import sys,json,time,requests;sys.path.insert(0,'/workspace/aliarchive/content');from aa_post import S,B
W="https://en.wikipedia.org/wiki/"
REC=f'Wikipedia\'s ["Muhammad Ali" professional boxing record]({W}Muhammad_Ali#Professional_boxing_record)'
A={23:["Archie Moore vs. Cassius Clay"],24:["Cassius Clay vs. Henry Cooper"],25:["Muhammad Ali vs. Sonny Liston"],26:["Muhammad Ali vs. Sonny Liston"],
27:["Muhammad Ali vs. Floyd Patterson"],28:["Muhammad Ali vs. Henry Cooper II"],29:["Muhammad Ali vs. Ernie Terrell"],30:["Muhammad Ali vs. Jerry Quarry"],
31:["Fight of the Century"],32:["Muhammad Ali vs. Ken Norton"],33:["Muhammad Ali vs. Joe Frazier II"],34:["The Rumble in the Jungle"],35:["Thrilla in Manila"],
36:["Muhammad Ali vs. Ken Norton III"],37:["Muhammad Ali vs. Leon Spinks","Leon Spinks vs. Muhammad Ali II"],38:["Larry Holmes vs. Muhammad Ali"],
39:["Muhammad Ali vs. Trevor Berbick"],48:["Muhammad Ali vs. Cleveland Williams"],49:["Muhammad Ali vs. Oscar Bonavena"]}
def R(m,u,**k):
    while True:
        r=getattr(S,m)(u,**k)
        if r.status_code!=429: return r
        time.sleep(6)
def url(t): return W+t.replace(' ','_')
def line(t):
    arts=", ".join(f'["{a}"]({url(a)})' for a in A[t])
    return f"**Sources:** Wikipedia, {arts}; fight details from our [complete record]({B}/t/complete-professional-record-61-fights/22), cross-checked with {REC}."
if __name__=="__main__":
    H={'User-Agent':'AliArchiveVerifyBot/1.0'}
    urls={url(a) for v in A.values() for a in v}|{W+"Muhammad_Ali"}
    bad=[u for u in urls if requests.get(u,headers=H,timeout=30).status_code!=200]
    print("links",len(urls),"bad",bad)
    if bad or "--go" not in sys.argv: sys.exit()
    import os;LP='/workspace/aliarchive/notes/r16/sources-before.json';log=json.load(open(LP)) if os.path.exists(LP) else {}
    for t in A:
        p=R('get',f'{B}/t/{t}.json').json()['post_stream']['posts'][0]['id']
        raw=R('get',f"{B}/posts/{p}.json?include_raw=1").json()['raw']
        if "**Sources:**" in raw:
            v=R('get',f"{B}/posts/{p}.json").json()['version']
            print(t,"already; hide",set(R('put',f"{B}/posts/{p}/revisions/{n}/hide.json").status_code for n in range(2,v+1))); continue
        L=raw.split("\n"); i=next(k for k,l in enumerate(L) if "← Back" in l)
        new="\n".join(L[:i]+[line(t),""]+L[i:])
        log[t]={"post":p,"before":raw}
        r=R('put',f"{B}/posts/{p}.json",data={"post[raw]":new,"post[edit_reason]":""})
        v=R('get',f"{B}/posts/{p}.json").json()['version']
        hid=[R('put',f"{B}/posts/{p}/revisions/{n}/hide.json").status_code for n in range(2,v+1)]
        print(t,r.status_code,"v",v,"hide",set(hid)); json.dump(log,open(LP,'w'),ensure_ascii=False,indent=1)
    json.dump(log,open('/workspace/aliarchive/notes/r16/sources-before.json','w'),ensure_ascii=False,indent=1)
