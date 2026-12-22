#!/usr/bin/env python3
"""Asset guard for Test-Game.

Runs locally and in CI. Checks under Assets/:
  1. Every asset file and folder has a matching .meta file.
  2. There are no orphan .meta files.
  3. Every .meta has a valid GUID and GUIDs are unique across Assets/.
  4. There are no temporary or OS junk files.

Unity does not import hidden placeholders such as .gitkeep, so they are allowed
without .meta; all other files and folders need one.

Usage:
    python .github/scripts/check_assets.py
"""

from __future__ import annotations

import os
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "Assets"

GUID_LINE = re.compile(r"^guid:\s*([0-9a-fA-F]{32})\s*$", re.MULTILINE)
ANY_GUID_LINE = re.compile(r"^guid:\s*(.*?)\s*$", re.MULTILINE)

PLACEHOLDERS = {".gitkeep"}
TEMP_NAMES = {".ds_store", "thumbs.db", "ehthumbs.db", "desktop.ini"}
TEMP_SUFFIXES = (
    "~",
    ".tmp",
    ".temp",
    ".bak",
    ".swp",
    ".swo",
    ".orig",
    ".rej",
    ".part",
    ".crdownload",
)


def rel(path: Path) -> str:
    return path.relative_to(ROOT).as_posix()


def walk_assets() -> list[Path]:
    entries: list[Path] = []
    for dirpath, dirnames, filenames in os.walk(ASSETS):
        dirnames.sort()
        filenames.sort()
        base = Path(dirpath)
        entries.extend(base / name for name in dirnames)
        entries.extend(base / name for name in filenames)
    return sorted(entries, key=rel)


def is_temp_name(path: Path) -> bool:
    name = path.name.lower()
    if name in TEMP_NAMES:
        return True
    if name.startswith("~$") or name.startswith("._"):
        return True
    return name.endswith(TEMP_SUFFIXES)


def check_assets(errors: list[str]) -> tuple[int, int]:
    if not ASSETS.is_dir():
        errors.append("Assets/: directory is missing")
        return 0, 0

    asset_count = 0
    meta_count = 0
    guids: dict[str, list[str]] = {}

    for path in walk_assets():
        if is_temp_name(path):
            errors.append(f"{rel(path)}: temporary file or folder")
            continue

        if path.is_dir():
            asset_count += 1
            meta = path.with_name(path.name + ".meta")
            if not meta.is_file():
                errors.append(f"{rel(path)}: folder is missing {meta.name}")
            continue

        if path.name.endswith(".meta"):
            meta_count += 1
            asset = path.with_name(path.name[: -len(".meta")])
            if not asset.exists():
                errors.append(f"{rel(path)}: orphan .meta (no {asset.name} next to it)")

            try:
                text = path.read_text(encoding="utf-8-sig")
            except (OSError, UnicodeDecodeError) as exc:
                errors.append(f"{rel(path)}: cannot read .meta ({exc})")
                continue

            match = GUID_LINE.search(text)
            if match:
                guids.setdefault(match.group(1).lower(), []).append(rel(path))
            else:
                raw = ANY_GUID_LINE.search(text)
                detail = f", got '{raw.group(1)}'" if raw else ""
                errors.append(
                    f"{rel(path)}: missing or invalid guid (expected 32 hex chars{detail})"
                )
            continue

        if path.name in PLACEHOLDERS:
            continue

        asset_count += 1
        meta = path.with_name(path.name + ".meta")
        if not meta.is_file():
            errors.append(f"{rel(path)}: asset is missing {meta.name}")

    for guid, paths in sorted(guids.items()):
        if len(paths) > 1:
            errors.append(f"duplicate GUID {guid}: {', '.join(paths)}")

    return asset_count, meta_count


def main() -> int:
    errors: list[str] = []
    asset_count, meta_count = check_assets(errors)

    if errors:
        print("Asset guard failed:\n", file=sys.stderr)
        for error in errors:
            print(f"  - {error}", file=sys.stderr)
        print(
            "\nCommit .meta files together with assets, keep GUIDs unique "
            "and remove temporary files from Assets/.",
            file=sys.stderr,
        )
        return 1

    print(
        f"Asset guard passed: {asset_count} assets and folders, "
        f"{meta_count} .meta files, GUIDs are unique."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
