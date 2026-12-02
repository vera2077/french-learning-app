using System.Text;
using System.Text.RegularExpressions;
using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>
/// Validates the in-memory curriculum and its file references against the content root.
/// For Pass 1 empty unit lists are allowed on A2/B1/B2/C1; A1 must be structurally valid
/// (present, with at least one unit containing at least one lesson).
/// </summary>
public sealed class ContentValidator : IContentValidator
{
    private static readonly Regex VersionPattern = new(
        @"^\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public ContentValidationResult Validate(Curriculum curriculum, string contentRoot)
    {
        var errors = new List<string>();
        int levelCount = 0;
        int lessonCount = 0;
        int audioReferenceCount = 0;

        if (curriculum is null)
        {
            errors.Add("Curriculum is null.");
            return new ContentValidationResult(false, errors, 0, 0, 0);
        }

        if (string.IsNullOrWhiteSpace(contentRoot) || !Directory.Exists(contentRoot))
        {
            errors.Add($"Content root does not exist: '{contentRoot}'.");
            return new ContentValidationResult(false, errors, 0, 0, 0);
        }

        var root = Path.GetFullPath(contentRoot);

        // File/encoding errors: the curriculum file must exist and be valid UTF-8.
        var curriculumPath = Path.Combine(root, ContentService.CurriculumFileName);
        if (!File.Exists(curriculumPath))
        {
            errors.Add($"Missing curriculum file: {curriculumPath}.");
        }
        else
        {
            try
            {
                _ = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                    .GetString(File.ReadAllBytes(curriculumPath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
            {
                errors.Add($"Curriculum file is not readable UTF-8: {curriculumPath}. {ex.Message}");
            }
        }

        // Curriculum-level fields.
        Require(errors, curriculum.Title, "curriculum.title");
        if (curriculum.SchemaVersion != CoreVersions.ContentSchemaVersion)
            errors.Add($"curriculum.schemaVersion is {curriculum.SchemaVersion}; expected {CoreVersions.ContentSchemaVersion}.");
        CheckVersion(errors, curriculum.Version, "curriculum.version");
        CheckVersion(errors, curriculum.MinimumAppVersion, "curriculum.minimumAppVersion");
        if (!string.Equals(curriculum.Version, CoreVersions.AppVersion, StringComparison.Ordinal))
            errors.Add($"curriculum.version is '{curriculum.Version}'; expected '{CoreVersions.AppVersion}'.");
        if (!string.Equals(curriculum.MinimumAppVersion, CoreVersions.AppVersion, StringComparison.Ordinal))
            errors.Add($"curriculum.minimumAppVersion is '{curriculum.MinimumAppVersion}'; expected '{CoreVersions.AppVersion}'.");

        if (curriculum.Levels is null)
        {
            errors.Add("curriculum.levels is null.");
            return new ContentValidationResult(false, errors, 0, 0, audioReferenceCount);
        }

        levelCount = curriculum.Levels.Count;
        var globalLessonIds = new HashSet<string>(StringComparer.Ordinal);
        var globalItemIds = new HashSet<string>(StringComparer.Ordinal);
        BuildGlobalIndex(curriculum, globalLessonIds, globalItemIds);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var levelCodes = new HashSet<CefrLevel>();
        int previousLevelOrder = -1;
        bool hasA1 = false;
        int a1Units = 0;
        int a1Lessons = 0;

        foreach (var level in curriculum.Levels)
        {
            if (level is null)
            {
                errors.Add("curriculum.levels contains a null level.");
                continue;
            }

            var levelName = $"level '{level.Code}'";

            if (!Enum.IsDefined(typeof(CefrLevel), level.Code))
                errors.Add($"{levelName}: invalid CEFR level value {(int)level.Code}.");
            if (!levelCodes.Add(level.Code))
                errors.Add($"{levelName}: duplicate level.");
            Require(errors, level.Title, $"{levelName}.title");
            Require(errors, level.Description, $"{levelName}.description");

            int order = LevelOrder(level.Code);
            if (order >= 0)
            {
                if (order <= previousLevelOrder)
                    errors.Add($"{levelName}: levels must be in CEFR order A1, A2, B1, B2, C1.");
                previousLevelOrder = order;
            }

            if (level.Code == CefrLevel.A1)
                hasA1 = true;
            if (level.Units is null)
            {
                errors.Add($"{levelName}.units is null.");
                continue;
            }

            if (level.Code == CefrLevel.A1)
                a1Units += level.Units.Count;

            foreach (var unit in level.Units)
            {
                if (unit is null)
                {
                    errors.Add($"{levelName}: contains a null unit.");
                    continue;
                }

                AddId(errors, ids, unit.Id, $"{levelName} unit");
                Require(errors, unit.Title, $"unit '{unit.Id}'.title");
                Require(errors, unit.Description, $"unit '{unit.Id}'.description");
                if (unit.CanDo is null || unit.CanDo.Count == 0)
                    errors.Add($"unit '{unit.Id}': canDo must contain at least one outcome.");
                else
                    RequireAllNonEmpty(errors, unit.CanDo, $"unit '{unit.Id}'.canDo");

                if (unit.Lessons is null)
                {
                    errors.Add($"unit '{unit.Id}'.lessons is null.");
                    continue;
                }

                if (level.Code == CefrLevel.A1)
                    a1Lessons += unit.Lessons.Count;

                var unitExerciseTypes = new HashSet<ExerciseType>();
                var unitSkills = new HashSet<Skill>();
                var unitSpeakingKinds = new HashSet<SpeakingTaskKind>();
                int unitSpeakingCount = 0;

                foreach (var lesson in unit.Lessons)
                {
                    if (lesson is null)
                    {
                        errors.Add($"unit '{unit.Id}': contains a null lesson.");
                        continue;
                    }

                    lessonCount++;
                    var lessonName = $"lesson '{lesson.Id}'";
                    AddId(errors, ids, lesson.Id, lessonName);
                    Require(errors, lesson.Title, $"{lessonName}.title");
                    Require(errors, lesson.Topic, $"{lessonName}.topic");
                    Require(errors, lesson.Summary, $"{lessonName}.summary");

                    // Unit link: a lesson must belong to the unit that contains it.
                    if (!string.Equals(lesson.UnitId, unit.Id, StringComparison.Ordinal))
                        errors.Add($"{lessonName}: unitId '{lesson.UnitId}' does not match containing unit '{unit.Id}'.");

                    if (lesson.Grammar is null)
                        errors.Add($"{lessonName}.grammar is null.");
                    else
                        foreach (var grammar in lesson.Grammar)
                        {
                            if (grammar is null) { errors.Add($"{lessonName}: null grammar point."); continue; }
                            AddId(errors, ids, grammar.Id, $"{lessonName} grammar point");
                            Require(errors, grammar.Title, $"grammar point '{grammar.Id}'.title");
                            Require(errors, grammar.Explanation, $"grammar point '{grammar.Id}'.explanation");
                            if (grammar.Examples is null || grammar.Examples.Count == 0)
                                errors.Add($"grammar point '{grammar.Id}': examples must not be empty.");
                            else
                                RequireAllNonEmpty(errors, grammar.Examples, $"grammar point '{grammar.Id}'.examples");
                        }

                    if (lesson.Vocabulary is null)
                        errors.Add($"{lessonName}.vocabulary is null.");
                    else
                        foreach (var vocab in lesson.Vocabulary)
                        {
                            if (vocab is null) { errors.Add($"{lessonName}: null vocabulary item."); continue; }
                            var where = $"vocabulary '{vocab.Id}'";
                            AddId(errors, ids, vocab.Id, where);
                            Require(errors, vocab.French, $"{where}.french");
                            Require(errors, vocab.English, $"{where}.english");
                            Require(errors, vocab.ExampleFrench, $"{where}.exampleFrench");
                            Require(errors, vocab.ExampleEnglish, $"{where}.exampleEnglish");
                            CheckAudio(errors, root, vocab.AudioFile, $"{where}.audioFile", ref audioReferenceCount);
                        }

                    if (lesson.Sections is null || lesson.Sections.Count == 0)
                        errors.Add($"{lessonName}.sections must contain at least one section.");
                    else
                        foreach (var section in lesson.Sections)
                        {
                            if (section is null) { errors.Add($"{lessonName}: null section."); continue; }
                            var sectionWhere = $"section '{section.Id}'";
                            AddId(errors, ids, section.Id, sectionWhere);
                            if (!string.IsNullOrWhiteSpace(section.Id) && !string.IsNullOrWhiteSpace(lesson.Id) &&
                                !section.Id.StartsWith(lesson.Id + "-", StringComparison.Ordinal))
                                errors.Add($"{sectionWhere}: id must start with parent lesson ID '{lesson.Id}-'.");
                            if (!Enum.IsDefined(typeof(LectureSectionKind), section.Kind))
                                errors.Add($"{sectionWhere}: invalid section kind {(int)section.Kind}.");
                            Require(errors, section.Title, $"{sectionWhere}.title");
                            Require(errors, section.Objective, $"{sectionWhere}.objective");
                            if (section.EstimatedMinutes <= 0)
                                errors.Add($"{sectionWhere}: estimatedMinutes must be positive.");
                            if (section.Blocks is null || section.Blocks.Count == 0)
                                errors.Add($"{sectionWhere}: blocks must not be empty.");
                            else
                                foreach (var block in section.Blocks)
                                {
                                    if (block is null) { errors.Add($"{sectionWhere}: null lecture block."); continue; }
                                    ValidateLectureBlock(errors, ids, root, block, lesson, sectionWhere, ref audioReferenceCount);
                                }
                        }

                    if (lesson.Objectives is not null &&
                        (lesson.Objectives.Count < 2 || lesson.Objectives.Count > 4))
                        errors.Add($"{lessonName}: objectives must contain two to four outcomes.");
                    if (lesson.EstimatedMinutes < 0)
                        errors.Add($"{lessonName}: estimatedMinutes must not be negative.");

                    if (lesson.Exercises is null || lesson.Exercises.Count < 4)
                        errors.Add($"{lessonName}: at least four exercises are required.");
                    else
                    {
                        var lessonTypes = new HashSet<ExerciseType>();
                        foreach (var exercise in lesson.Exercises)
                        {
                            if (exercise is null) { errors.Add($"{lessonName}: null exercise."); continue; }
                            ValidateExercise(errors, ids, root, exercise, lessonName, ref audioReferenceCount);
                            lessonTypes.Add(exercise.Type);
                            unitExerciseTypes.Add(exercise.Type);
                            unitSkills.Add(exercise.Skill);
                        }
                        if (lessonTypes.Count < 3)
                            errors.Add($"{lessonName}: at least three exercise types are required.");
                    }

                    int lessonSpeakingCount = 0;
                    if (lesson.Speaking is not null)
                        foreach (var task in lesson.Speaking)
                        {
                            if (task is null) { errors.Add($"{lessonName}: null speaking task."); continue; }
                            ValidateSpeakingTask(errors, ids, task, lesson);
                            lessonSpeakingCount++;
                            unitSpeakingCount++;
                            unitSpeakingKinds.Add(task.Kind);
                        }
                    if (lessonSpeakingCount < 1)
                        errors.Add($"{lessonName}: at least one speaking task is required.");
                }

                // The a2-u2 pilot excludes authentic dialogue: DialogueCompletion is
                // rejected outright, so only the seven permitted types are required.
                var isDialogueFreePilot = string.Equals(unit.Id, "a2-u2", StringComparison.Ordinal);
                var requiredTypeCount = Enum.GetValues<ExerciseType>().Length - (isDialogueFreePilot ? 1 : 0);
                if (unitExerciseTypes.Count < requiredTypeCount)
                    errors.Add(isDialogueFreePilot
                        ? $"unit '{unit.Id}': all seven permitted exercise types must be covered (DialogueCompletion is excluded)."
                        : $"unit '{unit.Id}': all eight exercise types must be covered.");
                if (unitSkills.Count < Enum.GetValues<Skill>().Length)
                    errors.Add($"unit '{unit.Id}': all five skills must be covered.");
                if (unitSpeakingCount < 1)
                    errors.Add($"unit '{unit.Id}': at least one speaking task is required.");
                if (unitSpeakingKinds.Count < Enum.GetValues<SpeakingTaskKind>().Length)
                    errors.Add($"unit '{unit.Id}': all four speaking task kinds must be covered.");

                ValidateMasteryUnit(errors, ids, root, unit, globalLessonIds, globalItemIds, ref audioReferenceCount);
            }
        }

        // A1 must be structurally valid for Pass 1; other levels may be empty.
        if (!hasA1)
            errors.Add("A1 level is required.");
        if (hasA1 && a1Units == 0)
            errors.Add("A1 must contain at least one unit.");
        if (hasA1 && a1Units > 0 && a1Lessons == 0)
            errors.Add("A1 must contain at least one lesson.");

        return new ContentValidationResult(errors.Count == 0, errors, levelCount, lessonCount, audioReferenceCount);
    }

    private static void BuildGlobalIndex(
        Curriculum curriculum, HashSet<string> lessonIds, HashSet<string> itemIds)
    {
        foreach (var level in curriculum.Levels ?? Array.Empty<Level>())
        {
            if (level?.Units is null)
                continue;
            foreach (var unit in level.Units)
            {
                if (unit is null)
                    continue;
                foreach (var lesson in unit.Lessons ?? Array.Empty<Lesson>())
                {
                    if (string.IsNullOrEmpty(lesson?.Id))
                        continue;
                    lessonIds.Add(lesson.Id);
                    foreach (var exercise in lesson.Exercises ?? Array.Empty<Exercise>())
                        if (!string.IsNullOrEmpty(exercise?.Id)) itemIds.Add(exercise.Id);
                    foreach (var task in lesson.Speaking ?? Array.Empty<SpeakingTask>())
                        if (!string.IsNullOrEmpty(task?.Id)) itemIds.Add(task.Id);
                }
                foreach (var item in unit.InputLibrary ?? Array.Empty<InputLibraryItem>())
                    foreach (var check in item?.Checks ?? Array.Empty<InputCheck>())
                        if (!string.IsNullOrEmpty(check?.Id)) itemIds.Add(check.Id);
                foreach (var pack in unit.TaskPacks ?? Array.Empty<TaskPack>())
                    if (!string.IsNullOrEmpty(pack?.Id)) itemIds.Add(pack.Id);
                foreach (var descriptor in unit.CanDoGraph ?? Array.Empty<CanDoDescriptor>())
                    if (!string.IsNullOrEmpty(descriptor?.Id)) itemIds.Add(descriptor.Id);
            }
        }
    }

    /// <summary>Validates schema-3 mastery content for one unit.</summary>
    private static void ValidateMasteryUnit(
        List<string> errors,
        HashSet<string> ids,
        string root,
        Unit unit,
        HashSet<string> globalLessonIds,
        HashSet<string> globalItemIds,
        ref int audioReferenceCount)
    {
        var unitName = $"unit '{unit.Id}'";
        var prefix = string.IsNullOrWhiteSpace(unit.Id) ? string.Empty : unit.Id + "-";
        var lessons = unit.Lessons ?? Array.Empty<Lesson>();
        var lessonIds = new HashSet<string>(
            lessons.Where(l => l is not null && !string.IsNullOrEmpty(l.Id)).Select(l => l!.Id), StringComparer.Ordinal);
        var exerciseIds = new HashSet<string>(
            lessons.SelectMany(l => l?.Exercises ?? Array.Empty<Exercise>())
                .Where(e => e is not null && !string.IsNullOrEmpty(e.Id)).Select(e => e!.Id), StringComparer.Ordinal);
        var autoGradedIds = new HashSet<string>(
            lessons.SelectMany(l => l?.Exercises ?? Array.Empty<Exercise>())
                .Where(e => e is not null && e.Type != ExerciseType.Writing && !string.IsNullOrEmpty(e.Id))
                .Select(e => e!.Id), StringComparer.Ordinal);
        var vocabularyIds = new HashSet<string>(
            lessons.SelectMany(l => l?.Vocabulary ?? Array.Empty<VocabularyItem>())
                .Where(v => v is not null && !string.IsNullOrEmpty(v.Id)).Select(v => v!.Id), StringComparer.Ordinal);
        var grammarIds = new HashSet<string>(
            lessons.SelectMany(l => l?.Grammar ?? Array.Empty<GrammarPoint>())
                .Where(g => g is not null && !string.IsNullOrEmpty(g.Id)).Select(g => g!.Id), StringComparer.Ordinal);
        var descriptors = unit.CanDoGraph ?? Array.Empty<CanDoDescriptor>();
        var descriptorIds = new HashSet<string>(
            descriptors.Where(d => d is not null && !string.IsNullOrEmpty(d.Id)).Select(d => d!.Id), StringComparer.Ordinal);
        var inputItems = unit.InputLibrary ?? Array.Empty<InputLibraryItem>();
        var checkIds = new HashSet<string>(
            inputItems.SelectMany(i => i?.Checks ?? Array.Empty<InputCheck>())
                .Where(c => c is not null && !string.IsNullOrEmpty(c.Id)).Select(c => c!.Id), StringComparer.Ordinal);
        var packs = unit.TaskPacks ?? Array.Empty<TaskPack>();
        var taskIds = new HashSet<string>(
            packs.Where(p => p is not null && !string.IsNullOrEmpty(p.Id)).Select(p => p!.Id), StringComparer.Ordinal);

        void MasteryId(string? id, string where)
        {
            AddId(errors, ids, id, where);
            if (!string.IsNullOrWhiteSpace(id) && prefix.Length > 0 && !id.StartsWith(prefix, StringComparison.Ordinal))
                errors.Add($"{where}: id must start with unit ID '{prefix}'.");
        }

        void CheckRule(EvidenceRule rule, string where)
        {
            if (rule.MinFirstAttemptSuccesses < 0 || rule.MinFirstAttemptSuccesses > 20)
                errors.Add($"{where}: minFirstAttemptSuccesses is outside 0-20.");
            if (rule.MinDelayedSuccesses < 0 || rule.MinDelayedSuccesses > 20)
                errors.Add($"{where}: minDelayedSuccesses is outside 0-20.");
            if (rule.MinCumulativeSuccesses < 0 || rule.MinCumulativeSuccesses > 20)
                errors.Add($"{where}: minCumulativeSuccesses is outside 0-20.");
            if (rule.MinArtefacts < 0 || rule.MinArtefacts > 20)
                errors.Add($"{where}: minArtefacts is outside 0-20.");
            if (rule.RecencyDays < 1 || rule.RecencyDays > 365)
                errors.Add($"{where}: recencyDays is outside 1-365.");
        }

        // Descriptors.
        var parentGraph = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var descriptor in descriptors)
        {
            if (descriptor is null) { errors.Add($"{unitName}: null can-do descriptor."); continue; }
            var where = $"can-do '{descriptor.Id}'";
            MasteryId(descriptor.Id, where);
            if (!Enum.IsDefined(typeof(CefrLevel), descriptor.Level)) errors.Add($"{where}: invalid level.");
            if (!Enum.IsDefined(typeof(CanDoActivityMode), descriptor.Mode)) errors.Add($"{where}: invalid mode.");
            else if (descriptor.Mode is CanDoActivityMode.Interaction or CanDoActivityMode.OnlineInteraction)
                errors.Add($"{where}: interaction modes are reserved and rejected in schema 3.");
            if (descriptor.Skills is null || descriptor.Skills.Count == 0)
                errors.Add($"{where}: at least one skill is required.");
            else
                foreach (var skill in descriptor.Skills)
                    if (!Enum.IsDefined(typeof(Skill), skill)) errors.Add($"{where}: invalid skill {(int)skill}.");
            Require(errors, descriptor.Text, $"{where}.text");
            Require(errors, descriptor.Provenance, $"{where}.provenance");
            CheckRule(descriptor.EvidenceRule ?? new EvidenceRule(), where);

            var parents = new List<string>();
            foreach (var parentId in descriptor.ParentIds ?? Array.Empty<string>())
            {
                if (!descriptorIds.Contains(parentId))
                    errors.Add($"{where}: parent '{parentId}' is not a descriptor in this unit.");
                parents.Add(parentId);
            }
            if (!string.IsNullOrEmpty(descriptor.Id))
                parentGraph[descriptor.Id] = parents;
        }
        if (HasCycle(parentGraph))
            errors.Add($"{unitName}: can-do parent relationships contain a cycle.");

        // Edges.
        var edgeGraph = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var endpoints = new HashSet<string>(lessonIds, StringComparer.Ordinal);
        endpoints.UnionWith(descriptorIds);
        endpoints.UnionWith(exerciseIds);
        endpoints.UnionWith(checkIds);
        endpoints.UnionWith(taskIds);
        foreach (var edge in unit.CanDoEdges ?? Array.Empty<CanDoEdge>())
        {
            if (edge is null) { errors.Add($"{unitName}: null can-do edge."); continue; }
            var where = $"can-do edge '{edge.Id}'";
            MasteryId(edge.Id, where);
            if (!Enum.IsDefined(typeof(CanDoEdgeKind), edge.Kind))
                errors.Add($"{where}: invalid edge kind {(int)edge.Kind}.");
            if (!endpoints.Contains(edge.FromId)) errors.Add($"{where}: fromId '{edge.FromId}' is not a valid endpoint.");
            if (!endpoints.Contains(edge.ToId)) errors.Add($"{where}: toId '{edge.ToId}' is not a valid endpoint.");
            if (edge.Kind is CanDoEdgeKind.Teaches or CanDoEdgeKind.Reviews && !string.IsNullOrEmpty(edge.FromId))
            {
                if (!edgeGraph.TryGetValue(edge.FromId, out var targets))
                    edgeGraph[edge.FromId] = targets = new List<string>();
                targets.Add(edge.ToId);
            }
        }
        if (HasCycle(edgeGraph))
            errors.Add($"{unitName}: teaches/reviews can-do edges contain a cycle.");

        // Input library.
        foreach (var item in inputItems)
        {
            if (item is null) { errors.Add($"{unitName}: null input item."); continue; }
            var where = $"input '{item.Id}'";
            MasteryId(item.Id, where);
            if (!lessonIds.Contains(item.LessonId))
                errors.Add($"{where}: lessonId '{item.LessonId}' must resolve in the same unit.");
            if (!Enum.IsDefined(typeof(InputMode), item.Mode)) errors.Add($"{where}: invalid input mode {(int)item.Mode}.");
            Require(errors, item.Title, $"{where}.title");
            Require(errors, item.French, $"{where}.french");
            Require(errors, item.English, $"{where}.english");

            if (item.Mode == InputMode.Reading)
            {
                if (!string.IsNullOrWhiteSpace(item.AudioFile))
                    errors.Add($"{where}: reading input must not have audio.");
            }
            else if (string.IsNullOrWhiteSpace(item.AudioFile))
                errors.Add($"{where}: narrated input requires an audioFile.");
            else
                CheckAudio(errors, root, item.AudioFile, $"{where}.audioFile", ref audioReferenceCount);

            var checks = item.Checks ?? Array.Empty<InputCheck>();
            if (checks.Count is < 1 or > 4)
                errors.Add($"{where}: between one and four checks are required.");
            foreach (var check in checks)
            {
                if (check is null) { errors.Add($"{where}: null input check."); continue; }
                var checkWhere = $"input check '{check.Id}'";
                MasteryId(check.Id, checkWhere);
                Require(errors, check.Prompt, $"{checkWhere}.prompt");
                Require(errors, check.Explanation, $"{checkWhere}.explanation");
                if (!Enum.IsDefined(typeof(Skill), check.Skill))
                    errors.Add($"{checkWhere}: invalid skill {(int)check.Skill}.");
                if (check.Options is null || check.Options.Count is < 2 or > 4)
                    errors.Add($"{checkWhere}: between two and four options are required.");
                else
                {
                    if (!check.Options.Contains(check.Answer, StringComparer.Ordinal))
                        errors.Add($"{checkWhere}: answer must be one of the options.");
                    var normalized = check.Options.Select(Normalize).Where(x => x.Length > 0).ToList();
                    if (normalized.Count != normalized.Distinct(StringComparer.Ordinal).Count())
                        errors.Add($"{checkWhere}: normalized option collision.");
                }
            }
            CheckUnitRefs(errors, item.VocabularyIds, vocabularyIds, $"{where}.vocabularyId");
            CheckUnitRefs(errors, item.GrammarIds, grammarIds, $"{where}.grammarId");
            CheckUnitRefs(errors, item.CanDoIds, descriptorIds, $"{where}.canDoId");
        }

        // Task packs.
        foreach (var pack in packs)
        {
            if (pack is null) { errors.Add($"{unitName}: null task pack."); continue; }
            var where = $"task pack '{pack.Id}'";
            MasteryId(pack.Id, where);
            if (!lessonIds.Contains(pack.LessonId))
                errors.Add($"{where}: lessonId '{pack.LessonId}' must resolve in the same unit.");
            Require(errors, pack.Title, $"{where}.title");
            Require(errors, pack.ScenarioEnglish, $"{where}.scenarioEnglish");
            if (!Enum.IsDefined(typeof(TaskArtefactType), pack.ArtefactType))
                errors.Add($"{where}: invalid artefact type {(int)pack.ArtefactType}.");
            var rubric = pack.Rubric ?? Array.Empty<RubricCriterion>();
            if (rubric.Count is < 3 or > 4)
                errors.Add($"{where}: rubric must contain three or four criteria.");
            foreach (var criterion in rubric)
            {
                if (criterion is null) { errors.Add($"{where}: null rubric criterion."); continue; }
                MasteryId(criterion.Id, $"{where} criterion");
                Require(errors, criterion.Text, $"{where} criterion text");
                Require(errors, criterion.Guidance, $"{where} criterion guidance");
            }
            if (pack.ArtefactType == TaskArtefactType.Text)
                Require(errors, pack.ModelText, $"{where}.modelText");
            else if (!string.IsNullOrWhiteSpace(pack.ModelText))
                errors.Add($"{where}: recording tasks must not have modelText.");
            CheckUnitRefs(errors, pack.InputIds, inputItems.Select(i => i?.Id).Where(x => x is not null).Select(x => x!), $"{where}.inputId");
            CheckUnitRefs(errors, pack.CanDoIds, descriptorIds, $"{where}.canDoId");
        }

        // Cumulative check.
        var cumulative = unit.CumulativeCheck;
        if (cumulative is not null)
        {
            var where = $"cumulative check '{cumulative.Id}'";
            MasteryId(cumulative.Id, where);
            Require(errors, cumulative.Title, $"{where}.title");
            Require(errors, cumulative.Description, $"{where}.description");
            var itemList = cumulative.ItemIds ?? Array.Empty<string>();
            if (itemList.Count == 0) errors.Add($"{where}: itemIds must not be empty.");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in itemList)
            {
                if (string.IsNullOrWhiteSpace(id) || (!autoGradedIds.Contains(id) && !checkIds.Contains(id)))
                    errors.Add($"{where}: item '{id}' is not an auto-graded item in this unit.");
                if (!seen.Add(id)) errors.Add($"{where}: duplicate item '{id}'.");
            }
            if (itemList.Contains(cumulative.Id, StringComparer.Ordinal))
                errors.Add($"{where}: itemIds must not contain the cumulative check ID.");
            CheckUnitRefs(errors, cumulative.CanDoIds, descriptorIds, $"{where}.canDoId");
        }

        // Spiral links (may cross units).
        foreach (var link in unit.SpiralLinks ?? Array.Empty<SpiralLink>())
        {
            if (link is null) { errors.Add($"{unitName}: null spiral link."); continue; }
            var where = $"spiral link '{link.Id}'";
            MasteryId(link.Id, where);
            if (!globalLessonIds.Contains(link.FromLessonId))
                errors.Add($"{where}: fromLessonId '{link.FromLessonId}' is unknown.");
            if (!globalLessonIds.Contains(link.ToLessonId))
                errors.Add($"{where}: toLessonId '{link.ToLessonId}' is unknown.");
            foreach (var id in link.ItemIds ?? Array.Empty<string>())
                if (!globalItemIds.Contains(id)) errors.Add($"{where}: item '{id}' is unknown.");
        }

        foreach (var lesson in lessons)
        {
            if (lesson is null)
                continue;
            foreach (var id in lesson.SpiralFromLessonIds ?? Array.Empty<string>())
                if (!globalLessonIds.Contains(id))
                    errors.Add($"lesson '{lesson.Id}': spiralFromLessonId '{id}' is unknown.");
            foreach (var id in lesson.RecycledItemIds ?? Array.Empty<string>())
                if (!globalItemIds.Contains(id))
                    errors.Add($"lesson '{lesson.Id}': recycledItemId '{id}' is unknown.");
        }

        // Scoped authentic-dialogue exclusion.
        if (string.Equals(unit.Id, "a2-u2", StringComparison.Ordinal))
        {
            foreach (var lesson in lessons)
            {
                if (lesson is null)
                    continue;
                foreach (var section in lesson.Sections ?? Array.Empty<LectureSection>())
                    foreach (var block in section?.Blocks ?? Array.Empty<LectureBlock>())
                        if (block is not null && block.Kind == LectureBlockKind.Dialogue)
                            errors.Add($"{unitName}: Dialogue blocks are not allowed.");
                foreach (var exercise in lesson.Exercises ?? Array.Empty<Exercise>())
                    if (exercise?.Type == ExerciseType.DialogueCompletion)
                        errors.Add($"{unitName}: DialogueCompletion exercises are not allowed.");
            }
        }
    }

    private static void CheckUnitRefs(
        List<string> errors, IReadOnlyList<string>? refs, IEnumerable<string> valid, string label)
    {
        var known = new HashSet<string>(valid, StringComparer.Ordinal);
        foreach (var id in refs ?? Array.Empty<string>())
            if (!known.Contains(id)) errors.Add($"{label} '{id}' does not resolve in the same unit.");
    }

    private static string Normalize(string value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();

    private static bool HasCycle(Dictionary<string, List<string>> graph)
    {
        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        bool Visit(string node)
        {
            if (state.TryGetValue(node, out var value))
                return value == 1;
            state[node] = 1;
            if (graph.TryGetValue(node, out var targets))
                foreach (var target in targets)
                    if (Visit(target)) return true;
            state[node] = 2;
            return false;
        }
        foreach (var node in graph.Keys)
            if (Visit(node)) return true;
        return false;
    }

    /// <summary>
    /// Validates one schema-2 lecture block. Spoken kinds require French model text and an
    /// existing MP3; non-spoken kinds prohibit audio and do not require French. All linked
    /// exercise/vocabulary/grammar IDs must resolve inside the same lesson.
    /// </summary>
    private static void ValidateLectureBlock(
        List<string> errors,
        HashSet<string> ids,
        string root,
        LectureBlock block,
        Lesson lesson,
        string sectionWhere,
        ref int audioReferenceCount)
    {
        var where = $"lecture block '{block.Id}'";
        AddId(errors, ids, block.Id, where);
        if (!string.IsNullOrWhiteSpace(block.Id) && !string.IsNullOrWhiteSpace(lesson.Id) &&
            !block.Id.StartsWith(lesson.Id + "-", StringComparison.Ordinal))
            errors.Add($"{where}: id must start with parent lesson ID '{lesson.Id}-'.");
        if (!Enum.IsDefined(typeof(LectureBlockKind), block.Kind))
            errors.Add($"{where}: invalid block kind {(int)block.Kind}.");
        Require(errors, block.English, $"{where}.english");
        if (block.Title is not null)
            Require(errors, block.Title, $"{where}.title");

        if (IsSpokenBlock(block.Kind))
        {
            Require(errors, block.French, $"{where}.french (required for a spoken block)");
            if (string.IsNullOrWhiteSpace(block.AudioFile))
                errors.Add($"{where}: audioFile is required for a spoken block.");
            else
                CheckAudio(errors, root, block.AudioFile, $"{where}.audioFile", ref audioReferenceCount);
        }
        else if (!string.IsNullOrWhiteSpace(block.AudioFile))
        {
            errors.Add($"{where}: non-spoken blocks must not set audioFile.");
        }

        var exerciseIds = new HashSet<string>(
            (lesson.Exercises ?? Array.Empty<Exercise>()).Where(e => e is not null).Select(e => e!.Id),
            StringComparer.Ordinal);
        CheckLinks(errors, block.ExerciseIds, exerciseIds, "exerciseId", where);
        if (block.Kind == LectureBlockKind.Checkpoint &&
            (block.ExerciseIds is null || block.ExerciseIds.Count == 0))
            errors.Add($"{where}: checkpoint blocks require at least one exerciseId.");

        var vocabularyIds = new HashSet<string>(
            (lesson.Vocabulary ?? Array.Empty<VocabularyItem>()).Where(v => v is not null).Select(v => v!.Id),
            StringComparer.Ordinal);
        var grammarIds = new HashSet<string>(
            (lesson.Grammar ?? Array.Empty<GrammarPoint>()).Where(g => g is not null).Select(g => g!.Id),
            StringComparer.Ordinal);
        CheckLinks(errors, block.VocabularyIds, vocabularyIds, "vocabularyId", where);
        CheckLinks(errors, block.GrammarIds, grammarIds, "grammarId", where);
    }

    private static bool IsSpokenBlock(LectureBlockKind kind) => kind is
        LectureBlockKind.Explanation or LectureBlockKind.Example or LectureBlockKind.Dialogue or
        LectureBlockKind.PracticePrompt or LectureBlockKind.Listening or LectureBlockKind.Reading or
        LectureBlockKind.GuidedPractice;

    private static void CheckLinks(
        List<string> errors, IReadOnlyList<string>? links, HashSet<string> valid, string label, string where)
    {
        if (links is null)
            return;
        foreach (var id in links)
            if (string.IsNullOrWhiteSpace(id) || !valid.Contains(id))
                errors.Add($"{where}: {label} '{id}' must reference an item in the same lesson.");
    }

    /// <summary>
    /// Speaking tasks are text-only. Their IDs join the global uniqueness set and must
    /// carry the parent lesson prefix. ModelItemId must point at a block or vocabulary
    /// item in the same lesson; no media field is validated or required.
    /// </summary>
    private static void ValidateSpeakingTask(
        List<string> errors, HashSet<string> ids, SpeakingTask task, Lesson lesson)
    {
        var where = $"speaking task '{task.Id}'";
        AddId(errors, ids, task.Id, where);
        if (!string.IsNullOrWhiteSpace(task.Id) && !string.IsNullOrWhiteSpace(lesson.Id) &&
            !task.Id.StartsWith(lesson.Id + "-", StringComparison.Ordinal))
            errors.Add($"{where}: id must start with parent lesson ID '{lesson.Id}-'.");

        if (!Enum.IsDefined(typeof(SpeakingTaskKind), task.Kind))
            errors.Add($"{where}: invalid speaking task kind {(int)task.Kind}.");
        Require(errors, task.Title, $"{where}.title");
        Require(errors, task.French, $"{where}.french");
        Require(errors, task.EnglishGuidance, $"{where}.englishGuidance");
        Require(errors, task.Guidance, $"{where}.guidance");

        if (task.Checklist is null || task.Checklist.Count == 0)
            errors.Add($"{where}: checklist must contain at least one item.");
        else
            RequireAllNonEmpty(errors, task.Checklist, $"{where}.checklist");

        if (!string.IsNullOrWhiteSpace(task.ModelItemId))
        {
            // Traverse Sections directly: the computed Lecture getter assumes non-null
            // sections, and malformed content may already have recorded that error.
            var isBlock = lesson.Sections?.Any(section => section?.Blocks is not null &&
                section.Blocks.Any(block => block is not null &&
                    string.Equals(block.Id, task.ModelItemId, StringComparison.Ordinal))) == true;
            var isVocabulary = lesson.Vocabulary?.Any(word => word is not null &&
                string.Equals(word.Id, task.ModelItemId, StringComparison.Ordinal)) == true;
            if (!isBlock && !isVocabulary)
                errors.Add($"{where}: modelItemId '{task.ModelItemId}' must reference a lecture block or vocabulary item in the same lesson.");
        }
    }

    private static void ValidateExercise(
        List<string> errors,
        HashSet<string> ids,
        string root,
        Exercise exercise,
        string lessonName,
        ref int audioReferenceCount)
    {
        var where = $"exercise '{exercise.Id}'";
        AddId(errors, ids, exercise.Id, where);
        if (!Enum.IsDefined(typeof(ExerciseType), exercise.Type))
            errors.Add($"{where}: invalid exercise type {(int)exercise.Type}.");
        if (!Enum.IsDefined(typeof(Skill), exercise.Skill))
            errors.Add($"{where}: invalid skill {(int)exercise.Skill}.");
        Require(errors, exercise.Prompt, $"{where}.prompt");
        Require(errors, exercise.Explanation, $"{where}.explanation");

        // Dictation can keep its answer only in acceptableAnswers and always needs audio;
        // every other type requires an answer and treats audio as optional.
        if (exercise.Type != ExerciseType.Dictation)
        {
            Require(errors, exercise.Answer, $"{where}.answer");
            CheckAudio(errors, root, exercise.AudioFile, $"{where}.audioFile", ref audioReferenceCount);
        }

        if (exercise.Options is not null)
            RequireAllNonEmpty(errors, exercise.Options, $"{where}.options");
        if (exercise.AcceptableAnswers is not null)
            RequireAllNonEmpty(errors, exercise.AcceptableAnswers, $"{where}.acceptableAnswers");
        if (exercise.Tokens is not null)
            RequireAllNonEmpty(errors, exercise.Tokens, $"{where}.tokens");

        // Translation is bidirectional: French may be absent when the prompt is English
        // and the answer is French, so no per-type French requirement is applied here.
        switch (exercise.Type)
        {
            case ExerciseType.MultipleChoice:
                if (exercise.Options is null || exercise.Options.Count < 2)
                    errors.Add($"{where}: multiple-choice exercises require at least two options.");
                else if (!exercise.Options.Contains(exercise.Answer, StringComparer.Ordinal))
                    errors.Add($"{where}: answer must be one of the options for a multiple-choice exercise.");
                break;
            case ExerciseType.FillBlank:
                Require(errors, exercise.French, $"{where}.french (required for fill-in-the-blank)");
                break;
            case ExerciseType.WordOrder:
                if (exercise.Tokens is null || exercise.Tokens.Count < 2)
                    errors.Add($"{where}: word-order exercises require at least two tokens.");
                break;
            case ExerciseType.Dictation:
                if (string.IsNullOrWhiteSpace(exercise.Answer) && !HasAnyNonEmpty(exercise.AcceptableAnswers))
                    errors.Add($"{where}: dictation exercises require a non-empty answer or acceptableAnswers.");
                if (string.IsNullOrWhiteSpace(exercise.AudioFile))
                    errors.Add($"{where}: dictation exercises require an audioFile.");
                else
                    CheckAudio(errors, root, exercise.AudioFile, $"{where}.audioFile", ref audioReferenceCount);
                break;
            case ExerciseType.ReadingComprehension:
                Require(errors, exercise.French, $"{where}.french (reading passage)");
                if (exercise.Options is null || exercise.Options.Count < 2)
                    errors.Add($"{where}: reading comprehension exercises require at least two options.");
                else if (!exercise.Options.Contains(exercise.Answer, StringComparer.Ordinal))
                    errors.Add($"{where}: answer must be one of the options for a reading comprehension exercise.");
                break;
            case ExerciseType.Writing:
                Require(errors, exercise.Answer, $"{where}.answer (model answer)");
                if (exercise.Checklist is null || exercise.Checklist.Count < 3)
                    errors.Add($"{where}: writing exercises require a checklist with at least three items.");
                else
                    RequireAllNonEmpty(errors, exercise.Checklist, $"{where}.checklist");
                if (exercise.Options is not null)
                    errors.Add($"{where}: writing exercises must not have options.");
                if (exercise.Tokens is not null)
                    errors.Add($"{where}: writing exercises must not have tokens.");
                break;
            case ExerciseType.DialogueCompletion:
            {
                Require(errors, exercise.French, $"{where}.french");
                var optionsContainAnswer = exercise.Options is not null &&
                    exercise.Options.Contains(exercise.Answer, StringComparer.Ordinal);
                if (!optionsContainAnswer && !HasAnyNonEmpty(exercise.AcceptableAnswers))
                    errors.Add($"{where}: dialogue completion requires options containing the answer or non-empty acceptableAnswers.");
                break;
            }
        }
    }

    private static void CheckAudio(
        List<string> errors,
        string root,
        string? audioFile,
        string where,
        ref int audioReferenceCount)
    {
        if (audioFile is null)
            return; // optional audio reference

        audioReferenceCount++;
        if (string.IsNullOrWhiteSpace(audioFile))
        {
            errors.Add($"{where}: audio path is empty.");
            return;
        }

        if (Path.IsPathRooted(audioFile))
        {
            errors.Add($"{where}: audio path '{audioFile}' must be relative to the content root.");
            return;
        }

        var normalized = audioFile.Replace('\\', '/');
        foreach (var segment in normalized.Split('/'))
        {
            if (segment is ".." or "." or "")
            {
                errors.Add($"{where}: audio path '{audioFile}' contains an unsafe segment.");
                return;
            }
        }

        string full;
        try
        {
            full = Path.GetFullPath(Path.Combine(root, normalized));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            errors.Add($"{where}: invalid audio path '{audioFile}'. {ex.Message}");
            return;
        }

        var relative = Path.GetRelativePath(root, full);
        if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal))
        {
            errors.Add($"{where}: audio path '{audioFile}' escapes the content root.");
            return;
        }

        if (!string.Equals(Path.GetExtension(full), ".mp3", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"{where}: audio file '{audioFile}' must have a .mp3 extension.");
            return;
        }

        if (!File.Exists(full))
        {
            errors.Add($"{where}: audio file not found: {relative}.");
            return;
        }

        try
        {
            if (new FileInfo(full).Length == 0)
                errors.Add($"{where}: audio file is empty: {relative}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errors.Add($"{where}: cannot read audio file '{relative}'. {ex.Message}");
        }
    }

    private static void AddId(List<string> errors, HashSet<string> ids, string? id, string where)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            errors.Add($"{where}: id is required.");
            return;
        }
        if (!ids.Add(id))
            errors.Add($"{where}: duplicate id '{id}'.");
    }

    private static void Require(List<string> errors, string? value, string where)
    {
        if (string.IsNullOrWhiteSpace(value))
            errors.Add($"{where} is required.");
    }

    private static void RequireAllNonEmpty(List<string> errors, IEnumerable<string> values, string where)
    {
        foreach (var value in values)
            if (string.IsNullOrWhiteSpace(value))
                errors.Add($"{where} contains an empty value.");
    }

    private static bool HasAnyNonEmpty(IReadOnlyList<string>? values) =>
        values is not null && values.Any(value => !string.IsNullOrWhiteSpace(value));

    private static void CheckVersion(List<string> errors, string? version, string where)
    {
        if (string.IsNullOrWhiteSpace(version) || !VersionPattern.IsMatch(version))
            errors.Add($"{where} '{version}' is not a valid semantic version (major.minor.patch).");
    }

    private static int LevelOrder(CefrLevel code) => code switch
    {
        CefrLevel.A1 => 0,
        CefrLevel.A2 => 1,
        CefrLevel.B1 => 2,
        CefrLevel.B2 => 3,
        CefrLevel.C1 => 4,
        _ => -1
    };
}
