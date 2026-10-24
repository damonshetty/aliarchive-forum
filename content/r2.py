from aa_post import *
RIV=f"""## Rivals: the men Ali fought more than once

Ali met nine opponents more than once. Two rivalries went to three fights. All dates and results are from our [complete record]({U('record')}).

### Joe Frazier: the trilogy (Ali 2–1)
| | Date | Venue | Result |
|---|---|---|---|
| I | 8 Mar 1971 | Madison Square Garden, New York | [Frazier won, unanimous decision, 15 rounds]({U('f32')}). Ali's first professional loss; floored in round 15 |
| II | 28 Jan 1974 | Madison Square Garden, New York | [Ali won, unanimous decision, 12 rounds]({U('f46')}). Non-title |
| III | 1 Oct 1975 | Philippine Coliseum, Quezon City | [Ali won, Frazier retired after 14 rounds]({U('f51')}). The Thrilla in Manila |

### Ken Norton: the trilogy (Ali 2–1)
| | Date | Venue | Result |
|---|---|---|---|
| I | 31 Mar 1973 | Sports Arena, San Diego | [Norton won, split decision, 12 rounds]({U('f43,44')}). Ali's jaw was broken |
| II | 10 Sep 1973 | The Forum, Inglewood | [Ali won, split decision, 12 rounds]({U('f43,44')}) |
| III | 28 Sep 1976 | Yankee Stadium, New York | [Ali won, unanimous decision, 15 rounds]({U('f55')}). Still argued about |

### Two-fight series
| Opponent | Fights | Topics |
|---|---|---|
| Sonny Liston | 1964 RTD 6, 1965 KO 1 | [I]({U('f20')}) · [II: the phantom punch]({U('f21')}) |
| Leon Spinks | 1978 lost SD 15, 1978 won UD 15 | [Both fights]({U('f58,59')}) |
| Henry Cooper | 1963 TKO 5, 1966 TKO 6 | [I]({U('f19')}) · [II]({U('f24')}) |
| Floyd Patterson | 1965 TKO 12, 1972 RTD 7 | [I]({U('f22')}) |
| George Chuvalo | 1966 UD 15, 1972 UD 12 | – |
| Jerry Quarry | 1970 RTD 3, 1972 TKO 7 | [I: the comeback]({U('f30')}) |
| Joe Bugner | 1973 UD 12, 1975 UD 15 | – |

Ali avenged every loss he had a rematch for: Frazier, Norton and Spinks.

**Debate:** Which rival brought out the best in Ali, Frazier or Norton? Vote in [the greatest win poll]({{POLL}}) or reply below.

**More:** [Fight Record Explorer]({U('explorer')}) (search an opponent's name to see every meeting) · [Famous fights hub]({U('hub')})"""
POLL=f"""## Poll: what was Ali's greatest win?

Pick one. You can change your vote later. Each fight links to its own topic so you can read up first.

[poll type=regular results=always public=false chartType=bar name=greatest]
# Ali's greatest win?
* Clay vs Sonny Liston I (1964)
* Ali vs Cleveland Williams (1966)
* Ali vs Joe Frazier II (1974)
* Rumble in the Jungle: Ali vs George Foreman (1974)
* Thrilla in Manila: Ali vs Joe Frazier III (1975)
* Ali vs Ken Norton III (1976)
* Ali vs Leon Spinks II (1978)
[/poll]

[poll type=regular results=always public=false chartType=bar name=era]
# Which Ali was the best fighter?
* Cassius Clay, 1960–1964
* Prime Ali, 1964–1967
* Comeback Ali, 1970–1974
* Champion again, 1974–1978
[/poll]

Read up: [Liston I]({U('f20')}) · [Cleveland Williams]({U('f27')}) · [Frazier II]({U('f46')}) · [Foreman]({U('f47')}) · [Frazier III]({U('f51')}) · [Norton III]({U('f55')}) · [Spinks]({U('f58,59')}) · [Rivals hub]({{RIV}})

**Tell us why you voted the way you did.**"""
GL=f"""## Boxing glossary for Ali fans

Plain-English meanings of the terms you'll see in our [record]({U('record')}), [explorer]({U('explorer')}) and fight topics.

**Result codes**
- **KO (knockout):** the fighter is knocked down and can't get up before the referee's count of ten.
- **TKO (technical knockout):** the referee (or sometimes the ringside doctor) stops the fight because a fighter can't continue safely.
- **RTD (retired):** a fighter or his corner ends the fight between rounds. Liston I, Quarry I and the Thrilla in Manila all ended this way.
- **UD / SD / MD:** unanimous, split or majority decision. The fight goes the distance and the judges' scorecards decide it.
- **Rd 6/15:** the fight ended in round 6 of a scheduled 15.

**Titles and bodies**
- **WBA, WBC:** the World Boxing Association and World Boxing Council, the two main sanctioning bodies in Ali's era.
- ***The Ring*:** the magazine's championship, given to the recognised \"man who beat the man\".
- **NABF:** the North American Boxing Federation, a regional title Ali held during his comeback.
- **NYSAC:** the New York State Athletic Commission, which also recognised world champions in the 1960s.
- **Lineal champion:** the fighter who beat the reigning champion, in an unbroken line.
- **Stripped:** a title taken away by a governing body rather than lost in the ring, as happened to Ali in 1967 ([The Exile]({U('exile')})).

**Styles and tactics**
- **Jab:** a fast, straight punch with the lead hand. Ali's was the base of his whole style.
- **Footwork / dancing:** moving around the ring on the toes to control distance.
- **Ali shuffle:** his quick back-and-forth foot movement used to distract opponents.
- **Rope-a-dope:** leaning on the ropes and covering up to let an opponent punch himself tired. Ali's name for his plan against Foreman in [Kinshasa]({U('f47')}).
- **Left hook:** a short, curved punch with the lead hand. Frazier's best punch, which put Ali down in [1971]({U('f32')}).
- **Counter-punch:** hitting back as, or just after, the opponent throws.
- **Southpaw / orthodox:** left-handed / right-handed stance. Ali boxed orthodox.

**Missing a term? Reply below and we'll add it.**"""
r=topic('rivals','Rivals: Frazier, Norton and every man Ali fought twice','{RIV}',7)
p=topic('poll_greatest',"Poll: what was Ali's greatest win?",POLL.replace('{RIV}',r['url']),11)
edit('rivals',RIV.replace('{POLL}',p['url']))
topic('glossary','Boxing glossary for Ali fans: KO, RTD, rope-a-dope and more',GL,5)
