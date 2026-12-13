#!/usr/bin/env python3
"""Put event text written compactly into Data/events/*.json, keeping each event's mechanics.

    python3 -I tools/eventtext.py Data/events/road.json words.txt

words.txt, one block an event:
    @id|voice|label over the speaker       (voice: man other companion lord local own, or a story person)
    T Title
    O                                      (the opening; then 1 line, or 7: brevon vespra skar qadir naryn brinemere tarn)
    C Button label                         (choices in the data's order)
    H hint                                 (only for a check)
    S                                      (what you say)
    R            or  R pass / R fail       (the answer)
"""
import json, re, sys

REALMS = ["brevon", "vespra", "skar", "qadir", "naryn", "brinemere", "tarn"]

def parse(path):
    events, ev, choice, lines = {}, None, None, None
    for row in open(path, encoding="utf-8").read().split("\n"):
        if not row.strip():
            continue
        head, _, rest = row.partition(" ")
        if row.startswith("@"):
            i, voice, who = row[1:].split("|")
            ev = events[i] = {"voice": voice, "who": who, "choices": []}
            lines = None
        elif head == "T": ev["title"], lines = rest, None
        elif row == "O": lines = ev["text"] = []
        elif head == "C":
            choice = {"label": rest, "out": {}}
            ev["choices"].append(choice)
            lines = None
        elif head == "H": choice["hint"], lines = rest, None
        elif row == "S": lines = choice["say"] = []
        elif head == "R" and rest in ("", "pass", "fail", "great", "awful"): lines = choice["out"][rest or "outcome"] = []
        else: lines.append(row)
    return events

def words(lines, at):
    assert len(lines) in (1, 7), f"{at}: {len(lines)} lines, want 1 or 7: {lines[:1]}"
    return lines[0] if len(lines) == 1 else dict(zip(REALMS, lines))

def main(data, text):
    raw = open(data, encoding="utf-8").read()
    head = raw[:raw.index("{")]
    doc = json.loads(re.sub(r",(\s*[\]}])", r"\1", re.sub(r"(?m)^\s*//.*$", "", raw)))
    new = parse(text)
    for e in doc["events"]:
        n = new.pop(e["id"], None)
        if n is None:
            continue
        at = e["id"]
        assert len(n["choices"]) == len(e["choices"]), f"{at}: choice count"
        e.update(voice=n["voice"], who=n["who"], title=n["title"], text=words(n["text"], at))
        for c, w in zip(e["choices"], n["choices"]):
            c["label"] = w["label"]
            if "hint" in w: c["hint"] = w["hint"]
            c["say"] = words(w["say"], at)
            keys = [k for k in ("outcome", "pass", "fail", "great", "awful") if k in c]
            assert sorted(keys) == sorted(w["out"]), f"{at}: outcomes {keys} vs {list(w['out'])}"
            for k in keys:
                c[k]["text"] = words(w["out"][k], at)
    assert not new, f"not in {data}: {list(new)}"
    body = ",\n".join("    " + json.dumps(e, ensure_ascii=False, indent=2).replace("\n", "\n    ") for e in doc["events"])
    open(data, "w", encoding="utf-8").write(f'{head}{{\n  "events": [\n{body}\n  ]\n}}\n')

main(*sys.argv[1:])
