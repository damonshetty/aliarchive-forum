# Round 12 (1 Nov 2026): approved fixes. Titles, dead links, Rocky wording handled in theme.
import sys,time,json,subprocess
sys.path.insert(0,'/workspace/aliarchive/content')
from aa_post import S,B,chown
def G(m,u,**k):
  while True:
    r=S.request(m,B+u,**k)
    if r.status_code!=429: return r
    time.sleep(6)
def raw(p): return G('GET',f'/posts/{p}.json').json()['raw']
def edit(p,old_new):
  r0=raw(p); r=r0
  for o,n in old_new:
    assert o in r,(p,o[:60]); r=r.replace(o,n)
  x=G('PUT',f'/posts/{p}.json',json={'post':{'raw':r,'edit_reason':'Ali Archive update: source links'}}); assert x.status_code==200,x.text[:200]
def hide(p):
  v=G('GET',f'/posts/{p}.json').json()['version']
  for rev in range(2,v+1): G('PUT',f'/posts/{p}/revisions/{rev}/hide.json')
TITLES={65:"The Exile: the draft, the stripped title and Clay v. US",87:"Quizzes: test your Ali knowledge (10, 20 and 30 questions)",76:"Ali vs Bugner (1973, 1975): Las Vegas and Kuala Lumpur",79:"Ali vs Shavers (1977): survival and a last-round rally",89:"Ali vs Mildenberger (1966): the first southpaw challenger",90:"Ali vs Ellis (1971): when Dundee worked the other corner",93:"Ali vs Foster (1972): light-heavyweight champion steps up",94:"Ali vs Coopman (1976): the title fight in Puerto Rico"}
before={}
first={}
for t,n in TITLES.items():
  assert len(n)<=60
  j=G('GET',f'/t/{t}.json').json(); before[t]=j['title']; first[t]=j['post_stream']['posts'][0]['id']
  x=G('PUT',f'/t/-/{t}.json',json={'title':n}); assert x.status_code==200,(t,x.text[:200])
json.dump(before,open('/workspace/aliarchive/notes/titles-before-2026-11-01.json','w'),indent=1,ensure_ascii=False)
BBC='http://news.bbc.co.uk/sport2/hi/boxing/6267397.stm'; BBCA='https://web.archive.org/web/20250928200208/http://news.bbc.co.uk/sport2/hi/boxing/6267397.stm'
r=raw(45)
r=raw(45)
r=r.replace('the name Ali. *Verified* ([BBC]('+BBC+'))','the name Ali. *Verified* ([Wikipedia: Ali vs Terrell](https://en.wikipedia.org/wiki/Muhammad_Ali_vs._Ernie_Terrell))')
r=r.replace(BBC,BBCA)
assert 'Wikipedia: Ali vs Terrell' in r and r.count(BBCA)==3
x=G('PUT','/posts/45.json',json={'post':{'raw':r,'edit_reason':'Ali Archive update: source links'}}); assert x.status_code==200
edit(66,[('**Years with Ali:** 1970s (about eight years)','**Years with Ali:** 1970s'),
 ('(ESPN, Chiefs).','(Chiefs).'),
 ('- Joined Ali for about eight years in the 1970s as an adviser (ESPN/AP).\n',''),
 ('- When Wells died, Ali said through Gene Kilroy: "He was as close to me as my brother" (ESPN/AP).\n',''),
 ('- [ESPN/AP: Chiefs scout, Ali adviser Wells dies at 81](https://www.espn.com/espn/news/story?id=2162476)\n','')])
edit(67,[('(https://www.ilga.gov/legislation/legisnet92/srgroups/sr/920SR0135LV.html)','(https://web.archive.org/web/20250328064920/https://www.ilga.gov/legislation/legisnet92/srgroups/sr/920SR0135LV.html)'),
 ('(https://www.ilga.gov/legislation/legisnet92/hrgroups/hr/920HR0298LV.html)','(https://web.archive.org/web/20250228024833/https://ilga.gov/legislation/legisnet92/hrgroups/hr/920HR0298LV.html)'),
 ('### Sources\n','### Sources (archived copies of the Illinois General Assembly pages)\n')])
edit(57,[('by John Mathew Smith (celebrity-photos.com)','by [Kingkongphoto](https://www.flickr.com/people/36277035@N06) & www.celebrity-photos\\.com')])
edit(61,[('by John Mathew Smith (celebrity-photos.com)','by John Mathew Smith & www.celebrity-photos\\.com')])
edit(7,[('* Ask our [AI-powered assistant](http://ask.discourse.com) anything about Discourse.\n','')])
for p in [45,66,67,57,61]+list(first.values()): hide(p)
hide(7)
print('done',json.dumps(before,ensure_ascii=False))
