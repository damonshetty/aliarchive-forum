from r8 import tile
from aa_post import *
HUB='/t/games-daily-ali-puzzle-higher-or-lower-and-who-said-it/102'
SRC="\n\n**Sources:** we only use weights we could verify, fight by fight: 58 of Ali's 61 pro fights. Most come from the infobox of each fight's Wikipedia article. The Foreman weigh-in comes from the [New York Times, 27 October 1974](https://www.nytimes.com/1974/10/27/archives/foreman-hits-220-ali-216-12-at-weighin-foreman-scales-220-ali-216.html). We left out three fights (Jim Robinson 1961, LaMar Clark 1961 and Henry Cooper 1966) because we couldn't verify their weights."
PRIV="\n\n*Scores and streaks are saved only in this browser. Nothing is sent anywhere. Sound is off unless you turn it on.*"
NAV=f"\n\n**More:** [Weigh-In Stories](/t/0) · [Games hub]({HUB}) · [Quizzes]({U('quizhub')})"
G={'game_weigh':("Weigh-In: guess Ali's weight on fight day","GUESS THE WEIGHT","1974","DAILY WEIGH-IN · FREE PLAY",
"Ali's weight moved from about 190 lb as a young fighter to 236 lb by his last fight. Can you read the scale? Pick a weight and watch the needle settle on the real figure.\n\n[wrap=aa-game id=weigh]\nLoading the scale…\n[/wrap]\n\n**Post your grid below.**"+SRC),
'game_heavier':("Who weighed more? Ali vs his opponents at the weigh-in","WHO WEIGHED MORE?","1971","ALI OR HIS OPPONENT",
"Ali gave away weight more often than you might think. Pick who was heavier at the weigh-in.\n\n[wrap=aa-game id=heavier]\nLoading…\n[/wrap]\n\n**Post your best run below.**"+SRC)}
STORIES="""Short, sourced facts about Ali at the scales. Want to test yourself? Play **[Guess the Weight]({w})** or **[Who weighed more?]({h})**.

### Miami, 1964: the wildest weigh-in
- Before he fought Sonny Liston for the title, Cassius Clay turned the weigh-in into chaos. He shouted at Liston and had to be held back by his own team.
- The Miami Beach commission **fined him $2,500** for his behaviour.
- His pulse was recorded at **120 beats a minute**, more than twice its normal rate. A commission doctor warned that the fight could be called off if his blood pressure didn't return to normal.
- On the scales: **Clay 210½ lb, Liston 218 lb**.
*Source: [Sonny Liston vs. Cassius Clay, Wikipedia](https://en.wikipedia.org/wiki/Sonny_Liston_vs._Cassius_Clay)*

### Kinshasa, 1974: a weigh-in in a stadium
- George Foreman weighed **220 lb** and Ali **216½ lb**, so Ali was 3½ lb lighter.
- The New York Times called it the "largest, loudest and latest weigh-in in heavyweight boxing history". It was held late at night at the Stade du 20 Mai.
*Source: [New York Times, 27 Oct 1974](https://www.nytimes.com/1974/10/27/archives/foreman-hits-220-ali-216-12-at-weighin-foreman-scales-220-ali-216.html). Wikipedia's infobox gives Ali as 216 lb; we use the contemporary NYT figure.*

### Heaviest and lightest
- **Heaviest: 236 lb**, for his last fight, against Trevor Berbick in 1981 ([Wikipedia](https://en.wikipedia.org/wiki/Muhammad_Ali_vs._Trevor_Berbick)).
- Before that, his heaviest was **230 lb** against Jimmy Young in 1976 ([Wikipedia](https://en.wikipedia.org/wiki/Muhammad_Ali_vs._Jimmy_Young)).
- **Lightest in our verified list: 188 lb**, against Alex Miteff in 1961 ([Wikipedia](https://en.wikipedia.org/wiki/Cassius_Clay_vs._Alex_Miteff)).
- Against Ron Lyle in 1975, his 224½ lb was the heaviest he had been at that point in his career ([Wikipedia](https://en.wikipedia.org/wiki/Muhammad_Ali_vs._Ron_Lyle)).
- Against Larry Holmes in 1980 he came in at 217½ lb, his lightest since the Foreman fight ([Wikipedia](https://en.wikipedia.org/wiki/Larry_Holmes_vs._Muhammad_Ali)).

### Giving and taking weight
- **Biggest gap:** Ali 221 lb against light-heavyweight champion Bob Foster at 180 lb in 1972, a 41 lb difference ([Wikipedia](https://en.wikipedia.org/wiki/Muhammad_Ali_vs._Bob_Foster)).
- **Heaviest opponent:** Buster Mathis, 256 lb against Ali's 227 lb in 1971 ([Wikipedia](https://en.wikipedia.org/wiki/Muhammad_Ali_vs._Buster_Mathis)).
- In the 58 fights with verified weights, Ali was the heavier man 40 times and the lighter man 18 times.

**Know a weigh-in story with a good source?** Reply below with a link.

*All weights are official weigh-in figures as reported in each source. The full list, with a source for every fight, is behind the games. We don't use photos here because we haven't found weigh-in images that are clearly licensed.*"""
if __name__=="__main__":
  for k,(t,nm,yr,nick,raw) in G.items():
    if not log().get(k,{}).get('url'): topic(k,t,tile(k,nm,yr,nick)+raw+PRIV+NAV,11)
  if not log().get('weighstories',{}).get('url'):
    topic('weighstories',"Weigh-In Stories: Ali at the scales (sourced trivia)",tile('weighstories','WEIGH-IN STORIES','1964','LISTON · FOREMAN · 236 LB')+STORIES.format(w=U('game_weigh'),h=U('game_heavier'))+NAV.replace('[Weigh-In Stories](/t/0) · ',''),6)
  ws=U('weighstories').split('sslip.io')[1]
  for k in G:
    r=S.get(f"{B}/posts/{log()[k]['post']}.json").json()['raw'].replace(FOOT,'')
    if '/t/0)' in r: edit(k,r.replace('/t/0)',ws+')')); hide_revs(k)
  print({k:U(k) for k in list(G)+['weighstories']})
