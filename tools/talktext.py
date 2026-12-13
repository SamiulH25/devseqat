#!/usr/bin/env python3
"""Put parley and court lines written compactly into Data/dialogue/parley.json, keeping each scene's mechanics.

    python3 -I tools/talktext.py words.txt

    %KEY              a reply used in several places: then 1 or 7 lines (brevon vespra skar qadir naryn brinemere tarn)
    @scene node       the other side's words: 1 or 7 lines
    !                 your sergeant's remark, if the node has one: 1 or 7 lines
    >                 your replies, one block a choice in the data's order: 1 or 7 lines, or >KEY
"""
import json, re, sys

REALMS = ["brevon", "vespra", "skar", "qadir", "naryn", "brinemere", "tarn"]
FILE = "Data/dialogue/parley.json"

def words(lines, at):
    assert len(lines) in (1, 7), f"{at}: {len(lines)} lines, want 1 or 7: {lines[:1]}"
    return lines[0] if len(lines) == 1 else dict(zip(REALMS, lines))

def main(path):
    keys, nodes, cur, node = {}, {}, None, None
    for row in open(path, encoding="utf-8").read().split("\n"):
        if not row.strip():
            continue
        if row.startswith("%"):
            cur = keys[row[1:]] = []
        elif row.startswith("@"):
            scene, name = row[1:].split()
            node = nodes[scene, name] = {"text": [], "bang": None, "replies": []}
            cur = node["text"]
        elif row == "!":
            cur = node["bang"] = []
        elif row.startswith(">"):
            node["replies"].append(row[1:].lstrip("=") or [])
            cur = node["replies"][-1] if row == ">" else None
        else:
            cur.append(row)
    raw = open(FILE, encoding="utf-8").read()
    head = raw[:raw.index("{")]
    doc = json.loads(re.sub(r",(\s*[\]}])", r"\1", re.sub(r"(?m)^\s*//.*$", "", raw)))
    for s in doc["scenes"]:
        for name, n in s["nodes"].items():
            new = nodes.pop((s["id"], name), None)
            if new is None:
                continue
            at = f"{s['id']} {name}"
            n["text"] = words(new["text"], at)
            assert bool(n.get("interject")) == (new["bang"] is not None), f"{at}: interject"
            if new["bang"] is not None:
                n["interject"]["text"] = words(new["bang"], at)
            assert len(new["replies"]) == len(n["choices"]), f"{at}: {len(new['replies'])} replies, {len(n['choices'])} choices"
            for c, r in zip(n["choices"], new["replies"]):
                c["label"] = words(keys[r] if isinstance(r, str) else r, at)
    assert not nodes, f"not in {FILE}: {list(nodes)}"
    body = ",\n".join("    " + json.dumps(s, ensure_ascii=False, indent=2).replace("\n", "\n    ") for s in doc["scenes"])
    open(FILE, "w", encoding="utf-8").write(f'{head}{{\n  "scenes": [\n{body}\n  ]\n}}\n')

main(*sys.argv[1:])
