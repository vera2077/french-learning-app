# Other-level modular lecture authoring brief

Status: Expansion Pass 4 shared lane contract  
Date: 2026-11-30  
Baseline: `C:\Users\melodi\AppData\Local\Temp\opencode\fla-other-levels-baseline-20261130`

## Goal

Append five complete lessons to each existing A2, B1, B2, and C1 unit, using the verified A1 L2–L6 template. The application already supports this structure; this pass changes content only.

## Freeze rules

- Do not edit, reorder, rename, or remove the existing L1 lesson in your unit.
- Do not change the unit `id`, `title`, `description`, or `canDo` in this lane. Return proposed expanded `canDo` text to the integrator instead.
- Do not touch any other unit, `content/curriculum.json`, audio files, `manifest.json`, tools, docs, Core, WPF, tests, goal, or progress.
- Existing IDs and media paths are immutable. New IDs must be globally unique and parent-prefixed.
- Preserve the existing L1 object semantically. JSON formatting may change, but no L1 field or array order may change.

## Per-level lesson map

Append lessons in this order. L2–L5 have seven exercises; L6 has eight. Every lesson has two grammar points, seven vocabulary items (L6 eight), two speaking tasks, three objectives, and 20–25 estimated minutes.

### A2 — `a2-u1`, Everyday routines

- `a2-u1-l2` **Food and everyday shopping** — partitive articles, quantities, prendre/vouloir, prices and polite requests.
- `a2-u1-l3` **Getting around town** — transport, directions, à/au/aux, near/far, simple imperatives.
- `a2-u1-l4` **Health and appointments** — body parts, avoir mal, pharmacy/doctor, devoir, prendre rendez-vous.
- `a2-u1-l5` **A past weekend** — passé composé with avoir/être, common irregulars, hier/week-end dernier.
- `a2-u1-l6` **Plans and invitations** — futur proche, vouloir/pouvoir, accepting/refusing politely, integrated routines/travel/health/past review.

### B1 — `b1-u1`, Weekend plans and past experiences

- `b1-u1-l2` **Telling a story** — passé composé vs imparfait, narrative connectors, sequence and reaction.
- `b1-u1-l3` **Giving opinions and reasons** — parce que/car, à mon avis, prefer/find expressions, adjective agreement.
- `b1-u1-l4` **Work and study** — work/study vocabulary, devoir/pouvoir, schedules, questions and short professional exchanges.
- `b1-u1-l5` **Advice and obligations** — il faut, devoir, health/life advice, pronoun placement where useful.
- `b1-u1-l6` **Plans, stories, and opinions lab** — integrated narrative, near-future plan, opinion and informal email; cumulative review.

### B2 — `b2-u1`, Cities and mobility

- `b2-u1-l2` **Hypotheses and consequences** — si/conditionnel, impact language, likely/unlikely outcomes.
- `b2-u1-l3` **Register and public speaking** — formal/informal choices, passive voice, reported speech, concise public statements.
- `b2-u1-l4` **Reading the news** — longer original article, stance, assumptions, connectors, source/evaluation vocabulary.
- `b2-u1-l5` **Writing a balanced essay** — thesis, counterargument, concession, nominalisation, linking and conclusion.
- `b2-u1-l6` **City debate and presentation lab** — formal debate, Q&A, balanced 150-word response and cumulative review.

### C1 — `c1-u1`, Persuasion and professional communication

- `c1-u1-l2` **Implicit meaning and tone** — understatement, irony, euphemism, stance and reservation.
- `c1-u1-l3` **Hedging and claims** — modalisation, evidence, apparently/seems, conditionals and calibrated claims.
- `c1-u1-l4` **Rhetoric and persuasion** — anaphora, antithesis, rhetorical questions, framing and conviction.
- `c1-u1-l5` **Professional writing and diplomacy** — courteous requests, reservations, disagreement, synthesis and formal email tone.
- `c1-u1-l6` **Executive briefing and discussion lab** — longer listening/reading, summary, nuanced position and 150–180-word professional response.

## Fixed lesson structure

Use exactly four sections and eight flattened blocks:

1. **Orientation**
   - `<lesson-id>-section-01`
   - block 01 `Objective`, non-spoken, `audioFile: null`
   - block 02 `WarmUp`, non-spoken, `audioFile: null`
2. **Presentation**
   - `<lesson-id>-section-02`
   - block 03 `Explanation`, spoken
   - block 04 `Example`, spoken
3. **Communication**
   - `<lesson-id>-section-03`
   - block 05 `Listening` for A2/B1 L2–L4 and C1 L2/L4; otherwise `Reading`; spoken
   - block 06 `GuidedPractice`, spoken
4. **Consolidation**
   - `<lesson-id>-section-04`
   - block 07 `Checkpoint`, non-spoken, `audioFile: null`, with ordered `exerciseIds`
   - block 08 `Recap`, non-spoken, `audioFile: null`

Section and block IDs stay lesson-prefixed. Section minutes are positive and roughly sum to the lesson estimate.

## Exercise contract

L2–L5 use these seven types:

- `-ex-mc-01` MultipleChoice, skill Recognition
- `-ex-fb-01` FillBlank, skill Grammar
- `-ex-wo-01` WordOrder, skill Production
- `-ex-tr-01` Translation, skill Meaning, except L3/L5 use `-ex-writ-01` Writing, skill Production
- `-ex-dict-01` Dictation, skill Listening
- `-ex-read-01` ReadingComprehension, skill Meaning
- `-ex-dlg-01` DialogueCompletion, skill Production

L6 uses all eight types: MC, FillBlank, WordOrder, Translation, Dictation, ReadingComprehension, Writing, DialogueCompletion.

Required fields:

- MultipleChoice: distinct options literally and after normalization; answer is one option.
- FillBlank: French source sentence; answer is the missing form.
- WordOrder: tokens assemble to answer; no French source required.
- Translation: prompt states direction; answer is target language; acceptable variants normalize to the same key.
- Dictation: exact prompt `Replay the audio and type exactly what you hear. The French transcript stays hidden until feedback.`; `french: null`; answer is spoken French; acceptable variants normalize to the answer; unique MP3.
- ReadingComprehension: original passage at least 20 characters, distinct options, answer in options.
- Writing: `french/options/tokens/audioFile/acceptableAnswers` null; model French answer; 3–4 English checklist items; prompt says self-assessment/no automatic scoring.
- DialogueCompletion: French dialogue contains `___`; either options+answer or typed acceptable variants; explanation names register/context.

Checkpoint subset:

- L2–L5: `[ex-mc-01, ex-fb-01, ex-wo-01, ex-dict-01, ex-read-01]` in lesson order.
- L6: same subset. It covers Recognition, Grammar, Production, Meaning, and Listening.

## Speaking contract

Two tasks per new lesson:

- `-spk-shadow-01`: Shadowing. Copy block 04 French verbatim and set `modelItemId` to block 04. Three or four English self-checks.
- Second task rotation:
  - L2 `-spk-prompt-01` SpeakingPrompt
  - L3 `-spk-pair-01` MinimalPair
  - L4 `-spk-rhythm-01` RhythmGuidance
  - L5 `-spk-prompt-01` SpeakingPrompt
  - L6 `-spk-rhythm-01` RhythmGuidance

Non-Shadowing tasks use `modelItemId: null` and no `audioFile`. MinimalPair and RhythmGuidance are text-only.

## Audio references

Each new lesson has exactly 12 unique MP3 references in L2–L5 and 13 in L6 (4 spoken blocks + 7/8 vocabulary + 1 dictation), for 61 new references per unit:

- four spoken blocks: `media/audio/<lesson-id>-block-03.mp3` through `block-06.mp3`
- seven vocabulary files (L6 eight): `media/audio/<lesson-id>-vocab-<slug>.mp3`
- one dictation file: `media/audio/<lesson-id>-ex-dict-01.mp3`

Do not create or regenerate audio in this lane. The integrator runs the generator once after all four unit files are reconciled. Do not add audio to MC, Translation, Reading exercise, Writing, Dialogue, speaking tasks, Objective, WarmUp, Checkpoint, or Recap.

## Quality bar

- Original natural French and clear English support; no copied textbook content.
- CEFR-appropriate complexity: A2 concrete and frequent; B1 connected and personal; B2 analytical and register-aware; C1 nuanced, implicit, and professional.
- Explanation precedes production; guided practice is meaningful; Objective, WarmUp and Recap text is lesson-specific, and the recap states what the learner can now do.
- Writing model answers approximate the length requested by the prompt; text-only MinimalPair guidance says “notice”, not “listen/hear”; choice prompts never promise audio when `audioFile` is null.
- Vocabulary and grammar recur in later lessons and in L6.
- No certification claims, automatic speech scoring, cloud/AI, streaks, ranking, guilt, or daily obligation.
- IPA may be null where uncertain; never invent a confident phonetic claim.
- Unit file stays below 5 MiB and uses strict UTF-8 without BOM.

## Lane acceptance evidence

Report:

- changed file only: `content/units/<unit-id>.json`
- Python JSON parse exit 0
- existing L1 semantic equality against the baseline
- new lesson/section/block/vocabulary/grammar/exercise/speaking counts
- new ID count and duplicate-ID count
- expected new audio-reference count and path list summary
- per-lesson five-skill coverage and unit eight-type/four-speaking coverage
- proposed expanded unit `canDo` strings for integrator use
- any unverified language/audio quality limitations
