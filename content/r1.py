import csv,collections
from aa_post import *
r=list(csv.DictReader(open('ali-fight-record.csv')))
W=[x for x in r if x['result']=='W']; ins=[x for x in W if x['method'] in('KO','TKO','RTD')]
world=[x for x in r if any(t in x['titles_at_stake'] for t in('WBA','WBC','The Ring'))]
ww=[x for x in world if x['result']=='W']
countries=sorted(set(x['country'] for x in r)); m=collections.Counter(x['method'] for x in W)
yrs=collections.Counter(x['date'][-4:] for x in r).most_common(1)[0]
cities=collections.Counter(x['city'] for x in r).most_common(3)
EXP=f"""## Fight Record Explorer

Filter all **61 professional fights** by year, result, method or title fight, or search by opponent, city or nickname. The strip of bars is the whole career in order: **gold** is a stoppage win, **grey** a points win, **red** a loss. Opponent names that are links go to that fight's own discussion topic.

[wrap=aa-explorer]
*Loading the explorer… If it doesn't appear, see the [complete record table]({U('record')}).*
[/wrap]

**Key:** KO knockout · TKO technical knockout · RTD retired in the corner · UD unanimous decision · SD split decision.

**Source:** Wikipedia, ["Muhammad Ali's professional record"](https://en.wikipedia.org/wiki/Muhammad_Ali#Professional_boxing_record), cross-checked against [BoxRec](https://boxrec.com/en/proboxer/180). Spotted an error? Post it in Site Feedback.

**More:** [Ali in numbers]({{NUM}}) · [Famous fights hub]({U('hub')}) · [On This Day]({U('onthisday')})"""
NUM=f"""## Ali in numbers

Every number below is counted straight from our [complete professional record]({U('record')}), so you can check them yourself in the [Fight Record Explorer]({{EXP}}).

| | |
|---|---|
| Professional fights | **{len(r)}** (1960–1981) |
| Wins | **{len(W)}** |
| Losses | **{len(r)-len(W)}** (Frazier 1971, Norton 1973, Spinks 1978, Holmes 1980, Berbick 1981) |
| Wins inside the distance (KO, TKO, retirement) | **{len(ins)}**: {m['KO']} KO, {m['TKO']} TKO, {m['RTD']} RTD |
| Wins on points | **{m['UD']+m['SD']}** |
| Fought as Cassius Clay / as Muhammad Ali | **{sum(x['fighting_as']=='Cassius Clay' for x in r)}** / **{sum(x['fighting_as']=='Muhammad Ali' for x in r)}** |
| World heavyweight title fights (WBA, WBC or *The Ring*) | **{len(world)}**, winning **{len(ww)}** |
| Times he won the world heavyweight title | **3** (Liston 1964, Foreman 1974, Spinks 1978) |
| Countries he fought in | **{len(countries)}**: {', '.join(countries)} |
| Busiest year | **{yrs[0]}**, with {yrs[1]} fights |
| Most-used cities | {', '.join(f'{c} ({n})' for c,n in cities)} |
| Opponents he fought three times | Joe Frazier (2–1), Ken Norton (2–1) |
| Losses he avenged in a rematch | Frazier, Norton, Spinks |
| Out of the ring during his exile | 3 years 7 months (22 Mar 1967 to 26 Oct 1970) |

### Talking points
- Only one of his {len(r)-len(W)} defeats came inside the distance: Larry Holmes in 1980, when Ali's corner retired him after 10 rounds.
- He never lost a fight as Cassius Clay: all {sum(x['fighting_as']=='Cassius Clay' for x in r)} were wins.

**Which number surprises you most? Reply below.**

**Sources:** our [record table]({U('record')}), built from Wikipedia's ["Muhammad Ali"](https://en.wikipedia.org/wiki/Muhammad_Ali#Professional_boxing_record) record table. Exile dates: [The Exile]({U('exile')})."""
n=topic('numbers','Ali in Numbers: the career by the stats',NUM.replace('{EXP}','#'),5)
e=topic('explorer','Fight Record Explorer: filter all 61 fights',EXP.replace('{NUM}',n['url']),5)
edit('numbers',NUM.replace('{EXP}',e['url']))
