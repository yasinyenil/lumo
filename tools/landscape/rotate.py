"""Turns portrait level files into landscape ones by rotating the grid a quarter turn clockwise.

A rotation keeps every rule and every par: a cell (x, y) of a W x H grid goes to (y, W-1-x) of an H x W grid,
facings turn clockwise (N->E->S->W->N) and "/" and "\\" swap (a "/" turned a quarter becomes a "\\").
A mirror image (transpose) would not do: it turns clockwise taps into counter-clockwise ones and changes par.
Run once from the repo root:  python tools/landscape/rotate.py unity/Assets/Levels
Files that are already landscape (w > h) are left alone, so running it twice is harmless.
"""
import json
import re
import sys
from pathlib import Path

CW = {"N": "E", "E": "S", "S": "W", "W": "N"}


def rotate(text: str) -> str:
    level = json.loads(text)
    w, h = level["size"]["w"], level["size"]["h"]
    if w > h:
        return text
    if level.get("hints"):
        raise SystemExit(f"{level['id']}: hints with cell or facing targets need rotating too; not supported")

    # Edit the text in place rather than re-dumping it, so the one-piece-per-line layout survives.
    out = re.sub(r'"size": \{ "w": (\d+), "h": (\d+) \}',
                 lambda m: f'"size": {{ "w": {m.group(2)}, "h": {m.group(1)} }}', text, count=1)

    def piece(m: re.Match) -> str:
        line = m.group(0)
        x = int(re.search(r'"x": (-?\d+)', line).group(1))
        y = int(re.search(r'"y": (-?\d+)', line).group(1))
        line = re.sub(r'"x": -?\d+', f'"x": {y}', line, count=1)
        line = re.sub(r'"y": -?\d+', f'"y": {w - 1 - x}', line, count=1)
        line = re.sub(r'"dir": "([NESW])"', lambda d: f'"dir": "{CW[d.group(1)]}"', line)
        if '"type": "mirror"' in line or '"type": "rotor"' in line:
            line = re.sub(r'"state": ([01])', lambda s: f'"state": {1 - int(s.group(1))}', line)
        if '"type": "ice"' in line:
            line = re.sub(r'"mirror": "(/|\\\\)"', lambda s: '"mirror": "\\\\"' if s.group(1) == "/" else '"mirror": "/"', line)
        return line

    return re.sub(r'\{ "type": [^\n]*\}', piece, out)


def main(root: str) -> None:
    changed = 0
    for path in sorted(Path(root).rglob("*.json")):
        text = path.read_text(encoding="utf-8")
        new = rotate(text)
        if new != text:
            path.write_text(new, encoding="utf-8", newline="")
            changed += 1
    print(f"{changed} levels rotated")


if __name__ == "__main__":
    main(sys.argv[1])
