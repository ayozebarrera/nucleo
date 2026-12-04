#!/usr/bin/env python3
"""Writes the credits roll of the ending (design/narrativa/final.md) to Assets/Nucleo/Data/creditos.json.

Third-party credits come from Assets/Art/CREDITS.md, the paragraph "Texto para los créditos del juego" (one sentence per
line, as written there: licence attributions are not translated). The project's own credits are the PROJECT list below;
section headings are localisation keys (loc:final.credits.*, Assets/Nucleo/Data/Resources/loc/<lang>.json).
The EditMode test EndingTests checks the JSON still carries every sentence of CREDITS.md: re-run this after editing it.

Usage: python3 tools/design/creditos.py
"""
import json
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Assets/Art/CREDITS.md")
OUT = os.path.join(ROOT, "Assets/Nucleo/Data/creditos.json")

# The project's own credits. "Capua Studios" is the company name in ProjectSettings; personal names are a decision
# for the developer (placeholder: final.md, "Pendiente").
PROJECT = [
    ("heading", "loc:final.credits.game"),
    ("name", "Capua Studios"),
    ("gap", ""),
    ("heading", "loc:final.credits.music"),
    ("name", "loc:final.credits.music_by"),
    ("gap", ""),
    ("heading", "loc:final.credits.font"),
    ("name", "loc:final.credits.font_by"),
    ("gap", ""),
]


def third_party():
    text = open(SRC, encoding="utf-8").read()
    m = re.search(r"Texto para los créditos del juego:\s*\*(.+?)\*", text, re.S)
    if not m:
        raise SystemExit("CREDITS.md: no 'Texto para los créditos del juego' paragraph")
    para = " ".join(m.group(1).split())
    return [s.strip() + ("" if s.strip().endswith(".") else ".") for s in re.split(r"(?<=\.)\s+(?=[A-Z])", para) if s.strip()]


def main():
    lines = [{"kind": "title", "text": "HEART OF TELLUR"}, {"kind": "gap", "text": ""}]
    lines += [{"kind": k, "text": t} for k, t in PROJECT]
    lines.append({"kind": "heading", "text": "loc:final.credits.art"})
    lines += [{"kind": "name", "text": s} for s in third_party()]
    lines += [{"kind": "gap", "text": ""}, {"kind": "gap", "text": ""},
              {"kind": "small", "text": "loc:final.credits.no_ai"},
              {"kind": "gap", "text": ""}, {"kind": "gap", "text": ""},
              {"kind": "heading", "text": "loc:final.credits.thanks"}]
    data = {"speed": 22.0, "startDelay": 1.0, "endHold": 4.0, "fadeOut": 1.2, "music": "",
            # ending B (design/narrativa/final.md, "Créditos de B"): its own music and last line
            "musicB": "ending_theme_gris", "lastB": "loc:final.credits.thanks_b", "lines": lines}
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print(f"{OUT}: {len(lines)} lines")


if __name__ == "__main__":
    main()
