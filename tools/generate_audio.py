#!/usr/bin/env python3
"""Generate bundled A1–C1 French audio from the original curriculum text.

Design notes
------------
* Content root (default: <repo>/content) is the single source of truth. The
  schema-2 curriculum.json is a manifest naming unit files under units/; the
  spoken text for every audio reference is read from those unit files, so no
  second transcript is kept in sync by hand.
* Authoring-time only: edge-tts contacts a speech service to *create* the MP3s.
  The finished app plays local files and needs no network at runtime.
* Only the French voice fr-FR-DeniseNeural is used. An English voice
  (en-US-AriaNeural) is intentionally not used because every audio asset in
  this pack carries French text; English support is supplied as visible text.
* Output is deterministic: the manifest has sorted keys, a sorted file list,
  no timestamps, and records SHA-256 plus byte counts of the final files.
"""

from __future__ import annotations

import argparse
import asyncio
import hashlib
import json
import sys
from pathlib import Path
from typing import Any

try:
    import edge_tts
except ImportError:  # pragma: no cover - environment guard
    print("ERROR: edge-tts is not installed. Install edge-tts==7.3.1 first.", file=sys.stderr)
    raise SystemExit(2)

REPO_ROOT = Path(__file__).resolve().parent.parent
DEFAULT_CONTENT_ROOT = REPO_ROOT / "content"
CURRICULUM_FILE = "curriculum.json"
MANIFEST_FILE = "manifest.json"
MANIFEST_SCHEMA_VERSION = 1

DEFAULT_VOICE = "fr-FR-DeniseNeural"
DEFAULT_RATE = "-10%"  # clear, unhurried A1 narration
DEFAULT_MAX_RETRIES = 3
RETRY_BASE_SECONDS = 1.0
RETRY_CAP_SECONDS = 4.0

LECTURE_KINDS = ("vocabulary", "exercises")
UNITS_DIR = "units"


def sha256_of(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(65536), b""):
            digest.update(chunk)
    return digest.hexdigest()


def safe_relative(audio_ref: str) -> Path:
    """Return a validated relative Path, or raise ValueError."""
    if not isinstance(audio_ref, str) or not audio_ref.strip():
        raise ValueError("audioFile must be a non-empty string")
    candidate = Path(audio_ref.replace("\\", "/"))
    if candidate.is_absolute() or any(part == ".." for part in candidate.parts):
        raise ValueError(f"audioFile must be relative and stay inside the content root: {audio_ref!r}")
    if candidate.suffix.lower() != ".mp3":
        raise ValueError(f"audioFile must reference an .mp3 asset: {audio_ref!r}")
    return candidate


def spoken_text(item: dict[str, Any], collection: str) -> str:
    """Pick the French text that the bundled MP3 for this item should say."""
    for key in ("french", "english" if collection == "block" else "answer"):
        value = item.get(key)
        if isinstance(value, str) and value.strip():
            return " ".join(value.split())  # stable whitespace, no IPA brackets
    raise ValueError(f"no speakable text found for {item.get('id')!r} in {collection!r}")


def load_units(manifest: dict[str, Any], content_root: Path) -> list[dict[str, Any]]:
    """Hydrate the manifest's unit summaries from their source files."""
    units: list[dict[str, Any]] = []
    for level in manifest.get("levels", []):
        if not isinstance(level, dict):
            continue
        for summary in level.get("units", []):
            if not isinstance(summary, dict):
                continue
            source = summary.get("sourceFile")
            if not isinstance(source, str):
                raise ValueError(f"unit {summary.get('id')!r} has no sourceFile")
            relative = Path(source.replace("\\", "/"))
            if relative.is_absolute() or relative.parts != (UNITS_DIR, f"{summary.get('id')}.json"):
                raise ValueError(f"unsafe unit sourceFile {source!r}")
            path = content_root / relative
            if not path.is_file():
                raise ValueError(f"missing unit file {source!r}")
            units.append(json.loads(path.read_text(encoding="utf-8")))
    return units


def collect_references(manifest: dict[str, Any], content_root: Path) -> dict[str, dict[str, str]]:
    """Map normalized audio path -> {id, collection, text}."""
    references: dict[str, dict[str, str]] = {}
    for unit in load_units(manifest, content_root):
        items: list[tuple[dict[str, Any], str]] = []
        for lesson in unit.get("lessons", []):
            for section in lesson.get("sections", []):
                for block in section.get("blocks", []):
                    if isinstance(block, dict):
                        items.append((block, "block"))
            for collection in LECTURE_KINDS:
                for item in lesson.get(collection, []):
                    if isinstance(item, dict):
                        items.append((item, collection))
        for item in unit.get("inputLibrary", []):
            if isinstance(item, dict) and item.get("audioFile") is not None:
                items.append((item, "input"))
        for item, collection in items:
                audio = item.get("audioFile")
                if audio is None:
                    continue
                relative = safe_relative(audio)
                key = relative.as_posix()
                if key in references:
                    raise ValueError(
                        f"duplicate audio reference {key!r}: "
                        f"{references[key]['id']} and {item.get('id')!r}"
                    )
                references[key] = {
                    "id": item["id"],
                    "collection": collection,
                    "text": spoken_text(item, collection),
                }
    return references


def load_manifest(path: Path) -> dict[str, Any]:
    if not path.exists():
        return {}
    try:
        with path.open("r", encoding="utf-8") as handle:
            data = json.load(handle)
    except (OSError, json.JSONDecodeError) as exc:
        print(f"WARNING: ignoring unreadable manifest {path}: {exc}", file=sys.stderr)
        return {}
    return data if isinstance(data, dict) else {}


def manifest_entries(manifest: dict[str, Any]) -> dict[str, dict[str, Any]]:
    entries = {}
    for entry in manifest.get("files", []) or []:
        if isinstance(entry, dict) and isinstance(entry.get("path"), str):
            entries[entry["path"]] = entry
    return entries


def write_manifest(path: Path, voice: str, rate: str, files: list[dict[str, Any]]) -> None:
    manifest = {
        "schemaVersion": MANIFEST_SCHEMA_VERSION,
        "source": f"{CURRICULUM_FILE}",
        "voice": voice,
        "rate": rate,
        "files": sorted(files, key=lambda entry: entry["path"]),
    }
    payload = json.dumps(manifest, indent=2, ensure_ascii=False, sort_keys=True) + "\n"
    path.write_text(payload, encoding="utf-8")


async def synthesize(text: str, destination: Path, voice: str, rate: str,
                     max_retries: int) -> str:
    """Create one MP3 with bounded retries. Returns 'generated'."""
    last_error: Exception | None = None
    for attempt in range(1, max_retries + 1):
        try:
            communicate = edge_tts.Communicate(text, voice, rate=rate)
            await communicate.save(str(destination))
            if destination.exists() and destination.stat().st_size > 0:
                return "generated"
            last_error = RuntimeError("speech service produced an empty file")
        except Exception as exc:  # network/service failures are bounded by max_retries
            last_error = exc
        if attempt < max_retries:
            await asyncio.sleep(min(RETRY_BASE_SECONDS * (2 ** (attempt - 1)), RETRY_CAP_SECONDS))
    raise RuntimeError(f"failed after {max_retries} attempts: {last_error}")


async def generate_all(content_root: Path, voice: str, rate: str,
                       max_retries: int) -> int:
    curriculum_path = content_root / CURRICULUM_FILE
    if not curriculum_path.exists():
        print(f"ERROR: missing {curriculum_path}", file=sys.stderr)
        return 2
    try:
        curriculum = json.loads(curriculum_path.read_text(encoding="utf-8"))
    except json.JSONDecodeError as exc:
        print(f"ERROR: invalid JSON in {curriculum_path}: {exc}", file=sys.stderr)
        return 2

    try:
        references = collect_references(curriculum, content_root)
    except (KeyError, TypeError, ValueError) as exc:
        print(f"ERROR: invalid audio references in {CURRICULUM_FILE}: {exc}", file=sys.stderr)
        return 2

    audio_dir = content_root / "media" / "audio"
    audio_dir.mkdir(parents=True, exist_ok=True)
    manifest_path = audio_dir / MANIFEST_FILE
    previous_entries = manifest_entries(load_manifest(manifest_path))

    counts = {"generated": 0, "regenerated": 0, "skipped": 0}
    files: list[dict[str, Any]] = []

    for relative_path in sorted(references):
        info = references[relative_path]
        destination = audio_dir / Path(relative_path).name
        destination.parent.mkdir(parents=True, exist_ok=True)
        previous = previous_entries.get(relative_path)
        status = "skipped"
        if destination.exists() and destination.stat().st_size == 0:
            destination.unlink()  # an empty file is not a usable asset
        if destination.exists():
            if previous and previous.get("sha256") == sha256_of(destination):
                status = "skipped"
            elif previous:
                status = await synthesize(info["text"], destination, voice, rate, max_retries)
                status = "regenerated"
            else:
                status = "skipped"  # explicit existing-file skip, untracked asset
        else:
            status = await synthesize(info["text"], destination, voice, rate, max_retries)
        counts[status] += 1

        files.append({
            "path": relative_path,
            "french": info["text"],
            "voice": voice,
            "rate": rate,
            "sha256": sha256_of(destination),
            "bytes": destination.stat().st_size,
            "id": info["id"],
        })
        print(f"[{status:11s}] {relative_path} ({files[-1]['bytes']} bytes)")

    write_manifest(manifest_path, voice, rate, files)

    # Reference validation: every referenced asset must exist and be non-empty;
    # every MP3 in the audio directory must be referenced by the curriculum.
    errors: list[str] = []
    referenced_names = {Path(path).name for path in references}
    for relative_path, info in sorted(references.items()):
        candidate = audio_dir / Path(relative_path).name
        if not candidate.exists() or candidate.stat().st_size == 0:
            errors.append(f"missing or empty media for {info['id']}: {relative_path}")
    for stray in sorted(audio_dir.glob("*.mp3")):
        if stray.name not in referenced_names:
            errors.append(f"unreferenced media is not in the curriculum: {stray.name}")

    total_bytes = sum(entry["bytes"] for entry in files)
    print(
        f"Audio assets: {len(files)} | generated {counts['generated']}, "
        f"regenerated {counts['regenerated']}, skipped {counts['skipped']} | "
        f"total bytes {total_bytes}"
    )
    print(f"Manifest: {manifest_path.relative_to(REPO_ROOT).as_posix()}")
    if errors:
        for error in errors:
            print(f"ERROR: {error}", file=sys.stderr)
        print(f"Reference validation FAILED: {len(errors)} problem(s).", file=sys.stderr)
        return 1
    print("Reference validation OK: zero missing media, zero unreferenced MP3s.")
    return 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--content-root", type=Path, default=DEFAULT_CONTENT_ROOT,
                        help="directory holding curriculum.json (default: <repo>/content)")
    parser.add_argument("--voice", default=DEFAULT_VOICE,
                        help=f"edge-tts French voice (default: {DEFAULT_VOICE})")
    parser.add_argument("--rate", default=DEFAULT_RATE,
                        help=f"edge-tts speaking rate (default: {DEFAULT_RATE.replace('%', '%%')})")
    parser.add_argument("--max-retries", type=int, default=DEFAULT_MAX_RETRIES,
                        help=f"bounded attempts per asset (default: {DEFAULT_MAX_RETRIES})")
    args = parser.parse_args(argv)
    if args.max_retries < 1:
        print("ERROR: --max-retries must be at least 1", file=sys.stderr)
        return 2
    content_root = args.content_root.resolve()
    return asyncio.run(generate_all(content_root, args.voice, args.rate, args.max_retries))


if __name__ == "__main__":
    raise SystemExit(main())
