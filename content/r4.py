import csv
from aa_post import *
R={x['no']:x for x in csv.DictReader(open('ali-fight-record.csv'))}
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
def more(): return f"\n\n**Explore more:** [Fight Record Explorer]({U('explorer')}) · [Rivals hub]({U('rivals')}) · [Ali in numbers]({U('numbers')}) · [Boxing glossary]({U('glossary')})"
T={}
T['f18']=("Clay vs Doug Jones (1963): the close call at the Garden",f"""## Clay vs Doug Jones, 1963

{box('18')}

### The story
- A ten-round heavyweight **title eliminator** at Madison Square Garden. Clay was ranked second and Jones third.
- Clay was a 3–1 favourite and predicted a fourth-round knockout. When it didn't happen he was booed at the end of round 4.
- Jones, the more experienced man, countered well and upset Clay's timing. Neither man was knocked down.
- Clay won a close but unanimous decision. *The Ring* named it **1963 Fight of the Year**.
- It was the Garden's first boxing sell-out in 13 years.

**Discuss:** Did Jones deserve the decision?"""+src("Muhammad_Ali_vs._Doug_Jones"))
T['f23']=("Ali vs George Chuvalo I (1966): 15 rounds in Toronto",f"""## Ali vs George Chuvalo I, 1966

{box('23')}

### The story
- Ali was meant to fight WBA champion Ernie Terrell in Chicago that night. After Ali's remarks about the Vietnam War and his refusal to apologise to the Illinois commission, the bout was declared illegal and moved.
- Canadian champion **George Chuvalo** took the fight in Toronto at **17 days' notice**.
- Ali won a unanimous decision; the Associated Press scored it 13–2. Chuvalo, famous for his chin, was never knocked down.
- They met again in Vancouver in 1972, Ali winning on points over 12 rounds.
- The fight is the subject of the 2003 documentary *The Last Round: Chuvalo vs. Ali*.

**More:** [The Exile]({U('exile')}) explains what the draft row led to a year later."""+src("Muhammad_Ali_vs._George_Chuvalo"))
T['f29']=("Ali vs Zora Folley (1967): the last fight before exile",f"""## Ali vs Zora Folley, 1967

{box('29')}

### The story
- The first world heavyweight title fight at Madison Square Garden since Ezzard Charles vs Lee Oma in January 1951.
- Ali knocked Folley out in the seventh round.
- Five weeks later, on 28 April 1967, Ali refused induction into the US Army and was stripped of his title. He didn't fight again for three and a half years. Read [The Exile]({U('exile')}).

**More:** [Ali vs Terrell]({U('f28')}), the fight before · [The comeback vs Quarry]({U('f30')}), the fight after"""+src("Muhammad_Ali_vs._Zora_Folley"))
T['f42,50']=("Ali vs Joe Bugner I & II (1973, 1975): Las Vegas and Kuala Lumpur",f"""## Ali vs Joe Bugner I and II

### Fight I: Las Vegas, 1973
{box('42')}

- Ali was an 8–1 favourite and predicted a seventh-round stoppage.
- He wore a jewelled robe reading **"People's Choice"**, a gift from Elvis Presley.
- Bugner was cut over the left eye in round 1 but went the full 12. Neither man was knocked down.
- It was Ali's last fight before [his first meeting with Ken Norton]({U('f43,44')}).

### Fight II: Kuala Lumpur, 1975
{box('50')}

- Ali's third title defence since regaining the crown in [Kinshasa]({U('f47')}).
- Still the only world heavyweight title fight held in Malaysia.
- Bugner again lasted the distance without being knocked down; Ali won clearly on points.
- **Date note:** often given as 30 June 1975 because it was the morning of 1 July in Malaysia.
- His next fight was the [Thrilla in Manila]({U('f51')}).

**Discuss:** Was British fans' frustration with Bugner fair?"""+src("Muhammad_Ali_vs._Joe_Bugner"))
T['f48']=("Ali vs Wepner (1975): widely credited with inspiring Rocky",f"""## Ali vs Chuck Wepner, 1975

{box('48')}

### The story
- Ali's first defence after [the Rumble in the Jungle]({U('f47')}). Wepner, 36, from Bayonne, New Jersey, was a 10–1 underdog nicknamed "The Bayonne Bleeder".
- Ali controlled most of the fight, and complained about Wepner's rabbit punches.
- **Round 9:** Wepner was credited with a knockdown, the fourth and last official knockdown of Ali's pro career. Ali said Wepner had stepped on his foot; film supports him.
- Ali stopped Wepner with 19 seconds left in the 15th round.
- The fight is widely credited with inspiring Sylvester Stallone's 1976 film *Rocky*.
- Ali donated 50 cents from each closed-circuit ticket to drought relief in the Sahel region of West Africa."""+src("Muhammad_Ali_vs._Chuck_Wepner"))
T['f49']=("Ali vs Ron Lyle (1975): behind on the cards, then round 11",f"""## Ali vs Ron Lyle, 1975

{box('49')}

### The story
- Shown live in prime time on ABC with Howard Cosell commentating.
- At 224½ lb, Ali was the heaviest he had been in his career so far.
- He predicted a knockout in round 8 but couldn't deliver it, and spent long spells on the ropes.
- **Ali was behind on two of the three scorecards** going into round 11.
- Early in the 11th he stunned Lyle with a right hand and the referee, Ferd Hernandez, stopped it at 1:08. Lyle's corner protested.

**Discuss:** Was it stopped too early?"""+src("Muhammad_Ali_vs._Ron_Lyle"))
T['f57']=("Ali vs Earnie Shavers (1977): survival and a last-round rally",f"""## Ali vs Earnie Shavers, 1977

{box('57')}

### The story
- Ali's 10th title defence since regaining the championship. He weighed 225 lb, about 15 lb more than Shavers.
- Ali was badly hurt in round 2, but acted as if he was pretending, and Shavers didn't press for the knockout.
- Shavers hurt Ali again in rounds 13 and 14. In the 15th Ali rallied and had Shavers staggering against the ropes at the final bell.
- Ali won a unanimous decision. Many experts rate it one of the best performances of his late career.
- Shavers was paid about a tenth of Ali's purse, but his $300,000 was more than he'd earned in his whole career before.

**More:** next came [Leon Spinks]({U('f58,59')})"""+src("Muhammad_Ali_vs._Earnie_Shavers"))
for k,(title,raw) in T.items(): topic(k,title,raw+more(),5)
