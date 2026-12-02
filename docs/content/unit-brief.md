# Unit authoring brief — full CEFR curriculum (1.3.0)

This brief is binding for every new unit authored under the 30-unit expansion. Read the design spec (`docs/superpowers/specs/2026-11-30-full-cefr-curriculum-design.md`), the implementation plan (`docs/superpowers/plans/2026-11-30-full-cefr-curriculum.md`) and this file before writing. The plan owns the unit roster: titles, lesson topics, grammar points, reading themes and the L6 task are already decided there. Do not rename them without the integrator's agreement.

The existing six units are frozen: do not edit their IDs, text, exercises, audio or manifest entries. New units only.

## Non-negotiables

- Offline, original, adult-learner French. No copied textbook passages, no third-party audio, no authentic dialogues. Model dialogues written for the course are allowed, but they must sound like a pedagogical model, not a transcript of a real conversation.
- English is the support language. French is the target language. Explanations may be in English; examples, prompts, answers and model texts are in French.
- One writer per unit file. Never edit another author's unit, `curriculum.json`, the manifest, tools, UI, docs or another unit's audio.
- IDs are globally unique and never reused. Use the unit prefix on everything.
- Do not add schema fields, versions, tables, dependencies or test projects.
- No authentic media. Audio is generated only through `tools/generate_audio.py`.

## Unit size and shape

Every new unit has exactly six lessons, `<unit>-l1` through `<unit>-l6`.

| Lesson | Role | Main content |
|---|---|---|
| L1 | Orientation | Objective, warm-up, first explanation/examples, short checkpoint |
| L2 | Input | Extended graded reading in 2–4 Reading blocks, vocabulary in context, gist/detail comprehension |
| L3 | Language focus | Two grammar points, form/meaning drills, translation, dictation |
| L4 | Interaction | Model dialogue or guided interaction, functional language, shadowing/prompt speaking |
| L5 | Production | Guided writing with a 3–4 item checklist, extended speaking prompt, revision-ready model |
| L6 | Consolidation | Mixed retrieval, spiral reuse, unit task pack, reflection, cumulative-check items |

Each lesson has:

- 4 sections: Getting started; New language; Using the language; Check and recap.
- 8–12 lecture blocks total, with at least one Objective, Explanation, Example, Checkpoint and Recap across the lesson. L2 uses 2–4 Reading blocks.
- 7–9 auto-graded exercises. Across the unit include all eight exercise types: MultipleChoice, FillBlank, WordOrder, Translation, Dictation, ReadingComprehension, Writing, DialogueCompletion.
- 2–3 speaking items. Across the unit include all four kinds: Shadowing, SpeakingPrompt, MinimalPair, RhythmGuidance.
- All five skills represented in the lesson's exercises: Recognition, Meaning, Listening, Grammar, Production. (The validator exempts only `a1-u1-l1`; new units get no exemption.)
- 16 vocabulary cards, each with French, English, gender where relevant, IPA, audio and one French/English example pair.
- 2 grammar points with a concise explanation and three examples.
- All spoken blocks and spoken exercises have audio; all non-spoken blocks and exercises use `audioFile: null`. This is validated.
- 7–9 exercises per lesson gives 42–54 per unit; 2–3 speaking items gives 12–18 per unit; 16 cards gives 96 per unit.

For the unit as a whole:

- Exactly one extended graded reading, split across 2–4 Reading blocks, with 3–5 comprehension items. Target lengths: A1 80–150 words, A2 150–250, B1 250–400, B2 400–600, C1 600–900. The reading must be original prose written for this course and must carry its own audio on each block.
- One task pack in L6 with 4 rubric criteria, two input-library references, a French prompt, a model text, a reflection prompt and can-do IDs.
- Six can-do descriptors, one per lesson, covering a spread of Reception, Production and Mediation. Interaction is represented through the descriptor text and `skills` where relevant, not through a reserved mode. Use the CEFR level of the unit and skills that match the lesson.
- 12–18 can-do edges. At minimum each lesson has a `Teaches` edge to its descriptor; input items and production/task artefacts add `Evidences` edges; add `Practises` and `Reviews` edges where they are true. Do not create decorative edges.
- Six input-library items, with 2–3 checks each, a mediation prompt, provenance, licence note and difficulty band. At least three inputs should carry audio where the level makes listening natural; all audio must exist.
- One cumulative check with 10–12 item IDs drawn from the unit's exercises and input checks, and 5–6 can-do IDs.
- One or two spiral links to earlier units. Spiral links must reference real earlier item IDs and explain the reuse.

The validator will reject a unit over 5 MB. Keep prose tight rather than padding.

## ID conventions

Use these exact patterns; the validator and backup logic rely on stable IDs.

- Unit: `<level>-u<n>`, for example `a1-u2`, `b2-u4`, `c1-u6`.
- Lesson: `<unit>-l1` … `<unit>-l6`.
- Section: `<lesson>-section-01` … `-section-04`.
- Block: `<lesson>-block-01` … in reading order.
- Exercise: `<lesson>-ex-mc-01`, `-ex-fb-01`, `-ex-wo-01`, `-ex-tr-01`, `-ex-dict-01`, `-ex-read-01`, `-ex-writ-01`, `-ex-dialogue-01`.
- Speaking: `<lesson>-spk-shadow-01`, `-spk-prompt-01`, `-spk-minimal-01`, `-spk-rhythm-01`.
- Vocabulary: `<lesson>-vocab-<short-slug>`. Slugs are lowercase ASCII, hyphenated, unique within the unit.
- Grammar: `<lesson>-grammar-01` and `-grammar-02`.
- Input item: `<unit>-in-01` … `-in-06`; check: `<unit>-in-01-check-01`.
- Can-do: `<unit>-can-01` … `-can-06`; edge: `<unit>-edge-01` …; spiral: `<unit>-spiral-01`.
- Task pack: `<unit>-task-01`; rubric: `<unit>-task-01-rub-01` … `-04`.
- Cumulative: `<unit>-cumcheck-01`.
- Audio: `media/audio/<item-id>.mp3`, where `<item-id>` is the exact block, vocabulary, exercise or speaking ID. Never invent a separate audio filename.

A checkpoint's `exerciseIds` must reference exercises in that lesson. A cumulative check's `itemIds` must reference real exercise or input-check IDs. A task pack's `inputIds` must reference this unit's input items. A spiral link's IDs must exist in the referenced earlier lesson.

## JSON shape

Use `docs/content/unit-template.json` as the structural skeleton. It contains one fully worked lesson copied from the existing `a2-u2` unit. That lesson is a structural example, not copyable content: write fresh French, fresh examples and fresh exercises for every new unit.

Top-level keys, in this order:

```json
{
  "id": "a1-u2",
  "title": "...",
  "description": "...",
  "canDo": ["..."],
  "lessons": [ /* six lesson objects */ ],
  "canDoGraph": [ /* six descriptors */ ],
  "canDoEdges": [ /* 12–18 edges */ ],
  "inputLibrary": [ /* six inputs */ ],
  "taskPacks": [ /* one task pack */ ],
  "spiralLinks": [ /* one or two */ ],
  "cumulativeCheck": { /* one object */ }
}
```

Lesson keys: `id, unitId, title, topic, summary, objectives, estimatedMinutes, prerequisiteLessonIds, spiralFromLessonIds, recycledItemIds, grammar, vocabulary, sections, exercises, speaking`.

- `objectives` is 2–4 learner-facing sentences.
- `estimatedMinutes` is 15–30 per lesson.
- `prerequisiteLessonIds` is usually the previous lesson in the same unit, empty for L1.
- `spiralFromLessonIds` and `recycledItemIds` must be empty or reference real earlier content. They are not placeholders for future items.
- `summary` is one short paragraph in English.

Section keys: `id, title, blocks`. Block keys: `id, kind, title, french, english, ipa, audioFile`; Checkpoint adds `exerciseIds`.

Exercise keys are type-specific but always include `type, id, prompt, french, answer, acceptableAnswers, options, explanation, skill, audioFile, tokens`. Writing adds `checklist` and must use `acceptableAnswers: null`. For choice exercises, `options` has 3–4 plausible entries, `answer` exactly matches one option after the validator's normalisation, and no two options normalise to the same string.

`skill` is one of `Recognition, Meaning, Listening, Grammar, Production`. `tokens` is the word-order token array for WordOrder and an empty array or null elsewhere.

Vocabulary keys: `id, french, english, gender, ipa, audioFile, exampleFrench, exampleEnglish`. Gender is `masculine`, `feminine` or null for non-nouns.

Grammar keys: `id, title, explanation, examples` (three French examples).

Speaking keys: `id, kind, title, french, englishGuidance, checklist, guidance, modelItemId`. `modelItemId` points to a real block or exercise in the same lesson.

Input keys: `id, lessonId, title, mode, french, english, audioFile, vocabularyIds, grammarIds, canDoIds, checks, mediationPrompt, provenance, licenceNote, difficultyBand`. Each check has `id, prompt, options, answer, explanation, skill` and follows the same option rules. Use `provenance: "Original text authored for this app"` and a licence note that says original/no third-party text. Difficulty bands should look like `A1 short`, `B2 extended`, `C1 demanding`.

Can-do descriptor keys: `id, level, mode, skills, text, provenance, parentIds, evidenceRule`. Mode is `Reception`, `Production` or `Mediation`; `Interaction` and `OnlineInteraction` are reserved in schema 3 and are rejected. `skills` is an array of one or more of `Listening, Reading, Speaking, Writing, Interaction` as appropriate. `parentIds` is null for a unit-level outcome. Evidence rule values mirror the existing units: `minFirstAttemptSuccesses: 2, minDelayedSuccesses: 1, minCumulativeSuccesses: 1, minArtefacts: 1, recencyDays: 90`. Use `provenance: "Local outcome adapted from CEFR Companion Volume ... scales."`.

Edge keys: `id, fromId, toId, kind`. Kind is one of `Teaches, Practises, Evidences, Reviews`. `fromId` and `toId` must be real lesson, exercise, input, task or descriptor IDs.

Task pack keys: `id, lessonId, title, scenarioEnglish, inputIds, artefactType, frenchPrompt, modelText, rubric, canDoIds, reflectionPrompt`. `artefactType` is `Text` or `Recording`. Rubric has four `{id, text, guidance}` items.

Spiral keys: `id, fromLessonId, toLessonId, itemIds, note`.

Cumulative keys: `id, title, description, itemIds, canDoIds`.

## Writing rules

- Teach one thing at a time. A lesson's explanation, examples, practice and checkpoint must all serve the same two grammar points and the same 16 cards.
- French must be natural and level-appropriate. A1 short sentences and high-frequency verbs; A2 connected everyday sentences; B1 clear connected prose with opinions and narrative; B2 abstract topics with concession and nuance; C1 dense, implicit, register-aware prose.
- English support explains meaning, not grammar jargon for its own sake.
- Every exercise has one defensible answer, useful feedback and a clear skill tag. Distractors must be plausible but unambiguously wrong.
- Listening and dictation audio must match the French text exactly. Do not add audio to text that is not spoken in the item.
- Writing checklists are 3–4 concrete, observable criteria. Model texts are short enough to imitate at the level.
- Avoid streak, rank, gamification, score or certification language. This is a mastery app, not a game.
- Avoid cultural stereotypes, political advocacy and named real people. Use invented towns, offices, services and families.
- No English-French code-switching inside a French answer unless the exercise is explicitly about translation.

## Validation path

1. Draft the unit and run `python tools/validate_content.py --no-media`. Media checks are deferred so structural errors surface first.
2. Fix every structural error. Do not weaken the validator.
3. When the text is frozen, run `python tools/generate_audio.py` for the unit only, then confirm every path in `media/audio/manifest.json` exists and is non-empty.
4. Run `python tools/validate_content.py --full-course`. It must report zero missing media and zero duplicate IDs.
5. Run the five new audio-rate checks through the built app when the integrator asks; do not add your own harness.

## Review rubric

A unit is ready for integration only when all of these are true:

- Counts: 6 lessons, 4 sections each, 8–12 blocks, 7–9 exercises, 2–3 speaking, 16 cards, 2 grammar points, six can-dos, 12–18 edges, six inputs, one task pack, one cumulative check, 1–2 spirals.
- Coverage: all eight exercise types and all four speaking kinds occur somewhere in the unit; all five skills occur in every lesson.
- Progression: L1 orients, L2 supplies extended input, L3 explains form, L4 models interaction, L5 produces, L6 consolidates. No lesson is a random grab bag.
- Language: French is accurate, idiomatic and pitched at the level; English support is clear; no copied text; no stereotypes.
- Assessment: answers are correct and unambiguous; feedback explains why; writing checklists are usable; the task rubric can be applied by a learner without a teacher.
- Evidence: can-dos describe what the learner can do, not what the app covers; edges connect real teaching and evidence; artefacts can actually credit production/mediation.
- Audio: every spoken block/vocabulary/exercise/speaking item has audio; no non-spoken item has audio; paths are flat and relative.
- Hygiene: IDs unique, no placeholders, no TODOs, no lorem ipsum, no duplicate options, no empty arrays that the validator expects to be populated.

Forbidden shortcuts: copying the a2-u2 text, padding word counts with repeated sentences, using the same exercise with different IDs, marking a block spoken only to get audio, adding can-dos that no item can credit, or using a cumulative check made only of MultipleChoice items.
