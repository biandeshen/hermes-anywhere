"""Location-independent console entry runner for a portable Python venv."""

from __future__ import annotations

import argparse
import importlib.metadata
import pathlib
import sys


def install_shims(target: pathlib.Path) -> None:
    target.mkdir(parents=True, exist_ok=True)
    python = pathlib.Path(sys.executable)
    commands = {
        ep.name
        for ep in importlib.metadata.entry_points(group="console_scripts")
        if ep.dist and ep.dist.name and ep.dist.name.lower().replace("_", "-") == "hermes-agent"
    }
    commands.add("hermes")
    for command in sorted(commands):
        shim = target / f"{command}.cmd"
        shim.write_text(
            f'@echo off\r\n"{python}" "%~dp0\\..\\Portable-Console-Entry.py" {command} %*\r\n',
            encoding="utf-8",
        )


def run(command: str, args: list[str]) -> int:
    matches = [ep for ep in importlib.metadata.entry_points(group="console_scripts") if ep.name == command]
    if not matches:
        raise SystemExit(f"Portable command entry point not found: {command}")
    sys.argv = [command, *args]
    result = matches[0].load()()
    return result if isinstance(result, int) else 0


def main() -> int:
    parser = argparse.ArgumentParser(add_help=False)
    parser.add_argument("--install-shims", type=pathlib.Path)
    known, rest = parser.parse_known_args()
    if known.install_shims:
        install_shims(known.install_shims)
        return 0
    if not rest:
        raise SystemExit("A console command name is required.")
    return run(rest[0], rest[1:])


if __name__ == "__main__":
    raise SystemExit(main())
