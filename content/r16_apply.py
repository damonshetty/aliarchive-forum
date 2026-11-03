import sys,json,time;sys.path.insert(0,'/workspace/aliarchive/content');from aa_post import S,B
def R(m,u,**k):
    while True:
        r=getattr(S,m)(u,**k)
        if r.status_code!=429: return r
        time.sleep(6)
TPL=open('/tmp/tpl.txt').read().strip()
TPL="**What is it?**\n"+TPL
TPL=TPL.replace('(No suitable photo? See "describe it, don\'t photograph it": B-describe-dont-photograph.md.)','(No suitable photo? Describe the item in words instead, or photograph only the back, stamp or label.)')
assert "B-describe" not in TPL and TPL.count("[ALI PHOTO RULES TBC]")==1
DESC=open('/tmp/desc.txt').read().strip()
r=R('put',B+'/categories/9.json',data={'name':'Memorabilia & memories','slug':'memorabilia','color':None,'topic_template':TPL,'category_setting_attributes[require_topic_approval]':'true','category_setting_attributes[require_reply_approval]':'false'})
print('cat',r.status_code,r.text[:200] if r.status_code!=200 else '')
# description = first paragraph of about topic /t/11
p=R('get',B+'/t/11.json').json()['post_stream']['posts'][0]
raw=R('get',f"{B}/posts/{p['id']}.json?include_raw=1").json()['raw']
json.dump({'about_raw':raw},open('/workspace/aliarchive/notes/r16/category9-about-before.json','w'),ensure_ascii=False)
parts=raw.split("\n\n",1); new=DESC+("\n\n"+parts[1] if len(parts)>1 else "")
print('about',R('put',f"{B}/posts/{p['id']}.json",data={'post[raw]':new}).status_code, p['username'])
v=R('get',f"{B}/posts/{p['id']}.json").json()['version']
print('hide',set(R('put',f"{B}/posts/{p['id']}/revisions/{n}/hide.json").status_code for n in range(2,v+1)))
# holds: TL0 only
for k in ('approve_unless_allowed_groups','skip_review_media_groups'):
    print(k,R('put',f"{B}/admin/site_settings/{k}.json",data={k:'1|2|11'}).status_code)
# tag group
r=R('post',B+'/tag_groups.json',json={'tag_group':{'name':'Staff-only tags','tag_names':['extra-sources-wanted'],'one_per_topic':False,'permissions':{'staff':1,'everyone':3}}})
print('taggroup',r.status_code,r.text[:300])
# badges
BG=[("Sourced Contributor","Added a reliable source that staff accepted for a fact on the site.","book",3),
    ("Archive Donor","Shared an item from their own collection, with permission, in Memorabilia & memories, as photos or as a text description.","gift",2),
    ("Fight Historian","Accepted sources on 10 or more different fight threads.","trophy",1)]
ex={b['name'] for b in R('get',B+'/admin/badges.json').json()['badges']}
for n,d,i,t in BG:
    if n in ex: print('badge exists',n); continue
    r=R('post',B+'/admin/badges.json',data={'name':n,'description':d,'long_description':d,'icon':i,'badge_type_id':t,'badge_grouping_id':5,'enabled':'true','allow_title':'false','multiple_grant':'false','listable':'true','show_posts':'false','auto_revoke':'false'})
    print('badge',n,r.status_code,r.text[:150] if r.status_code!=200 else '')
