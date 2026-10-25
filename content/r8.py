import csv,io,sys
sys.path.insert(0,'.')
from aa_post import *
from PIL import Image,ImageDraw,ImageFont
R={x['no']:x for x in csv.DictReader(open('ali-fight-record.csv'))}
F='/usr/share/fonts/truetype/sand-box/google/Oswald/Oswald-VariableFont_wght.ttf'
def font(s,w='Bold'):
    f=ImageFont.truetype(F,s)
    try:f.set_variation_by_name(w)
    except Exception:pass
    return f
def tile(key,name,yr,nick):
    W,H=600,400;im=Image.new('RGB',(W,H),(26,26,26));d=ImageDraw.Draw(im)
    d.text((W-20,H+30),yr,font=font(260),fill=(36,36,36),anchor='rd')
    d.rectangle([0,0,W,10],fill=(201,162,39));d.rectangle([0,H-10,W,H],fill=(178,34,34))
    s=110
    while font(s).getlength(name)>W-60:s-=4
    d.text((30,150),name,font=font(s),fill=(201,162,39),anchor='ls')
    d.rectangle([30,180,130,186],fill=(178,34,34))
    d.text((30,240),nick,font=font(40,'Medium'),fill=(240,240,240),anchor='ls')
    d.text((30,H-40),"ALI ARCHIVE · FAN FORUM",font=font(22,'Light'),fill=(150,150,150),anchor='ls')
    fn=f'../thumbnails/tile-{key}.webp';im.save(fn,'WEBP',quality=80,method=6)
    r=S.post(f"{B}/uploads.json",data={'type':'composer','synchronous':'true'},files={'file':(f'tile-{key}.webp',open(fn,'rb'),'image/webp')}).json()
    return f"<!-- thumb -->\n![tile-{key}.webp|600x400]({r['short_url']})\n<small>*Graphic: Ali Archive original design (text only). No photo used.*</small>\n<!-- /thumb -->\n\n"
def box(n):
    x=R[n]; t=x['titles_at_stake'] or 'Non-title'
    return f"""| Fight facts | |
|---|---|
| Date | {x['date']} |
| Venue | {x['venue']}, {x['city']}, {x['country']} |
| Result | **Ali won, {x['method']}**, round {x['round']}{(' at '+x['time']) if x['time'] else ''} |
| Titles | {t} |
| Ali's record after | {x['record_after']} (fight no. {n} of 61) |"""
WP="https://en.wikipedia.org/wiki/"
def src(page): return f"\n\n**Sources:** Wikipedia, [\"{page.replace('_',' ')}\"]({WP}{page}); fight details from our [complete record]({U('record')}), cross-checked with [BoxRec](https://boxrec.com/en/box-pro/180)."
def more(): return f"\n\n**Explore more:** [Fight Hub](/t/40) · [Fight Record Explorer]({U('explorer')}) · [Rivals hub]({U('rivals')}) · [Ali in numbers]({U('numbers')}) · [Boxing glossary]({U('glossary')}) · [Quizzes]({U('quizhub')})"
T={}
T['f25']=("Ali vs Brian London (1966): three rounds at Earls Court","BRIAN LONDON","1966","EARLS COURT · KO 3",f"""## Ali vs Brian London, 1966

{box('25')}

### The story
- A world title defence in London, scheduled for 15 rounds.
- Ali, 24, had the advantages of height, weight, reach and youth over the 32-year-old Briton.
- London chased Ali for two rounds but landed little.
- In round 3 Ali pinned London in a corner and threw a fast combination; one punch put him down and the fight was over.
- Years later London said he had boxed not to get hurt, and called that a mistake.

**Discuss:** Was this a mismatch, or did London just freeze?""","Muhammad_Ali_vs._Brian_London")
T['f26']=("Ali vs Karl Mildenberger (1966): the first southpaw challenger","MILDENBERGER","1966","FRANKFURT · TKO 12",f"""## Ali vs Karl Mildenberger, 1966

{box('26')}

### The story
- The first world heavyweight title fight held in Germany, in front of more than 40,000 people.
- Mildenberger, the European champion, was the first southpaw to get a heavyweight title shot.
- It was the first sports event broadcast live in colour by satellite.
- The southpaw style troubled Ali early, but he took control by the middle rounds.
- Ali scored knockdowns in rounds 5, 8 and 10. The referee stopped it in round 12.

**Discuss:** How did southpaws give Ali trouble?""","Muhammad_Ali_vs._Karl_Mildenberger")
T['f33']=("Ali vs Jimmy Ellis (1971): when Dundee worked the other corner","JIMMY ELLIS","1971","HOUSTON · TKO 12",f"""## Ali vs Jimmy Ellis, 1971

{box('33')}

### The story
- Ali's first fight after his loss to Joe Frazier in March 1971.
- Ellis and Ali shared a trainer, Angelo Dundee, who also managed Ellis. Dundee worked Ellis's corner for this one.
- Harry Wiley, who had worked with Sugar Ray Robinson, trained Ali instead.
- Ellis held his own for three rounds. A straight right in round 4 hurt him, and Ali controlled the fight from then on.
- Another right in round 12 wobbled Ellis, and the referee stopped the fight.

**Discuss:** Should Dundee have sat this one out?""","Muhammad_Ali_vs._Jimmy_Ellis")
T['f34']=("Ali vs Buster Mathis (1971): the points win in Houston","BUSTER MATHIS","1971","HOUSTON · UD 12",f"""## Ali vs Buster Mathis, 1971

{box('34')}

### The story
- An NABF title defence at the Astrodome, four months after the Ellis fight.
- Ali controlled the fight from start to finish.
- He put Mathis down twice in round 11 and twice in round 12.
- According to Wikipedia's account, he chose not to go all out for the knockout.

**Discuss:** Was holding back the right call?""","Muhammad_Ali_vs._Buster_Mathis")
T['f40']=("Ali vs Floyd Patterson II (1972): Patterson's last fight","PATTERSON II","1972","MSG · RTD 7",f"""## Ali vs Floyd Patterson II, 1972

{box('40')}

### The story
- A rematch seven years after Ali beat Patterson in 1965. A 1967 rematch had fallen through when Ali was banned from boxing.
- The fight was first set for August 28 and then moved to September 20.
- Ali used his jab to control the distance, while Patterson found some success with a lunging left hook.
- Ali's hooks in round 6 swelled Patterson's left eye, and it was closed by round 7.
- After the ringside doctor checked the eye, referee Arthur Mercante Sr. stopped Patterson coming out for round 8.
- It was Patterson's last professional fight.

**More:** [Ali vs Patterson I (1965)]({U('f22')})""","Muhammad_Ali_vs._Floyd_Patterson_II")
T['f41']=("Ali vs Bob Foster (1972): the light-heavyweight champion steps up","BOB FOSTER","1972","LAKE TAHOE · KO 8",f"""## Ali vs Bob Foster, 1972

{box('41')}

### The story
- Foster was the reigning light-heavyweight champion. Ali weighed 221 lb to Foster's 180.
- The two men had the same height and reach.
- Foster's jab cut Ali near the left eye in round 5. Ali then became much more aggressive.
- Ali knocked Foster down seven times in all, four of them in round 5. The last knockdown ended it in round 8.
- It was one of the first fights refereed by Mills Lane.

*Foster's title: Wikipedia, ["Bob Foster (boxer)"](https://en.wikipedia.org/wiki/Bob_Foster_(boxer)).*

**Discuss:** How would Foster have done against Ali at his own weight?""","Muhammad_Ali_vs._Bob_Foster")
T['f52']=("Ali vs Jean-Pierre Coopman (1976): the title fight in Puerto Rico","COOPMAN","1976","SAN JUAN · KO 5",f"""## Ali vs Jean-Pierre Coopman, 1976

{box('52')}

### The story
- Ali's first fight after the Thrilla in Manila.
- It was shown live on CBS in the United States, to more than 40 million viewers.
- Ali was about 20 lb heavier and had a five-inch reach advantage. He was also recovering from flu.
- A combination ending with a right uppercut put the Belgian down in round 5, and he was counted out at 2:46.
- It was the first world heavyweight title fight held in Puerto Rico.

**Discuss:** Did this kind of fight help or hurt Ali after Manila?""","Muhammad_Ali_vs._Jean-Pierre_Coopman")
T['f53']=("Ali vs Jimmy Young (1976): the decision the crowd booed","JIMMY YOUNG","1976","LANDOVER · UD 15",f"""## Ali vs Jimmy Young, 1976

{box('53')}

### The story
- Ali weighed 230 lb, his heaviest for any fight until his last bout in 1981.
- Young's footwork and defence made him a hard opponent for Ali.
- Young ducked through the ropes several times under pressure. In round 12 the referee counted it as a knockdown.
- All three judges scored for Ali, and the crowd booed the decision.
- According to Wikipedia's figures, Young landed more punches than Ali.

**Discuss:** Did Young deserve the decision?""","Muhammad_Ali_vs._Jimmy_Young")
T['f54']=("Ali vs Richard Dunn (1976): Ali's last stoppage win","RICHARD DUNN","1976","MUNICH · TKO 5",f"""## Ali vs Richard Dunn, 1976

{box('54')}

### The story
- An undisputed title defence against the British and European champion from Bradford.
- Dunn came forward from the start. Ali dropped him with a right in round 3.
- Dunn went down twice more in round 4 and twice in round 5 before the referee stopped it.
- It was the last time Ali stopped an opponent and the last time he scored a knockdown.
- Crowds lined the streets of Bradford to welcome Dunn home.

*Dunn's titles: Wikipedia, ["Richard Dunn (boxer)"](https://en.wikipedia.org/wiki/Richard_Dunn_(boxer)).*

**Discuss:** Should Dunn's corner have pulled him out sooner?""","Muhammad_Ali_vs._Richard_Dunn")
T['f56']=("Ali vs Alfredo Evangelista (1977): 15 hard rounds","EVANGELISTA","1977","LANDOVER · UD 15",f"""## Ali vs Alfredo Evangelista, 1977

{box('56')}

### The story
- Ali's first fight since Norton III, more than seven months earlier.
- Evangelista was young and inexperienced, but ranked in the top 10 by the WBA and WBC.
- Ali used rope-a-dope and his jab. Evangelista landed his left hook and stunned Ali in rounds 6 and 8.
- Ali won a unanimous decision: 71–65, 72–64 and 72–64.
- Commentator Howard Cosell later called it one of the worst fights he had covered.

**Discuss:** Was this a sign of decline?""","Muhammad_Ali_vs._Alfredo_Evangelista")
if __name__=="__main__":
    for k,(title,nm,yr,nick,raw,page) in T.items():
        if log().get(k,{}).get('url'): print('skip',k); continue
        topic(k,title,tile(k,nm,yr,nick)+raw+src(page)+more(),5); print(k,U(k))
