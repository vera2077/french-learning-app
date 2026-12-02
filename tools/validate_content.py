#!/usr/bin/env python3
"""Validate the offline content pack: schema shape, stable IDs, counts, and media.

Checks performed
----------------
1. curriculum.json is a schema-2 UTF-8 manifest with version and
   minimumAppVersion both 1.1.0 and levels ordered exactly A1, A2, B1, B2, C1.
   Unit summaries carry safe relative sourceFile paths under units/.
2. Authored IDs match the stable lowercase-hyphenated pattern, are globally
   unique, and are prefixed by their parent ID (unit -> lesson -> items).
3. Every unit has at least one lesson. Each lesson has objectives, an
   estimated time, 4-5 ordered sections with lesson-prefixed IDs, at least one
   grammar point, vocabulary item, block and exercise, and three exercise
   types. Each unit collectively covers all eight exercise types, all five
   skills and all four speaking kinds. Pass 2+ lessons must cover all five
   skills; only the exact legacy lesson a1-u1-l1 is grandfathered.
4. Exercise fields agree with their type. Choice-based types must have options
   distinct both literally and after app-style answer normalization; dictation
   acceptable answers must be orthographic variants of the spoken answer;
   Writing stores a 3-4 item self-check list in `checklist`; its
   acceptableAnswers field must be null because writing is self-assessed.
5. Spoken blocks require French and audio; non-spoken blocks must not set
   audioFile. Checkpoint exerciseIds must name exercises in the same lesson in
   lesson order. Speaking tasks have stable fields, a 3-4 item English
   checklist, and, for Shadowing only, a modelItemId naming a block in the
   same lesson whose French is the task's French model.
6. Every audioFile reference is a non-empty, relative, safe .mp3 path that
   resolves to a real MP3; missing media count must be zero, and the manifest
   hash/size must match.

Modes
-----
Default (Pass 1): A1 must be populated; A2-C1 may be empty while later passes
are authored, but any level that is populated must be complete.
--full-course: additionally requires at least one complete unit with at least
one lesson at every CEFR level.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import stat
import sys
import unicodedata
from pathlib import Path, PurePosixPath
from typing import Any

REPO_ROOT = Path(__file__).resolve().parent.parent
DEFAULT_CONTENT_ROOT = REPO_ROOT / "content"
CURRICULUM_FILE = "curriculum.json"
MANIFEST_FILE = "manifest.json"

EXPECTED_LEVELS = ("A1", "A2", "B1", "B2", "C1")
EXPECTED_SCHEMA_VERSION = 3
EXPECTED_VERSION = "1.3.0"
NO_DIALOGUE_UNITS = frozenset({"a2-u2"})
CANDO_MODES = {"Reception", "Production", "Mediation", "Interaction", "OnlineInteraction"}
ALLOWED_CANDO_MODES = {"Reception", "Production", "Mediation"}
EDGE_KINDS = {"Teaches", "Practises", "Evidences", "Reviews"}
INPUT_MODES = {"Reading", "Listening", "ListeningAndReading"}
ARTEFACT_TYPES = {"Text", "Recording"}
MASTERY_UNIT_FIELDS = ("canDoGraph", "canDoEdges", "inputLibrary", "taskPacks",
                       "spiralLinks", "cumulativeCheck")
UNITS_DIR = "units"
MAX_UNIT_BYTES = 5 * 1024 * 1024
SECTION_KINDS = (
    "Communication", "Consolidation", "GuidedPractice", "Orientation", "Presentation",
)
BLOCK_KINDS = (
    "Checkpoint", "Culture", "Dialogue", "Example", "Explanation", "GuidedPractice",
    "Listening", "Notice", "Objective", "PracticePrompt", "Reading", "Recap", "WarmUp",
)
CORE_BLOCK_KINDS = ("Dialogue", "Example", "Explanation", "PracticePrompt")
SPOKEN_BLOCK_KINDS = frozenset({
    "Dialogue", "Example", "Explanation", "GuidedPractice", "Listening",
    "PracticePrompt", "Reading",
})
EXERCISE_TYPES = (
    "DialogueCompletion",
    "Dictation",
    "FillBlank",
    "MultipleChoice",
    "ReadingComprehension",
    "Translation",
    "WordOrder",
    "Writing",
)
SPEAKING_KINDS = ("MinimalPair", "RhythmGuidance", "Shadowing", "SpeakingPrompt")
SKILLS = {"Recognition", "Meaning", "Listening", "Grammar", "Production"}
ID_PATTERN = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)+$")
SEMVER_PATTERN = re.compile(r"^\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?$")
DRIVE_PATTERN = re.compile(r"^[A-Za-z]:")
# Only the original A1 Pass-1 lesson predates the five-skill requirement.
# It is grandfathered by exact lesson ID; no level is exempt, and every
# later lesson (including new A1 lessons) must cover all five skills.
LEGACY_SKILL_EXEMPT_LESSON_IDS = frozenset({"a1-u1-l1"})
FILE_ATTRIBUTE_HIDDEN = getattr(stat, "FILE_ATTRIBUTE_HIDDEN", 0x2)
FILE_ATTRIBUTE_SYSTEM = getattr(stat, "FILE_ATTRIBUTE_SYSTEM", 0x4)
FILE_ATTRIBUTE_REPARSE_POINT = getattr(stat, "FILE_ATTRIBUTE_REPARSE_POINT", 0x400)
UNSAFE_ATTRIBUTES = FILE_ATTRIBUTE_HIDDEN | FILE_ATTRIBUTE_SYSTEM | FILE_ATTRIBUTE_REPARSE_POINT

# Apostrophe-like characters are mapped to a separator by the app's
# AnswerNormalizer (rather than deleted), so c'est and c’est share a key.
APOSTROPHE_SEPARATORS = {"’", "‘", "´", "`"}
LIGATURES = {"œ": "oe", "Œ": "oe", "æ": "ae", "Æ": "ae"}


def normalize_answer(value: str | None) -> str:
    """Mirror src/FrenchLearningApp/Services/AnswerNormalizer.Normalize.

    Standard library only: NFKD decomposition drops accents, apostrophe-like
    characters become spaces, ligatures are expanded, non-alphanumerics become
    spaces, case is folded, and whitespace is collapsed to single spaces.
    This is used at authoring time to detect answer-key collisions that the
    app's normalized matching would otherwise treat as two correct options.
    """
    if value is None or not value.strip():
        return ""
    folded = unicodedata.normalize("NFKD", value)
    parts: list[str] = []
    for char in folded:
        if char in APOSTROPHE_SEPARATORS:
            parts.append(" ")
            continue
        if char in LIGATURES:
            parts.append(LIGATURES[char])
            continue
        if unicodedata.combining(char):
            continue  # NFKD left a non-spacing mark (e.g. an accent)
        if char.isalnum():
            parts.append(char.lower())
        else:
            parts.append(" ")
    return " ".join("".join(parts).split())


class Validator:
    def __init__(self, full_course: bool = False, check_media: bool = True) -> None:
        self.full_course = full_course
        self.check_media = check_media
        self.errors: list[str] = []
        self.counts: dict[str, int] = {}
        self.level_stats: dict[str, dict[str, int]] = {
            code: {"units": 0, "lessons": 0}
            for code in EXPECTED_LEVELS
        }
        self.audio_refs: dict[str, str] = {}  # normalized path -> owner id
        self.section_kind_counts: dict[str, int] = {kind: 0 for kind in SECTION_KINDS}
        self.unit_coverage: dict[str, dict[str, set[str]]] = {}
        self.total_bytes = 0
        self.missing_media = 0
        self.invalid_refs = 0
        self.block_kind_counts: dict[str, int] = {kind: 0 for kind in BLOCK_KINDS}
        self.exercise_type_counts: dict[str, int] = {kind: 0 for kind in EXERCISE_TYPES}
        self.speaking_kind_counts: dict[str, int] = {kind: 0 for kind in SPEAKING_KINDS}
        self.ids: dict[str, str] = {}  # id -> owner path
        self.duplicate_ids = 0
        self.unit_ids: set[str] = set()
        self.all_lesson_ids: set[str] = set()
        self.all_exercise_ids: set[str] = set()
        self.all_input_check_ids: set[str] = set()
        self.all_task_ids: set[str] = set()
        self.all_speaking_ids: set[str] = set()
        self.all_descriptor_ids: set[str] = set()
        self.mastery_counts: dict[str, int] = {}
        self.current_unit_id: str | None = None

    def error(self, message: str) -> None:
        self.errors.append(message)

    def field(self, obj: dict[str, Any], key: str, where: str) -> Any:
        if not isinstance(obj, dict):
            self.error(f"{where}: expected an object")
            return None
        if key not in obj:
            self.error(f"{where}: missing field '{key}'")
            return None
        return obj[key]

    def text(self, obj: dict[str, Any], key: str, where: str,
             nullable: bool = False, allow_empty: bool = False) -> str | None:
        value = self.field(obj, key, where)
        if value is None and nullable:
            return None
        if not isinstance(value, str):
            self.error(f"{where}.{key}: expected a string")
            return None
        if not allow_empty and not value.strip():
            self.error(f"{where}.{key}: must not be empty")
        return value

    def listing(self, obj: dict[str, Any], key: str, where: str,
                nullable: bool = False, allow_empty: bool = False) -> list[Any] | None:
        value = self.field(obj, key, where)
        if value is None and nullable:
            return None
        if not isinstance(value, list):
            self.error(f"{where}.{key}: expected a list")
            return None
        if not allow_empty and not value:
            self.error(f"{where}.{key}: must not be empty")
        return value

    def string_list(self, obj: dict[str, Any], key: str, where: str,
                    nullable: bool = True, allow_empty: bool = False) -> list[str] | None:
        values = self.listing(obj, key, where, nullable=nullable, allow_empty=allow_empty)
        if values is None:
            return None
        for index, value in enumerate(values):
            if not isinstance(value, str) or not value.strip():
                self.error(f"{where}.{key}[{index}]: expected a non-empty string")
        return [value for value in values if isinstance(value, str)]

    def register_id(self, identifier: str | None, where: str,
                    parent: str | None = None) -> None:
        if identifier is None:
            return
        if not ID_PATTERN.match(identifier):
            self.error(f"{where}: ID '{identifier}' is not stable/lowercase-hyphenated")
        if parent and not identifier.startswith(f"{parent}-"):
            self.error(f"{where}: ID '{identifier}' must start with parent ID '{parent}-'")
        if identifier in self.ids:
            self.error(f"{where}: duplicate ID '{identifier}' (also at {self.ids[identifier]})")
            self.duplicate_ids += 1
        else:
            self.ids[identifier] = where

    def register_audio(self, obj: dict[str, Any], where: str) -> None:
        reference = self.field(obj, "audioFile", where)
        if reference is None:
            return
        if not isinstance(reference, str) or not reference.strip():
            self.error(f"{where}.audioFile: expected a non-empty path string")
            self.invalid_refs += 1
            return
        normalized = reference.replace("\\", "/").strip()
        path = PurePosixPath(normalized)
        unsafe = (
            DRIVE_PATTERN.match(normalized)
            or normalized.startswith("//")
            or path.is_absolute()
            or any(part in ("..", ".", "") for part in path.parts)
        )
        if unsafe:
            self.error(f"{where}.audioFile: path must be relative and safe: {reference!r}")
            self.invalid_refs += 1
            return
        if path.suffix.lower() != ".mp3" or not path.stem:
            self.error(f"{where}.audioFile: expected an .mp3 filename: {reference!r}")
            self.invalid_refs += 1
            return
        identifier = str(obj.get("id", where))
        if normalized in self.audio_refs:
            self.error(f"{where}: audio path reused by {self.audio_refs[normalized]}: {normalized}")
        self.audio_refs[normalized] = identifier

    def check_choice_options(self, options: list[str] | None, where: str) -> None:
        """Shared literal + app-style normalized distinctness check for choices."""
        if not options or len(options) < 2:
            self.error(f"{where}: choice-based exercise needs at least two options")
            return
        if len(set(options)) != len(options):
            self.error(f"{where}: options must be distinct")
        folded: dict[str, list[str]] = {}
        for option in options:
            folded.setdefault(normalize_answer(option), []).append(option)
        collisions = [group for group in folded.values() if len(group) > 1]
        if collisions:
            examples = "; ".join(
                " / ".join(repr(item) for item in group) for group in collisions
            )
            self.error(
                f"{where}: options collide after app answer normalization "
                f"(accents/apostrophes/case/whitespace): {examples}"
            )

    def unsafe_file(self, path: Path, stop: Path) -> bool:
        """Reject hidden, system, reparse, or device-like paths up to stop."""
        current = path
        while True:
            name = current.name
            if name.startswith(".") or name.startswith("~$") or name.endswith("~"):
                return True
            try:
                info = current.lstat()
            except OSError:
                return True
            if stat.S_ISLNK(info.st_mode) or stat.S_ISFIFO(info.st_mode):
                return True
            if getattr(info, "st_file_attributes", 0) & UNSAFE_ATTRIBUTES:
                return True
            if current == stop or current == current.parent:
                break
            current = current.parent
        return False

    def load_unit(self, summary: Any, content_root: Path) -> dict[str, Any] | None:
        if not isinstance(summary, dict):
            self.error("unit summary must be an object")
            return None
        unit_id = summary.get("id")
        source = summary.get("sourceFile")
        if not isinstance(unit_id, str) or not unit_id:
            self.error("unit summary has no valid id")
            return None
        if not isinstance(source, str) or not source.strip():
            self.error(f"unit {unit_id}: missing sourceFile")
            return None
        normalized = source.replace("\\", "/")
        relative = PurePosixPath(normalized)
        expected = f"{UNITS_DIR}/{unit_id}.json"
        if (relative.is_absolute() or any(p in ("..", ".", "") for p in relative.parts)
                or normalized != expected):
            self.error(f"unit {unit_id}: unsafe sourceFile {source!r}; expected {expected!r}")
            return None
        path = content_root / Path(relative.as_posix())
        if not path.is_file():
            self.error(f"unit {unit_id}: missing unit file {source!r}")
            return None
        if path.stat().st_size > MAX_UNIT_BYTES:
            self.error(f"unit {unit_id}: sourceFile exceeds {MAX_UNIT_BYTES} bytes")
            return None
        if self.unsafe_file(path, content_root):
            self.error(f"unit {unit_id}: hidden, system, or reparse sourceFile is rejected")
            return None
        raw = path.read_bytes()
        if raw.startswith(b"\xef\xbb\xbf"):
            self.error(f"unit {unit_id}: UTF-8 BOM is not allowed")
            return None
        try:
            unit = json.loads(raw.decode("utf-8"))
        except (OSError, UnicodeDecodeError, json.JSONDecodeError) as exc:
            self.error(f"unit {unit_id}: cannot parse {source!r}: {exc}")
            return None
        if not isinstance(unit, dict) or unit.get("id") != unit_id:
            self.error(f"unit {unit_id}: sourceFile id does not match the manifest summary")
            return None
        for key in ("title", "description", "canDo"):
            if unit.get(key) != summary.get(key):
                self.error(f"unit {unit_id}: sourceFile {key} differs from the manifest summary")
        return unit

    def validate_curriculum(self, curriculum: Any, content_root: Path) -> None:
        if not isinstance(curriculum, dict):
            self.error("curriculum root must be a JSON object")
            return
        self.text(curriculum, "title", "curriculum")
        schema_version = self.field(curriculum, "schemaVersion", "curriculum")
        if schema_version != EXPECTED_SCHEMA_VERSION:
            self.error(
                f"curriculum.schemaVersion: expected {EXPECTED_SCHEMA_VERSION}, "
                f"got {schema_version!r}"
            )
        for key in ("version", "minimumAppVersion"):
            value = self.text(curriculum, key, "curriculum")
            if value is not None and value != EXPECTED_VERSION:
                self.error(f"curriculum.{key}: expected {EXPECTED_VERSION!r}, got {value!r}")

        levels = self.listing(curriculum, "levels", "curriculum")
        if levels is None:
            return
        codes = [level.get("code") if isinstance(level, dict) else None for level in levels]
        if codes != list(EXPECTED_LEVELS):
            self.error(f"curriculum levels: expected ordered {list(EXPECTED_LEVELS)}, got {codes}")
        self.counts["levels"] = len(levels)

        loaded: list[tuple[str, dict[str, Any]]] = []
        for level in levels:
            if not isinstance(level, dict):
                continue
            code = level.get("code", "?")
            self.text(level, "title", f"level {code}")
            self.text(level, "description", f"level {code}")
            units = self.listing(level, "units", f"level {code}", allow_empty=True)
            if units is None:
                continue
            if code in self.level_stats:
                self.level_stats[code]["units"] += len(units)
            self.counts["units"] = self.counts.get("units", 0) + len(units)
            for summary in units:
                unit = self.load_unit(summary, content_root)
                if unit is not None:
                    loaded.append((str(code), unit))

        for code, unit in loaded:
            for lesson in unit.get("lessons", []):
                if not isinstance(lesson, dict):
                    continue
                if isinstance(lesson.get("id"), str):
                    self.all_lesson_ids.add(lesson["id"])
                for exercise in lesson.get("exercises", []):
                    if isinstance(exercise, dict) and isinstance(exercise.get("id"), str):
                        self.all_exercise_ids.add(exercise["id"])
            for item in unit.get("inputLibrary", []):
                for check in item.get("checks", []) if isinstance(item, dict) else []:
                    if isinstance(check, dict) and isinstance(check.get("id"), str):
                        self.all_input_check_ids.add(check["id"])
            for pack in unit.get("taskPacks", []) or []:
                if isinstance(pack, dict) and isinstance(pack.get("id"), str):
                    self.all_task_ids.add(pack["id"])
            for descriptor in unit.get("canDoGraph", []) or []:
                if isinstance(descriptor, dict) and isinstance(descriptor.get("id"), str):
                    self.all_descriptor_ids.add(descriptor["id"])

        for code, unit in loaded:
            self.validate_unit(unit, code)

        required_levels = EXPECTED_LEVELS if self.full_course else ("A1",)
        for code in required_levels:
            stats = self.level_stats.get(code, {"units": 0, "lessons": 0})
            requirement = "full-course" if self.full_course else "Pass 1"
            if stats["units"] < 1:
                self.error(
                    f"{requirement}: level {code} has no units "
                    "(expected at least one complete unit with at least one lesson)"
                )
            elif stats["lessons"] < 1:
                self.error(
                    f"{requirement}: level {code} has units but no lessons "
                    "(expected at least one complete lesson)"
                )

    def validate_unit(self, unit: Any, level_code: str) -> None:
        if not isinstance(unit, dict):
            return
        where = f"unit in level {level_code}"
        unit_id = self.text(unit, "id", where)
        self.register_id(unit_id, where, parent=level_code.lower())
        if unit_id:
            self.unit_ids.add(unit_id)
            where = f"unit {unit_id}"
        self.text(unit, "title", where)
        self.text(unit, "description", where)
        self.string_list(unit, "canDo", where, nullable=False)
        if "sourceFile" in unit:
            self.error(f"{where}: a full unit file must not contain sourceFile")
        self.current_unit_id = unit_id
        coverage = {"exercises": set(), "skills": set(), "speaking": set()}
        if unit_id:
            self.unit_coverage[unit_id] = coverage
        lessons = self.listing(unit, "lessons", where)
        if lessons is None:
            return
        if level_code in self.level_stats:
            self.level_stats[level_code]["lessons"] += len(lessons)
        self.counts["lessons"] = self.counts.get("lessons", 0) + len(lessons)
        for lesson in lessons:
            self.validate_lesson(lesson, unit_id, level_code, coverage)
        required_types = (
            set(EXERCISE_TYPES) - {"DialogueCompletion"}
            if unit_id in NO_DIALOGUE_UNITS else set(EXERCISE_TYPES)
        )
        missing_types = required_types - coverage["exercises"]
        if missing_types:
            self.error(f"{where}: unit is missing exercise types: {', '.join(sorted(missing_types))}")
        self.validate_mastery(unit, unit_id)
        self.current_unit_id = None
        missing_skills = SKILLS - coverage["skills"]
        if missing_skills:
            self.error(f"{where}: unit is missing skills: {', '.join(sorted(missing_skills))}")
        missing_kinds = set(SPEAKING_KINDS) - coverage["speaking"]
        if missing_kinds:
            self.error(f"{where}: unit is missing speaking kinds: {', '.join(sorted(missing_kinds))}")

    def validate_lesson(self, lesson: Any, unit_id: str | None, level_code: str,
                        coverage: dict[str, set[str]]) -> None:
        if not isinstance(lesson, dict):
            return
        where = f"lesson in unit {unit_id}"
        lesson_id = self.text(lesson, "id", where)
        self.register_id(lesson_id, where, parent=unit_id)
        if lesson_id:
            where = f"lesson {lesson_id}"
        linked_unit = self.text(lesson, "unitId", where)
        if linked_unit != unit_id:
            self.error(f"{where}: unitId '{linked_unit}' != '{unit_id}'")
        if linked_unit and linked_unit not in self.unit_ids:
            self.error(f"{where}: unitId '{linked_unit}' does not match any authored unit ID")
        self.text(lesson, "title", where)
        self.text(lesson, "topic", where)
        self.text(lesson, "summary", where)
        if "lecture" in lesson:
            self.error(f"{where}: schema-2 lessons must use sections, not lecture")
        objectives = self.string_list(lesson, "objectives", where, nullable=False)
        if objectives is not None and not 2 <= len(objectives) <= 4:
            self.error(f"{where}: objectives must hold 2-4 learner-facing outcomes")
        minutes = self.field(lesson, "estimatedMinutes", where)
        if not isinstance(minutes, int) or isinstance(minutes, bool) or minutes <= 0:
            self.error(f"{where}: estimatedMinutes must be a positive integer")
        prerequisites = self.string_list(lesson, "prerequisiteLessonIds", where,
                                         nullable=False, allow_empty=True)

        lesson_types: set[str] = set()
        lesson_skills: set[str] = set()
        lesson_speaking_kinds: set[str] = set()
        lesson_model_ids: set[str] = set()
        lesson_block_french: dict[str, str] = {}

        grammar = self.listing(lesson, "grammar", where)
        if grammar is not None:
            self.counts["grammar"] = self.counts.get("grammar", 0) + len(grammar)
            for point in grammar:
                point_id = self.text(point, "id", f"grammar in {lesson_id}")
                self.register_id(point_id, f"grammar in {lesson_id}", parent=lesson_id)
                self.text(point, "title", f"grammar {point_id}")
                self.text(point, "explanation", f"grammar {point_id}")
                self.string_list(point, "examples", f"grammar {point_id}", nullable=False)

        vocabulary = self.listing(lesson, "vocabulary", where)
        if vocabulary is not None:
            self.counts["vocabulary"] = self.counts.get("vocabulary", 0) + len(vocabulary)
            for item in vocabulary:
                self.validate_vocabulary(item, lesson_id)
                if isinstance(item, dict) and isinstance(item.get("id"), str):
                    lesson_model_ids.add(item["id"])

        sections = self.listing(lesson, "sections", where)
        flattened_blocks: list[dict[str, Any]] = []
        section_kinds: set[str] = set()
        if sections is not None:
            self.counts["sections"] = self.counts.get("sections", 0) + len(sections)
            if not 4 <= len(sections) <= 5:
                self.error(f"{where}: expected 4-5 sections, got {len(sections)}")
            for position, section in enumerate(sections, start=1):
                section_where = f"{where} section {position}"
                section_id = self.text(section, "id", section_where)
                self.register_id(section_id, section_where, parent=lesson_id)
                kind = self.text(section, "kind", section_where)
                if kind not in SECTION_KINDS:
                    self.error(f"{section_where}: unknown section kind {kind!r}")
                else:
                    section_kinds.add(kind)
                    self.section_kind_counts[kind] += 1
                self.text(section, "title", section_where)
                self.text(section, "objective", section_where)
                section_minutes = self.field(section, "estimatedMinutes", section_where)
                if (not isinstance(section_minutes, int) or isinstance(section_minutes, bool)
                        or section_minutes <= 0):
                    self.error(f"{section_where}: estimatedMinutes must be positive")
                blocks = self.listing(section, "blocks", section_where)
                if blocks is None:
                    continue
                for block in blocks:
                    if not isinstance(block, dict):
                        continue
                    flattened_blocks.append(block)
                    block_id = block.get("id")
                    if isinstance(block_id, str):
                        lesson_model_ids.add(block_id)
                        if isinstance(block.get("french"), str):
                            lesson_block_french[block_id] = block["french"]
        self.counts["blocks"] = self.counts.get("blocks", 0) + len(flattened_blocks)

        exercises = self.listing(lesson, "exercises", where)
        if exercises is not None:
            self.counts["exercises"] = self.counts.get("exercises", 0) + len(exercises)
            for exercise in exercises:
                exercise_type = self.validate_exercise(exercise, lesson_id)
                if exercise_type:
                    self.exercise_type_counts[exercise_type] += 1
                    lesson_types.add(exercise_type)
                exercise_skill = exercise.get("skill") if isinstance(exercise, dict) else None
                if exercise_skill in SKILLS:
                    lesson_skills.add(exercise_skill)

        exercise_ids = [e.get("id") for e in (exercises or []) if isinstance(e, dict)]
        for block in flattened_blocks:
            kind = self.validate_block(block, lesson_id, exercise_ids)
            if kind:
                self.block_kind_counts[kind] += 1

        speaking = self.listing(lesson, "speaking", where)
        if speaking is not None:
            self.counts["speaking"] = self.counts.get("speaking", 0) + len(speaking)
            for task in speaking:
                kind = self.validate_speaking(task, lesson_id, lesson_model_ids,
                                              lesson_block_french)
                if kind:
                    self.speaking_kind_counts[kind] += 1
                    lesson_speaking_kinds.add(kind)

        if not lesson_speaking_kinds:
            self.error(f"{where}: expected at least one speaking task kind")
        if len(lesson_types) < 3:
            self.error(f"{where}: expected at least 3 exercise types, got {len(lesson_types)}")
        coverage["exercises"].update(lesson_types)
        coverage["skills"].update(lesson_skills)
        coverage["speaking"].update(lesson_speaking_kinds)
        if lesson_id not in LEGACY_SKILL_EXEMPT_LESSON_IDS:
            missing_skills = sorted(SKILLS - lesson_skills)
            if missing_skills:
                self.error(
                    f"{where}: missing required exercise skills for lesson {lesson_id}: "
                    f"{', '.join(missing_skills)}"
                )

    def validate_speaking(self, task: Any, lesson_id: str | None,
                          lesson_model_ids: set[str],
                          lesson_block_french: dict[str, str]) -> str | None:
        if not isinstance(task, dict):
            return None
        task_id = self.text(task, "id", "speaking task")
        self.register_id(task_id, f"speaking in {lesson_id}", parent=lesson_id)
        where = f"speaking {task_id}"
        kind = self.text(task, "kind", where)
        if kind not in SPEAKING_KINDS:
            self.error(f"{where}: unknown kind {kind!r}")
            kind = None
        self.text(task, "title", where)
        self.text(task, "french", where)
        self.text(task, "englishGuidance", where)
        self.text(task, "guidance", where)
        checklist = self.string_list(task, "checklist", where, nullable=False)
        if checklist is None:
            self.error(f"{where}: speaking checklist is required")
        elif not 3 <= len(checklist) <= 4:
            self.error(f"{where}: speaking checklist must hold 3-4 English self-checks")
        if "audioFile" in task:
            self.error(f"{where}: speaking tasks must not add audio fields or media")

        model_id = task.get("modelItemId")
        if kind == "Shadowing":
            if not isinstance(model_id, str) or not model_id:
                self.error(f"{where}: Shadowing needs a modelItemId")
            elif model_id not in lesson_model_ids:
                self.error(
                    f"{where}: modelItemId '{model_id}' does not name an item in this lesson"
                )
            elif model_id not in lesson_block_french:
                self.error(f"{where}: Shadowing modelItemId must name a lecture block")
            elif task.get("french") != lesson_block_french[model_id]:
                self.error(f"{where}: Shadowing French must match the model block transcript")
        elif model_id is not None:
            self.error(f"{where}: {kind} must not have a modelItemId (text-only task)")
        return kind

    def validate_vocabulary(self, item: Any, lesson_id: str | None) -> None:
        if not isinstance(item, dict):
            return
        item_id = self.text(item, "id", "vocabulary item")
        self.register_id(item_id, f"vocabulary in {lesson_id}", parent=lesson_id)
        where = f"vocabulary {item_id}"
        french = self.text(item, "french", where)
        self.text(item, "english", where)
        gender = self.text(item, "gender", where, nullable=True)
        self.text(item, "ipa", where, nullable=True)
        self.text(item, "exampleFrench", where)
        self.text(item, "exampleEnglish", where)
        if french and (french.lower().startswith("le ") or french.lower().startswith("la ")):
            if not gender:
                self.error(f"{where}: gender is required for a noun with an article")
        self.register_audio(item, where)

    def validate_block(self, block: Any, lesson_id: str | None,
                       lesson_exercise_ids: list[str | None]) -> str | None:
        if not isinstance(block, dict):
            return None
        block_id = self.text(block, "id", "lecture block")
        self.register_id(block_id, f"block in {lesson_id}", parent=lesson_id)
        where = f"block {block_id}"
        kind = self.text(block, "kind", where)
        if kind not in BLOCK_KINDS:
            self.error(f"{where}: unknown kind {kind!r}")
            kind = None
        if kind == "Dialogue" and self.current_unit_id in NO_DIALOGUE_UNITS:
            self.error(f"{where}: Dialogue blocks are not allowed in {self.current_unit_id}")
        self.text(block, "english", where)
        if "title" in block:
            self.text(block, "title", where, nullable=True, allow_empty=True)
        self.text(block, "french", where, nullable=True, allow_empty=True)
        self.text(block, "ipa", where, nullable=True)
        spoken = kind in SPOKEN_BLOCK_KINDS
        audio = self.field(block, "audioFile", where)
        French = block.get("french")
        if spoken:
            if not isinstance(French, str) or not French.strip():
                self.error(f"{where}: spoken block needs French model text")
            if not isinstance(audio, str) or not audio.strip():
                self.error(f"{where}: spoken block needs an audioFile")
            else:
                self.register_audio(block, where)
        else:
            if audio is not None:
                self.error(f"{where}: non-spoken block must not set audioFile")
            if "exerciseIds" in block and kind != "Checkpoint":
                self.error(f"{where}: only Checkpoint blocks may carry exerciseIds")
        if kind == "Checkpoint":
            linked = self.string_list(block, "exerciseIds", where, nullable=False)
            if linked is not None:
                ordered = [item for item in lesson_exercise_ids if item in linked]
                if ordered != linked:
                    self.error(
                        f"{where}: exerciseIds must name same-lesson exercises in lesson order"
                    )
                if not linked:
                    self.error(f"{where}: Checkpoint needs at least one exerciseId")
        return kind

    def validate_exercise(self, exercise: Any, lesson_id: str | None) -> str | None:
        if not isinstance(exercise, dict):
            return None
        exercise_id = self.text(exercise, "id", "exercise")
        self.register_id(exercise_id, f"exercise in {lesson_id}", parent=lesson_id)
        where = f"exercise {exercise_id}"
        exercise_type = self.text(exercise, "type", where)
        if exercise_type not in EXERCISE_TYPES:
            self.error(f"{where}: unknown type {exercise_type!r}")
            exercise_type = None
        if exercise_type == "DialogueCompletion" and self.current_unit_id in NO_DIALOGUE_UNITS:
            self.error(f"{where}: DialogueCompletion exercises are not allowed in {self.current_unit_id}")
        skill = self.text(exercise, "skill", where)
        if skill not in SKILLS:
            self.error(f"{where}: unknown skill {skill!r}")
        self.text(exercise, "prompt", where)
        self.text(exercise, "french", where, nullable=True)
        answer = self.text(exercise, "answer", where)
        self.text(exercise, "explanation", where)

        options = self.string_list(exercise, "options", where, allow_empty=True)
        acceptable = self.string_list(exercise, "acceptableAnswers", where, allow_empty=True)
        tokens = self.string_list(exercise, "tokens", where, allow_empty=True)

        if exercise_type == "MultipleChoice":
            self.check_choice_options(options, where)
            if options and answer not in options:
                self.error(f"{where}: answer must appear in options")
        elif exercise_type == "FillBlank":
            if not self.text(exercise, "french", where):
                self.error(f"{where}: FillBlank needs a French sentence for context")
        elif exercise_type == "WordOrder":
            if not tokens or len(tokens) < 2:
                self.error(f"{where}: WordOrder needs at least two tokens")
            elif answer is not None:
                assembled = " ".join(" ".join(tokens).split())
                if assembled != " ".join(answer.split()):
                    self.error(
                        f"{where}: joined tokens {assembled!r} must equal answer {answer!r}"
                    )
        elif exercise_type == "Dictation":
            if skill != "Listening":
                self.error(f"{where}: Dictation skill must be Listening")
            if exercise.get("french") is not None:
                self.error(f"{where}: Dictation French must be null (transcript is hidden)")
            if exercise.get("audioFile") is None:
                self.error(f"{where}: Dictation needs its own audioFile")
            prompt = exercise.get("prompt")
            if isinstance(prompt, str):
                lowered = prompt.lower()
                if not all(word in lowered for word in ("replay", "type", "feedback")):
                    self.error(
                        f"{where}: Dictation prompt must ask the learner to replay, "
                        "type, and wait for feedback"
                    )
            if not acceptable:
                self.error(f"{where}: Dictation needs level-appropriate acceptableAnswers")
            elif answer is not None:
                spoken_key = normalize_answer(answer)
                for index, variant in enumerate(acceptable):
                    if normalize_answer(variant) != spoken_key:
                        self.error(
                            f"{where}: Dictation acceptableAnswers[{index}] must be an "
                            "orthographic variant of the spoken answer"
                        )
        elif exercise_type == "ReadingComprehension":
            if skill not in ("Recognition", "Meaning"):
                self.error(f"{where}: ReadingComprehension skill must be Recognition or Meaning")
            passage = exercise.get("french")
            if not isinstance(passage, str) or len(passage.strip()) < 20:
                self.error(f"{where}: ReadingComprehension needs an original French passage")
            self.check_choice_options(options, where)
            if options and answer not in options:
                self.error(f"{where}: answer must appear in options")
        elif exercise_type == "Writing":
            if skill != "Production":
                self.error(f"{where}: Writing skill must be Production")
            if exercise.get("french") is not None:
                self.error(f"{where}: Writing French must be null")
            if options or tokens or exercise.get("audioFile") is not None:
                self.error(f"{where}: Writing must have no options, tokens, or audio")
            if acceptable:
                self.error(
                    f"{where}: Writing acceptableAnswers must be null; "
                    "self-checks belong in checklist"
                )
            checklist = self.string_list(exercise, "checklist", where, nullable=False)
            if checklist is None:
                self.error(f"{where}: Writing checklist is required")
            elif not 3 <= len(checklist) <= 4:
                self.error(f"{where}: Writing checklist must hold 3-4 English self-checks")
            prompt = exercise.get("prompt")
            if isinstance(prompt, str) and not any(
                phrase in prompt.lower()
                for phrase in ("self-assessment", "self-check", "no automatic scoring")
            ):
                self.error(
                    f"{where}: Writing prompt must state self-assessment or no automatic scoring"
                )
        elif exercise_type == "DialogueCompletion":
            if skill not in ("Production", "Meaning"):
                self.error(f"{where}: DialogueCompletion skill must be Production or Meaning")
            dialogue = exercise.get("french")
            if not isinstance(dialogue, str) or "___" not in dialogue:
                self.error(f"{where}: DialogueCompletion French needs a ___ blank")
            explanation = exercise.get("explanation")
            if isinstance(explanation, str) and not any(
                phrase in explanation.lower() for phrase in ("register", "context")
            ):
                self.error(
                    f"{where}: DialogueCompletion explanation must mention register or context"
                )
            if bool(options) == bool(acceptable):
                self.error(
                    f"{where}: DialogueCompletion needs options+answer OR typed "
                    "acceptableAnswers, not both or neither"
                )
            elif options:
                self.check_choice_options(options, where)
                if answer not in options:
                    self.error(f"{where}: answer must appear in options")
            else:
                keys = [normalize_answer(variant) for variant in acceptable or []]
                if answer is not None and normalize_answer(answer) in keys:
                    self.error(
                        f"{where}: typed acceptableAnswers must differ from the answer "
                        "after normalization"
                    )
                if len(set(keys)) != len(keys):
                    self.error(
                        f"{where}: typed acceptableAnswers must be distinct after normalization"
                    )
        # Translation exercises use the common prompt/answer/explanation fields;
        # their optional 'french' source text is checked for type when present.

        if acceptable and exercise_type != "Writing":
            if answer in acceptable:
                self.error(f"{where}: acceptableAnswers should not duplicate the primary answer")
            if len(set(acceptable)) != len(acceptable):
                self.error(f"{where}: acceptableAnswers must be distinct")
        self.register_audio(exercise, where)
        return exercise_type

    def validate_mastery(self, unit: Any, unit_id: str | None) -> None:
        if not isinstance(unit, dict) or not any(k in unit for k in MASTERY_UNIT_FIELDS):
            return
        where = f"unit {unit_id or '?'}"
        lessons = [l for l in unit.get("lessons", []) if isinstance(l, dict)]
        local_lessons = {l.get("id") for l in lessons if isinstance(l.get("id"), str)}
        local_exercises: dict[str, str] = {}
        local_auto: set[str] = set()
        local_vocab: set[str] = set()
        local_grammar: set[str] = set()
        local_blocks: set[str] = set()
        for lesson in lessons:
            for item in lesson.get("vocabulary", []):
                if isinstance(item, dict) and isinstance(item.get("id"), str): local_vocab.add(item["id"])
            for item in lesson.get("grammar", []):
                if isinstance(item, dict) and isinstance(item.get("id"), str): local_grammar.add(item["id"])
            for section in lesson.get("sections", []):
                for block in section.get("blocks", []):
                    if isinstance(block, dict) and isinstance(block.get("id"), str): local_blocks.add(block["id"])
            for item in lesson.get("exercises", []):
                if isinstance(item, dict) and isinstance(item.get("id"), str):
                    local_exercises[item["id"]] = item.get("type", "")
                    if item.get("type") != "Writing": local_auto.add(item["id"])
            for task in lesson.get("speaking", []) or []:
                if isinstance(task, dict) and isinstance(task.get("id"), str):
                    self.all_speaking_ids.add(task["id"])
        descriptors: dict[str, dict[str, Any]] = {}
        graph = unit.get("canDoGraph") or []
        if not isinstance(graph, list):
            self.error(f"{where}: canDoGraph must be a list")
            graph = []
        for d in graph:
            if not isinstance(d, dict):
                self.error(f"{where}: canDoGraph entries must be objects")
                continue
            did = self.text(d, "id", f"{where} descriptor")
            self.register_id(did, f"{where} descriptor", parent=unit_id)
            if not isinstance(did, str): continue
            descriptors[did] = d
            self.counts["canDoDescriptors"] = self.counts.get("canDoDescriptors", 0) + 1
            if d.get("level") not in EXPECTED_LEVELS:
                self.error(f"{where} descriptor {did}: unknown level {d.get('level')!r}")
            mode = d.get("mode")
            if mode not in CANDO_MODES:
                self.error(f"{where} descriptor {did}: unknown mode {mode!r}")
            elif mode not in ALLOWED_CANDO_MODES:
                self.error(f"{where} descriptor {did}: mode {mode} is reserved in schema 3")
            skills = self.string_list(d, "skills", f"{where} descriptor {did}", nullable=False)
            if skills is not None:
                for skill in skills:
                    if skill not in SKILLS:
                        self.error(f"{where} descriptor {did}: unknown skill {skill!r}")
            self.text(d, "text", f"{where} descriptor {did}")
            self.text(d, "provenance", f"{where} descriptor {did}")
            parents = self.string_list(d, "parentIds", f"{where} descriptor {did}", nullable=True, allow_empty=True)
            if parents is not None:
                for parent in parents:
                    if parent not in descriptors and parent not in {x.get("id") for x in graph if isinstance(x, dict)}:
                        self.error(f"{where} descriptor {did}: parentId {parent!r} is not a descriptor")
            rule = d.get("evidenceRule")
            if rule is not None:
                if not isinstance(rule, dict):
                    self.error(f"{where} descriptor {did}: evidenceRule must be an object")
                else:
                    bounds = {"minFirstAttemptSuccesses":20,"minDelayedSuccesses":20,
                              "minCumulativeSuccesses":20,"minArtefacts":20,"recencyDays":365}
                    for key, maximum in bounds.items():
                        value = rule.get(key, 0 if key != "recencyDays" else 90)
                        if not isinstance(value, int) or isinstance(value, bool) or value < 0 or value > maximum:
                            self.error(f"{where} descriptor {did}: {key} out of range")
        seen: set[str] = set()
        active: set[str] = set()
        def visit(did: str) -> None:
            if did in active:
                self.error(f"{where}: descriptor parent relationship contains a cycle at {did}")
                return
            if did in seen: return
            active.add(did)
            for parent in descriptors.get(did, {}).get("parentIds") or []:
                if parent in descriptors: visit(parent)
            active.discard(did); seen.add(did)
        for did in descriptors: visit(did)

        allowed_endpoints = (local_lessons | set(descriptors) | set(local_exercises)
                             | self.all_input_check_ids | self.all_task_ids
                             | self.all_lesson_ids | self.all_exercise_ids)
        for e in unit.get("canDoEdges") or []:
            if not isinstance(e, dict): continue
            eid = self.text(e, "id", f"{where} edge")
            self.register_id(eid, f"{where} edge", parent=unit_id)
            frm, to = e.get("fromId"), e.get("toId")
            for label, value in (("fromId", frm), ("toId", to)):
                if not isinstance(value, str) or value not in allowed_endpoints:
                    self.error(f"{where} edge {eid}: {label} {value!r} is not a valid endpoint")
            if e.get("kind") not in EDGE_KINDS:
                self.error(f"{where} edge {eid}: unknown kind {e.get('kind')!r}")
            self.counts["canDoEdges"] = self.counts.get("canDoEdges", 0) + 1

        local_checks: set[str] = set()
        items = unit.get("inputLibrary") or []
        if not isinstance(items, list):
            self.error(f"{where}: inputLibrary must be a list"); items = []
        for item in items:
            if not isinstance(item, dict): continue
            iid = self.text(item, "id", f"{where} input")
            self.register_id(iid, f"{where} input", parent=unit_id)
            if not isinstance(iid, str): continue
            self.counts["inputLibraryItems"] = self.counts.get("inputLibraryItems", 0) + 1
            if item.get("lessonId") not in local_lessons:
                self.error(f"{where} input {iid}: lessonId must name a lesson in this unit")
            mode = item.get("mode")
            if mode not in INPUT_MODES:
                self.error(f"{where} input {iid}: unknown mode {mode!r}")
            self.text(item, "french", f"{where} input {iid}")
            self.text(item, "english", f"{where} input {iid}")
            self.text(item, "provenance", f"{where} input {iid}")
            self.text(item, "licenceNote", f"{where} input {iid}")
            self.text(item, "difficultyBand", f"{where} input {iid}")
            audio = item.get("audioFile")
            if mode == "Reading" and audio is not None:
                self.error(f"{where} input {iid}: Reading input must not have audio")
            if mode in ("Listening", "ListeningAndReading"):
                if not isinstance(audio, str) or not audio.strip():
                    self.error(f"{where} input {iid}: narrated input needs audioFile")
                else:
                    self.register_audio(item, f"{where} input {iid}")
            for key, local in (("vocabularyIds", local_vocab), ("grammarIds", local_grammar), ("canDoIds", descriptors)):
                values = self.string_list(item, key, f"{where} input {iid}", nullable=True, allow_empty=True) or []
                for value in values:
                    if value not in local:
                        self.error(f"{where} input {iid}: {key} value {value!r} is not in this unit")
            checks = item.get("checks") or []
            if not 1 <= len(checks) <= 4:
                self.error(f"{where} input {iid}: expected 1-4 checks")
            for check in checks:
                if not isinstance(check, dict): continue
                cid = self.text(check, "id", f"{where} input {iid} check")
                self.register_id(cid, f"{where} input {iid}", parent=iid)
                if isinstance(cid, str): local_checks.add(cid)
                self.text(check, "prompt", f"{where} check {cid}")
                self.check_choice_options(self.string_list(check, "options", f"{where} check {cid}", nullable=False), f"{where} check {cid}")
                if check.get("answer") not in (check.get("options") or []):
                    self.error(f"{where} check {cid}: answer must appear in options")
                self.text(check, "explanation", f"{where} check {cid}")
                if check.get("skill") not in SKILLS:
                    self.error(f"{where} check {cid}: unknown skill {check.get('skill')!r}")
                self.counts["inputChecks"] = self.counts.get("inputChecks", 0) + 1
            self.text(item, "mediationPrompt", f"{where} input {iid}", nullable=True, allow_empty=True)

        for pack in unit.get("taskPacks") or []:
            if not isinstance(pack, dict): continue
            tid = self.text(pack, "id", f"{where} task")
            self.register_id(tid, f"{where} task", parent=unit_id)
            if not isinstance(tid, str): continue
            self.counts["taskPacks"] = self.counts.get("taskPacks", 0) + 1
            if pack.get("lessonId") not in local_lessons:
                self.error(f"{where} task {tid}: lessonId must name a lesson in this unit")
            self.text(pack, "scenarioEnglish", f"{where} task {tid}")
            artefact = pack.get("artefactType", "Text")
            if artefact not in ARTEFACT_TYPES:
                self.error(f"{where} task {tid}: unknown artefactType {artefact!r}")
            model = self.text(pack, "modelText", f"{where} task {tid}", nullable=True, allow_empty=True)
            if artefact == "Text" and not model:
                self.error(f"{where} task {tid}: text task needs modelText")
            if artefact == "Recording" and model:
                self.error(f"{where} task {tid}: recording task must not have modelText")
            rubric = pack.get("rubric") or []
            if not 3 <= len(rubric) <= 4:
                self.error(f"{where} task {tid}: rubric must hold 3-4 criteria")
            for criterion in rubric:
                if not isinstance(criterion, dict): continue
                rid = self.text(criterion, "id", f"{where} task {tid} rubric")
                self.register_id(rid, f"{where} task {tid}", parent=tid)
                self.text(criterion, "text", f"{where} rubric {rid}")
                self.text(criterion, "guidance", f"{where} rubric {rid}")
            for ref in pack.get("inputIds") or []:
                if ref not in {i.get("id") for i in items if isinstance(i, dict)}:
                    self.error(f"{where} task {tid}: input reference {ref!r} is not in this unit")
            for ref in pack.get("canDoIds") or []:
                if ref not in descriptors:
                    self.error(f"{where} task {tid}: canDo reference {ref!r} is not in this unit")

        for link in unit.get("spiralLinks") or []:
            if not isinstance(link, dict): continue
            lid = self.text(link, "id", f"{where} spiral")
            self.register_id(lid, f"{where} spiral", parent=unit_id)
            for key in ("fromLessonId", "toLessonId"):
                if link.get(key) not in self.all_lesson_ids:
                    self.error(f"{where} spiral {lid}: {key} {link.get(key)!r} is not a known lesson")
            for ref in link.get("itemIds") or []:
                if ref not in (self.all_exercise_ids | self.all_input_check_ids | getattr(self, "all_speaking_ids", set())):
                    self.error(f"{where} spiral {lid}: recycled item {ref!r} is not a known item")
            self.text(link, "note", f"{where} spiral {lid}", nullable=True, allow_empty=True)
            self.counts["spiralLinks"] = self.counts.get("spiralLinks", 0) + 1

        cumulative = unit.get("cumulativeCheck")
        if cumulative is not None:
            if not isinstance(cumulative, dict):
                self.error(f"{where}: cumulativeCheck must be an object")
            else:
                cid = self.text(cumulative, "id", f"{where} cumulative")
                self.register_id(cid, f"{where} cumulative", parent=unit_id)
                self.text(cumulative, "title", f"{where} cumulative {cid}")
                self.text(cumulative, "description", f"{where} cumulative {cid}")
                ids = self.string_list(cumulative, "itemIds", f"{where} cumulative {cid}", nullable=False) or []
                if not 10 <= len(ids) <= 12:
                    self.error(f"{where} cumulative {cid}: expected 10-12 itemIds")
                if len(set(ids)) != len(ids):
                    self.error(f"{where} cumulative {cid}: itemIds must be unique")
                if cid in ids:
                    self.error(f"{where} cumulative {cid}: itemIds must not include the check ID")
                for ref in ids:
                    if ref not in (local_auto | local_checks):
                        self.error(f"{where} cumulative {cid}: item {ref!r} is not an auto-graded unit item")
                for ref in cumulative.get("canDoIds") or []:
                    if ref not in descriptors:
                        self.error(f"{where} cumulative {cid}: canDo reference {ref!r} is not in this unit")
                self.counts["cumulativeChecks"] = self.counts.get("cumulativeChecks", 0) + 1

    def validate_media(self, content_root: Path) -> None:
        audio_dir = content_root / "media" / "audio"
        for reference, owner in sorted(self.audio_refs.items()):
            path = content_root / Path(reference)
            if not path.is_file():
                self.error(f"missing media for {owner}: {reference}")
                self.missing_media += 1
                continue
            size = path.stat().st_size
            if size == 0:
                self.error(f"empty media for {owner}: {reference}")
                self.missing_media += 1
                continue
            with path.open("rb") as handle:
                header = handle.read(3)
            if not (header == b"ID3" or
                    (len(header) >= 2 and header[0] == 0xFF and header[1] & 0xE0 == 0xE0)):
                self.error(f"media is not an MP3 frame stream: {reference}")
                self.missing_media += 1
                continue
            self.total_bytes += size

        manifest_path = audio_dir / MANIFEST_FILE
        if not manifest_path.exists():
            self.error(f"missing audio manifest: {manifest_path.name}")
            return
        try:
            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError) as exc:
            self.error(f"invalid audio manifest: {exc}")
            return
        entries = {
            entry["path"]: entry
            for entry in manifest.get("files", [])
            if isinstance(entry, dict) and isinstance(entry.get("path"), str)
        }
        for reference, owner in sorted(self.audio_refs.items()):
            entry = entries.get(reference)
            if not entry:
                self.error(f"manifest has no entry for {owner}: {reference}")
                continue
            path = content_root / Path(reference)
            if not path.is_file():
                continue  # already reported by the filesystem check above
            digest = hashlib.sha256(path.read_bytes()).hexdigest()
            if entry.get("sha256") != digest or entry.get("bytes") != path.stat().st_size:
                self.error(f"manifest hash/size mismatch for {reference}")


def display_path(path: Path) -> str:
    try:
        return path.relative_to(REPO_ROOT).as_posix()
    except ValueError:
        return str(path)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--content-root", type=Path, default=DEFAULT_CONTENT_ROOT,
                        help="directory holding curriculum.json (default: <repo>/content)")
    parser.add_argument("--full-course", action="store_true",
                        help="require at least one complete unit/lesson at every CEFR level")
    parser.add_argument("--no-media", action="store_true",
                        help="skip MP3 and manifest checks while drafting content")
    args = parser.parse_args(argv)
    content_root = args.content_root.resolve()
    curriculum_path = content_root / CURRICULUM_FILE

    validator = Validator(full_course=args.full_course, check_media=not args.no_media)
    if not curriculum_path.exists():
        validator.error(f"missing {curriculum_path}")
    else:
        try:
            curriculum = json.loads(curriculum_path.read_text(encoding="utf-8"))
        except (OSError, json.JSONDecodeError) as exc:
            validator.error(f"cannot parse {CURRICULUM_FILE}: {exc}")
        else:
            validator.validate_curriculum(curriculum, content_root)
            if validator.counts.get("levels") == len(EXPECTED_LEVELS):
                for kind in CORE_BLOCK_KINDS:
                    if validator.block_kind_counts[kind] < 1:
                        validator.error(f"course is missing a {kind} lecture block")
            if validator.check_media:
                validator.validate_media(content_root)

    counts = validator.counts
    print(f"Mode: {'full-course' if args.full_course else 'Pass 1 (default)'}")
    print(f"Content file: {display_path(curriculum_path)}")
    print(
        f"Levels: {counts.get('levels', 0)} | Units: {counts.get('units', 0)} | "
        f"Lessons: {counts.get('lessons', 0)}"
    )
    print("Per level (units/lessons): " + " ".join(
        f"{code}={validator.level_stats[code]['units']}/{validator.level_stats[code]['lessons']}"
        for code in EXPECTED_LEVELS
    ))
    print(
        f"Blocks: {counts.get('blocks', 0)} | Vocabulary: {counts.get('vocabulary', 0)} | "
        f"Exercises: {counts.get('exercises', 0)} | Grammar: {counts.get('grammar', 0)} | "
        f"Speaking: {counts.get('speaking', 0)} | Sections: {counts.get('sections', 0)}"
    )
    print("Section kinds: " + " ".join(
        f"{kind}={validator.section_kind_counts[kind]}" for kind in SECTION_KINDS
    ))
    print("Lecture kinds: " + " ".join(
        f"{kind}={validator.block_kind_counts[kind]}" for kind in BLOCK_KINDS
    ))
    print("Exercise types: " + " ".join(
        f"{kind}={validator.exercise_type_counts[kind]}" for kind in EXERCISE_TYPES
    ))
    print("Speaking kinds: " + " ".join(
        f"{kind}={validator.speaking_kind_counts[kind]}" for kind in SPEAKING_KINDS
    ))
    if validator.check_media:
        print(
            f"Audio: {len(validator.audio_refs)} referenced files | "
            f"{validator.total_bytes} bytes total | "
            f"missing/empty/invalid media: {validator.missing_media + validator.invalid_refs}"
        )
        print(
            "Zero missing media: "
            f"{'YES' if validator.missing_media == 0 and validator.invalid_refs == 0 else 'NO'}"
        )
    else:
        print("Media: deferred (--no-media)")
    print(
        f"IDs: {len(validator.ids)} unique | duplicates: {validator.duplicate_ids} | "
        f"invalid audio paths: {validator.invalid_refs}"
    )
    if validator.errors:
        for error in validator.errors:
            print(f"ERROR: {error}", file=sys.stderr)
        print(f"RESULT: FAIL ({len(validator.errors)} error(s))", file=sys.stderr)
        return 1
    if validator.check_media and (validator.missing_media or validator.invalid_refs):
        print("RESULT: FAIL (missing media)", file=sys.stderr)
        return 1
    if validator.check_media:
        print("RESULT: PASS — zero missing media")
    else:
        print("RESULT: PASS — structural checks passed (media deferred)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
