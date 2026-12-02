# Offline French mastery app: implementation research (2026-11-30)

Status: research only; no source, content, tool, goal, README, or release file was changed by this task.
Audience: integrator and future implementation lanes.
Scope: the approved priority order supplied by the caller — (1) deeper curriculum and offline comprehensible-input library, (2) adaptive retention and cumulative assessment, (3) writing/speaking feedback and revision, (4) real-world task modes, (5) mastery diagnostics and personalized plans. Authentic dialogues are explicitly excluded for now. The app is an offline/personal C#/.NET 8 WPF French-learning app at C:\Users\melodi\hobby\FrenchLearningApp.

## How to read this document

Evidence labels used throughout:

- **CEFR-OFFICIAL** — a claim made by the Council of Europe in the CEFR 2001 text, the 2020 Companion Volume, or an official Council of Europe web page. Quotation or close paraphrase is identified with a source ID.
- **RESEARCH** — a claim from a peer-reviewed journal article or meta-analysis, with a DOI where verified. Effect sizes are reported only where the abstract or publisher page supplied them.
- **PROJECT FACT** — a claim about this repository's current files, versions, counts, or verified commands.
- **ENGINEERING INFERENCE** — my design recommendation or interpretation, not a claim made by the cited source. These are explicitly marked.

I do not attribute to the CEFR any requirement for a particular app architecture, number of lessons, review intervals, hours of study, automatic scoring, or certified mastery. The CEFR is a reference framework for describing and aligning language education, not a syllabus, timer, or exam board.

---

## 1. Source register and authority notes

### Official CEFR / Council of Europe sources

| ID | Source | Year | URL | Authority and limitation |
|---|---|---:|---|---|
| S1 | Council of Europe, Common European Framework of Reference for Languages: Learning, teaching, assessment | 2001 | https://rm.coe.int/1680459f97 | Primary official framework. Conceptual and descriptive; the detailed chapters remain valid, but the 2001 descriptor set was replaced by the Companion Volume. Quote used here: descriptors are recommendations and are not mandatory. |
| S2 | Council of Europe, CEFR Companion Volume | 2020 (preliminary online version 2018) | https://rm.coe.int/common-european-framework-of-reference-for-languages-learning-teaching/16809ea0d4 ; product page https://book.coe.int/en/education-and-modern-languages/8152-common-european-framework-of-reference-for-languages-learning-teaching-assessment-companion-volume.html | Primary official update. Replaces the 2001 illustrative descriptors; adds Pre-A1, enriched A1/C descriptions, a new phonological-control scale, and scales for mediation, online interaction, plurilingual/pluricultural competence and signing. Copyright notice limits reproduction; this document uses short quotations and section references, not full descriptor tables. |
| S3 | Council of Europe, CEFR website key-concept and descriptor pages: home, action-oriented approach, mediation, plurilingualism, online interaction, phonological competence, assessment, global scale, descriptors | pages current 2026; underlying framework 2001/2020 | https://www.coe.int/en/web/common-european-framework-reference-languages ; https://www.coe.int/en/web/common-european-framework-reference-languages/the-action-oriented-approach ; https://www.coe.int/en/web/common-european-framework-reference-languages/mediation ; https://www.coe.int/en/web/common-european-framework-reference-languages/plurilingualism-and-pluriculturalism ; https://www.coe.int/en/web/common-european-framework-reference-languages/online-interaction ; https://www.coe.int/en/web/common-european-framework-reference-languages/phonological-competence ; https://www.coe.int/en/web/common-european-framework-reference-languages/assessment ; https://www.coe.int/en/web/common-european-framework-reference-languages/table-1-cefr-3.3-common-reference-levels-global-scale ; https://www.coe.int/en/web/common-european-framework-reference-languages/cefr-descriptors | Official, concise explanations intended for practitioners. They summarise, not replace, the full volumes. Page dates on the site are publication/maintenance dates of the web material, not new CEFR standards. |
| S4 | Council of Europe, Relating Language Examinations to the CEFR: A Manual | 2009 | https://rm.coe.int/1680667a2d ; https://www.coe.int/en/web/common-european-framework-reference-languages/relating-examinations-to-the-cefr | Official guidance for examination providers. Explicitly says there is no compulsion to link and that the Council of Europe does not verify or validate a provider's link. Useful here as a boundary: an offline lesson app is not an examination and makes no CEFR-link claim. |
| S5 | Council of Europe, Policy Toolbox on Plurilingual and Intercultural Education: Assessment; Action-oriented approach | 2026 | https://rm.coe.int/policy-toolbox-entry-assessment-lv/48802a6f87 ; https://rm.coe.int/policy-toolbox-entry-action-orientated-approach-long-version/48802a6f78 | Official policy summaries. Define assessment as systematic gathering and interpretation of information to monitor progress, diagnose difficulty, measure achievement and support reflection; describe action orientation as task-based, agency-oriented learning. They are policy guidance, not empirical studies. |
| S6 | Council of Europe, Companion Volume chapter extracts: plurilingual/pluricultural scales and phonological-control scales | 2020 | https://rm.coe.int/chapter-4-plurilingual-and-pluricultural-competence/1680a084b5 ; https://rm.coe.int/chapter-5-the-cefr-illustrative-descriptor-scales/1680a084c3 | Official chapter extracts. Supply the exact wording for the single interrelated repertoire and for C1/C2 phonological control. |

### Peer-reviewed research sources

| ID | Source | Year | URL / DOI | Authority and limitation |
|---|---|---:|---|---|
| R1 | Roediger & Karpicke, «Test-Enhanced Learning: Taking Memory Tests Improves Long-Term Retention», Psychological Science 17(3), 249-255 | 2006 | https://doi.org/10.1111/j.1467-9280.2006.01693.x | Seminal peer-reviewed experiment: delayed testing produced substantially greater retention than restudying prose passages. Materials were prose passages, not French grammar; do not transfer the magnitude to this app. |
| R2 | Cepeda, Pashler, Vul, Wixted & Rohrer, «Distributed practice in verbal recall tasks: A review and quantitative synthesis», Psychological Bulletin 132(3), 354-380 | 2006 | https://doi.org/10.1037/0033-2909.132.3.354 | Meta-analysis of 839 assessments in 317 experiments across 184 articles. Key finding: the interstudy interval that maximises retention increases as the retention interval increases. Verbal recall tasks, not whole-course language proficiency. |
| R3 | Dunlosky, Rawson, Marsh, Nathan & Willingham, «Improving Students' Learning With Effective Learning Techniques», Psychological Science in the Public Interest 14(1), 4-58 | 2013 | https://doi.org/10.1177/1529100612453266 | Authoritative peer-reviewed review. Practice testing and distributed practice rated high utility; interleaved practice rated moderate utility because evidence was then only beginning to be systematically explored. General education, not French-specific. |
| R4 | Kulik, Kulik & Bangert-Drowns, «Effectiveness of Mastery Learning Programs: A Meta-Analysis», Review of Educational Research 60(2), 265-299 | 1990 | https://doi.org/10.3102/00346543060002265 | Meta-analysis of 108 controlled evaluations: positive effects on examination performance and attitudes, stronger for weaker students, but programs may increase time on task and self-paced programs often reduced completion rates. This is a warning against compulsory gating, not a mandate for lock-step progression. |
| R5 | Sangers, van der Sande, Welie, Dobber & van Steensel, «Learning a Language Through Reading: A Meta-analysis...», Educational Psychology Review 37, article 96 | 2025 | https://doi.org/10.1007/s10648-025-10068-6 | Open-access peer-reviewed meta-analysis: 86 experimental comparisons, small significant positive overall effect (Cohen's d = 0.41; immediate d = 0.38). Larger effects when text choice was limited by reading level and when learners were accountable for reading. Mostly L2/foreign-language English; duration in weeks was not a significant moderator. |
| R6 | Hidayati, Renandya & Basthomi, «Extensive reading research: What have we learned and what questions remain?», Asian Journal of English Language Studies 10 | 2022 | https://doi.org/10.59960/10.a1 | Peer-reviewed narrative review of five earlier ER meta-analyses; reports Nakanishi 2015 d = 0.46 / 0.71 and Liu & Zhang 2018 large vocabulary effects, with variation by duration and outcome. Secondary synthesis; use R5 as the primary current estimate. |
| R7 | In'nami, Koizumi, Jeon & Arai, «L2 listening and its correlates: A meta-analysis», in Understanding L2 Proficiency (Benjamins) | 2022 | https://doi.org/10.1075/bpa.13.08inn | Meta-analysis of 118 studies / 533 correlations: L2 listening related moderately to its components (r = 0.446), more strongly to grammar and vocabulary than to cognitive or affective variables. Correlational, not an intervention effect. |
| R8 | Karlin & Karlin, «Developing L2 listening comprehension through extensive and intensive listening», AILA Review 36 | 2023 | https://doi.org/10.1075/aila.22015.kar | Quasi-experiment with 269 learners: extensive group improved on raw scores but not Rasch estimates; intensive group improved on both. One context (Japanese university EFL, TOEIC-type measure); evidence for extensive listening is weaker than for extensive reading. |
| R9 | Lee, Jang & Plonsky, «The Effectiveness of Second Language Pronunciation Instruction: A Meta-Analysis», Applied Linguistics 36(3), 345-366 | 2015 | https://doi.org/10.1093/applin/amu040 | Meta-analysis of 86 reports: large overall effects (d = 0.89 within-group, 0.80 between-group); larger effects for longer interventions, treatments providing feedback, and more controlled outcome measures. Does not justify machine scoring of free speech. |
| R10 | Thomson & Derwing, «The Effectiveness of L2 Pronunciation Instruction: A Narrative Review», Applied Linguistics 36(3), 326-344 | 2015 | https://doi.org/10.1093/applin/amu076 | Review of 75 studies: mixed results; most studies still treated native-like pronunciation as the target and very few measured spontaneous speech. Supports an intelligibility-first, non-native-like goal. |
| R11 | Lyster & Saito, «Oral Feedback in Classroom SLA: A Meta-Analysis», Studies in Second Language Acquisition 32(2), 265-302 | 2010 | https://doi.org/10.1017/S0272263109990520 | Meta-analysis of 15 classroom studies (N = 827): corrective feedback had significant durable effects; prompts larger than recasts and effects clearest in free constructed responses. Classroom, teacher-mediated; not an app self-check. |
| R12 | Lyster, Saito & Sato, «Oral corrective feedback in second language classrooms», Language Teaching 46(1), 1-40 | 2013 | https://doi.org/10.1017/S0261444812000365 | State-of-the-art review: many variables mediate feedback effectiveness; learners tend to want more feedback than teachers think they should give. Supports learner-controlled feedback depth. |
| R13 | Kang & Han, «The Efficacy of Written Corrective Feedback in Improving L2 Written Accuracy: A Meta-Analysis», Modern Language Journal 99(1), 1-18 | 2015 | https://doi.org/10.1111/modl.12189 | 21 primary studies: WCF can improve grammatical accuracy, but effects are mediated by proficiency, setting and genre. Accurate, not a guarantee for all writers. |
| R14 | Kang, «A Meta-Analysis of Short- and Long-Term Effects of Written Corrective Feedback on L2 Grammatical Accuracy in Writing», Korean Journal of English Language and Linguistics 22, 1269-1286 | 2022 | https://doi.org/10.15738/kjell.22..202211.1269 | 25 studies: moderate immediate effect (g = 0.62) and small-to-moderate delayed effect (g = 0.46); genre and feedback type were moderators. Decay over time argues for revisiting writing, not one-off correction. |
| R15 | Hattie & Timperley, «The Power of Feedback», Review of Educational Research 77(1), 81-112 | 2007 | https://doi.org/10.3102/003465430298487 | Review: feedback can help or harm depending on type and delivery; task/process/self levels matter. Not language-specific. |
| R16 | Kluger & DeNisi, «The Effects of Feedback Interventions on Performance...», Psychological Bulletin 119(2), 254-284 | 1996 | https://doi.org/10.1037/0033-2909.119.2.254 | Meta-analysis of 607 effect sizes / 23,663 observations: average d = 0.41, but over one-third of interventions decreased performance; effectiveness fell as attention shifted toward the self. Strong reason to keep feedback task-focused and non-judgmental. |

Note on hour estimates: the Council of Europe sources used here do not set guided-learning hour requirements. Some exam boards publish their own approximate hours, but those are commercial exam-guidance figures, not CEFR requirements. This research deliberately proposes no hour estimates or guaranteed time-to-mastery.

---

## 2. What current CEFR education actually says — and what it does not

### 2.1 Action-oriented approach and tasks

**CEFR-OFFICIAL.** The CEFR adopts an action-oriented approach: learners are viewed as social agents accomplishing tasks in contexts, using their competences strategically; language activity is embedded in a wider social context [S1, section 2.1]. The Council of Europe's current summary adds that the approach uses realistic, unifying scenarios spanning several lessons, leading to a final collaborative task or project, with reception, production, interaction and mediation activities inspired by CEFR descriptors, and with self-assessment against selected descriptors [S3, «The action-oriented approach»]. Policy guidance describes syllabuses based on tasks rather than linear grammatical progression [S5, action-oriented approach].

**ENGINEERING INFERENCE.** For a lone offline learner, the implementable analogue is a solo task scenario: a sequence of graded inputs and short productive artefacts (a note, a summary, a plan, an email, a voice memo) with a transparent checklist and a final artefact the learner keeps locally. Do not import the collaborative/classroom claims as if the app provided them; the app cannot supply peer interaction, and authentic dialogues are excluded by scope. A task mode can be action-oriented in structure without claiming to deliver CEFR interaction descriptors.

### 2.2 Can-do descriptors

**CEFR-OFFICIAL.** Common Reference Levels are defined by illustrative «can-do» descriptors; the 2001 set was replaced by the complete updated set in the 2020 Companion Volume [S1; S2; S3, «CEFR Descriptors»]. The 2001 text presents the descriptors as recommendations and not mandatory [S1]. Practitioner guidance describes them as open-ended, incomplete examples rather than an exhaustive list; the Companion Volume recommends selecting a short, relevant subset (roughly 10-20 descriptors) for local purposes rather than using the entire bank [S2, chapter 2; S3, «Assessment»]. Descriptors distinguish what a learner can do from how well they perform; simpler descriptors serve learner-facing aims and self-assessment, more complex ones serve curriculum and assessment design [S2, chapter 2, Table 2].

**ENGINEERING INFERENCE.** This app's Unit.CanDo strings are already learner-facing local outcomes, but they are not CEFR-calibrated and should not be labelled as official descriptors. A skill/can-do graph should carry a local ID, the level band, the activity mode, a local paraphrase, and a provenance field saying «local outcome aligned to CEFR theme» or «adapted from Companion Volume scale X» — never «officially calibrated». Use short, focused descriptor subsets per unit rather than trying to cover every descriptor.

### 2.3 Plurilingual and pluricultural competence

**CEFR-OFFICIAL.** The CEFR distinguishes multilingualism (separate, static languages in society or an individual) from plurilingualism (the dynamic, developing repertoire of one user/learner). Plurilinguals have a single, interrelated repertoire; resources in different languages may be uneven and partial, and all are valued [S2, section 2.3; S3, «Plurilingualism and pluriculturalism»; S6, chapter 4]. The plurilingual-comprehension scale describes using knowledge of one or more languages as leverage for texts in another, exploiting cues, similarities and false friends (from B1 upward), parallel sources and collation across sources [S6, chapter 4].

**ENGINEERING INFERENCE.** The audience is English speakers learning French, so English scaffolding is not a crutch to be eliminated. Explicit contrastive notes (false friends, cognates, false cognates, register differences, English/French word order) implement a local, partial plurilingual-repertoire task. Cultural/pragmatic notes (tu/vous, politeness, Francophone contexts) address the pluricultural side. These are local pedagogical adaptations, not CEFR certification of plurilingual competence.

### 2.4 Mediation

**CEFR-OFFICIAL.** Mediation is the fourth CEFR mode alongside reception, production and interaction. It focuses on making meaning and enabling communication across linguistic or cultural barriers; it combines reception, production and interaction, happens across languages or within one language, and relies on collaborative processes. The Companion Volume provides scales for mediating a text (relaying information, explaining data, processing text, translating, note-taking, responding to and analysing creative texts), mediating concepts (collaborating, facilitating, managing interaction, encouraging conceptual talk) and mediating communication (facilitating pluricultural space, acting as intermediary, facilitating delicate situations) [S2, section 3.4; S3, «Mediation»].

**ENGINEERING INFERENCE.** Offline, the feasible subset is text mediation: read or listen to an original graded passage, then produce a short summary, a rephrasing for a defined audience, a note, or a simple explanation of a chart/text. That is a local adaptation of «mediating a text» / «processing text». Peer mediation and live facilitation cannot be delivered by a single-user offline app and must not be claimed. This also gives a legitimate purpose for graded input beyond comprehension questions.

### 2.5 Online interaction

**CEFR-OFFICIAL.** The Companion Volume adds online-interaction descriptors covering multimodal web activities: checking responses, live spoken interaction, chat, blogging/written contributions and embedding media; these descriptors support analysis of real-world digitally mediated needs and digitally enhanced action-oriented scenarios [S2, section 3.3.1.3; S3, «Online interaction»].

**ENGINEERING INFERENCE.** The product explicitly excludes accounts, cloud and internet dependence, so the app does not deliver online interaction and must not claim those descriptors. A local «write a message» or «prepare a voice note» task is written/oral production with a simulated audience, not online interaction. If a future release exports a file for a human to exchange elsewhere, that is still outside the app's own descriptor coverage.

### 2.6 Pronunciation and phonology

**CEFR-OFFICIAL.** The 2020 Companion Volume replaced the 2001 phonological-control scale. Its rationale says the old scale gave the impression that progression meant becoming more like a native speaker, whereas research shows intelligibility is more important to communication than accent; the new scale has overall phonological control, sound articulation and prosody [S2, chapter 5; S3, «Phonological competence»; S6, chapter 5]. The C1 overall descriptor says the learner can employ the full range of phonological features with sufficient control to ensure intelligibility throughout; accent features may be noticeable but do not affect intelligibility. C2 adds high control and precision, with finer points of meaning clear [S6, chapter 5]. The Companion Volume also states explicitly that C2 has no relation to an idealised, well-educated or near-native speaker, and quotes CEFR 2001 section 3.6 that «Mastery» is not intended to imply native-speaker or near-native-speaker competence [S2, section 2.6].

**RESEARCH.** Pronunciation instruction generally shows large effects in meta-analysis, with larger effects for longer interventions, feedback and more controlled outcome measures [R9]; a narrative review warns that much research still uses native-like targets and rarely measures spontaneous speech [R10]. Oral corrective feedback in classrooms shows significant durable effects, with prompts more effective than recasts and clearest effects in free constructed responses [R11], though many variables moderate effectiveness [R12].

**ENGINEERING INFERENCE.** Keep the existing model audio, slow playback, shadowing, minimal pairs and rhythm guidance, plus local recording and self-checklists. Frame success as intelligibility and learner-noticed improvement, not accent elimination. Do not add automatic pronunciation scoring: no offline engine in scope can be validated here, and the CEFR phonology scale is a descriptive scale, not a scoring algorithm. Do not tell learners they have reached C1/C2 phonological control from a self-check.

### 2.7 Assessment literacy and learning-oriented assessment

**CEFR-OFFICIAL.** The Council of Europe says one of the main aims of descriptors is to facilitate an action-oriented approach to teacher assessment: focus on what learners show they can do; provide assessment as and for learning, not exclusively assessment of learning; the primary function of assessment is to inform and facilitate teaching and learning [S3, «Assessment»]. Policy guidance defines assessment as purposeful, systematic gathering and interpretation of information to monitor progress, diagnose difficulties, measure achievement and offer reflection; it stresses clear objectives, self-assessment and learner agency [S5, «Assessment»]. The self-assessment grid is explicitly an orientation tool to help learners profile skills and decide which detailed descriptor list to consult [S3, self-assessment grid].

**ENGINEERING INFERENCE.** An assessment-literacy surface in the app should explain, in plain English: what each local mastery state means; that «mature» and «confidence» are local scheduling heuristics; that self-assessment is evidence of attention and reflection, not an exam grade; that feedback is task-focused; and that nothing here is a CEFR certificate. The existing Progress, Review and Practice screens already expose pieces of this; they need a coherent explanation, not a new scoring system.

### 2.8 What C1 does and does not imply

**CEFR-OFFICIAL.** The global scale describes C1 as: understanding a wide range of demanding, longer texts and recognising implicit meaning; expressing oneself fluently and spontaneously without much obvious searching for expressions; using language flexibly and effectively for social, academic and professional purposes; producing clear, well-structured, detailed text on complex subjects with controlled organisational patterns, connectors and cohesive devices [S3, global scale]. C2 is the higher «Proficient user» band and is explicitly not native or near-native competence [S2, section 2.6]. The six levels are broad bands on a continuum, not absolute boxes; they can be subdivided, and Reference Level Descriptions exist because the framework is deliberately broad and language-neutral [S2, section 2.6; S3, «The CEFR Levels»]. The Council of Europe does not verify or validate the quality of a provider's CEFR link [S4].

**ENGINEERING INFERENCE.** This app covers A1-C1 content bands only; it has no C2 content and no claim to C2. «C1 unit» means locally authored material and outcomes aimed at the C1 band, not «learner has achieved C1». Completion of all C1 lessons, mature local items, or a good task rubric does not entitle the app to report a CEFR level. The placement route already avoids assigning a level silently; keep that principle. Never put a CEFR badge, DELF/DALF equivalence, exam score or guaranteed outcome on a progress screen. Do not invent hours-to-level figures.

---

## 3. Current repository state relevant to the roadmap

All items in this section are **PROJECT FACT**, read directly during this task.

| Area | Current state | Source file(s) |
|---|---|---|
| Content shape | Schema 2 modular pack: small manifest content/curriculum.json with five ordered levels and a sourceFile per unit; full units in content/units/«unit-id».json; media under content/media/audio with manifest.json. Manifest requires version and minimumAppVersion both 1.1.0. | content/curriculum.json; src/FrenchLearningApp.Core/Models/ContentModels.cs (CurriculumManifest, ManifestLevel, UnitSource); src/FrenchLearningApp.Core/Services/ContentService.cs |
| Content scale | 5 levels, 5 units, 30 lessons, 121 sections, 243 blocks, 220 vocabulary items, 240 exercises, 60 grammar points, 70 speaking tasks, 405 MP3s / 12,241,728 bytes, 989 unique IDs, zero missing media. Content version prefix fbcd52b41690. | docs/VERIFICATION_PLAN.md; docs/CONTENT_PROVENANCE.md; goal.md final 2026-11-30 entries |
| Content model | Lesson.Sections serialises sections; Lecture is a computed, JsonIgnore flattening. Lecture sections have 5 kinds; blocks have 13 kinds including Checkpoint and Recap. Exercises have 8 types and 5 skills. Speaking has 4 task kinds, text-only, with optional ModelItemId. | src/FrenchLearningApp.Core/Models/ContentModels.cs |
| Validation | Core ContentValidator enforces level order, global ID uniqueness, parent-prefixed IDs, spoken/non-spoken audio rules, same-lesson links, per-lesson minimums (4 exercises, 3 types, 1 speaking task) and unit-level coverage of all 8 exercise types, all 5 skills and all 4 speaking kinds. Python validator has intentionally different rules, including a narrow five-skill grandfather for exactly a1-u1-l1, normalized answer-collision checks, and manifest hash/size checks. | src/FrenchLearningApp.Core/Services/ContentValidator.cs; tools/validate_content.py; docs/CONTENT_AUTHORING.md |
| Loading and safety | ContentService loads once at construction, validates unit paths under content/units, rejects rooted/traversal/hidden/system/reparse paths, caps manifest 1 MiB / other files 5 MiB / total 64 MiB, computes a deterministic SHA-256 over all content files, and intentionally never re-reads disk later. Load returns the same snapshot. | src/FrenchLearningApp.Core/Services/ContentService.cs; docs/ARCHITECTURE.md |
| Audio authoring | tools/generate_audio.py uses edge_tts, voice fr-FR-DeniseNeural, rate -10%, skips files whose manifest hash matches, and needs network only at authoring time. Runtime uses native Media Foundation IMFMediaEngine, no network. | tools/generate_audio.py; docs/CONTENT_PROVENANCE.md; docs/ARCHITECTURE.md |
| Learner state | SQLite PRAGMA user_version 2. Tables: Settings, LessonProgress, ItemProgress, SavedVocabulary, Notes, Bookmarks, Events. Events capped at newest 5000. UTC timestamps; WAL/NORMAL; transactional RecordReview; status-preserving SaveLessonProgressPosition. | src/FrenchLearningApp.Core/Services/SqliteLearnerStore.cs (schema near lines 737-797; migration v2 near 795-797); docs/ARCHITECTURE.md |
| Scheduler | ReviewScheduler: first-attempt pass increments confidence and repetitions with ladder 1, 3, 6, 12, 24, 48 days then ~1.5x capped 365; failure steps confidence down and resets; pass-after-retry resets repetitions/interval. Mature = repetitions >= 3 and confidence >= 4. | src/FrenchLearningApp.Core/Services/ReviewScheduler.cs; docs/ARCHITECTURE.md |
| Backup | Envelope format 1, snapshot schema 1, app version from CoreVersions.AppVersion (1.1.0), exact ContentVersion match required; checksum, version and semantic validation before a safety copy and atomic restore. Recordings are excluded from content hashes and JSON backups. | src/FrenchLearningApp.Core/Services/BackupService.cs; src/FrenchLearningApp.Core/Services/CoreVersions.cs; docs/ARCHITECTURE.md |
| Routes | Ten registered routes in AppServices: eight visible (Path, Lecture, Practice, Review, Vocabulary, Progress, Search, Settings) plus hidden Placement and Speaking. Startup validates content before creating routes. | src/FrenchLearningApp/Services/AppServices.cs |
| Practice | PracticeViewModel handles 8 exercise types, normalized answer checking, locked submitted answers, retry never counted as first-attempt success, checkpoint subsets ordered in lesson order, and transactional review writes. Writing records an event only and shows a neutral model/checklist with no «Correct» verdict or review state. | src/FrenchLearningApp/ViewModels/PracticeViewModel.cs (public surface near lines 112-240, navigation at 240, submit at 414, writing at 468, review recording at 627) |
| Review ordering | ReviewViewModel orders due items by skill average confidence, then item confidence, due time and ID; status text says ordering reflects mastery need, not obligation or rank. | src/FrenchLearningApp/ViewModels/ReviewViewModel.cs (lines 107-153) |
| Progress and mastery | ProgressViewModel builds item rows (confidence, mature, due), skill rows, weakest ten, level rows and a 100-event history; exports Markdown notes and CSV progress; reset item and review weakest commands exist. | src/FrenchLearningApp/ViewModels/ProgressViewModel.cs (lines 71-160, 260-301); src/FrenchLearningApp/Services/LearnerExports.cs |
| Placement | Optional, session-only hidden route using five stable ex-fb-01 samples; writes no learner state; all-correct suggests C1, skipped items are unproven; explicitly a short grammar/structure sample, not a full four-skill diagnosis or certification. | src/FrenchLearningApp/ViewModels/PlacementViewModel.cs; docs/VERIFICATION_PLAN.md; goal.md Pass 4 entries |
| Speaking | Hidden route; model playback; native winmm 16 kHz/16-bit mono WAV capture capped at 60 seconds/5 MB; index allowlist; deletions moved to retained .deleted-«UTC» folders; self-assessment writes only a speaking.assessment event and explicitly changes no review/mastery state. | src/FrenchLearningApp/ViewModels/SpeakingViewModel.cs (lines 419-434); src/FrenchLearningApp/Services/IAudioRecordingService.cs; docs/ARCHITECTURE.md |
| Release constraints | No network APIs, accounts, cloud, telemetry, streaks, admin/signing, new test projects, mocks, CI gates or automatic speech scoring. Portable self-contained win-x64 package with checksums is the release form. | README.md; docs/VERIFICATION_PLAN.md; packaging/publish-portable.ps1; goal.md non-goals |

---

## 4. Prioritized architecture and content roadmap

The order below follows the caller's approved priority. Each phase lists the research rationale, the design, the release impact, and an engineering inference label where I am making a design choice rather than reporting a source claim.

### Priority 1 — Multiple units per level, cumulative spiral curriculum, offline graded input library

**Why (research).** The action-oriented approach favours scenarios spanning several lessons and ending in a purposeful outcome [S3]. Extensive reading shows a small but reliable positive effect across many outcomes, with better effects when texts match reader level and there is some accountability [R5]; extensive listening evidence is weaker and context-dependent [R7, R8]. The Companion Volume's reception and mediation scales give a language for organising listening/reading and text-mediation outcomes [S2].

**ENGINEERING INFERENCE — content design.**

1. Multiple units per level need no new top-level model. Level.Units is already a list and manifest UnitSource already supports many units. Add units as «level-u2», «level-u3», etc. Keep every existing ID, block order and MP3 byte-stable; append only. Freeze the current 30 lessons as the first unit at each level.
2. Spiral metadata. Add optional lesson fields such as spiralFromLessonIds and recycledItemIds, and use the existing prerequisiteLessonIds as informational only. New lessons deliberately reuse earlier vocabulary, grammar and functions in new contexts. The study-plan service and cumulative practice selector read these links. Validate that referenced IDs exist; never make a prerequisite lock navigation, because the current product explicitly allows proceeding.
3. Unit shape. Keep the proven four-section template (Orientation / Presentation / Communication / Consolidation) for core lessons, and add a fifth kind of unit-level component: one or two integration workshop lessons per unit that produce an artefact rather than merely answer items. Do not create new lecture-block enum values unless a real authoring need appears; the existing kinds already cover objective, notice, listening, reading, guided practice, checkpoint, recap and culture.
4. Offline input library. Add a unit-level inputLibrary collection of graded items, separate from lessons and exercises. Each item has a stable ID, level and local difficulty band, activity mode (Listening, Reading, ListeningReading), original French text/transcript, optional MP3, English glosses, links to vocabulary/grammar/can-do IDs, provenance/licence, and two to four comprehension checks. Reuse existing Exercise types for checks where possible, but give library-owned check IDs their own prefix and add validator rules so they do not inflate lesson exercise counts. Texts are original and authored for this app; no copied exam texts or third-party graded readers.
5. Use, not collection. A library item is selected by a Read/Listen now card in Lecture/Path and by the study-plan service; after a short comprehension check, the learner can do a mediation follow-up (summary, rephrasing, note). Keep sessions short and optional; do not add a daily quota or streak.
6. Scale and packaging. MP3s dominate size. Text-only library items are cheap; narrated items grow the 64 MiB content cap and package size. Prefer a bounded number of narrated items per unit, with text-first items at higher levels. The hash covers every content file, so any addition changes ContentVersion.

**Release impact.** Additive if optional fields are ignored by old runtimes and no new enum values are used. Adding new enum values or new required fields is effectively breaking for an older app reading the new pack; because the app already pins version/minimumAppVersion to CoreVersions.AppVersion, plan a deliberate app/content version step (for example 1.2.0) if new enum values are introduced. Content bytes change in any case, so old backups will be rejected under the existing exact-content-version gate; batch content releases and document this.

### Priority 2 — Adaptive retention, interleaving and cumulative assessment

**Why (research).** Retrieval practice improves delayed retention [R1]; spacing works and optimal lag grows with the intended retention interval [R2]; practice testing and distributed practice are high-utility techniques while interleaving is promising but moderate-utility [R3]. Mastery programs can improve achievement but may increase time on task and self-paced completion can fall [R4] — an argument for optional cumulative sessions rather than compulsory gates.

**ENGINEERING INFERENCE — design.**

1. Keep ReviewScheduler as the single source of scheduling truth. Its ladder is a transparent local heuristic; do not present it as scientifically calibrated spacing. If later evidence supports changes, make them in that one service and expose the rule in Settings/Progress («why this item is due»).
2. Add a cumulative session selector service, not a new scheduler: candidates are due items plus a sampled set of older, already-mature items and one current lesson's items, mixed across skills and exercise types. Interleaving means mixing item types and skills inside one optional session; it does not mean randomising a learner out of a lesson sequence.
3. Add a cumulative check at unit boundaries: a short mixed set drawn from earlier lessons and the current unit, using existing exercise types. It updates item progress through the existing RecordReview transaction and uses the same first-attempt/retry semantics. It does not block lesson completion or level progression.
4. Keep first-attempt and retry distinct; never let a retry create a mature item. Review ordering already prefers weak skills; extend it with a small deterministic jitter or unit-recency term only if UIA evidence shows the current ordering is too repetitive. Jitter is a design preference, not a CEFR or research requirement.
5. Expose «why am I seeing this?» text on Review cards: due date, skill, confidence and source lesson. This supports assessment literacy [S3/S5] and avoids opaque adaptive behaviour.

**Release impact.** No content change required for the scheduler itself if new selection logic reads existing metadata. Adding recycledItemIds or unit-level cumulative specs changes content bytes. No learner schema change needed: sessions are ordinary review events.

### Priority 3 — Writing and speaking feedback and revision without AI or speech scoring

**Why (research).** Written corrective feedback can improve accuracy, with effects moderated by proficiency, setting and genre [R13] and decaying from immediate to delayed tests [R14]. Feedback can also harm performance when it directs attention to the self rather than the task [R15, R16]. Pronunciation feedback helps in controlled settings [R9], oral corrective feedback works best with prompts and free responses in classrooms [R11], but native-like targets are questionable [R10].

**ENGINEERING INFERENCE — design.**

1. Writing: revision cycle, not auto-correction. Keep the current neutral Writing behaviour (model answer plus 3-4 item checklist, event-only, no «Correct»). Add a local draft using the existing NoteRecord (lesson ID, optional block ID, text, timestamp). A revision cycle stores draft, self-check results, model reference, revision number, reflection text and optional human-provided feedback pasted as plain text. No grammar parser, no AI, no LLM, no cloud. Feedback stays task-focused: «Does your answer name the place and give a reason?» rather than «Good job / weak work» [R15, R16].
2. Delayed revisit. Schedule a second look at a writing task in a later session through the ordinary due-item mechanism only if the learner opts in; otherwise surface it as a local reflection prompt. This responds to the immediate-to-delayed drop in written-feedback effects [R14] without creating compulsory review debt.
3. Speaking: listen-back and re-record. Keep the hidden Speaking route, model playback, local recording and self-checklist. Add a structured listen-back step: play model, play own recording, compare against intelligibility/prosody prompts grounded in the CEFR phonology ideas (Was the message understandable? Did stress/linking help?), then optionally re-record. Only a speaking.assessment event is written; no item progress, no automatic score, no CEFR level.
4. Rubrics as content. Author local analytic checklists per writing/speaking task, with criterion text and level bands labelled «local task rubric». Keep them short (3-4 criteria) and tied to the task, not a generic CEFR score.
5. Human feedback import. Allow the learner to paste a teacher's or study partner's comments into the revision record as text. This is a local file operation; no account, upload, microphone transcription or scoring.

**Release impact.** Can be done almost entirely with existing Events, Notes, recordings and content checklists. If structured revision state is needed, a more formal RevisionCycle table is possible, but that implies learner DB migration 3 and a backup decision (see section 6). Prefer the event/note route first to preserve DB migration 2 and backup schema 1.

### Priority 4 — Real-world task modes

**Why (research).** Action-oriented scenarios are task-led, span lessons and culminate in an artefact or performance [S3, S5]. Mediation scales give vocabulary for summarising, relaying and note-taking [S2]. Extensive reading is more effective when learners are accountable for what they read [R5].

**ENGINEERING INFERENCE — design.**

1. Add a unit-level taskPack with solo, offline scenarios: write a short email, summarise this notice for a friend, plan a route from a local map/text and list three stops, prepare a 30-second voice note from notes, complete a simple form using information in a passage. No live interlocutor and no authentic dialogue audio.
2. Each task has: input references from the input library or lesson; a short scenario in English with French model text; an expected artefact type (text note or local recording); a rubric/checklist; can-do references; and an optional completion reflection. Completion writes an event and, if the learner chooses, a note or recording; it never unlocks or penalises anything.
3. Use the artefact as the solo analogue of a final project: the artefact is saved locally and can be exported through the existing notes/progress export path if desired. Do not claim peer collaboration or online interaction.
4. Keep tasks at the learner's current band but allow earlier-language recycling; a task can require one mediated step (summary or rephrasing) rather than a dialogue exchange.

**Release impact.** Additive content and one new ViewModel/route (hidden or visible only from Path/Lecture, preserving the eight-item navigation rail). No change to core content schema if task packs are optional arrays with new IDs and validator rules; new enum values would require a version step.

### Priority 5 — Mastery diagnostics and personalized study plans

**Why (research).** Assessment should monitor progress, diagnose difficulty and support reflection [S5]; self-assessment grids are orientation tools [S3]; mastery evidence should be interpreted cautiously because mastery programs' benefits vary and may cost time [R4]. Feedback must stay task-focused [R15, R16].

**ENGINEERING INFERENCE — design.**

1. Extend the optional placement route into an optional diagnostic report: sample items across Recognition, Meaning, Listening, Grammar and Production; report local strengths and «needs more evidence» areas; allow override; write no learner state unless the learner explicitly accepts a study-plan preference. Keep the current honesty that a five-item grammar sample is not a full four-skill diagnosis.
2. Build a mastery evidence view as a projection over ItemProgress, Events, lesson completion and task artefacts: per local can-do, count first-attempt successes, delayed successes, interleaved successes, task artefacts and self-reflections; show a local status such as «emerging / developing / secure in this app». State in the UI that this is local practice evidence, not CEFR certification.
3. Build a study-plan rule set that produces suggestions only: current unit work first; due items next; weak skills next; then recycled spiral items from previous units; then an optional task or input-library item. Respect learner goals, available time entered by the learner, and accessibility settings. No daily obligation, no missed-day message, no rank, no penalty for ignoring a suggestion.
4. Show the plan as a short Suggested next steps list in Progress/Path with reasons («due», «weak skill», «recycle from unit 1»). Let the learner dismiss or reshuffle. This avoids the completion-rate problem seen in self-paced mastery programs [R4] while keeping the mastery principle.

**Release impact.** Mostly ViewModel/service work over existing state. If plan preferences are persisted, they can live in AppSettings with defaults (additive DB migration and backup field) or, more conservatively, in a local note/event; prefer settings only if the UI needs a durable preference.

---

## 5. Concrete mapping to existing code

### 5.1 Additive versus breaking changes

| Proposed area | Existing file(s) | Change type | Content-version / compatibility implication |
|---|---|---|---|
| More units per level | content/curriculum.json, content/units/*.json, ContentModels.cs, ContentService.cs, ContentValidator.cs, tools/validate_content.py, docs/CONTENT_AUTHORING.md, docs/CURRICULUM_COVERAGE.md | Additive in shape: Level.Units already a list. Add level-u2.json files and manifest summaries; freeze existing IDs/bytes. | Any manifest or unit byte change changes ContentVersion; old backups rejected. No data migration if IDs stay stable. |
| Spiral links | Lesson model, both validators, generator (no audio effect), CurriculumIndex.cs, PathViewModel, PracticeViewModel, new plan service | Additive optional fields with defaults. Breaking only if made required or if old runtimes must read new enum values. | Content bytes change. Validate that referenced IDs exist and point to same-level or earlier-level items. prerequisiteLessonIds remains informational. |
| Offline input library | Unit model, both validators, tools/generate_audio.py if narrated, CurriculumIndex.cs, LectureViewModel/new library route, SearchViewModel | Additive content section. If check items reuse existing Exercise type with new ownership, validator needs an explicit library rule. | Text-only additions change content hash; narrated additions also change audio manifest and package size. No learner-state migration. |
| Cumulative sessions / interleaving | ReviewScheduler.cs (keep), new selector service, ReviewViewModel, PracticeViewModel, ProgressViewModel | Additive service/UI. Keep scheduler semantics unchanged unless evidence demands a change. | No content change required if selectors read existing IDs. New content for cumulative specs changes hash. |
| Writing/speaking revision | PracticeViewModel, SpeakingViewModel, NoteRecord, EventRecord, RecordingIndexStore, AudioPlaybackService | Additive use of existing artifacts. New structured table would be breaking-ish; avoid initially. | No content hash change unless rubrics/checklists are authored. No DB migration if events/notes used. Recordings stay excluded from backups. |
| Real-world task packs | New optional unit arrays; AppServices, PathViewModel, LectureViewModel, new hidden/visible route and ViewModel, both validators | Additive. Preserve eight visible navigation entries. | Content hash changes. No schema cutover if optional fields and no new enums. |
| Diagnostics and plan | PlacementViewModel, ProgressViewModel, ReviewViewModel, AppSettings or events, LearnerExports | Additive. Placement must stay session-only unless learner opts in. | Persisting new settings fields implies DB migration 3 and backup decision; see section 6. |
| Release package | packaging/publish-portable.ps1, docs/PORTABLE_RELEASE.md, docs/VERIFICATION_PLAN.md | Packaging script already copies content/** and emits checksums; no script change needed for new content files. | Rebuild package, refresh hashes/zip sidecar, rerun packaged checks. |

### 5.2 Version gates to respect

- CoreVersions.ContentSchemaVersion = 2, DatabaseSchemaVersion = 2, BackupFormatVersion = 1, BackupSnapshotSchemaVersion = 1, AppVersion = 1.1.0 in src/FrenchLearningApp.Core/Services/CoreVersions.cs.
- ContentService requires manifest version and minimumAppVersion to equal CoreVersions.AppVersion exactly. Adding a new app version means changing the constants, manifest fields and docs together, and re-verifying the startup gate.
- BackupService rejects backups from a newer app, rejects mismatched snapshot/format versions, and rejects any content-version mismatch. This is intentional: changed content means old backups are refused. Any new release must document that learners should export a fresh backup after updating.
- SqliteLearnerStore.RunMigrations is one-way by PRAGMA user_version; new columns must be additive with defaults, as migration 2 was.
- AppServices.EnsureContentValid runs Core validation before any route is constructed; new content rules must pass this gate or the app will not start.

---

## 6. Proposed new data contracts and services (design only)

No code edits are proposed here. These are shapes for a later implementation lane.

### 6.1 Skill / can-do graph (content-side, additive)

A local descriptor node should carry: local ID; CEFR band (A1-C1 only); activity mode from the CEFR scheme (reception, production, interaction, mediation; online interaction explicitly unused); skill tags from the existing Skill enum; local can-do wording; source/provenance note (local outcome, or adapted from a named Companion Volume scale); parent outcome IDs; prerequisite IDs; and evidence rule (which item types or artefacts count). Edges are typed: teaches, practises, evidences, reviews. Crucially, a node is a local descriptor, not an official calibrated CEFR descriptor. Keep a short set per unit.

Compatibility: add as an optional skills/canDoGraph array in manifest or unit files. Old runtimes ignore unknown JSON fields; old IDs remain untouched.

### 6.2 Input-library item (content-side, additive)

Fields: ID prefixed by owning unit/item; level; local difficulty band; mode (listening, reading, listening+reading); original French text/transcript; optional MP3 reference validated by the same path rules; English glosses; linked vocabulary/grammar/can-do IDs; provenance and licence statement; estimated local reading/listening length; two to four comprehension checks; optional mediation follow-up (summary/rephrase/note prompt). Difficulty bands are editorial, not CEFR-calibrated.

Compatibility: text-only items add no media; narrated items add MP3s and manifest entries. Check IDs must not collide with lesson exercise IDs and must be validated as library-owned.

### 6.3 Assessment attempts and rubrics

An assessment attempt should record: local attempt ID; item or task ID; session kind (lesson practice, checkpoint, cumulative, library check, task artefact); start/end UTC; per-item outcome using existing ReviewOutcome where applicable; optional criterion-level self-rating; rubric version; evidence references (note ID, recording ID, event IDs). A rubric is content: ID, task ID, 3-4 criteria, plain-English descriptors, and a provenance note saying «local rubric».

Compatibility: phase 1 stores attempts as EventRecord rows with a structured Detail string, reusing practice.review, review.answer, practice.writing, speaking.assessment plus new event types such as task.completed and revision.saved. Events are capped at 5000, so long-term analytics must be recomputed from current state, not assumed complete. Phase 2 could add an AssessmentAttempt table with a migration, but only if event detail proves insufficient.

### 6.4 Feedback and revision cycles

A revision cycle should carry: draft reference (note ID), prompt/task ID, model reference, self-check results, revision number, learner reflection, optional human feedback as plain text, and timestamps. It is deliberately not a correction engine. Feedback text is authored by the learner or a human they choose; the app supplies prompts and models only.

Compatibility: implement with existing Notes + Events. Recordings remain under the learner data root with index allowlist and are excluded from JSON backups; the Settings notice already says so.

### 6.5 Mastery evidence (computed, not authoritative)

A mastery-evidence projection should combine: item confidence and repetitions from ItemProgress; first-attempt versus retry outcomes from events; delayed successes due to spaced review; interleaved/cumulative successes; task artefacts; and self-reflections. Output per local can-do: evidence counts, most recent success, local status, and a plain-English explanation of the rule. Never output a CEFR level, exam score or pass/fail certificate.

Compatibility: pure projection over existing tables; no new DB column required.

### 6.6 Study-plan rules

A rule set should be data-driven and inspectable: goal can-do IDs; optional learner-entered minutes per session; mix weights for new input, due review, weak-skill practice and recycled items; maximum suggestions per session; and hard exclusions (no streak language, no daily requirement, no compulsory order). Output is an ordered list of suggestions with reasons and a not-now action.

Compatibility: phase 1 computes the plan at view time; no persistence. If preferences must persist, prefer existing settings with additive defaults; that implies a DB migration and backup-snapshot decision.

### 6.7 Backup and migration decision point

Two viable paths:

- Preferred, preserves current versions: use only existing tables, events, notes, recordings and content fields. Learner DB stays at migration 2; backup envelope/snapshot stay at 1; app version changes only if the content pack requires it; content version changes with any content byte.
- Only if needed: add structured tables/settings. That means DatabaseSchemaVersion 3 with ALTER TABLE ... DEFAULT migrations, and either (a) keep snapshot schema 1 with additive optional arrays and accept that an older app could restore a newer backup and silently drop new fields, or (b) bump the backup snapshot schema to 2, making old restores explicitly reject new backups. Engineering inference: choose (b) if new state is essential to learning progress; choose (a) only for recoverable preferences. Never bypass the exact-content-version gate to make an old backup import.

---

## 7. Verification strategy within current project rules

**PROJECT FACT / constraint.** The repository's verification path explicitly forbids new test projects, mocks, harnesses, CI gates, cloud services, AI correction, speech-scoring engines, admin actions or paid tools. Existing evidence uses the Release build, Python validators, an in-app smoke diagnostic, real audio-rate diagnostics, temporary external WPF UIA probes, static audits and a checksummed portable package.

Recommended gate for each implementation increment:

1. Settled Release build from the repo root using the workspace SDK (currently C:\Users\melodi\hobby\.dotnet\dotnet.exe), expecting 0 warnings and 0 errors.
2. python tools/validate_content.py and python tools/validate_content.py --full-course, both exit 0, with counts and zero duplicate/missing/invalid media.
3. python tools/generate_audio.py rerun for idempotency: 0 generated / 0 regenerated / all skipped, zero missing or unreferenced media. Network use is authoring-time only.
4. Isolated smoke via Start-Process -Wait -PassThru with FRENCH_LEARNING_DATA_DIR set to a temporary non-repo folder; extend existing assertions for new content structure, new event types, checkpoint/cumulative item-only writes, and unchanged first-attempt/retry/completion/backup/reset semantics. Record exact stdout/stderr and exit code.
5. Real audio-rate-check runs for representative narrated items and any new narrated library/task item: MediaOpened, no MediaFailed, replay reset and measured 0.75x/1.25x timing.
6. Focused, temporary external WPF UIA probes (kept outside the repository) for the new routes and flows: Path unit cards and lessons, input library open/check/mediation, cumulative session and interleaved mix, writing draft/revision, speaking listen-back/re-record, task artefact, diagnostic report and plan suggestions; plus keyboard-only and accessibility-toggle paths, clean close exit 0, restart persistence, and zero diagnostic exceptions.
7. Static audit of source-only C#/XAML for network APIs, remote XAML, secrets, hardcoded fonts, anti-streak copy and diagnostic exceptions; preserve the current zero-network invariant.
8. Content/media baseline preservation check: legacy IDs, lesson records, MP3 hashes and manifest entries unchanged; only intentional appends and documented edits. Update docs/CONTENT_PROVENANCE.md, docs/CURRICULUM_COVERAGE.md, docs/VERIFICATION_PLAN.md, docs/ARCHITECTURE.md, docs/UI_CONTRACT.md, docs/PORTABLE_RELEASE.md and goal.md with exact hashes, counts and exit statuses.
9. Rebuild the no-admin portable package with packaging/publish-portable.ps1; verify content hashes, SHA256SUMS, zip sidecar, packaged smoke, packaged audio and packaged UIA.
10. Human review gates: native/fluent French and IPA review, listening clarity and level appropriateness, pedagogical review of can-do wording and rubrics, and review of Edge TTS redistribution terms before any public redistribution. These are not automatable here.

### What cannot be proven offline or in this environment

- No physical network disconnect has been performed; offline evidence is bundled runtime plus zero application network APIs and packaged execution, not a disconnected-machine test.
- Audible pitch preservation, actual sound output, pause/resume/seek/end quality and microphone quality are not proven by timing diagnostics; human listening is required.
- No CEFR calibration or certification can be established: the CoE explicitly does not validate a provider's link and exam linking requires a documented standardisation/validation process [S4].
- No learning efficacy, retention gain, mastery guarantee or time-to-level claim can be proven without a longitudinal learner study; the research cited reports group-level effects in other populations and languages.
- No automatic speech-scoring validity, pronunciation level, or intelligibility score can be claimed from local recordings; this app intentionally has no scorer.
- No real-world transfer, peer mediation, online interaction, or collaborative artefact work is delivered by a single-user offline app.
- No learner testing has been performed; human content/pronunciation review remains pending per docs/VERIFICATION_PLAN.md.
- Windows 10 caption fallback/DWM getters and some platform-specific audio/recording behaviours remain environment-limited.

---

## 8. Risks, trade-offs and explicit non-goals

| Risk / trade-off | Evidence | Mitigation |
|---|---|---|
| Content growth hits caps (1 MiB manifest, 5 MiB per unit, 64 MiB total) and package size. | ContentService.cs; current 405 MP3s / 12 MB; docs/PORTABLE_RELEASE.md package ~183 MB. | Keep manifest small; split units; prefer text-only library items; budget narrated items; re-audit package after each expansion. |
| Every content byte change rejects old backups. | BackupService exact content-version gate; documented repeatedly in goal.md. | Batch content releases; document «export a fresh backup after updating»; never bypass the gate. |
| Mastery heuristics may be mistaken for CEFR levels. | CEFR is broad, non-prescriptive and not a score [S2, S4]; project scheduler is a local rule. | Call states «local practice evidence»; no badges, no level claims, no exam equivalence; explain rules in UI. |
| Feedback can reduce performance or shift attention to the self. | [R15, R16]; over one-third of feedback interventions decreased performance in [R16]. | Task- and process-focused checklists, neutral wording, learner-controlled depth, no ranking or guilt. |
| Interleaving evidence is moderate, not high. | [R3]. | Use light interleaving in optional cumulative sessions; keep lesson sequence coherent; do not claim an evidence-proven optimal mix. |
| Mastery programs can increase time cost and reduce completion when self-paced. | [R4]. | Suggestions only; no compulsory gates; not-now always available; no streaks. |
| Extensive-listening evidence is weaker than reading evidence. | [R7, R8]. | Build the library with strong reading first; treat listening additions as pedagogically plausible but not efficacy-proven. |
| Extensive-reading effects are mostly from English L2/EFL studies. | [R5, R6]. | Do not transfer effect sizes to French; treat as direction-of-evidence only. |
| TTS licensing and content provenance. | docs/CONTENT_PROVENANCE.md flags Edge TTS terms review. | Keep original text; record provenance; review redistribution terms before public release. |
| Structured revision/plan state may force a DB and backup schema change. | Backup version policy in CoreVersions.cs and BackupService.cs. | Implement phase 1 with events/notes; only add tables with an explicit migration and backup-version decision. |
| New enums break older app/pack combinations. | ContentService pins versions; JsonStringEnumConverter deserialisation is strict. | Avoid new enum values or make a deliberate version step with documentation. |

**Explicit non-goals (reaffirmed from goal.md and the caller context):** authentic dialogues for now; accounts; cloud sync; telemetry; AI tutor or automated correction; automatic speech scoring; certification or DELF/DALF claims; C2 content; online-interaction descriptor coverage; streaks, leaderboards, daily obligations or guilt mechanics; new test projects, mocks, harnesses or CI; admin/signing/paid tools; unlicensed third-party course text or audio; mobile clients.

---

## 9. Research method and reproducibility note

Tools used in this task, with outcomes:

- Read-only file enumeration: PowerShell Get-ChildItem -Recurse -File filtered to exclude bin, obj, release and media for the source inventory; exit code 0.
- File reads: the read tool on goal.md, README.md, docs/ARCHITECTURE.md, docs/CEFR_SCOPE.md, docs/CONTENT_AUTHORING.md, docs/CONTENT_PROVENANCE.md, docs/CURRICULUM_COVERAGE.md, docs/VERIFICATION_PLAN.md, docs/PORTABLE_RELEASE.md, docs/UI_CONTRACT.md, the expansion spec/plan, Core models/services, WPF ViewModels/services, content manifest, validator/generator scripts and packaging/publish-portable.ps1; no errors.
- Targeted pattern extraction: Select-String over SqliteLearnerStore.cs and ViewModels for schema/migration/public member lines; exit code 0.
- Pre-edit safety check: aidevops_pre_edit_check with the target path returned exit 1 («target workdir must resolve to an existing Git worktree»), as expected in this non-Git workspace. No Git state was changed.
- External research: websearch queries against Council of Europe domains and DOI/publisher pages. One combined query batch returned an internal search error for one item; that item was re-run individually and resolved. No blog or vendor marketing page was used as an authority. Cambridge guided-learning-hour material appeared in results but is not used as a CEFR requirement.
- Changed file: only docs/research/2026-11-30-mastery-app-implementation-research.md (this file). No build, validator, generator, smoke, audio, UIA or packaging command was run as part of this research task; verification commands in section 7 are recommendations for later implementation passes.

Unverified items: the full text of every cited PDF was not line-by-line checked; quotations and section references come from Council of Europe PDF/web text and official publisher abstracts returned by search. Effect sizes are quoted only from publisher/abstract text. Page-level citation accuracy should be confirmed by the integrator against the linked official PDFs before any numbers are published in product UI.
