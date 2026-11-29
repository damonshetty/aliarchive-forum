import requests,json,time
_g=requests.get
def _get(*a,**k):
    for i in range(8):
        r=_g(*a,**k)
        if r.status_code!=429: return r
        time.sleep(15)
    return r
requests.get=_get
K=open('../.apikey').read().strip();B=__import__("os").environ["ALIARCHIVE_BASE"]
def h(u='aa_admin'):return {'Api-Key':K,'Api-Username':u}
A=h('aa_admin')
CR={28:"Photo: Muhammad Ali, 1966 (Dutch National Archives / Anefo) — via [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Muhammad_Ali_1966.jpg). Cropped, [CC BY-SA 3.0 NL](https://creativecommons.org/licenses/by-sa/3.0/nl/deed.en). Not taken at this fight; shows Ali in the same year.",
29:"Photo: Ira Rosenberg, World Journal Tribune, 1967 (Library of Congress, NYWT&S collection) — via [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Muhammad_Ali_NYWTS.jpg). Cropped. Public domain ([no known restrictions](https://www.loc.gov/rr/print/res/076_nyw.html)). Not taken at this fight; shows Ali in the same year.",
35:"Photo: Bernard Gotfryd, c. 1975 (Library of Congress) — via [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Muhammad_Ali_1975_(cropped).jpg). Cropped. Public domain ([no known restrictions](https://www.loc.gov/pictures/collection/gtfy/)). Not taken at this fight; shows Ali in the same period."}
log=json.load(open('../content/post_log.json'));res={}
topics=[35,36,37,38,39,40,48,49]
import time
for t in topics:
    time.sleep(3)
    f=f'photo-{t}.jpg' if t in CR else f'tile-{t}.jpg'
    up=requests.post(B+'/uploads.json',headers=h(),data={'type':'composer','synchronous':'true'},files={'file':(f,open(f,'rb'),'image/jpeg')}).json()
    pid=requests.get(B+f'/t/{t}.json',headers=A).json()['post_stream']['posts'][0]['id']
    raw=requests.get(B+f'/posts/{pid}.json',headers=A).json()['raw']
    if '<!-- thumb -->' in raw: continue
    img=f"![{f}|600x400]({up['short_url']})"
    cap=CR.get(t,"*Graphic: Ali Archive original design (text only). No photo used.*")
    new=f"<!-- thumb -->\n{img}\n<small>{cap}</small>\n<!-- /thumb -->\n\n"+raw
    r=requests.put(B+f'/posts/{pid}.json',headers=h(),json={'post':{'raw':new,'edit_reason':'Add thumbnail'}});
    if r.status_code!=200: print(r.text[:200]); r=requests.put(B+f'/posts/{pid}.json',headers=A,json={'post':{'raw':new,'edit_reason':'Add thumbnail'}})
    res[t]=(f,r.status_code);print(t,f,r.status_code)
json.dump(res,open('applied.json','w'))
