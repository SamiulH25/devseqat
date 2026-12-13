#!/usr/bin/env python3
"""The whole unit tree as one self-contained web page, with a notes box for each realm and each unit.

    python3 tools/unit_tree.py <dir of <troop id>.png> [dist/unit-tree.html]

The pictures come from `IRONFIELD_TROOPS=/dir` (people) and `IRONFIELD_TROOP_VIEWS=<ids>` (creatures); docs/TOOLING.md.
"""
import base64, json, pathlib, re, subprocess, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
TIERS = ["", "I", "II", "III", "IV", "V", "VI"]
COLOURS = {"azure": "#5b82d8", "crimson": "#d45348", "northern": "#4ea878", "southern": "#dc9138", "steppe": "#36aab6",
           "league": "#9a68cc", "order": "#d8d4c8", "common": "#d0aa3c", "bandit": "#a08e6c", "wild": "#8a9a5a"}


def load(name):
    text = (ROOT / "Data" / name).read_text()
    text = re.sub(r'("(?:\\.|[^"\\])*")|//[^\n]*|/\*.*?\*/', lambda m: m.group(1) or "", text, flags=re.S)
    return json.loads(re.sub(r",(\s*[}\]])", r"\1", text))


def cut_out(pic):
    """The picture with the black round the figure made clear (ImageMagick), as a data address."""
    png = subprocess.run(["magick", str(pic), "-alpha", "set", "-bordercolor", "black", "-border", "1", "-fill", "none",
                          "-draw", "color 0,0 floodfill", "-shave", "1x1", "png:-"], check=True, capture_output=True).stdout
    return "data:image/png;base64," + base64.b64encode(png).decode()


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    pics = pathlib.Path(sys.argv[1])
    out = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else ROOT / "dist" / "unit-tree.html"
    troops = load("troops.json")["troops"]
    cultures = {c["id"]: c for c in load("factions.json")["cultures"]}
    by_id = {t["id"]: t for t in troops}
    parents = {t["id"]: [] for t in troops}
    for t in troops:
        for u in t.get("upgradesTo", []):
            parents[u].append(t["id"])
    realm_of = lambda t: t["culture"].split("_")[0]

    def reach(starts, allowed):
        seen, todo = [], list(starts)
        while todo:
            i = todo.pop(0)
            if i in allowed and i not in seen:
                seen.append(i)
                todo += by_id[i].get("upgradesTo", [])
        return seen

    def tree(title, ids, first=None):
        """Lay one tree out: a column per tier, a row per branch tip, each unit level with the middle of what it becomes."""
        pos, nxt = {}, [0.0]

        def place(i):
            pos[i] = None
            kids = []
            for u in by_id[i].get("upgradesTo", []):
                if u in ids and u not in pos:
                    place(u)
                    kids.append(u)
            if kids:
                pos[i] = (pos[kids[0]] + pos[kids[-1]]) / 2
            else:
                pos[i] = nxt[0]
                nxt[0] += 1

        tops = sorted((i for i in ids if not any(p in ids for p in parents[i])), key=lambda i: (i != first, by_id[i]["tier"], -len(reach([i], ids))))
        for i in tops + ids:
            if i not in pos:
                place(i)
        # A second way in (a region's own recruits) whose units are all placed already stands just under the first.
        under = 0
        for i in tops[1:]:
            becomes = by_id[i].get("upgradesTo", [])
            if first and becomes and all(u in by_id[first].get("upgradesTo", []) for u in becomes):
                under += 1
                pos[i] = pos[first] + under
        if under:
            nxt[0] = max(pos.values()) + 1
        links = [[i, u] for i in ids for u in by_id[i].get("upgradesTo", []) if u in ids]
        leaves = {i: [u for u in by_id[i].get("upgradesTo", []) if u not in ids] for i in ids}
        return {"title": title, "rows": nxt[0], "nodes": [[i, pos[i]] for i in ids], "links": links,
                "away": {i: v for i, v in leaves.items() if v}}

    def realm(key):
        c = cultures[key]
        mine = {t["id"] for t in troops if realm_of(t) == key}
        taken, trees = set(), []
        for title, field in (("Noble foot", "nobleFoot"), ("Noble horse", "nobleHorse"), ("Mages", "mageRoot")):
            ids = reach([c[field]], mine - taken) if field in c else []
            if ids:
                taken |= set(ids)
                trees.append(tree(title, ids))
        roots = [c["root"]] + [s["root"] for k, s in cultures.items() if k.startswith(key + "_") and s["root"] != c["root"]]
        common = reach(roots, mine - taken)
        taken |= set(common)
        trees.insert(0, tree("Common line", common, c["root"]))
        rest = [t["id"] for t in troops if t["id"] in mine - taken]
        if rest:
            trees.append(tree("Reached another way", rest))
        regions = [s["name"] for k, s in cultures.items() if k.startswith(key + "_")]
        return {"key": key, "name": c["name"], "blurb": c.get("flavour", ""), "arms": c.get("text", ""), "regions": regions,
                "colour": COLOURS[key], "trees": trees, "count": len(mine)}

    sections = [realm(k) for k in ("azure", "crimson", "northern", "southern", "steppe", "league", "order")]
    for key, name, blurb in (("common", "Shared", "Open to more than one realm, and your own captain."),
                             ("bandit", "Outlaws", "Brigand bands, pirates and deserters."),
                             ("wild", "Creatures", "No upgrade lines: never recruited.")):
        mine = [t for t in troops if realm_of(t) == key]
        ids = [t["id"] for t in mine]
        sec = {"key": key, "name": name, "blurb": blurb, "arms": "", "regions": [], "colour": COLOURS[key], "count": len(ids), "trees": []}
        if key == "wild":
            sec["grid"] = [t["id"] for t in sorted(mine, key=lambda t: (t["tier"], t["name"]))]
        else:
            sec["trees"] = [tree("", ids)]
        sections.append(sec)

    units, missing = {}, []
    for t in troops:
        pic = pics / (t["id"] + ".png")
        if not pic.exists():
            missing.append(t["id"])
        sub = cultures.get(t["culture"], {}).get("name", "") if "_" in t["culture"] else ""
        look = t.get("look", {})
        kit = {k: str(look[k]).replace("_", " ") for k in ("weapon", "shield", "head", "body", "legs") if look.get(k) not in (None, "none", False)}
        if t.get("mount"):
            kit["mount"] = str(t["mount"]).replace("_", " ")
        units[t["id"]] = {"name": t["name"], "tier": t["tier"], "cls": t.get("class", ""), "region": sub, "order": t.get("order", ""),
                          "realm": realm_of(t), "kit": kit, "from": parents[t["id"]], "to": t.get("upgradesTo", []),
                          "pic": cut_out(pic) if pic.exists() else ""}

    data = json.dumps({"sections": sections, "units": units, "tiers": TIERS}).replace("</", "<\\/")
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text((ROOT / "tools" / "unit_tree.html").read_text().replace("__DATA__", data))
    print(f"{len(units)} units, {len(missing)} without a picture {missing[:5]} -> {out} ({out.stat().st_size // 1024} KB)")


main()
