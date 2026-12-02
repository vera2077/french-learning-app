# Full CEFR curriculum: A1–C1 breadth

Date: 2026-11-30
Status: design builder-checked; awaiting user approval
Owner: integrator

## Intent

The app now has a verified engine, a coherent shell, and a mastery layer, but its
content is a sample: 36 lessons, 263 vocabulary cards and 214 unique French forms.
That is below normal A1 vocabulary, let alone C1. The user wants the app to be a
course someone can actually learn French from, with C1-level breadth.

This design expands the content from six units to thirty, from 36 lessons to 180,
and from 263 cards to more than 2,500, while preserving the existing offline,
personal, no-streak, lecture-led product and all released engineering behaviour.

## What exists today

- 5 levels, 6 units, 36 lessons.
- Level distribution: A1 1 unit, A2 2, B1 1, B2 1, C1 1.
- 263 vocabulary entries; 214 unique forms; 481 MP3s / 13,816,224 bytes.
- 1,242 stable content IDs.
- One mastery-instrumented unit (a2-u2): can-do graph, input library, cumulative
  check, writing revision and task pack. Other units use the legacy lesson shape.
- Content schema 3, database schema 2, backup format/schema 1, app/content 1.2.0.
- The portable package is release-closed: 960 files / 185,353,545 bytes; zip
  83,346,145 bytes; SHA-256 C2852788F0D9A0FF0C9A8EF996A928B7575E90436404D27B6EAAF3269F2BE95E.

## Goals

1. Thirty units: six per CEFR level, 180 lessons total, 144 new lessons.
2. At least 2,500 active vocabulary cards, at least 1,900 unique French forms after
   deliberate spiral repetition. Each new lesson carries 16 cards.
3. One substantial original reading per unit, graded by level, with comprehension
   work and audio; lesson-level readings continue as today.
4. Full audio coverage for every spoken block, vocabulary card and narrated input.
5. Every new unit carries the complete schema-3 mastery shape: can-do descriptors,
   edges, input library, task pack, cumulative check and at least one spiral link.
6. The Units route adds a level filter (A1–C1 plus All) so thirty cards stay usable without a wall of scroll.
7. Existing six units, 989 legacy IDs, 30 legacy lessons and 405 legacy MP3s remain
   intact. No content is removed or renumbered.
8. Release-quality verification: structural validation, audio validation, Release
   build, source smoke, live UIA, portable rebuild, package audit, packaged smoke,
   packaged UIA and packaged audio checks.

## Non-goals

- Authentic dialogues, live conversation or a conversation partner.
- Certification, examination entry, or claims that the app replaces a teacher.
- Accounts, cloud sync, runtime AI, telemetry, streaks, ranks or paid services.
- Mobile or web clients.
- New database tables, schema changes or backup-format changes.
- Rewriting the six existing units or their audio.
- New test projects, CI pipelines, test harnesses or test-only app interfaces.
- Native-speaker review inside this project. Human French/audio review remains a
  recommended external quality gate, reported honestly in the docs.

## Anti-goals

The expansion fails if it produces any of these:

- Filler lessons that repeat the same six sentences with swapped nouns.
- Machine-translated or unidiomatic French, wrong gender/agreement, missing accents.
- Units that pass the validator but do not teach a coherent can-do outcome.
- Duplicate IDs, broken cross-references, or regenerated legacy assets.
- A package that cannot be built, smoked, driven by UIA, or restored from backup.
- A 30-card flat list that is painful to navigate.

## Approaches considered

### A. Vocabulary decks only

Add large thematic word lists with audio and examples. Fastest way to raise counts,
but it turns the lecture-led course into a phrasebook and does not add reading,
grammar or production. Rejected.

### B. Moderate unit growth

Add two or three units per level, roughly 20 units / 120 lessons / 1,600 cards.
Affordable and coherent, but still samples C1 rather than covering it. Rejected by
the user in favour of full breadth.

### C. Full thirty-unit curriculum (chosen)

Six units per level, 180 lessons, 2,500+ cards, extended readings, full audio and
mastery instrumentation. The largest content programme so far, but the only option
that matches "a person can actually learn the whole language from it". Chosen.

### D. Rewrite existing units to sixteen cards per lesson

Would make every unit equally dense, but changes released content and forces
regeneration of legacy audio. Rejected; new units carry the new density.

## Curriculum map

Each level has six units. Existing units keep their IDs and content. New units use
the next free IDs. Six lessons per unit follow a consistent arc.

| Level | Unit | Status | Theme |
|---|---|---|---|
| A1 | a1-u1 | existing | First words: hello and my name |
| A1 | a1-u2 | new | Family and people |
| A1 | a1-u3 | new | Home and everyday objects |
| A1 | a1-u4 | new | Food, café and shopping |
| A1 | a1-u5 | new | Daily routine and time |
| A1 | a1-u6 | new | Town, directions and travel |
| A2 | a2-u1 | existing | Everyday routines |
| A2 | a2-u2 | existing | Around town: services and practical errands |
| A2 | a2-u3 | new | Shopping, money and clothes |
| A2 | a2-u4 | new | Health, body and appointments |
| A2 | a2-u5 | new | Work, study and plans |
| A2 | a2-u6 | new | Past events and leisure |
| B1 | b1-u1 | existing | Weekend plans and past experiences |
| B1 | b1-u2 | new | Housing and neighbourhood |
| B1 | b1-u3 | new | Education and learning |
| B1 | b1-u4 | new | Work and careers |
| B1 | b1-u5 | new | Media, technology and opinion |
| B1 | b1-u6 | new | Travel, problems and solutions |
| B2 | b2-u1 | existing | Cities and mobility |
| B2 | b2-u2 | new | Society and inequality |
| B2 | b2-u3 | new | Economy and work |
| B2 | b2-u4 | new | Science, health and technology |
| B2 | b2-u5 | new | Politics, law and justice |
| B2 | b2-u6 | new | Arts and culture |
| C1 | c1-u1 | existing | Persuasion and professional communication |
| C1 | c1-u2 | new | Debate and argumentation |
| C1 | c1-u3 | new | Academic and scientific writing |
| C1 | c1-u4 | new | Ethics, policy and global affairs |
| C1 | c1-u5 | new | Environment, research and data |
| C1 | c1-u6 | new | Identity, memory and culture |

New units: 24. New lessons: 144. New vocabulary cards: 2,304. Total cards: 2,567.
Expected unique forms after deliberate reuse: 1,900–2,100.

## Unit shape

Every new unit follows the same teaching arc. The titles and content are original
and theme-specific; only the structure repeats.

- **L1 Orientation** — enter the scenario, first receptive input, 16 cards, 2 grammar
  points, concrete model language.
- **L2 Input and noticing** — the unit's substantial reading/listening, 16 cards,
  2 grammar points, comprehension and noticing work.
- **L3 Language focus** — form, contrast and controlled practice, 16 cards, 2 grammar
  points, guided exercises.
- **L4 Interaction** — functional exchange, turn-taking and repair, 16 cards, 2
  grammar points, dialogue completion and speaking.
- **L5 Production** — extended writing or speaking from a brief, 16 cards, 2 grammar
  points, writing revision.
- **L6 Consolidation** — synthesis, task pack, cumulative check, 16 cards, review
  grammar and spiral recycling.

Every lesson has 4 sections in order: Orientation, Presentation, Communication,
Consolidation. Each lesson has 8–12 blocks and 7–9 exercises, covers all five skills
and reuses at least one earlier item. Each unit collectively covers all eight
exercise types, all five skills and all four speaking kinds, as the validator
requires.

### Reading targets

| Level | Extended unit text | Lesson passages |
|---|---|---|
| A1 | 80–150 words | 30–80 words |
| A2 | 150–250 words | 50–120 words |
| B1 | 250–400 words | 80–180 words |
| B2 | 400–600 words | 120–250 words |
| C1 | 600–900 words | 180–350 words |

Extended texts are split into 2–4 Reading blocks so each audio file stays manageable.
Each text is original, level-appropriate, and accompanied by 3–5 comprehension items.
No third-party text.

### Mastery shape per unit

Following a2-u2:

- 6 can-do descriptors, one per lesson, with level, mode, skills, provenance and the
  standard evidence rule.
- 12–18 edges covering Teaches, Practises, Evidences and Reviews.
- 6 input-library items, one per lesson, each with 1–2 checks and can-do/vocabulary/
  grammar links.
- 1 task pack at L6 with a French prompt, model text or recording brief, and a 3–4
  criterion rubric.
- 1 cumulative check with 10–12 auto-graded items drawn from the unit.
- 1–2 spiral links to earlier units, using recycled items and a short note.

## Content production

### Tooling

1. Extend tools/validate_content.py with --no-media, which performs every
   structural check but defers MP3 existence and manifest verification. Final
   validation always runs without the flag.
2. Keep tools/generate_audio.py as the only audio writer. No hand-made MP3s.
3. Add one shared unit brief template under docs/content/ with the exact JSON
   shape, ID conventions, block/exercise requirements and a completed example
   reference to a2-u2.
4. No new test project. Structural validation, smoke and UIA remain the gates.

### Authoring waves

**Wave 0 — pilot.** Author c1-u2 only, end to end: unit JSON, structural
validation, independent language review, repairs, mastery validation, audio,
full validation, Release build and a focused app run. Measure file size, audio
count, generation time and review defects. Adjust the brief before scaling.

**Wave 1 — twelve units.** A1 u2–u6, A2 u3–u6, and B1 u2–u4, one agent per unit,
disjoint files. Twelve agents maximum.

**Wave 2 — eleven units.** B1 u5–u6, B2 u2–u6, C1 u3–u6, one agent per unit,
disjoint files.

The integrator alone edits content/curriculum.json, version files, tools, UI and
docs. Authors only create their own unit file.

### Review and repair

Each wave gets a per-level language review by a fresh agent that does not edit. The
review rubric covers French correctness, accents, gender and agreement, tense and
register, English accuracy, IPA, CEFR fit, answer-key ambiguity, distractor quality,
reading quality, task/rubric alignment, audio-text match and originality. Findings
go back to a repair agent; the reviewer rechecks the repaired unit.

Then the integrator runs structural validation across the whole pack, followed by
audio generation and full media validation. No unit proceeds to audio while a
language finding is open.

### Parallelism rules

- One writer per unit file.
- Reviewers are read-only.
- Repairs go through the unit's existing author session where possible.
- Integrator reconciles before any build, audio batch or package step.
- No agent edits another agent's unit to avoid lost updates.

## App changes

1. **Units route level filter.** PathViewModel exposes a selected level filter
   (All or A1–C1). PathView renders filter chips above the unit list and shows only
   matching units. The default is the level of the resume lesson (All when there is
   no resume lesson), so a returning learner sees six cards rather than thirty; All
   remains one click away. Unit cards keep AutomationProperties.Name =
   "Unit: {Title}", and the eight-route rail is unchanged.
2. **Placement sampling.** Leave PlacementService unchanged. Its five fixed sample
   IDs are one per level (a1-u1, a2-u1, b1-u1, b2-u1, c1-u1), so it still samples
   every CEFR level after expansion; it does not assume one unit per level. Record
   this in the plan and verify the five samples still resolve.
3. **Counts and empty states.** Progress, Diagnostics, Vocabulary and Search must
   tolerate the larger pack without layout breakage. Verify virtualization and
   filtering on the 2,500-card set; no new features.
4. **Version.** App and content move to 1.3.0; minimumAppVersion 1.3.0. Content
   schema stays 3, database schema 2, backup format/schema 1.
5. **Smoke and UIA.** Replace hard-coded six-unit/one-unit-per-level assumptions
   with counts and title-based lookup. Keep diagnostic evidence assertions scoped
   to a2-u2 so they remain meaningful.

## Verification plan

Per unit/wave:

- JSON parses; validate_content.py --no-media exits 0.
- Language review has no open critical or major findings.
- IDs are unique and parent-prefixed; all references resolve.
- Eight exercise types, five skills, four speaking kinds per unit.
- Mastery edges, inputs, task pack and cumulative check validate.

After text freeze:

- tools/generate_audio.py exits 0 with zero missing and zero unreferenced MP3s.
- validate_content.py --full-course exits 0.
- Manifest hash/size and audio byte totals recorded.

Release:

- Release solution build exit 0, 0 warnings/0 errors.
- Isolated source --smoke exit 0, zero stderr, all PASS lines.
- Live source UIA exit 0 with 30 unit cards under All, six under a single level,
  eight rail entries, Library/Review/cumulative/Diagnostics/revision/task/restart
  markers.
- Portable rebuild; package audit PASS with exact content hashes.
- Packaged smoke, packaged UIA and six packaged audio checks exit 0.
- Docs and goal updated with counts, hashes, commands and evidence.

## Acceptance criteria

1. 30 units, 6 per level; 180 lessons; every unit has 6 lessons.
2. At least 2,500 vocabulary cards and 1,900 unique forms, counted from content.
3. 24 new units, 144 new lessons, 24 new task packs, 24 cumulative checks, 24
   can-do graphs and at least 24 spiral links.
4. Every new unit passes the full validator and has complete audio.
5. Existing six units and all legacy IDs/audio remain present and unchanged.
6. Units route offers All/A1/A2/B1/B2/C1 filters, shows six cards for a single
   level and exactly 30 cards under All; eight visible rail routes remain.
7. Build, smoke, live UIA, package audit, packaged smoke, packaged UIA and packaged
   audio checks all pass.
8. App/content 1.3.0; schema 3, DB 2, backup 1 unchanged.
9. Docs state the scale honestly: 2,500+ active cards is a broad core, not the full
   receptive lexicon of an educated C1 speaker; human review remains recommended.

## Risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| C1 French quality drifts | Learners acquire errors | Pilot, per-level review rubric, repairs, human review recommendation |
| 16 cards/lesson becomes shallow | Cards without context | Every card has example French/English, IPA, gender and audio; readings recycle them |
| Agent divergence | Validator noise, inconsistent style | Shared brief, one unit per agent, integrator-only manifest, review gates |
| edge-tts rate limits or failures | Incomplete audio | Generate per level, bounded retries, resume, full media validation |
| Package size grows too far | Slow copy/start | Measure after pilot; readings split; MP3 bitrate unchanged; report size |
| 30-card Units page | Poor navigation | All/A1–C1 filter defaulted to the resume level, stable scroll, no rail changes |
| Hard-coded smoke/UIA counts | False failures | Title-based lookup and dynamic counts |
| Scope creep into dialogues | Schedule blowout | Authentic dialogue explicitly out of scope |

## Size of the work

This is a project, not a patch. The bulk is authored content: 24 units, 144 lessons,
2,304 new cards, 24 extended readings, roughly 3,800–4,300 new MP3s and 24 mastery
packs. Engineering is comparatively small: grouping, validator flag, version,
counts, probes and packaging. The released engine is not redesigned.

## Builder-owned details

These do not change the design and are settled during planning or the pilot:

- Exact per-unit lesson titles and vocabulary lists, produced from the shared unit
  brief.
- Exact audio count and package size, measured after the C1 pilot.
- The six-unit level is the chosen scope; a seventh unit per level is a future
  request, not part of this project.
- Placement sampling stays as-is; the five fixed sample IDs still cover all levels.
