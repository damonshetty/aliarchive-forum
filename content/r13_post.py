import sys,json,time
sys.path.insert(0,'/workspace/aliarchive/content')
from aa_post import S,B,topic,log
from r13_anniv import A
h=json.load(open('/workspace/aliarchive/notes/r13/hubs-draft.json'))
name=topic('clay-to-ali',"Cassius Clay to Muhammad Ali: how and when the name changed",open('/workspace/aliarchive/content/r13_name.md').read(),6)
az=topic('opp-az',"Ali's opponents A–Z: all 50 men he fought as a pro",h['az'],5)
wd=topic('world',"Ali around the world: his 15 fights outside the US",h['world'],5)
for k,(t,b) in A.items():
  b=b.replace('/t/clay-to-ali',f"/t/{name['id']}")
  if k in log(): continue
  # create, then unlist straight away
  d=topic(k,t,b+"\n\n<small>*Staff draft: unlisted until a staff member publishes it by hand on the date.*</small>",10)
  r=S.put(f"{B}/t/{d['id']}/status.json",data={'status':'visible','enabled':'false'}); assert r.status_code==200,r.text[:200]
print({k:log()[k]['id'] for k in ['clay-to-ali','opp-az','world']+list(A)})
