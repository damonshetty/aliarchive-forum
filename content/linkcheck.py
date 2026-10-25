from aa_post import S,B
import re,time,json,requests,concurrent.futures as cf
def G(u):
  for _ in range(20):
    r=S.get(u)
    if r.status_code==429: time.sleep(6); continue
    return r
  return r
topics=[];page=0
while True:
  r=G(f"{B}/latest.json?page={page}&per_page=100&no_definitions=true").json()['topic_list']['topics']
  if not r: break
  topics+=[t['id'] for t in r]; page+=1
  if len(r)<30: break
links={}
for tid in sorted(set(topics)):
  r=G(f"{B}/t/{tid}.json?print=true")
  j=r.json()
  if "post_stream" not in j: print("skip",tid,r.status_code,str(j)[:80]); continue
  for p in j["post_stream"]["posts"]:
    for u in re.findall(r'href="([^"#]+)',p['cooked']):
      if u.startswith('/') and not u.startswith('//'): u=B+u
      if u.startswith('http') and '/u/' not in u and 'mailto' not in u: links.setdefault(u,set()).add(tid)
print(len(topics),'topics',len(links),'links')
H={'User-Agent':'Mozilla/5.0 (AliArchive link check)'}
def chk(u):
  for _ in range(3):
    try:
      if u.startswith(B): r=S.get(u,allow_redirects=True,timeout=20)
      else:
        r=requests.head(u,headers=H,allow_redirects=True,timeout=20)
        if r.status_code in (403,405,404,400): r=requests.get(u,headers=H,allow_redirects=True,timeout=20)
      if r.status_code==429: time.sleep(6); continue
      return u,r.status_code
    except Exception as e: err=str(e)[:60]
  return u,'ERR '+err if 'err' in dir() else 429
with cf.ThreadPoolExecutor(6) as ex: res=list(ex.map(chk,links))
bad=[(u,s,sorted(links[u])) for u,s in res if s!=200]
for b in bad: print(b)
json.dump({'checked':len(res),'bad':bad},open('../linkcheck.json','w'),indent=1)
