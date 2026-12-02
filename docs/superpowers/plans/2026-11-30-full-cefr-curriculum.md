# Full CEFR Curriculum Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (- [ ]) syntax for tracking.

**Goal:** Expand the offline French app from 6 units/36 lessons/263 cards to 30 units/180 lessons/2,567 cards with full C1-level breadth, one extended reading per unit, full audio and mastery instrumentation.

**Architecture:** Keep the existing WPF/MVVM shell and Core services. Add a level filter to the Units route, add a no-media validator mode, move app/content to 1.3.0, then author 24 new schema-3 unit files against one shared brief. The c1-u2 pilot proves the authoring pipeline before two parallel waves. Audio generation, full validation, smoke, UIA, packaging and docs close the release.

**Tech Stack:** C#/.NET 8 WPF, Python 3 standard library, edge-tts authoring-time audio, SQLite learner store, PowerShell UIA probes, existing portable packaging scripts.

**Spec:** docs/superpowers/specs/2026-11-30-full-cefr-curriculum-design.md

## Global Constraints

- Offline/personal app: no accounts, cloud sync, runtime AI, telemetry, streaks, ranks, admin, signing or paid services.
- Preserve all 989 legacy IDs, 30 legacy lessons, five legacy unit files and 405 legacy MP3s unchanged.
- Existing six units keep their IDs, JSON, audio and lesson shape. Do not rewrite them.
- App/content version 1.3.0. Content schema 3, database schema 2, backup format 1/schema 1 unchanged.
- No new database tables, schema migrations, backup-format changes or content-schema changes.
- No new test projects, CI pipelines, test harnesses or test-only app interfaces. Use the existing validator, smoke, UIA and packaged checks.
- One writer per unit file. The integrator alone edits content/curriculum.json, version files, tools, UI and docs.
- Reviewers are read-only. Repairs go through the unit's author session.
- No authentic dialogues. Pedagogical model dialogues and DialogueCompletion exercises are allowed, except a2-u2 keeps its existing no-dialogue rule.
- Runtime network is forbidden. edge-tts is used only during authoring.
- The workspace is not a Git repository. Do not run git commands or create commits; record evidence in goal.md and .slim/deepwork/french-learning-app/progress.md.
- Every command runs from C:/Users/melodi/hobby/FrenchLearningApp unless a step says otherwise.
- Use C:/Users/melodi/hobby/.dotnet/dotnet.exe for builds.

## File Structure

- tools/validate_content.py: add --no-media; keep full validation as the release gate.
- src/FrenchLearningApp.Core/CoreVersions.cs: app version 1.3.0.
- content/curriculum.json: version 1.3.0 and 24 new unit summaries.
- content/units/<unit-id>.json: one new unit per author; 24 new files.
- content/media/audio/<item-id>.mp3: generated audio, flat layout matching existing units.
- docs/content/unit-brief.md: binding authoring brief and acceptance rubric.
- docs/content/unit-template.json: structural skeleton with one worked example.
- src/FrenchLearningApp/ViewModels/SharedRows.cs: UnitPathRow gains LevelCode.
- src/FrenchLearningApp/ViewModels/PathViewModel.cs: level filter state and FilteredUnits.
- src/FrenchLearningApp/Views/PathView.xaml: filter chips; unit list binds FilteredUnits.
- src/FrenchLearningApp/Services/Diagnostics/SmokeDiagnostic.cs: version assertions use CoreVersions; content prefix asserts 64 hex characters.
- C:/Users/melodi/AppData/Local/Temp/opencode/fla-ui-mastery.ps1: temporary UIA probe updated for level filters and 30 units.
- docs/CEFR_SCOPE.md, README.md, goal.md, docs/VERIFICATION_PLAN.md, docs/ARCHITECTURE.md, docs/UI_CONTRACT.md, docs/PORTABLE_RELEASE.md: release documentation.
- .slim/deepwork/french-learning-app/progress.md: lane and evidence tracker.

## Unit Roster

Each row defines the six lesson titles, the two grammar points, the extended reading topic and the L6 task. Vocabulary is 16 cards per lesson chosen from the unit's lexical field; every card needs French, English, IPA, gender where relevant, example French, example English and audio. Every unit uses the standard lesson arc: L1 Orientation, L2 Input and noticing, L3 Language focus, L4 Interaction, L5 Production, L6 Consolidation.

| Unit | Theme | Lesson titles | Grammar | Reading | L6 task |
|---|---|---|---|---|---|
| a1-u2 | Family and people | Meet my family; This is my sister; My, your, his; Talking about people; A family photo; Family review | être and avoir; possessive adjectives | A short family portrait, 80–150 words | Five-sentence family introduction |
| a1-u3 | Home and everyday objects | Rooms in my home; There is, there are; Furniture and objects; Where is it?; My room; Home review | il y a; prepositions of place | A simple home listing, 80–150 words | Describe your room |
| a1-u4 | Food, café and shopping | At the café; I would like; Food and quantities; At the market; A shopping list; Food review | partitive articles; je voudrais | A café menu and market notice, 80–150 words | Café order and shopping list |
| a1-u5 | Daily routine and time | My day; Telling the time; Morning to evening; Making an appointment; A busy week; Routine review | reflexive verbs; time expressions | A weekly schedule, 80–150 words | Your daily schedule |
| a1-u6 | Town, directions and travel | Places in town; Where are you going?; Asking the way; Buying a ticket; A day out; Town review | aller + à; imperative directions | A short town guide, 80–150 words | A one-day itinerary |
| a2-u3 | Shopping, money and clothes | Clothes; Sizes and colours; Comparing; Returns and exchanges; A shopping trip; Review | comparatives; demonstrative adjectives | A shop returns policy, 150–250 words | Return message and shopping dialogue |
| a2-u4 | Health, body and appointments | The body; Aches and pains; At the doctor; Pharmacy advice; Healthy habits; Review | avoir mal à; imperative advice | A health-centre notice, 150–250 words | Appointment request and advice |
| a2-u5 | Work, study and plans | Jobs; Plans; Studies; A simple interview; A profile message; Review | futur proche; depuis | A training-course page, 150–250 words | Profile and study plan |
| a2-u6 | Past events and leisure | Weekend activities; The passé composé; Telling a story; Invitations; A diary entry; Review | passé composé with avoir/être; time markers | A weekend diary, 150–250 words | Diary entry |
| b1-u2 | Housing and neighbourhood | Finding a home; Describing a home; Qui, que, où; A problem with the flat; Neighbourhood guide; Review | relative pronouns; comparatives | A neighbourhood profile, 250–400 words | Complaint email |
| b1-u3 | Education and learning | The school system; Learning goals; Comparing options; In the classroom; A study plan; Review | si + present/future; il faut | A course prospectus, 250–400 words | Study plan |
| b1-u4 | Work and careers | The job search; Experience; Polite requests; The interview; The cover letter; Review | conditionnel de politesse; depuis and il y a | A job advert, 250–400 words | Cover letter |
| b1-u5 | Media, technology and opinion | Media today; Giving an opinion; Agreeing and disagreeing; Discussing a story; A review; Review | subjunctive introduction; connectors | A media analysis, 250–400 words | Review article |
| b1-u6 | Travel, problems and solutions | Travel plans; When things go wrong; Finding solutions; Making a complaint; A new itinerary; Review | si + present/future; y and en | A travel-problem story, 250–400 words | Complaint and alternative itinerary |
| b2-u2 | Society and inequality | Social facts; The subjunctive; Building an argument; The debate; The op-ed; Review | subjunctive; concession | A social-policy article, 400–600 words | Op-ed |
| b2-u3 | Economy and work | Economic trends; The passive; Work and pay; Negotiation; The report; Review | passive voice; cause and consequence | An economy briefing, 400–600 words | Analytical report |
| b2-u4 | Science, health and technology | Discoveries; Hypothesis; The conditional; Ethics; The explainer; Review | conditional; nominalization | A science feature, 400–600 words | Explainer |
| b2-u5 | Politics, law and justice | Institutions; Rights; The law; The debate; The open letter; Review | passive and gerund; modal nuance | A rights case study, 400–600 words | Open letter |
| b2-u6 | Arts and culture | The arts; Describing a work; Interpretation; The critique; The review; Review | comparatives and superlatives; adjective nuance | An arts review, 400–600 words | Critical review |
| c1-u2 | Debate and argumentation (pilot) | The shape of an argument; Concede and qualify; Refute with evidence; The debate; The opinion essay; Consolidation: argue and reflect | concession; rhetorical structure | A debate brief, 600–900 words | Argumentative essay |
| c1-u3 | Academic and scientific writing | Academic style; Hedging claims; Using sources; The abstract; The literature review; Consolidation: write and revise | nominalization; impersonal and passive | A research summary, 600–900 words | Abstract |
| c1-u4 | Ethics, policy and global affairs | Values and dilemmas; Policy options; Stakeholders; The negotiation; The policy brief; Consolidation: recommend and justify | modal nuance; conditional | A policy dilemma, 600–900 words | Policy brief |
| c1-u5 | Environment, research and data | Climate and evidence; Reading data; Cause and effect; The research meeting; The data report; Consolidation: present findings | cause and effect; figures and trends | An environment report, 600–900 words | Data report |
| c1-u6 | Identity, memory and culture | Identity; Memory; Narrative voice; The interview; The memoir; Consolidation: perform and reflect | tense harmony; emphasis | A cultural essay, 600–900 words | Memoir or speech |

## Unit Authoring Protocol

Every unit task uses this protocol. The unit task supplies the roster row and any unit-specific notes.

1. Read the spec, docs/content/unit-brief.md, docs/content/unit-template.json and content/units/a2-u2.json. Do not copy a2-u2 text; copy its structure and quality bar.
2. Create only content/units/<unit-id>.json. Use the exact roster theme, six lesson titles, grammar points, reading topic and task.
3. Use 6 lessons, 4 sections per lesson, 8–12 blocks per lesson, 7–9 exercises per lesson, 16 vocabulary cards per lesson, 2 grammar points per lesson and 2–3 speaking items per lesson.
4. Use the standard exercise mapping so every lesson covers all five skills and every unit covers all eight exercise types: L1/L2/L3/L5 carry 7 exercises; L4/L6 carry 8 including DialogueCompletion. Include at least one Listening exercise and one Writing exercise in every lesson.
5. Use 2–4 Reading blocks for the extended unit reading, with 3–5 ReadingComprehension items. Split by level: A1 80–150 words, A2 150–250, B1 250–400, B2 400–600, C1 600–900.
6. Use all four speaking kinds across the unit: Shadowing, SpeakingPrompt, MinimalPair and RhythmGuidance.
7. Add full mastery: 6 can-do descriptors (one per lesson), 12–18 edges, 6 input-library items, 1 task pack, 1 cumulative check with 10–12 item IDs and 1–2 spiral links. Link Production and Mediation descriptors to the L5 writing revision or L6 task through Evidences edges so they can earn artefacts.
8. Use media/audio/<item-id>.mp3 for every spoken block, vocabulary card and narrated input. Never reference an absolute path or an existing file owned by another unit.
9. Run python -m json.tool content/units/<unit-id>.json. It must exit 0.
10. Report the file path, lesson/vocabulary/exercise/speaking/audio-reference counts and any uncertainty. Do not edit curriculum.json, tools, UI, docs or another unit.

## Task 1: Add a structural-only validator mode

**Files:**
- Modify: tools/validate_content.py around Validator.__init__ (line 142), main (line 1120).
- Test: existing validator command only.

**Interfaces:**
- Produces: Validator(full_course: bool = False, check_media: bool = True); --no-media CLI flag.

- [ ] **Step 1: Add the flag and state**

Add check_media to Validator.__init__, store self.check_media = check_media, and add parser.add_argument("--no-media", action="store_true", help="defer MP3 and manifest checks").

Instantiate Validator(full_course=args.full_course, check_media=not args.no_media). Call validator.validate_media(content_root) only when validator.check_media is true.

Print "Media: deferred (--no-media)" when skipped, and keep the existing media summary when checked. The final result line for structural-only mode is "RESULT: PASS — structural checks passed (media deferred)".

- [ ] **Step 2: Verify structural mode**

Run:
~~~
python tools/validate_content.py --no-media
~~~
Expected: exit 0; output contains "Media: deferred (--no-media)" and "RESULT: PASS — structural checks passed (media deferred)".

- [ ] **Step 3: Verify full mode still gates media**

Run:
~~~
python tools/validate_content.py --full-course
~~~
Expected: exit 0; output contains "Zero missing media: YES" and "RESULT: PASS — zero missing media".

## Task 2: Move app and content to 1.3.0

**Files:**
- Modify: src/FrenchLearningApp.Core/CoreVersions.cs:25.
- Modify: content/curriculum.json version and minimumAppVersion.
- Modify: tools/validate_content.py EXPECTED_VERSION.
- Modify: src/FrenchLearningApp/Services/Diagnostics/SmokeDiagnostic.cs:146-147,167-168,496-497.

**Interfaces:**
- Produces: CoreVersions.AppVersion = "1.3.0"; curriculum version/minimumAppVersion = "1.3.0".

- [ ] **Step 1: Update version constants**

Set CoreVersions.AppVersion to "1.3.0", curriculum.json version and minimumAppVersion to "1.3.0", and validate_content.py EXPECTED_VERSION to "1.3.0".

- [ ] **Step 2: Remove hard-coded version checks from smoke**

Replace both literal 1.2.0 comparisons with CoreVersions.AppVersion. Replace the content-version prefix check at lines 167-168 with a 64-character hexadecimal check:
~~~
Ensure(contentVersion.Length == 64 && contentVersion.All(Uri.IsHexDigit),
    "content version is not a 64-character SHA-256 value");
~~~
This keeps the assertion meaningful without forcing a prefix edit after every content change.

- [ ] **Step 3: Build and smoke**

Run:
~~~
& 'C:/Users/melodi/hobby/.dotnet/dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo
~~~
Expected: exit 0, 0 warnings, 0 errors.

Run smoke in a fresh directory:
~~~
$env:FRENCH_LEARNING_DATA_DIR='C:/Users/melodi/AppData/Local/Temp/opencode/fla-130-smoke'; & 'src/FrenchLearningApp/bin/Release/net8.0-windows/FrenchLearningApp.exe' --smoke
~~~
Expected: exit 0; no stderr; output ends "PASS smoke: all checks passed in an isolated temporary directory."

## Task 3: Add the Units level filter

**Files:**
- Modify: src/FrenchLearningApp/ViewModels/SharedRows.cs:82-90.
- Modify: src/FrenchLearningApp/ViewModels/PathViewModel.cs:42-45,105-125.
- Modify: src/FrenchLearningApp/Views/PathView.xaml:84-95.
- Modify: C:/Users/melodi/AppData/Local/Temp/opencode/fla-ui-mastery.ps1.

**Interfaces:**
- Produces: UnitPathRow(UnitId, LevelCode, Title, Description, CanDo, LessonCount, CompletedCount, Lessons).
- Produces: PathViewModel.LevelFilters, SelectedLevelFilter, FilteredUnits.
- Consumes: curriculum level codes A1–C1.

- [ ] **Step 1: Add LevelCode to UnitPathRow**

Insert string LevelCode after UnitId. Update the construction in PathViewModel to pass level.Code.

- [ ] **Step 2: Add filter state to PathViewModel**

Add:
~~~
public ObservableCollection<string> LevelFilters { get; } = new() { "All", "A1", "A2", "B1", "B2", "C1" };
public ObservableCollection<UnitPathRow> FilteredUnits { get; } = new();
private string _selectedLevelFilter = "All";
public string SelectedLevelFilter
{
    get => _selectedLevelFilter;
    set { if (SetProperty(ref _selectedLevelFilter, value)) ApplyLevelFilter(); }
}
private void ApplyLevelFilter()
{
    FilteredUnits.Clear();
    foreach (var unit in Units)
        if (_selectedLevelFilter == "All" || string.Equals(unit.LevelCode, _selectedLevelFilter, StringComparison.Ordinal))
            FilteredUnits.Add(unit);
}
~~~

After Units are populated and ResumeLesson is chosen, set the default without double-filtering:
~~~
_selectedLevelFilter = ResumeLesson?.Level ?? "All";
OnPropertyChanged(nameof(SelectedLevelFilter));
ApplyLevelFilter();
~~~

- [ ] **Step 3: Render filter chips and bind the unit list**

Add a horizontal ListBox named LevelFilterList above PathItemsList, ItemsSource={Binding LevelFilters}, SelectedItem={Binding SelectedLevelFilter, Mode=TwoWay}, with a horizontal StackPanel ItemsPanel and the existing chip/list item style. Give it AutomationProperties.Name="CEFR level filter". Change PathItemsList ItemsSource to {Binding FilteredUnits}.

- [ ] **Step 4: Update the temporary probe for the current 6-unit pack**

Add a helper that selects a level filter by name, waits for the list to refresh, and returns the visible unit rows. Replace the fixed $unitIndex = 2 with a lookup by the a2-u2 title after selecting A2. Assert:
~~~
MASTERY_LEVEL_FILTER_ALL_OK=6
MASTERY_LEVEL_FILTER_A1_OK=1
MASTERY_LEVEL_FILTER_A2_OK=2
MASTERY_LEVEL_FILTER_A2U2_OK
~~~
Before each Path interaction, select A2 and look up a2-u2 dynamically.

- [ ] **Step 5: Build and run the probe**

Build Release. Run the probe with a fresh data directory:
~~~
powershell.exe -NoProfile -ExecutionPolicy Bypass -File 'C:/Users/melodi/AppData/Local/Temp/opencode/fla-ui-mastery.ps1'
~~~
Expected: exit 0; "MASTERY_UI_WORKFLOW_PASS" plus the four new level-filter markers.

## Task 4: Write the unit brief and template

**Files:**
- Create: docs/content/unit-brief.md.
- Create: docs/content/unit-template.json.
- Modify: docs/CEFR_SCOPE.md.

- [ ] **Step 1: Write the brief**

Cover: file location; top-level keys; exact counts; the six-lesson arc; four section kinds; 8–12 blocks; 7–9 exercises; 16 cards; 2 grammar points; 2–3 speaking items; all five skills per lesson; all eight exercise types and four speaking kinds per unit; reading lengths and 2–4 blocks; mastery shape; ID conventions; audio path convention; answer-key rules; originality and CEFR-fit rules; review rubric; forbidden shortcuts (swapped-noun filler, machine translation, duplicate examples, absolute media paths, copied a2-u2 text).

Include the standard exercise blueprint:
~~~
L1: MultipleChoice, FillBlank, WordOrder, Translation, Dictation, ReadingComprehension, Writing
L2: MultipleChoice, FillBlank, ReadingComprehension, Translation, Dictation, WordOrder, Writing
L3: MultipleChoice, FillBlank, WordOrder, Translation, Writing, Dictation, ReadingComprehension
L4: DialogueCompletion, MultipleChoice, FillBlank, WordOrder, Translation, Dictation, ReadingComprehension, Writing
L5: Writing, Translation, ReadingComprehension, MultipleChoice, FillBlank, WordOrder, Dictation
L6: MultipleChoice, FillBlank, WordOrder, Translation, Dictation, ReadingComprehension, DialogueCompletion, Writing
~~~

- [ ] **Step 2: Write the template**

Create a valid JSON skeleton with the exact top-level keys and one fully worked lesson example. Use real French from the existing a2-u2 unit (not placeholder tokens or TODO strings) and explicitly mark it as a structural example that must not be copied into new units. The example must pass python -m json.tool.

- [ ] **Step 3: Update the course map**

Add all 30 units to docs/CEFR_SCOPE.md with the six-per-level structure, themes and the honest vocabulary statement: 2,567 active cards is a broad core, not the full receptive lexicon of an educated C1 speaker.

## Task 5: Author the c1-u2 pilot

**Files:**
- Create: content/units/c1-u2.json.
- Modify: content/curriculum.json (integrator only).

**Interfaces:**
- Consumes: Task 4 brief/template.
- Produces: one complete 6-lesson C1 unit with full mastery and audio references.

- [ ] **Step 1: Author the unit**

Use the roster row for c1-u2: Debate and argumentation. Six lessons exactly:
1. The shape of an argument
2. Concede and qualify
3. Refute with evidence
4. The debate
5. The opinion essay
6. Consolidation: argue and reflect

Include a 600–900 word debate brief split into 3 Reading blocks, 3–5 comprehension items, 96 vocabulary cards, 12 grammar points, 12–18 speaking items and all eight exercise types. Use full mastery with 6 can-dos, 12–18 edges, 6 input items, 1 task pack, a 10–12-item cumulative check and 1–2 spiral links.

- [ ] **Step 2: Check the JSON**

Run:
~~~
python -m json.tool content/units/c1-u2.json > $null
~~~
Expected: exit 0.

- [ ] **Step 3: Register the unit**

Add the c1-u2 summary to content/curriculum.json under C1 with title, description, six canDo strings matching canDoGraph texts, and sourceFile "units/c1-u2.json".

- [ ] **Step 4: Structural validation**

Run:
~~~
python tools/validate_content.py --no-media
~~~
Expected: exit 0 with 7 units and 42 lessons. Fix every error in the unit file; do not weaken the validator.

- [ ] **Step 5: Independent language review**

Dispatch a fresh read-only reviewer with the rubric from docs/content/unit-brief.md. Require findings with lesson/item IDs, severity critical/major/minor, and exact proposed French. Repairs go back to the author session. Re-run structural validation after repairs.

- [ ] **Step 6: Generate pilot audio**

Run:
~~~
python tools/generate_audio.py
~~~
Expected: exit 0; new MP3s only for c1-u2 references; manifest updated. No unit proceeds to audio while a critical or major language finding is open.

- [ ] **Step 7: Full validation, build and smoke**

Run full validator, Release build and isolated smoke from Tasks 1–2. Expected: all exit 0.

- [ ] **Step 8: Record pilot measurements**

Record unit JSON bytes, new MP3 count, audio bytes, generation wall time, validator counts and review defect counts in goal.md. If the pilot reveals a systemic brief problem, update the brief before Wave 1.

## Task 6: Pilot gate

**Files:**
- Modify: docs/content/unit-brief.md only if the pilot exposed a systemic issue.
- Modify: .slim/deepwork/french-learning-app/progress.md.

- [ ] **Step 1: Review the pilot evidence**

Confirm c1-u2 has 6 lessons, 96 cards, all eight exercise types, all four speaking kinds, full mastery, a 600–900 word reading, audio and a clean language review. Confirm legacy hashes and counts are unchanged.

- [ ] **Step 2: Decide proceed or repair**

If any structural, language, audio or evidence issue remains, repair it before Wave 1. Record the decision and measurements. Do not start Wave 1 with an open pilot defect.

## Wave 1: Twelve Units

Dispatch one author per unit in parallel (maximum 12). Each author writes only its own file using the Unit Authoring Protocol. After all 12 files exist, the integrator registers them in curriculum.json, runs structural validation, routes errors back to the owning author, then runs per-level language reviews (A1, A2, B1), repairs, revalidates, generates audio, and runs full validation/build/smoke.

### Task 7: a1-u2 Family and people

**Files:** Create content/units/a1-u2.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 80–150 words; task: five-sentence family introduction; grammar: être/avoir, possessives.
- [ ] **Step 2:** Run python -m json.tool on the file; expect exit 0.
- [ ] **Step 3:** Report counts: 6 lessons, 96 cards, 42–54 exercises, 12–18 speaking items, 6 can-dos, 12–18 edges, 6 inputs, 1 task, 10–12 cumulative items, 1–2 spiral links.
- [ ] **Step 4:** After integrator registration, run python tools/validate_content.py --no-media and fix only this unit's errors.

### Task 8: a1-u3 Home and everyday objects

**Files:** Create content/units/a1-u3.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 80–150 words; task: describe your room; grammar: il y a, prepositions.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts from Task 7 Step 3.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 9: a1-u4 Food, café and shopping

**Files:** Create content/units/a1-u4.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 80–150 words; task: café order and shopping list; grammar: partitive articles, je voudrais.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 10: a1-u5 Daily routine and time

**Files:** Create content/units/a1-u5.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 80–150 words; task: daily schedule; grammar: reflexives, time expressions.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 11: a1-u6 Town, directions and travel

**Files:** Create content/units/a1-u6.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 80–150 words; task: one-day itinerary; grammar: aller + à, imperative directions.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 12: a2-u3 Shopping, money and clothes

**Files:** Create content/units/a2-u3.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 150–250 words; task: return message and shopping dialogue; grammar: comparatives, demonstratives.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 13: a2-u4 Health, body and appointments

**Files:** Create content/units/a2-u4.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 150–250 words; task: appointment request and advice; grammar: avoir mal à, imperative advice.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 14: a2-u5 Work, study and plans

**Files:** Create content/units/a2-u5.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 150–250 words; task: profile and study plan; grammar: futur proche, depuis.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 15: a2-u6 Past events and leisure

**Files:** Create content/units/a2-u6.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 150–250 words; task: diary entry; grammar: passé composé with avoir/être, time markers.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 16: b1-u2 Housing and neighbourhood

**Files:** Create content/units/b1-u2.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 250–400 words; task: complaint email; grammar: qui/que/où, comparatives.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 17: b1-u3 Education and learning

**Files:** Create content/units/b1-u3.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 250–400 words; task: study plan; grammar: si + present/future, il faut.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Task 18: b1-u4 Work and careers

**Files:** Create content/units/b1-u4.json.

- [ ] **Step 1:** Author the unit with the roster row and Unit Authoring Protocol. Reading 250–400 words; task: cover letter; grammar: conditionnel de politesse, depuis/il y a.
- [ ] **Step 2:** Run python -m json.tool; expect exit 0.
- [ ] **Step 3:** Report the standard counts.
- [ ] **Step 4:** After registration, validate and fix only this unit's errors.

### Wave 1 Gate

- [ ] Register all 12 units in curriculum.json with summaries and sourceFile entries.
- [ ] Run python tools/validate_content.py --no-media; expect exit 0 with 19 units and 114 lessons.
- [ ] Dispatch three read-only language reviewers (A1 five units, A2 four units, B1 three units). Repair all critical and major findings through the owning author; recheck.
- [ ] Run python tools/generate_audio.py; expect exit 0.
- [ ] Run python tools/validate_content.py --full-course; expect exit 0 with zero missing media.
- [ ] Build Release and run isolated smoke; expect exit 0, 0 warnings/errors and PASS smoke.

## Wave 2: Eleven Units

Dispatch one author per unit in parallel (maximum 11). Same protocol, registration, review, audio and gate as Wave 1.

### Task 19: b1-u5 Media, technology and opinion

**Files:** Create content/units/b1-u5.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 250–400 words; task: review article; grammar: subjunctive introduction, connectors.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 20: b1-u6 Travel, problems and solutions

**Files:** Create content/units/b1-u6.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 250–400 words; task: complaint and alternative itinerary; grammar: si + present/future, y/en.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 21: b2-u2 Society and inequality

**Files:** Create content/units/b2-u2.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 400–600 words; task: op-ed; grammar: subjunctive, concession.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 22: b2-u3 Economy and work

**Files:** Create content/units/b2-u3.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 400–600 words; task: analytical report; grammar: passive, cause/consequence.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 23: b2-u4 Science, health and technology

**Files:** Create content/units/b2-u4.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 400–600 words; task: explainer; grammar: conditional, nominalization.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 24: b2-u5 Politics, law and justice

**Files:** Create content/units/b2-u5.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 400–600 words; task: open letter; grammar: passive/gerund, modal nuance.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 25: b2-u6 Arts and culture

**Files:** Create content/units/b2-u6.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 400–600 words; task: critical review; grammar: comparatives/superlatives, adjective nuance.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 26: c1-u3 Academic and scientific writing

**Files:** Create content/units/c1-u3.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 600–900 words; task: abstract; grammar: nominalization, impersonal/passive.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 27: c1-u4 Ethics, policy and global affairs

**Files:** Create content/units/c1-u4.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 600–900 words; task: policy brief; grammar: modal nuance, conditional.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 28: c1-u5 Environment, research and data

**Files:** Create content/units/c1-u5.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 600–900 words; task: data report; grammar: cause/effect, figures and trends.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Task 29: c1-u6 Identity, memory and culture

**Files:** Create content/units/c1-u6.json.

- [ ] **Step 1:** Author with the roster row and protocol. Reading 600–900 words; task: memoir or speech; grammar: tense harmony, emphasis.
- [ ] **Step 2:** python -m json.tool; exit 0. **Step 3:** report standard counts. **Step 4:** validate after registration and fix only this unit.

### Wave 2 Gate

- [ ] Register all 11 units in curriculum.json. Expect 30 units and 180 lessons.
- [ ] Run python tools/validate_content.py --no-media; exit 0.
- [ ] Dispatch two read-only reviewers (B1 two units; B2 five; C1 four — split as B1+B2 and C1). Repair all critical/major findings and recheck.
- [ ] Run python tools/generate_audio.py; exit 0.
- [ ] Run python tools/validate_content.py --full-course; exit 0 with zero missing media.
- [ ] Build Release and run isolated smoke; exit 0, 0 warnings/errors.

## Task 30: Freeze content and record counts

**Files:** Modify goal.md, docs/VERIFICATION_PLAN.md, .slim/deepwork/french-learning-app/progress.md.

- [ ] **Step 1: Run the full gate**

Run:
~~~
python tools/validate_content.py --full-course
~~~
Expected: exit 0; 5 levels, 30 units, 180 lessons, at least 2,567 vocabulary cards, zero missing media, zero duplicate IDs.

- [ ] **Step 2: Record exact counts**

Run a Python standard-library count over content/units and content/media/audio. Record units, lessons, sections, blocks, vocabulary cards, unique French forms, grammar points, exercises, speaking items, IDs, MP3 count and total audio bytes. Verify unique forms are at least 1,900.

- [ ] **Step 3: Verify legacy preservation**

Record the SHA-256 of the five legacy unit files, the curriculum and the manifest. Confirm all 989 legacy IDs and 405 legacy MP3s are still present and unchanged. The expected legacy curriculum count is 30 lessons; the new total is 180.

- [ ] **Step 4: Update the plan status**

Mark content tasks complete in .slim/deepwork/french-learning-app/progress.md with exact counts.

## Task 31: Release build and smoke

**Files:** No source edits unless a check fails.

- [ ] **Step 1: Build**

Run:
~~~
& 'C:/Users/melodi/hobby/.dotnet/dotnet.exe' build FrenchLearningApp.sln -c Release -v:minimal -nologo
~~~
Expected: exit 0, 0 warnings, 0 errors.

- [ ] **Step 2: Isolated smoke**

Use a fresh FRENCH_LEARNING_DATA_DIR and run src/FrenchLearningApp/bin/Release/net8.0-windows/FrenchLearningApp.exe --smoke. Expected: exit 0; zero stderr; all PASS lines including mastery artefact and evidence checks.

- [ ] **Step 3: Record the content version**

Record the 64-character content version printed by smoke. This replaces any old prefix in docs.

## Task 32: Expand and run live UIA

**Files:** Modify C:/Users/melodi/AppData/Local/Temp/opencode/fla-ui-mastery.ps1.

- [ ] **Step 1: Update counts and filters**

Change the six-unit assertion to:
~~~
MASTERY_THIRTY_UNITS_OK=30
MASTERY_LEVEL_FILTER_ALL_OK=30
MASTERY_LEVEL_FILTER_A1_OK=6
MASTERY_LEVEL_FILTER_A2_OK=6
MASTERY_LEVEL_FILTER_B1_OK=6
MASTERY_LEVEL_FILTER_B2_OK=6
MASTERY_LEVEL_FILTER_C1_OK=6
~~~
Select All before counting 30. Select A2 and look up a2-u2 dynamically before every a2-u2 action. Keep the eight-route rail assertion.

- [ ] **Step 2: Parse-check the probe**

Run the PowerShell parser over the probe. Expected: PARSER_OK with zero errors.

- [ ] **Step 3: Run the source UIA**

Use a fresh isolated data directory and FLA_EXE/FLA_DATA environment overrides. Timeout 300 seconds. Expected: exit 0 and MASTERY_UI_WORKFLOW_PASS with the existing Library/Review/cumulative/Diagnostics/revision/task/restart markers plus the seven new level-filter/count markers, and zero diagnostic exceptions.

## Task 33: Rebuild and verify the portable package

**Files:** No source edits unless a check fails.

- [ ] **Step 1: Publish**

Run:
~~~
powershell.exe -NoProfile -ExecutionPolicy Bypass -File 'packaging/publish-portable.ps1' -Configuration Release -OutputPath 'C:/Users/melodi/hobby/FrenchLearningApp/release/FrenchLearningApp-portable' -DotnetPath 'C:/Users/melodi/hobby/.dotnet/dotnet.exe'
~~~
Expected: exit 0.

- [ ] **Step 2: Audit**

Run the existing package audit script C:/Users/melodi/AppData/Local/Temp/opencode/fla-expansion-package-audit.ps1. Expected: PACKAGE_AUDIT_PASS with exact content hashes, no unsafe zip entries, valid sidecar and BOM-free notice. Record folder file count/bytes, zip bytes and SHA-256, EXE SHA-256.

- [ ] **Step 3: Packaged smoke**

Run the packaged EXE with --smoke in a fresh data directory. Expected: exit 0, zero stderr, PASS smoke.

- [ ] **Step 4: Packaged UIA**

Run the probe against the packaged EXE with a fresh data directory. Expected: exit 0 and MASTERY_UI_WORKFLOW_PASS.

- [ ] **Step 5: Packaged audio**

Run six --audio-rate-check invocations: one from each level's first unit dictation plus a2-u2-in-03.mp3. Expected: all exit 0, zero stderr.

## Task 34: Close documentation and release

**Files:** Modify README.md, goal.md, docs/VERIFICATION_PLAN.md, docs/ARCHITECTURE.md, docs/UI_CONTRACT.md, docs/PORTABLE_RELEASE.md, docs/CEFR_SCOPE.md, .slim/deepwork/french-learning-app/progress.md.

- [ ] **Step 1: Update status and counts**

State 30 units, 180 lessons, 2,567 cards, unique forms, MP3 count/bytes, package size/SHA, build/smoke/UIA/audio evidence, app/content 1.3.0 and unchanged schema versions.

- [ ] **Step 2: State the honest limit**

Write that 2,567 active cards is a broad core, not the full receptive lexicon of an educated C1 speaker; the readings add exposure; native French/audio review and learner testing remain recommended external gates.

- [ ] **Step 3: Final consistency audit**

Search docs for stale six-unit, 36-lesson, 263-card, 481-MP3, 1.2.0 and old package-hash claims. Replace them with the measured release values. Confirm no doc claims certification, streak mechanics or runtime network.

- [ ] **Step 4: Report completion**

Summarize exact commands, exit codes, hashes and any open issues. Do not claim completion for any check that did not run.
