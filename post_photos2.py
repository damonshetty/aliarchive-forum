import csv,re,time,json,os,io,requests,sys
sys.argv=['x'];exec(open('/workspace/aliarchive/post_content.py').read().split("FOOT=")[0])
FOOT="\n\n---\n*Ali Archive is an unofficial fan site. It isn't affiliated with Muhammad Ali Enterprises or ABG.*"
if "cat" not in log:
    r=req("POST","/categories.json",data={"name":"Photo Archive","color":"8C6D46","text_color":"FFFFFF","parent_category_id":9})
    print(r.status_code,r.text[:200]);log["cat"]=r.json()["category"]["id"];save()
C=log["cat"]
pol=open("photo-archive-policy.md").read().split("\n",1)[1].replace(" (draft)","")
pol=pol.replace("- Every staff-added photo comes from `content/photo-sources.csv`. Use only rows marked `high`. Rows marked `medium` need a second check. Never use rows marked `low` or `EXCLUDE`.","- Staff-added photos come only from our checked source list, and only where the licence is confirmed.")
pol=pol.replace("(`/t/terms-of-service/15`)","([Terms of Service](/t/terms-of-service/15))")
topic("policy","Photo Archive: rules and credits","# Photo Archive: rules and credits\n"+pol+FOOT,C,True)
LIC={"public domain":"https://en.wikipedia.org/wiki/Public_domain","cc0":"https://creativecommons.org/publicdomain/zero/1.0/","cc by 2.0":"https://creativecommons.org/licenses/by/2.0/","cc by 4.0":"https://creativecommons.org/licenses/by/4.0/","cc by-sa 2.0":"https://creativecommons.org/licenses/by-sa/2.0/","cc by-sa 2.5":"https://creativecommons.org/licenses/by-sa/2.5/","cc by-sa 3.0":"https://creativecommons.org/licenses/by-sa/3.0/","cc by-sa 3.0 nl":"https://creativecommons.org/licenses/by-sa/3.0/nl/","cc by-sa 4.0":"https://creativecommons.org/licenses/by-sa/4.0/","ogl-on":"https://www.ontario.ca/page/open-government-licence-ontario","no restrictions":"https://commons.wikimedia.org/wiki/Template:No_restrictions"}
rows=[x for x in csv.DictReader(open("photo-sources.csv")) if x["confidence"]=="high"]
def year(x):
    c=re.search(r"Muhammad Ali in (\d{4})",x["verification notes"])
    if c: return int(c.group(1))
    m=re.search(r"(19[4-9]\d|20[0-2]\d)",x["title"]) or re.search(r"(19[4-9]\d|20[0-2]\d)",x["date"]);return int(m.group(1)) if m else 2100
groups={"1960s":[],"1970s":[],"later":[]}
for x in rows:
    y=year(x);groups["1960s" if y<1970 else "1970s" if y<1980 else "later"].append(x)
UA={"User-Agent":"AliArchiveBot/1.0 (https://aliarchive.org; legal@aliarchive.org)"}
skipped=log.setdefault("skipped",[]);os.makedirs("img",exist_ok=True)
def up(x,i):
    k="img:"+x["title"]
    if k in log: return log[k]
    try:
        b=requests.get(x["direct image URL"],headers=UA,timeout=90);b.raise_for_status()
        im=Image.open(io.BytesIO(b.content));im.thumbnail((2000,2000))
        if im.mode not in("RGB","L"): im=im.convert("RGB")
        fn=f"img/{i}.jpg";im.save(fn,"JPEG",quality=85)
        r=req("POST","/uploads.json",data={"type":"composer","synchronous":"true"},files={"file":(re.sub(r"[^\w.-]","_",x["title"].rsplit(".",1)[0])[:80]+".jpg",open(fn,"rb"),"image/jpeg")})
        r.raise_for_status();log[k]=r.json()["short_url"];save();time.sleep(1.5);return log[k]
    except Exception as e:
        skipped.append(f"{x['title']}: {str(e)[:120]}");save();return None
names={"1960s":"Photo Archive: Cassius Clay and the 1960s","1970s":"Photo Archive: the 1970s","later":"Photo Archive: later life, honours and memorabilia (1980s onwards)"}
n=0;i=0
for g,xs in groups.items():
    xs.sort(key=year);body=f"Public-domain and openly licensed photos only, each with its credit and licence. Rules: [Photo Archive: rules and credits]({log['policy']['url']}).\n\n"
    for x in xs:
        i+=1;s=up(x,i)
        if not s: continue
        n+=1;lic=x["licence"];lu=LIC.get(lic.lower().strip())
        cred=x["author/credit line required"].replace("Unknown authorUnknown author or not provided","Unknown author")
        t=x["title"].rsplit(".",1)[0];resized=" (resized)" if True else ""
        body+=f"### {t}\n![{t[:60]}|690x460]({s})\n*Date (as given on Commons): {re.sub(r'date QS:.*','',x['date']).strip()}* · Credit: {cred} · Licence: "+(f"[{lic}]({lu})" if lu else lic)+f" · [Source file page]({x['source URL']})\n\n"
    if f"pg{g}" in log: edit(f"pg{g}",(body+"Have a photo you took yourself, or a public-domain one we've missed? Post it with its source and licence."+FOOT).replace("|690x460",""))
    else: topic(f"pg{g}",names[g],body+"Have a photo you took yourself, or a public-domain one we've missed? Post it with its source and licence."+FOOT,C)
log["photos_posted"]=n;save();print(n,skipped,[(x["title"][:30],year(x)) for x in rows if 1970<=year(x)<1980][:40],{k:len(v) for k,v in groups.items()})
