#!/usr/bin/env python3
"""Rotate local Pixicon build artifacts.

Keeps the newest Build IDs plus any explicitly protected Build IDs. All
variants of one Build ID (for example ``Pixicon-RC-<ID>`` and
``Pixicon-RC-<ID>-self-contained``) count as one build and are retained or
removed together.

Only direct child directories of ``artifacts/`` whose names match
``Pixicon-<Phase>-<9-digit BuildID>[-self-contained]`` are considered.
Logs, unrelated folders and approved milestone packages under
``artifacts/milestones/`` are never touched.

Usage:
    python3 tools/rotate_artifacts.py [--root PATH] [--keep 3]
                                      [--protect BUILD_ID] [--dry-run]

Exit codes:
    0  success
    2  invalid arguments
    1  I/O failure
"""

from __future__ import annotations

import argparse
import os
import re
import shutil
import sys

ARTIFACT_DIR_NAME = "artifacts"
ARTIFACT_PATTERN = re.compile(
    r"^Pixicon-[A-Za-z]+-(?P<build_id>\d{9})(?P<variant>-self-contained)?$"
)
BUILD_ID_PATTERN = re.compile(r"^\d{9}$")


def positive_int(value: str) -> int:
    try:
        parsed = int(value)
    except ValueError as exc:
        raise argparse.ArgumentTypeError("must be an integer") from exc
    if parsed < 1:
        raise argparse.ArgumentTypeError("must be at least 1")
    return parsed


def parse_args(argv: list[str]) -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--root",
        default=None,
        help="project root containing artifacts/ (default: parent of tools/)",
    )
    parser.add_argument(
        "--keep",
        type=positive_int,
        default=3,
        help="number of newest Build IDs to keep (default: 3)",
    )
    parser.add_argument(
        "--protect",
        action="append",
        default=[],
        metavar="BUILD_ID",
        help="Build ID that must be kept even if it is older than --keep",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="print what would be removed without deleting anything",
    )
    return parser.parse_args(argv)


def main(argv: list[str]) -> int:
    args = parse_args(argv)
    for build_id in args.protect:
        if not BUILD_ID_PATTERN.match(build_id):
            print(f"rotate_artifacts: invalid Build ID: {build_id}", file=sys.stderr)
            return 2

    root = os.path.abspath(args.root or os.path.join(os.path.dirname(__file__), ".."))
    artifacts_dir = os.path.join(root, ARTIFACT_DIR_NAME)
    if not os.path.isdir(artifacts_dir):
        return 0

    groups: dict[str, list[tuple[str, str]]] = {}
    try:
        with os.scandir(artifacts_dir) as entries:
            for entry in entries:
                if entry.is_symlink() or not entry.is_dir(follow_symlinks=False):
                    continue
                match = ARTIFACT_PATTERN.match(entry.name)
                if not match:
                    continue
                build_id = match.group("build_id")
                groups.setdefault(build_id, []).append((entry.name, entry.path))
    except OSError as exc:
        print(f"rotate_artifacts: cannot scan {artifacts_dir}: {exc}", file=sys.stderr)
        return 1

    ordered_ids = sorted(groups, key=int, reverse=True)
    keep_ids = set(ordered_ids[: args.keep])
    keep_ids.update(args.protect)
    real_artifacts = os.path.realpath(artifacts_dir)

    removed = 0
    try:
        for build_id in ordered_ids:
            if build_id in keep_ids:
                continue
            for name, path in sorted(groups[build_id]):
                if os.path.islink(path):
                    continue
                real_target = os.path.realpath(path)
                if os.path.dirname(real_target) != real_artifacts:
                    raise OSError(f"refusing to remove path outside artifacts/: {path}")
                prefix = "[dry-run] would remove " if args.dry_run else "remove "
                print(f"{prefix}{name}")
                if not args.dry_run:
                    shutil.rmtree(path)
                removed += 1
    except OSError as exc:
        print(f"rotate_artifacts: cleanup failed: {exc}", file=sys.stderr)
        return 1

    if args.dry_run:
        print(f"dry-run: {removed} director{'y' if removed == 1 else 'ies'} would be removed")
    elif removed:
        print(f"rotated artifacts: removed {removed} director{'y' if removed == 1 else 'ies'}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
