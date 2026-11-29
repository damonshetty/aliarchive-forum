# Install the theme + legal footer component from THIS checkout into the LOCAL test Discourse only.
import json, os, sys, zipfile, io, urllib.request, uuid
B = "http://127.0.0.1:18097"
assert B.startswith("http://127.0.0.1"), "local only"
HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.dirname(HERE)
KEY = open(os.path.join(HERE, "work/local-discourse/key")).read().strip()
H = {"Api-Key": KEY, "Api-Username": "local_admin"}

def req(method, path, data=None, files=None):
    headers = dict(H)
    body = None
    if files:
        bnd = uuid.uuid4().hex; parts = []
        for k, (fn, content) in files.items():
            parts.append(f'--{bnd}\r\nContent-Disposition: form-data; name="{k}"; filename="{fn}"\r\nContent-Type: application/zip\r\n\r\n'.encode() + content + b"\r\n")
        body = b"".join(parts) + f"--{bnd}--\r\n".encode(); headers["Content-Type"] = f"multipart/form-data; boundary={bnd}"
    elif data is not None:
        body = json.dumps(data).encode(); headers["Content-Type"] = "application/json"
    r = urllib.request.urlopen(urllib.request.Request(B + path, data=body, method=method, headers=headers), timeout=120)
    return json.loads(r.read() or b"{}")

def zipdir(d, names):
    buf = io.BytesIO()
    with zipfile.ZipFile(buf, "w") as z:
        for n in names:
            p = os.path.join(d, n)
            if os.path.isfile(p): z.write(p, n)
            else:
                for root, _, fs in os.walk(p):
                    for f in fs: z.write(os.path.join(root, f), os.path.relpath(os.path.join(root, f), d))
    return buf.getvalue()

main = req("POST", "/admin/themes/import.json", files={"theme": ("theme.zip", zipdir(os.path.join(REPO, "theme"), ["about.json", "assets", "common", "javascripts"]))})["theme"]
foot = req("POST", "/admin/themes/import.json", files={"theme": ("footer.zip", zipdir(os.path.join(REPO, "theme-components/legal-footer"), ["about.json", "common"]))})["theme"]
req("PUT", f"/admin/themes/{main['id']}.json", {"theme": {"child_theme_ids": [foot["id"]], "default": True}})
errs = []
for t in (main, foot):
    full = req("GET", f"/admin/themes/{t['id']}.json")["theme"] if False else None
th = req("GET", "/admin/themes.json")["themes"]
for t in th:
    if t["id"] in (main["id"], foot["id"]):
        for f in t.get("theme_fields", []):
            if f.get("error"): errs.append((t["name"], f["name"], f["error"][:300]))
print(json.dumps({"main": main["id"], "footer": foot["id"], "field_errors": errs}))
