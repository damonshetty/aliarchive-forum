import json, sys
d = json.load(open(sys.argv[1]))
for k, o in d.items():
    if "error" in o: print(k, "ERROR", o["error"][:120]); continue
    print(f"{k:20} sw={o['dom']['scrollW']:4} h1={'yes' if o['dom']['h1'] else 'NO '} axe={[v['id']+'('+str(v['nodes'])+')' for v in o['axe']]}")
