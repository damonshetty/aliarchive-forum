import csv,re,time,json,os,io,requests
from PIL import Image
B="https://<server-ip-dashed>.sslip.io"
S=requests.Session();S.headers.update({"Api-Key":open("../.apikey").read().strip(),"Api-Username":"damon_admin"})
log=json.load(open("post_log.json")) if os.path.exists("post_log.json") else {}
def save(): json.dump(log,open("post_log.json","w"),indent=1)
def req(m,p,**k):
    for i in range(6):
        r=S.request(m,B+p,**k)
        if r.status_code==429: time.sleep(int(r.headers.get("Retry-After",10))+1);continue
        return r
    return r
def topic(key,title,raw,cat,pin=False):
    if key in log: return log[key]
    r=req("POST","/posts.json",data={"title":title,"raw":raw,"category":cat})
    if r.status_code!=200: raise SystemExit(f"{key}: {r.status_code} {r.text[:300]}")
    j=r.json();url=f"{B}/t/{j['topic_slug']}/{j['topic_id']}"
    log[key]={"url":url,"id":j["topic_id"],"post":j["id"]};save()
    if pin: req("PUT",f"/t/{j['topic_id']}/status.json",data={"status":"pinned","enabled":"true"})
    return log[key]
def edit(key,raw): req("PUT",f"/posts/{log[key]['post']}.json",data={"post[raw]":raw})
FOOT="\n\n---\n*Ali Archive is an unofficial fan site. It isn't affiliated with Muhammad Ali Enterprises or ABG.*"
rows=list(csv.DictReader(open("ali-fight-record.csv")));R={r["no"]:r for r in rows}
# full record
t="| # | Date | Fighting as | Opponent | Result | Method | Round | Time | Venue | Location | Titles | Record |\n|"+"---|"*12+"\n"
for r in rows:
    d=r["date"]+(" ⚠️" if r["no"]=="50" else "")
    tm=r["time"]+(" ⚠️" if r["no"]=="21" else "")
    t+="| "+" | ".join([r["no"],d,r["fighting_as"],r["opponent"],r["result"],r["method"],r["round"],tm,r["venue"],r["city"]+", "+r["country"],r["titles_at_stake"] or "–",r["record_after"]])+" |\n"
W=sum(r["result"]=="W" for r in rows);L=sum(r["result"]=="L" for r in rows)
rec=f"""Muhammad Ali's complete professional record: **{len(rows)} fights, {W} wins, {L} losses**. Fights 1–20 were boxed as **Cassius Clay**.

Key: UD/SD = unanimous/split decision, KO/TKO = (technical) knockout, RTD = opponent retired in the corner. Round shows round ended / scheduled rounds.

{t}
**Notes to double-check (⚠️):**
- **Ali vs Bugner II (#50):** listed as 1 July 1975 local time in Kuala Lumpur; often reported as 30 June 1975.
- **Ali vs Liston II (#21):** the stoppage time of the "Phantom Punch" knockout varies between sources.

*Source: Wikipedia, "Boxing career of Muhammad Ali", professional record table (checked 24 Oct 2026). Spotted an error? Reply with a source.*"""+FOOT
topic("record","Complete Professional Record (61 fights)",rec,5,True)
# fight topics
def line(r):
    m=r["method"]+(f" (round {r['round']}"+(f", {r['time']}" if r['time'] else "")+")" if r["round"] else "")
    res={"W":"Win","L":"Loss"}.get(r["result"],r["result"])
    return f"""**{r['fighting_as']} vs {r['opponent']}**
- **Date:** {r['date']}
- **Venue:** {r['venue']}, {r['city']}, {r['country']}
- **Result:** {res} – {m}
- **Titles at stake:** {r['titles_at_stake'] or 'None'}
- **Record after:** {r['record_after']}"""+(f"\n- **Known as:** {r['nickname']}" if r['nickname'] else "")
hub=[("16","Clay vs Archie Moore (1962)"),("19","Clay vs Henry Cooper I (1963)"),("20","Clay vs Sonny Liston I (1964)"),("21","Ali vs Liston II – the Phantom Punch (1965)"),("22","Ali vs Floyd Patterson I (1965)"),("24","Ali vs Henry Cooper II (1966)"),("28","Ali vs Ernie Terrell – \"What's my name?\" (1967)"),("30","Ali vs Jerry Quarry I – the comeback (1970)"),("32","Fight of the Century: Ali vs Joe Frazier I (1971)"),("43,44","Ali vs Ken Norton I & II (1973)"),("46","Ali vs Joe Frazier II (1974)"),("47","Rumble in the Jungle: Ali vs George Foreman (1974)"),("51","Thrilla in Manila: Ali vs Frazier III (1975)"),("55","Ali vs Ken Norton III (1976)"),("58,59","Ali vs Leon Spinks I & II (1978)"),("60","Ali vs Larry Holmes – The Last Hurrah (1980)"),("61","Drama in Bahama: Ali vs Trevor Berbick (1981)")]
urls=[]
for nos,title in hub:
    body="\n\n".join(line(R[n]) for n in nos.split(","))
    if "21" in nos.split(","): body+="\n\n⚠️ The exact stoppage time is reported differently by different sources."
    body+="\n\n**Over to you:** what do you remember about this fight? Share stats, round-by-round analysis, stories and opinions below – and please cite sources for facts.\n\n← Back to [Muhammad Ali's Famous Fights](HUBURL) · [Complete Professional Record](%s)"%log["record"]["url"]+FOOT
    urls.append(topic("f"+nos,title,body,5))
ff=open("famous-fights.md").read().split("\n")
out=[];i=0
for l in ff[1:]:
    if re.match(r"^\d+\. ",l): l+=f" → [Discuss this fight]({urls[i]['url']})";i+=1
    if l.startswith("*Source"): l=l.replace(" The full record is in `ali-fight-record.csv`.","")+f"\n\n**Full record:** [Complete Professional Record (61 fights)]({log['record']['url']})"
    out.append(l)
h=topic("hub","Muhammad Ali's Famous Fights","\n".join(out).strip()+FOOT,5,True)
for k in [k for k in log if k.startswith("f")]:
    r=S.get(B+f"/posts/{log[k]['post']}.json").json()["raw"]
    if "HUBURL" in r: edit(k,r.replace("HUBURL",h["url"]))
# quotes
q=open("quotes-hub.md").read()
title_q=q.split("\n")[0][2:];qb=q.split("\n",1)[1]
qb=qb.replace("*(The full list of 79 quotes, with sources, is kept in the archive's data file, `ali-quotes.csv`.)*","")
qb=re.sub(r"\(\[Slate\]\(https://slate[^)]*\)\)","(Slate, 2016)",qb); qb=qb.replace("; [Slate](https://slate.com/culture/2016/06/did-muhammad-ali-ever-say-no-viet-cong-ever-called-me-nigger.html))","; Slate, 2016)")
head,deb=qb.split("## Did Ali really say that?")
qs=list(csv.DictReader(open("ali-quotes.csv")))
mis=[x for x in qs if x["status"]=="misattributed"]
db="Lots of quotes credited to Muhammad Ali online weren't his, or weren't his first. Here's what our research found – do you know better? Post your evidence (with a source) below.\n\n## Not Ali (misattributed)\n"
for x in mis: db+=f"- **\"{x['quote']}\"** – {x['notes']} ([source]({x['source_url']}))\n" if x['source_url'] else f"- **\"{x['quote']}\"** – {x['notes']}\n"
db+="\n## Ali said it – but it wasn't originally his\n"+"\n".join(l for l in deb.split("\n") if l.startswith("- ") and any(s in l for s in["Service to others","I'm so fast","I hated every","No Viet Cong"]))
db+="\n\n**Debate:** which misattributed quote surprised you most? And which 'Ali quotes' do you still think he really said first?\n\n← Back to [Famous Muhammad Ali Quotes](QHUB)"+FOOT
d=topic("debate","Did Ali really say that? Misattributed Muhammad Ali quotes",db,8)
qh=topic("qhub","Famous Muhammad Ali Quotes",head.strip()+f"\n\n## Did Ali really say that?\nSome of the most-shared 'Ali quotes' weren't his. See the debate thread: **[Did Ali really say that?]({d['url']})**"+FOOT,8,True)
r=S.get(B+f"/posts/{d['post']}.json").json()["raw"]
if "QHUB" in r: edit("debate",r.replace("QHUB",qh["url"]))
save();print(json.dumps(log,indent=1))
