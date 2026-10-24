import json,os,time,requests,sys
sys.path.insert(0,'.');from people import P,PHOTO
K=open('../../.apikey').read().strip();B='https://<server-ip-dashed>.sslip.io'
S=requests.Session();S.headers.update({'Api-Key':K,'Api-Username':'damon_admin'})
def req(m,p,**k):
    for i in range(8):
        r=S.request(m,B+p,**k)
        if r.status_code==429: time.sleep(int(r.headers.get('Retry-After',10))+1);continue
        return r
    return r
L='log.json';log=json.load(open(L)) if os.path.exists(L) else {}
def save(): json.dump(log,open(L,'w'),indent=1)
FOOT="\n\n---\n*Ali Archive is an unofficial fan site. It isn't affiliated with Muhammad Ali Enterprises or ABG.*"
# category
if 'cat' not in log:
    r=req('POST','/categories.json',json={'name':'Entourage & Inner Circle','color':'C9A227','text_color':'111111','slug':'entourage','style_type':'icon','icon':'users',
      'description':"The trainers, cornermen, managers, friends and family who were around Ali."})
    print(r.status_code,r.text[:300]);log['cat']=r.json()['category']['id'];save()
cid=log['cat']
cats=req('GET','/categories.json').json()['category_list']['categories']
order=[c['id'] for c in sorted(cats,key=lambda c:c['position']) if c['id']!=cid]
i=order.index(5)+1;order.insert(i,cid)
print('reorder',req('POST','/categories/reorder.json',data={'mapping':json.dumps({str(c):n for n,c in enumerate(order)})}).status_code)
def up(f):
    return req('POST','/uploads.json',data={'type':'composer','synchronous':'true'},files={'file':(os.path.basename(f),open(f,'rb'),'image/jpeg')}).json()['short_url']
def cap(k):
    return PHOTO[k][1] if k in PHOTO else "*Graphic: Ali Archive original design (text only). No photo used.*"
def topic(key,title,raw,pin=False):
    if key in log: req('PUT',f"/posts/{log[key]['post']}.json",json={'post':{'raw':raw}});return log[key]
    r=req('POST','/posts.json',json={'title':title,'raw':raw,'category':cid})
    if r.status_code!=200: raise SystemExit(f'{key} {r.text[:300]}')
    j=r.json();log[key]={'url':f"{B}/t/{j['topic_slug']}/{j['topic_id']}",'id':j['topic_id'],'post':j['id']};save()
    if pin: req('PUT',f"/t/{j['topic_id']}/status.json",data={'status':'pinned','enabled':'true','until':''})
    time.sleep(2);return log[key]
for p in P:
    k=p['k'];img=up(f'img/{k}.jpg')
    raw=f"<!-- thumb -->\n![{p['name']}|600x400]({img})\n<small>{cap(k)}</small>\n<!-- /thumb -->\n\n"
    raw+=f"## {p['name']}\n\n**Role:** {p['role']}  \n**Years with Ali:** {p['years']}\n\n{p['line']}\n\n### Key facts\n"+"".join(f"- {f}\n" for f in p['facts'])
    if p.get('uncertain'): raw+=f"\n> ⚠️ **Not fully confirmed:** {p['uncertain']}\n"
    raw+="\n### Sources\n"+"".join(f"- [{a}]({b})\n" for a,b in p['src'])
    raw+=f"\n### Your stories\nDid you meet {p['name'].split(' (')[0]}, or have a story, photo or memory about them? Please reply below. If you post a photo, make sure it's your own, and include a source for any facts.\n"+FOOT
    topic(k,p['title'],raw)
hub="<!-- thumb -->\n![Inner Circle|600x400]("+up('img/hub.jpg')+")\n<small>*Graphic: Ali Archive original design (text only). No photo used.*</small>\n<!-- /thumb -->\n\n"
hub+="Ali never travelled alone. These are the trainers, cornermen, managers, friends and family around him, from a Louisville gym in 1954 to his last fight in 1981. Each one has their own thread with sourced facts. Add your stories there.\n\n| Who | Role | Years | Why they matter |\n|---|---|---|---|\n"
for p in P: hub+=f"| [{p['name']}]({log[p['k']]['url']}) | {p['role']} | {p['years']} | {p['line']} |\n"
hub+="\nAnything marked ⚠️ in a thread is still being checked. Know someone we've missed, like Lana Shabazz (camp cook), Jimmy Ellis (sparring partner) or Ali's sparring partners? Reply with a source and we'll add a thread.\n"+FOOT
topic('hub',"Ali's Entourage: The Inner Circle",hub,pin=True)
ids=[log[x]['id'] for x in log if x!='cat']
for t in ids:
    pids=[q['id'] for q in req('GET',f'/t/{t}.json').json()['post_stream']['posts']]
    r=req('POST',f'/t/{t}/change-owner.json',data={'username':'AliArchive','post_ids[]':pids});print(t,'owner',r.status_code)
for t in ids: print(t,req('GET',f'/t/{t}.json').json()['details']['created_by']['username'])
