import json,requests,subprocess
B=__import__("os").environ["ALIARCHIVE_BASE"]  # site base URL; host details in the local private notes
S=requests.Session();S.headers.update({"Api-Key":open("/workspace/aliarchive/.apikey").read().strip(),"Api-Username":"aa_admin"})
LOG="/workspace/aliarchive/content/post_log.json"
FOOT="\n\n---\n*Ali Archive is an unofficial fan site. It isn't affiliated with Muhammad Ali Enterprises or ABG.*"
def log(): return json.load(open(LOG))
def U(k): return log()[k]["url"]
def topic(key,title,raw,cat,tags=None):
    l=log()
    if key in l: return l[key]
    d={"title":title,"raw":raw+FOOT,"category":cat}
    r=S.post(B+"/posts.json",data=d); assert r.status_code==200,r.text[:300]
    j=r.json();l[key]={"url":f"{B}/t/{j['topic_slug']}/{j['topic_id']}","id":j["topic_id"],"post":j["id"]}
    json.dump(l,open(LOG,"w"),indent=1); chown([j["topic_id"]]); print(key,l[key]["url"]); return l[key]
def edit(key,raw):
    p=log()[key]["post"]; r=S.put(f"{B}/posts/{p}.json",json={"post":{"raw":raw+FOOT,"edit_reason":"Ali Archive update"}}); assert r.status_code==200,r.text[:300]
def chown(tids):
    rb=f"u=User.find(2);a=User.find_by(username: 'aa_admin');Post.where(topic_id: {list(tids)}, post_number: 1).each{{|p| PostOwnerChanger.new(post_ids: [p.id], topic_id: p.topic_id, new_owner: u, acting_user: a, skip_revision: true).change_owner!}};puts 'chown ok'"
    r=subprocess.run(["ssh","-i","/workspace/aliarchive/ssh/id_ed25519",__import__("os").environ["ALIARCHIVE_SSH"],"sudo docker exec -i app bash -c 'cat > /tmp/c.rb && cd /var/www/discourse && su discourse -c \"bundle exec rails r /tmp/c.rb\"'"],input=rb,text=True,capture_output=True)
    print(r.stdout.strip()[-200:], r.stderr.strip()[-300:])
import time as _t
def hide_revs(key):
    p=log()[key]["post"]
    while True:
        j=S.get(f"{B}/posts/{p}.json")
        if j.status_code==429: _t.sleep(5); continue
        break
    for rev in range(2,j.json()['version']+1):
        while S.put(f"{B}/posts/{p}/revisions/{rev}/hide.json").status_code==429: _t.sleep(5)
