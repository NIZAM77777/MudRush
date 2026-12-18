"""Tighten per-level star time targets from the autopilot validation table.

target = ceil((autopilot_time * 1.45 + 4) / 5) * 5, never lower than 25 s and never above the current value.
The autopilot is a steady but unoptimised rider, so ~1.45x its time is a fair "good run" bar for a human on touch.
Usage: python -I AgentScripts/tune_targets.py [--apply]
"""
import math, re, sys
root = "C:/Users/ASUS/Documents/Unity/MudRush"
table = open(f"{root}/Docs/QA/level_validation.md", encoding="utf-8").read()
gen_path = f"{root}/Assets/Scripts/Editor/Generators/LevelDataGenerator.cs"
gen = open(gen_path, encoding="utf-8").read()
apply = "--apply" in sys.argv
changes = []
for line in table.splitlines():
    cells = [c.strip() for c in line.strip().strip("|").split("|")]
    if len(cells) < 6 or not cells[0].isdigit():
        continue
    lid, result, t, target = cells[1], cells[2], cells[3], cells[4]
    if result != "PASS":
        continue
    t = float(t); target = float(target)
    new = max(25, math.ceil((t * 1.45 + 4) / 5) * 5)
    new = min(new, target)
    if new == target:
        continue
    pat = re.compile(r'(Def\(W, \d+, "%s", [^\n]*?LevelDifficulty\.\w+, )%s(f, t)' % (re.escape(lid), re.escape(("%g" % target))))
    m = pat.search(gen)
    if not m:
        print("NO MATCH", lid, target); continue
    gen = gen[:m.start()] + m.group(1) + ("%d" % new) + m.group(2) + gen[m.end():]
    changes.append((lid, t, target, new))
for c in changes:
    print("%-10s autopilot %5.1f  target %3.0f -> %3d" % c)
if apply and changes:
    open(gen_path, "w", encoding="utf-8").write(gen)
    print("APPLIED", len(changes))
