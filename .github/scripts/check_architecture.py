#!/usr/bin/env python3
"""Architecture guard for Test-Game.

Runs locally and in CI. Checks:
  1. Assembly definitions exist and do not reference forbidden assemblies.
  2. Scripts in Core / Gameplay / UI do not use forbidden namespaces.

Usage:
    python .github/scripts/check_architecture.py
"""

from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "Assets" / "Scripts"

ASMDEFS = {
    "Core": SCRIPTS / "Core" / "TestGame.Core.asmdef",
    "Gameplay": SCRIPTS / "Gameplay" / "TestGame.Gameplay.asmdef",
    "UI": SCRIPTS / "UI" / "TestGame.UI.asmdef",
    "Editor": SCRIPTS / "Editor" / "TestGame.Editor.asmdef",
}

ASMDEF_RULES = {
    "Core": {
        "name": "TestGame.Core",
        "must_reference": set(),
        "forbidden_references": {
            "TestGame.Gameplay",
            "TestGame.UI",
            "TestGame.Editor",
            "UnityEngine.UI",
            "Unity.TextMeshPro",
            "Unity.InputSystem",
        },
        "editor_only": False,
    },
    "Gameplay": {
        "name": "TestGame.Gameplay",
        "must_reference": {"TestGame.Core"},
        "forbidden_references": {
            "TestGame.UI",
            "TestGame.Editor",
            "UnityEngine.UI",
            "Unity.TextMeshPro",
        },
        "editor_only": False,
    },
    "UI": {
        "name": "TestGame.UI",
        "must_reference": {"TestGame.Core"},
        "forbidden_references": {
            "TestGame.Gameplay",
            "TestGame.Editor",
        },
        "editor_only": False,
    },
    "Editor": {
        "name": "TestGame.Editor",
        "must_reference": {"TestGame.Core"},
        "forbidden_references": set(),
        "editor_only": True,
    },
}

# Patterns are applied to every non-comment line of *.cs files in the folder.
FORBIDDEN_CODE = {
    "Core": [
        (r"\bTestGame\.(?:Gameplay|UI|Editor)\b", "Core must not reference Gameplay/UI/Editor"),
        (r"\bUnityEngine\.UI\b", "Core must not use UnityEngine.UI"),
        (r"\bTMPro\b", "Core must not use TMPro"),
        (r"\bUnity\.TextMeshPro\b", "Core must not use TextMeshPro"),
        (r"\bUnity\.InputSystem\b", "Core must not use Input System (input lives in Gameplay/UI)"),
    ],
    "Gameplay": [
        (r"\bTestGame\.(?:UI|Editor)\b", "Gameplay must not reference UI/Editor"),
        (r"\bUnityEngine\.UI\b", "Gameplay must not use UnityEngine.UI"),
        (r"\bTMPro\b", "Gameplay must not use TMPro"),
        (r"\bUnity\.TextMeshPro\b", "Gameplay must not use TextMeshPro"),
    ],
    "UI": [
        (r"\bTestGame\.(?:Gameplay|Editor)\b", "UI must not reference Gameplay/Editor"),
    ],
}

FOLDERS = {
    "Core": SCRIPTS / "Core",
    "Gameplay": SCRIPTS / "Gameplay",
    "UI": SCRIPTS / "UI",
}


def check_asmdefs(errors: list[str]) -> None:
    for key, path in ASMDEFS.items():
        rule = ASMDEF_RULES[key]
        rel = path.relative_to(ROOT).as_posix()
        if not path.is_file():
            errors.append(f"{rel}: assembly definition is missing")
            continue
        try:
            data = json.loads(path.read_text(encoding="utf-8"))
        except json.JSONDecodeError as exc:
            errors.append(f"{rel}: invalid JSON ({exc})")
            continue

        if data.get("name") != rule["name"]:
            errors.append(f"{rel}: name must be '{rule['name']}', got '{data.get('name')}'")

        refs = set(data.get("references", []))
        for ref in data.get("references", []):
            # Unity also allows GUID-prefixed references; only plain names are expected here.
            if ref.startswith("GUID:"):
                errors.append(f"{rel}: use assembly name instead of GUID reference '{ref}'")

        missing = rule["must_reference"] - refs
        if missing:
            errors.append(f"{rel}: missing required reference(s): {', '.join(sorted(missing))}")

        forbidden = rule["forbidden_references"] & refs
        if forbidden:
            errors.append(f"{rel}: forbidden reference(s): {', '.join(sorted(forbidden))}")

        platforms = data.get("includePlatforms", [])
        if rule["editor_only"] and "Editor" not in platforms:
            errors.append(f"{rel}: must be Editor-only (includePlatforms: ['Editor'])")


def strip_line_comment(line: str) -> str:
    index = line.find("//")
    return line if index < 0 else line[:index]


def check_code(errors: list[str]) -> None:
    for key, folder in FOLDERS.items():
        if not folder.is_dir():
            continue
        for path in sorted(folder.rglob("*.cs")):
            rel = path.relative_to(ROOT).as_posix()
            lines = path.read_text(encoding="utf-8-sig").splitlines()
            for number, line in enumerate(lines, start=1):
                code = strip_line_comment(line)
                for pattern, message in FORBIDDEN_CODE[key]:
                    if re.search(pattern, code):
                        errors.append(f"{rel}:{number}: {message}")


def main() -> int:
    errors: list[str] = []
    check_asmdefs(errors)
    check_code(errors)

    if errors:
        print("Architecture guard failed:\n", file=sys.stderr)
        for error in errors:
            print(f"  - {error}", file=sys.stderr)
        print(
            "\nFix the boundary violation or discuss an architecture change in docs/DECISIONS.md.",
            file=sys.stderr,
        )
        return 1

    print("Architecture guard passed: module boundaries are intact.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
