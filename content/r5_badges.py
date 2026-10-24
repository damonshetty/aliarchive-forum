from aa_post import *
import json
B_=[("Shook Up the World","For a post that changed how the community sees a fight or moment.","bolt"),
("Phantom Punch","For spotting and correcting a factual error on the site, with a source.","magnifying-glass"),
("Corner Man","For helping newcomers find their way around Ali Archive.","handshake"),
("People's Choice","Picked by the moderators as a standout post of the month.","star"),
("Archivist","For sharing a properly credited public-domain or Creative Commons photo or document.","book"),
("Fight of the Year","For the best-researched fight write-up of the year.","trophy")]
out={}
for n,d,ic in B_:
    r=S.post(B+"/admin/badges.json",data={"name":n,"description":d,"long_description":d+" Awarded by the Ali Archive moderators.","icon":ic,"badge_type_id":3,"badge_grouping_id":5,"allow_title":"true","multiple_grant":"true","listable":"true","enabled":"true","auto_revoke":"false","show_posts":"true"})
    print(n,r.status_code,r.text[:120]); 
    if r.ok: out[n]=r.json()['badge']['id']
json.dump(out,open('badges.json','w'))
