#!/usr/bin/env python3
"""Register one unit JSON in content/curriculum.json without editing other units."""
from __future__ import annotations
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CURRICULUM = ROOT / "content" / "curriculum.json"
UNITS = ROOT / "content" / "units"

def main() -> int:
    if len(sys.argv) != 2:
        print("usage: python tools/register_unit.py <unit-id>")
        return 1
    unit_id = sys.argv[1].strip()
    path = UNITS / f"{unit_id}.json"
    if not path.exists():
        print(f"missing unit file: {path}")
        return 1
    unit = json.loads(path.read_text(encoding="utf-8"))
    if unit.get("id") != unit_id:
        print(f"unit id mismatch: file has {unit.get('id')!r}")
        return 1
    level_code = unit_id.split("-", 1)[0].upper()
    can_do = unit.get("canDo") or []
    if not isinstance(can_do, list) or not can_do:
        print("unit has no top-level canDo strings")
        return 1
    entry = {
        "id": unit_id,
        "title": unit.get("title", unit_id),
        "description": unit.get("description", ""),
        "sourceFile": f"units/{unit_id}.json",
        "canDo": can_do,
    }
    curriculum = json.loads(CURRICULUM.read_text(encoding="utf-8"))
    levels = curriculum.get("levels") or []
    level = next((x for x in levels if str(x.get("code", "")).upper() == level_code), None)
    if level is None:
        print(f"unknown level {level_code}")
        return 1
    units = level.setdefault("units", [])
    for index, current in enumerate(units):
        if current.get("id") == unit_id:
            units[index] = entry
            break
    else:
        units.append(entry)
    CURRICULUM.write_text(json.dumps(curriculum, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"registered {unit_id} under {level_code}: units={len(units)}")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
