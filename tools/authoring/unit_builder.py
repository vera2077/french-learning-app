"""Build one schema-3 mastery unit from a compact, level-specific spec."""
from __future__ import annotations

import json
import os
from typing import Any


def _block(unit: str, lesson: str, n: int, kind: str, title: str, french: str | None,
           english: str | None, audio: bool, exercise_ids: list[str] | None = None) -> dict[str, Any]:
    bid = f"{lesson}-block-{n:02d}"
    item: dict[str, Any] = {
        "id": bid, "kind": kind, "title": title,
        "french": french, "english": english, "ipa": None,
        "audioFile": f"media/audio/{bid}.mp3" if audio else None,
    }
    if exercise_ids is not None:
        item["exerciseIds"] = exercise_ids
    return item


def _ex(lesson: str, slug: str, n: int, data: dict[str, Any]) -> dict[str, Any]:
    item = {
        "id": f"{lesson}-ex-{slug}-{n:02d}",
        "type": data["type"],
        "skill": data["skill"],
        "prompt": data["prompt"],
        "french": data.get("french"),
        "options": data.get("options"),
        "answer": data.get("answer"),
        "acceptableAnswers": data.get("acceptableAnswers"),
        "tokens": data.get("tokens"),
        "explanation": data.get("explanation", ""),
        "audioFile": data.get("audioFile"),
    }
    if data.get("checklist") is not None:
        item["checklist"] = data["checklist"]
    return item


def build(spec: dict[str, Any], out_path: str) -> dict[str, Any]:
    unit = spec["id"]
    lessons_out: list[dict[str, Any]] = []
    all_exercises: dict[str, list[dict[str, Any]]] = {}
    all_readings: dict[str, list[str]] = {}

    for idx, lesson_spec in enumerate(spec["lessons"], 1):
        lesson = f"{unit}-l{idx}"
        vocab = []
        for j, (fr, en, gender, ex_fr, ex_en) in enumerate(lesson_spec["vocab"], 1):
            slug = (lesson_spec.get("vocab_slugs") or [f"v{k:02d}" for k in range(1, len(lesson_spec["vocab"]) + 1)])[j - 1]
            vid = f"{lesson}-vocab-{slug}"
            vocab.append({
                "id": vid, "french": fr, "english": en, "gender": gender, "ipa": None,
                "audioFile": f"media/audio/{vid}.mp3",
                "exampleFrench": ex_fr, "exampleEnglish": ex_en,
            })
        grammar = []
        for j, g in enumerate(lesson_spec["grammar"], 1):
            grammar.append({
                "id": f"{lesson}-grammar-{j:02d}",
                "title": g["title"], "explanation": g["explanation"],
                "examples": g["examples"],
            })

        ex: list[dict[str, Any]] = []
        e = lesson_spec["exercises"]
        ex.append(_ex(lesson, "mc", 1, {
            "type": "MultipleChoice", "skill": "Recognition",
            "prompt": f"Choose the English meaning of « {e['focus_fr']} ».",
            "french": e["focus_example"], "options": e["focus_options"],
            "answer": e["focus_answer"], "acceptableAnswers": None, "tokens": None,
            "explanation": e["focus_explanation"], "audioFile": None,
        }))
        ex.append(_ex(lesson, "mc", 2, {
            "type": "MultipleChoice", "skill": "Listening",
            "prompt": "Listen and choose the sentence you hear.",
            "french": e["listen"], "options": e["listen_options"],
            "answer": e["listen"], "acceptableAnswers": None, "tokens": None,
            "explanation": e["listen_explanation"],
            "audioFile": f"media/audio/{lesson}-ex-mc-02.mp3",
        }))
        ex.append(_ex(lesson, "fb", 1, {
            "type": "FillBlank", "skill": "Grammar",
            "prompt": e["fill_prompt"], "french": e["fill_fr"],
            "options": e["fill_options"], "answer": e["fill_answer"],
            "acceptableAnswers": None, "tokens": None,
            "explanation": e["fill_explanation"], "audioFile": None,
        }))
        if e.get("word_order"):
            wo = e["word_order"]
            ex.append(_ex(lesson, "wo", 1, {
                "type": "WordOrder", "skill": "Production", "prompt": wo["prompt"],
                "french": None, "options": None, "answer": wo["answer"],
                "acceptableAnswers": None, "tokens": wo["answer"].split(),
                "explanation": wo["explanation"], "audioFile": None,
            }))
        if e.get("translation"):
            tr = e["translation"]
            ex.append(_ex(lesson, "tr", 1, {
                "type": "Translation", "skill": "Meaning", "prompt": tr["prompt"],
                "french": tr["fr"], "options": None, "answer": tr["en"],
                "acceptableAnswers": tr.get("acceptable"),
                "tokens": None, "explanation": tr["explanation"], "audioFile": None,
            }))
        ex.append(_ex(lesson, "dict", 1, {
            "type": "Dictation", "skill": "Listening",
            "prompt": "Replay the audio and type exactly what you hear. The French transcript stays hidden until feedback.",
            "french": None, "options": None, "answer": e["dictation"],
            "acceptableAnswers": [e["dictation"].rstrip(".!?")],
            "tokens": None, "explanation": e["dictation_explanation"],
            "audioFile": f"media/audio/{lesson}-ex-dict-01.mp3",
        }))
        for j, rc in enumerate(e.get("reading_checks", []), 1):
            ex.append(_ex(lesson, "read", j, {
                "type": "ReadingComprehension", "skill": "Meaning",
                "prompt": rc["prompt"], "french": rc["passage"],
                "options": rc["options"], "answer": rc["answer"],
                "acceptableAnswers": None, "tokens": None,
                "explanation": rc["explanation"], "audioFile": None,
            }))
        if e.get("dialogue_completion"):
            dc = e["dialogue_completion"]
            ex.append(_ex(lesson, "dialogue", 1, {
                "type": "DialogueCompletion", "skill": "Production", "prompt": dc["prompt"],
                "french": dc["fr"], "options": dc["options"], "answer": dc["answer"],
                "acceptableAnswers": None, "tokens": None,
                "explanation": dc["explanation"], "audioFile": None,
            }))
        w = e["writing"]
        wp = w["prompt"]
        if "self-assessment" not in wp.lower() and "no automatic scoring" not in wp.lower():
            wp = wp.rstrip() + " Self-assessment only; no automatic scoring."
        ex.append(_ex(lesson, "writ", 1, {
            "type": "Writing", "skill": "Production", "prompt": wp,
            "french": None, "options": None, "answer": w.get("answer") or lesson_spec["example_fr"],
            "acceptableAnswers": None, "tokens": None,
            "explanation": w["explanation"], "audioFile": None,
            "checklist": w["checklist"],
        }))
        all_exercises[lesson] = ex

        ex_ids = [x["id"] for x in ex]
        blocks: list[dict[str, Any]] = []
        blocks.append(_block(unit, lesson, 1, "Objective", "Lesson goal",
                             lesson_spec["objective_fr"], lesson_spec["objective"],
                             False))
        blocks.append(_block(unit, lesson, 2, "WarmUp", "Warm up",
                             lesson_spec["warmup_fr"], lesson_spec["warmup"], False))
        n = 3
        for g in lesson_spec["grammar"]:
            blocks.append(_block(unit, lesson, n, "Explanation", g["title"],
                                 g["examples"][0], g["explanation"], True))
            n += 1
        blocks.append(_block(unit, lesson, n, "Example", "Model",
                             lesson_spec["example_fr"], lesson_spec["example"], True))
        n += 1
        if lesson_spec.get("reading"):
            for r in lesson_spec["reading"]:
                blocks.append(_block(unit, lesson, n, "Reading", r["title"],
                                     r["fr"], r["en"], True))
                n += 1
        if lesson_spec.get("dialogue"):
            d = lesson_spec["dialogue"]
            blocks.append(_block(unit, lesson, n, "Dialogue", d["title"],
                                 d["fr"], d["en"], True))
            n += 1
        blocks.append(_block(unit, lesson, n, "Listening", "Listen",
                             lesson_spec["listening_fr"], lesson_spec["listening"], True))
        n += 1
        blocks.append(_block(unit, lesson, n, "GuidedPractice", "Guided practice",
                             lesson_spec["practice_fr"], lesson_spec["practice"], True))
        n += 1
        blocks.append(_block(unit, lesson, n, "PracticePrompt", "Your turn",
                             lesson_spec["prompt_fr"], lesson_spec["prompt"], True))
        n += 1
        blocks.append(_block(unit, lesson, n, "Checkpoint", "Checkpoint",
                             None, "Check your understanding before moving on.", False, ex_ids))
        n += 1
        blocks.append(_block(unit, lesson, n, "Recap", "Recap",
                             lesson_spec["recap_fr"], lesson_spec["recap"], False))

        sections = [
            {"id": f"{lesson}-section-01", "kind": "Orientation", "title": "Orientation",
             "objective": lesson_spec["section_objective"], "estimatedMinutes": 4,
             "blocks": blocks[:2]},
            {"id": f"{lesson}-section-02", "kind": "Presentation", "title": "Presentation",
             "objective": "Notice the forms and meaning in a short model.", "estimatedMinutes": 8,
             "blocks": blocks[2:2 + len(lesson_spec["grammar"]) + 1]},
            {"id": f"{lesson}-section-03", "kind": "Communication", "title": "Communication",
             "objective": "Use the language in listening, reading and speaking.", "estimatedMinutes": 9,
             "blocks": blocks[2 + len(lesson_spec["grammar"]) + 1:-2]},
            {"id": f"{lesson}-section-04", "kind": "Consolidation", "title": "Consolidation",
             "objective": "Check what you can do and note one next step.", "estimatedMinutes": 5,
             "blocks": blocks[-2:]},
        ]

        speaking = [
            {"id": f"{lesson}-spk-shadow-01", "kind": "Shadowing",
             "title": "Shadow the model", "french": lesson_spec["example_fr"],
             "englishGuidance": "Play the model audio and repeat it, copying the rhythm.",
             "checklist": ["Did I say the words clearly?", "Did I keep the rhythm?", "Did I finish the sentence?"],
             "guidance": "Model audio comes from the same lesson.",
             "modelItemId": f"{lesson}-block-{2 + len(lesson_spec['grammar']) + 1:02d}"},
            {"id": f"{lesson}-spk-prompt-01", "kind": "SpeakingPrompt",
             "title": "Say it yourself", "french": lesson_spec["prompt_fr"],
             "englishGuidance": lesson_spec["prompt"],
             "checklist": ["Did I use the key phrase?", "Did I speak clearly?", "Did I finish my idea?"],
             "guidance": "Self-assessment only.", "modelItemId": None},
        ]
        for extra in lesson_spec.get("extra_speaking", []):
            speaking.append({
                "id": f"{lesson}-spk-{extra['kind'].lower()[:4]}-01",
                "kind": extra["kind"], "title": extra["title"], "french": extra["french"],
                "englishGuidance": extra["guidance"], "checklist": extra["checklist"],
                "guidance": extra.get("note", "Text-only practice."), "modelItemId": None,
            })

        lessons_out.append({
            "id": lesson, "unitId": unit, "title": lesson_spec["title"],
            "topic": lesson_spec["topic"], "summary": lesson_spec["summary"],
            "objectives": lesson_spec["objectives"],
            "estimatedMinutes": 26,
            "prerequisiteLessonIds": [] if idx == 1 else [f"{unit}-l{idx-1}"],
            "spiralFromLessonIds": [],
            "recycledItemIds": [],
            "grammar": grammar, "vocabulary": vocab,
            "sections": sections, "exercises": ex, "speaking": speaking,
        })
        if lesson_spec.get("reading"):
            all_readings[lesson] = [r["fr"] for r in lesson_spec["reading"]]

    inputs = []
    for idx, item in enumerate(spec["inputs"], 1):
        lesson = f"{unit}-l{idx}"
        checks = []
        for j, c in enumerate(item["checks"], 1):
            checks.append({
                "id": f"{unit}-in-{idx:02d}-check-{j:02d}",
                "prompt": c["prompt"], "options": c["options"],
                "answer": c["answer"], "explanation": c["explanation"],
                "skill": c.get("skill", "Meaning"),
            })
        inputs.append({
            "id": f"{unit}-in-{idx:02d}", "lessonId": lesson, "title": item["title"],
            "mode": item["mode"], "french": item["fr"], "english": item["en"],
            "audioFile": f"media/audio/{unit}-in-{idx:02d}.mp3" if item["mode"] == "Listening" else None,
            "vocabularyIds": [v["id"] for v in lessons_out[idx - 1]["vocabulary"][:3]],
            "grammarIds": [g["id"] for g in lessons_out[idx - 1]["grammar"]],
            "canDoIds": [f"{unit}-can-0{idx}"],
            "checks": checks,
            "mediationPrompt": item.get("mediation", "Explain the key idea to a partner."),
            "provenance": "Original text authored for this app",
            "licenceNote": "Original; no third-party text or audio",
            "difficultyBand": spec["difficulty_band"],
        })

    graph = []
    for idx, c in enumerate(spec["can_do"], 1):
        graph.append({
            "id": f"{unit}-can-0{idx}", "level": spec["level"], "mode": c["mode"],
            "skills": c["skills"], "text": c["text"],
            "provenance": "Local outcome adapted from CEFR Companion Volume scales.",
            "parentIds": None,
            "evidenceRule": {
                "minFirstAttemptSuccesses": 2, "minDelayedSuccesses": 1,
                "minCumulativeSuccesses": 1, "minArtefacts": 1, "recencyDays": 90,
            },
        })

    edges = []
    def edge(frm: str, to: str, kind: str) -> None:
        edges.append({"id": f"{unit}-edge-{len(edges)+1:02d}", "fromId": frm, "toId": to, "kind": kind})
    for i in range(1, 7):
        edge(f"{unit}-l{i}", f"{unit}-can-0{i}", "Teaches")
    for i in range(1, 7):
        edge(f"{unit}-in-0{i}-check-01", f"{unit}-can-0{i}", "Evidences")
    edge(f"{unit}-task-01", f"{unit}-can-06", "Evidences")
    edge(f"{unit}-l2-ex-fb-01", f"{unit}-can-02", "Practises")
    for i in (2, 4, 5, 6):
        edge(f"{unit}-l{i}-ex-writ-01", f"{unit}-can-0{i}", "Evidences")

    cumulative_ids = []
    for lidx in (1, 2, 3, 4, 5, 6):
        for x in all_exercises[f"{unit}-l{lidx}"]:
            if x["type"] != "Writing" and len(cumulative_ids) < 10:
                cumulative_ids.append(x["id"])
    if len(cumulative_ids) < 10:
        for inp in inputs:
            for c in inp["checks"]:
                if len(cumulative_ids) < 10:
                    cumulative_ids.append(c["id"])

    task = spec["task"]
    unit_obj = {
        "id": unit, "title": spec["title"], "description": spec["description"],
        "canDo": [c["text"] for c in spec["can_do"]],
        "lessons": lessons_out,
        "canDoGraph": graph,
        "canDoEdges": edges,
        "inputLibrary": inputs,
        "taskPacks": [{
            "id": f"{unit}-task-01", "lessonId": f"{unit}-l6", "title": task["title"],
            "scenarioEnglish": task["scenario"], "inputIds": task["input_ids"],
            "artefactType": "Text", "frenchPrompt": task["prompt"],
            "modelText": task["model"], "rubric": task["rubric"],
            "canDoIds": [f"{unit}-can-06"], "reflectionPrompt": task["reflection"],
        }],
        "spiralLinks": spec["spirals"],
        "cumulativeCheck": {
            "id": f"{unit}-cumcheck-01", "title": task["cumulative_title"],
            "description": "A mixed session drawn from this unit's auto-graded exercises, in authored order.",
            "itemIds": cumulative_ids, "canDoIds": [f"{unit}-can-0{i}" for i in range(1, 7)],
        },
    }
    def _dedupe(values):
        out = []
        for value in values or []:
            if value not in out:
                out.append(value)
        return out

    def _clean_choice(item):
        options = _dedupe(item.get("options"))
        answer = item.get("answer")
        if options and answer is not None and answer not in options:
            options.append(answer)
        item["options"] = options or None
        acceptable = _dedupe(item.get("acceptableAnswers"))
        if answer is not None:
            acceptable = [x for x in acceptable if str(x).strip().casefold() != str(answer).strip().casefold()]
        item["acceptableAnswers"] = acceptable or None

    for lesson in lessons_out:
        for exercise in lesson["exercises"]:
            _clean_choice(exercise)
    for item in inputs:
        for check in item.get("checks") or []:
            _clean_choice(check)

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(unit_obj, f, ensure_ascii=False, indent=2)
        f.write("\n")
    return unit_obj


def vocabulary_count(unit: dict[str, Any]) -> int:
    return sum(len(l["vocabulary"]) for l in unit["lessons"])


def summary(unit: dict[str, Any]) -> str:
    return (f'{unit["id"]}: lessons={len(unit["lessons"])} vocab={vocabulary_count(unit)} '
            f'exercises={sum(len(l["exercises"]) for l in unit["lessons"])} '
            f'speaking={sum(len(l["speaking"]) for l in unit["lessons"])} '
            f'edges={len(unit["canDoEdges"])} inputs={len(unit["inputLibrary"])}')
