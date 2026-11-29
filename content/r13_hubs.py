# Round 13: Opponents A-Z, Ali around the world, Clay-to-Ali name explainer. Built from ali-fight-record.csv (Wikipedia).
import csv,json,re,requests,collections,sys
B=__import__("os").environ["ALIARCHIVE_BASE"];H={'User-Agent':'Mozilla/5.0 AliArchiveBuildBot'}
R=list(csv.DictReader(open('/workspace/aliarchive/content/ali-fight-record.csv')))
# topic map: fight-topic titles mention opponent surname + year
ts=[];p=0
while True:
  t=requests.get(f'{B}/latest.json?page={p}',headers=H).json()['topic_list']['topics']
  if not t: break
  ts+=t;p+=1
fights=[t for t in ts if t['category_id']==5 and re.search(r'\(\d{4}',t['title']) or t['id'] in (31,34,35,39)]
def link(r):
  if r['opponent']=='Mac Foster': return None  # /t/93 is Bob Foster
  sur=r['opponent'].split()[-1]; yr=r['date'][-4:]
  for t in fights:
    if sur in t['title'] and yr in t['title']: return f"/t/{t['slug']}/{t['id']}"
  return None
M={'UD':'unanimous decision','SD':'split decision','MD':'majority decision','KO':'KO','TKO':'TKO','RTD':'RTD'}
def res(r):
  rd=r['round'].split('/')[0]
  m=r['method']; s=('Won' if r['result']=='W' else 'Lost')+' '+M.get(m,m)
  return s+('' if m in('UD','SD','MD') else f', round {rd}')
SRC="\n\n**Source:** [Muhammad Ali's professional record (Wikipedia)](https://en.wikipedia.org/wiki/Muhammad_Ali#Professional_boxing_record), as compiled in our [Complete Professional Record](/t/complete-professional-record-61-fights/22). Spotted a mistake? Reply with an official source and we'll fix it."
# 1 A-Z
by=collections.OrderedDict()
for r in sorted(R,key=lambda r:(r['opponent'].split()[-1],r['opponent'],int(r['no']))): by.setdefault(r['opponent'],[]).append(r)
L=["Every man Muhammad Ali fought as a professional, in alphabetical order by surname. "
   f"That's **{len(by)} opponents** across **{len(R)} fights**. Click a fight to open its discussion thread, where one exists.\n",
   "| Opponent | Fight | Date | Result |","|---|---|---|---|"]
for o,rs in by.items():
  for i,r in enumerate(rs):
    u=link(r); f=f"[#{r['no']}]({u})" if u else f"#{r['no']}"
    L.append(f"| {'**'+o+'**' if i==0 else ''} | {f} | {r['date']} | {res(r)} |")
twice=[o for o,rs in by.items() if len(rs)>1]
L.append(f"\n**Fought more than once ({len(twice)}):** "+", ".join(f"{o} ({len(by[o])})" for o in twice)+". See [Rivals](/t/rivals-frazier-norton-and-every-man-ali-fought-twice/69).")
L.append("\n**Discuss:** Which opponent deserves a thread of their own? Who was the most underrated man on this list?")
AZ="\n".join(L)+SRC
# 2 world
ab=[r for r in R if r['country'] not in ('U.S.','Puerto Rico')]
pr=[r for r in R if r['country']=='Puerto Rico']
byc=collections.OrderedDict()
for r in ab: byc.setdefault(r['country'],[]).append(r)
W=[f"Muhammad Ali had **{len(ab)} of his {len(R)} professional fights outside the United States**, in **{len(byc)} countries**. One more, against Jean-Pierre Coopman in 1976, was in San Juan, Puerto Rico, a US territory. Here they are, country by country, in date order.\n"]
for c,rs in list(byc.items())+[('Puerto Rico (US territory)',pr)]:
  W.append(f"### {c}")
  for r in rs:
    u=link(r); name=f"[{r['opponent']}]({u})" if u else r['opponent']
    W.append(f"- **{r['date']}:** {name}, {r['venue']}, {r['city']}. {res(r)}."+(f" *{r['titles_at_stake']}.*" if r['titles_at_stake'] else ''))
  W.append("")
eng=byc.get('England',[])
W.append(f"**UK and Irish fans:** Ali boxed {len(eng)} times in London: Henry Cooper in 1963 (as Cassius Clay) and 1966, and Brian London in 1966. He also fought Alvin Lewis at Croke Park, Dublin, in 1972." if len(eng)==3 and 'Ireland' in byc else "")
W.append("\n**Discuss:** Were you at any of these fights, or did you watch them live at home or in a cinema? Tell us where.")
WD="\n".join(W)+SRC
json.dump({'az':AZ,'world':WD},open('/workspace/aliarchive/notes/r13/hubs-draft.json','w'),indent=1,ensure_ascii=False)
print(AZ[:1500]);print('....');print(WD)
