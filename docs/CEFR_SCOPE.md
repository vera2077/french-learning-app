# CEFR course scope

This document describes the intended learning scope for an English-speaking adult learner. It is a course-design guide, not an official DELF/DALF syllabus and not a promise of certification. Mastery is measured by the learner's performance in this app, not by an external exam score.

## Full-course target

The released course target is 30 units, six per CEFR level, and 180 lessons. All 30 units are built, structurally validated, fully voiced and included in the 1.3.0 package. Every new unit follows the binding authoring brief in `docs/content/unit-brief.md` and the roster in `docs/superpowers/plans/2026-11-30-full-cefr-curriculum.md`.

Each unit contains:

- a short lecture sequence with original French text and synchronized English support;
- bundled audio for every lecture block and vocabulary item;
- 16 explicit vocabulary cards per lesson, with IPA, gender where relevant, an example pair and audio;
- explicit grammar points with examples;
- exercises covering recognition, meaning, listening, grammar and production in every lesson;
- review items derived from actual answers, with first-attempt and retry outcomes kept distinct;
- a clear `canDo` statement written from the learner's point of view.

New units also carry full schema-3 mastery: six can-do descriptors, 12–18 edges, six input-library items, one task pack, a 10–12-item cumulative check and one or two spiral links. Existing units keep their legacy shape. All content is original or properly licensed. IDs are stable slugs and audio paths are relative to the content root.

## Unit map

Status value: **Built** means the unit is in the current 30-unit content pack and package.

### A1 — first contact

Goal: understand and use familiar everyday expressions and simple sentences.

| Unit | Title | Focus | Status |
|---|---|---|---|
| a1-u1 | First words: hello and my name | Greetings, introductions, spelling, basic personal information | Built |
| a1-u2 | Family and people | Family, possessives, describing people | Built |
| a1-u3 | Home and everyday objects | Rooms, furniture, `il y a`, prepositions of place | Built |
| a1-u4 | Food, café and shopping | Partitive articles, polite orders, quantities, market | Built |
| a1-u5 | Daily routine and time | Reflexive verbs, telling the time, appointments | Built |
| a1-u6 | Town, directions and travel | Places, `aller + à`, directions, tickets | Built |

### A2 — everyday independence

Goal: communicate in routine situations and describe immediate needs and experiences.

| Unit | Title | Focus | Status |
|---|---|---|---|
| a2-u1 | Everyday routines | Daily routines, recent past, simple future | Built |
| a2-u2 | Around town: services and practical errands | Services, opening hours, polite requests, local problems | Built |
| a2-u3 | Shopping, money and clothes | Clothes, sizes, comparatives, returns | Built |
| a2-u4 | Health, body and appointments | Body, aches, doctor, pharmacy advice, healthy habits | Built |
| a2-u5 | Work, study and plans | Jobs, studies, `futur proche`, `depuis` | Built |
| a2-u6 | Past events and leisure | `Passé composé`, narration, invitations, diary | Built |

### B1 — connected communication

Goal: handle most situations while travelling and explain opinions, plans, and experiences.

| Unit | Title | Focus | Status |
|---|---|---|---|
| b1-u1 | Weekend plans and past experiences | Plans, past narration, simple opinions | Built |
| b1-u2 | Housing and neighbourhood | Finding a home, relative pronouns, neighbourhood, complaints | Built |
| b1-u3 | Education and learning | School system, goals, `si + present/future`, `il faut` | Built |
| b1-u4 | Work and careers | Job search, experience, polite conditional, cover letter | Built |
| b1-u5 | Media, technology and opinion | Media, opinion, agreement/disagreement, review | Built |
| b1-u6 | Travel, problems and solutions | Travel plans, complaints, solutions, alternative itinerary | Built |

### B2 — nuanced understanding

Goal: understand complex material and communicate with clarity on a wide range of subjects.

| Unit | Title | Focus | Status |
|---|---|---|---|
| b2-u1 | Cities and mobility | Urban life, transport, contrast and concession | Built |
| b2-u2 | Society and inequality | Social facts, subjunctive, argument, op-ed | Built |
| b2-u3 | Economy and work | Trends, passive voice, work and pay, analytical report | Built |
| b2-u4 | Science, health and technology | Discoveries, hypothesis, conditional, ethics, explainer | Built |
| b2-u5 | Politics, law and justice | Institutions, rights, law, debate, open letter | Built |
| b2-u6 | Arts and culture | Arts, interpretation, critique, critical review | Built |

### C1 — autonomous use

Goal: understand a broad range of demanding material and express ideas precisely and flexibly.

| Unit | Title | Focus | Status |
|---|---|---|---|
| c1-u1 | Persuasion and professional communication | Argument, register, professional writing | Built |
| c1-u2 | Debate and argumentation | Concede and qualify, refute with evidence, opinion essay | Built |
| c1-u3 | Academic and scientific writing | Academic style, hedging, sources, abstract, literature review | Built |
| c1-u4 | Ethics, policy and global affairs | Values, policy options, stakeholders, negotiation, policy brief | Built |
| c1-u5 | Environment, research and data | Climate evidence, data reading, cause/effect, data report | Built |
| c1-u6 | Identity, memory and culture | Identity, memory, narrative voice, interview, memoir | Built |

## Content acceptance rules

A complete new unit is accepted only when:

1. its lecture, vocabulary, grammar and exercise data pass `tools/validate_content.py --no-media` while drafting;
2. every referenced audio file exists, is non-empty and is generated by `tools/generate_audio.py`;
3. every exercise has a correct answer, useful feedback and stable item IDs;
4. English support is accurate and level-appropriate;
5. French is natural, respectful and free of unlicensed copied material;
6. the unit has six lessons, four sections per lesson, 8–12 blocks, 7–9 exercises, 2–3 speaking items, 16 cards per lesson, two grammar points per lesson and full mastery data;
7. all eight exercise types, four speaking kinds and five skills are represented as specified in the brief;
8. the unit can be completed, reviewed, backed up and restored offline;
9. full `tools/validate_content.py --full-course` reports zero missing media and zero duplicate IDs.

## Deliberate exclusions

- No authentic dialogues or recordings of real conversations. Pedagogical model dialogues are allowed.
- No streak, rank, score or certification claim. Progress is local evidence, not an external qualification.
- No cloud account, telemetry or AI service. The app remains offline and personal.
- No claim that the app replaces a teacher, a human language partner or external CEFR assessment. Human native review and learner testing remain recommended before treating the course as exam preparation.
