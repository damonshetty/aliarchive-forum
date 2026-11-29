import json,time,requests
B=__import__("os").environ["ALIARCHIVE_BASE"]
S=requests.Session();S.headers.update({"Api-Key":open("../.apikey").read().strip(),"Api-Username":"aa_admin"})
log=json.load(open("post_log.json"))
U=lambda k:log[k]["url"]
FOOT="\n\n---\n*Ali Archive is an unofficial fan site. It isn't affiliated with Muhammad Ali Enterprises or ABG.*"
def topic(key,title,raw,cat):
    if key in log: return
    r=S.post(B+"/posts.json",data={"title":title,"raw":raw+FOOT,"category":cat})
    assert r.status_code==200,r.text[:300]
    j=r.json();log[key]={"url":f"{B}/t/{j['topic_slug']}/{j['topic_id']}","id":j["topic_id"],"post":j["id"]}
    json.dump(log,open("post_log.json","w"),indent=1)
OLY=f"""## Rome 1960: Cassius Clay wins Olympic gold

At 18, Cassius Clay of Louisville won the **light heavyweight gold medal** (up to 81 kg) at the 1960 Summer Olympics in Rome. The tournament ran from **26 August to 5 September 1960** at the Palazzo dello Sport, with 19 boxers from 19 nations.

### Clay's route to gold
| Round | Date | Opponent | Result |
|---|---|---|---|
| Round of 32 | 26 Aug 1960 | – | Bye |
| Round of 16 | 30 Aug 1960 | Yvon Becaus (Belgium) | Won, referee stopped contest |
| Quarter-final | 1 Sep 1960 | Gennady Shatkov (Soviet Union) | Won 5–0 |
| Semi-final | 3 Sep 1960 | Tony Madigan (Australia) | Won 5–0 |
| **Final** | **5 Sep 1960** | **Zbigniew Pietrzykowski (Poland)** | **Won 5–0** |

**Podium:** Gold – Cassius Clay (USA). Silver – Zbigniew Pietrzykowski (Poland). Bronze – Tony Madigan (Australia) and Giulio Saraudi (Italy). There was no bronze-medal bout, so both losing semi-finalists got bronze.

### Before and after Rome
- Clay started boxing at 12 under Louisville police officer and coach Joe E. Martin, and made his amateur debut in 1954.
- As an amateur he won six Kentucky Golden Gloves titles, two national Golden Gloves titles, two AAU national titles and the US Olympic Trials.
- He turned professional less than two months after Rome, beating Tunney Hunsaker on **29 October 1960** in Louisville. See the [complete professional record]({U('record')}).
- At the **1996 Atlanta Olympics**, where he lit the flame, the IOC gave him a replacement gold medal for the one from 1960.

![Clay's 1960 Olympics USA sweatshirt|500x500]({log['img:ClayOlympicSweatshirt1960 (1).tif']})
*Clay's USA team sweatshirt from the 1960 Games. Photo: R6830, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), via [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:ClayOlympicSweatshirt1960_(1).tif).*

**Discuss:** How much did Rome shape the fighter he became?

**More:** [Famous fights hub]({U('hub')}) · [Photo archive: the 1960s]({U('pg1960s')})

**Sources**
- Wikipedia, ["Boxing at the 1960 Summer Olympics – Men's light heavyweight"](https://en.wikipedia.org/wiki/Boxing_at_the_1960_Summer_Olympics_%E2%80%93_Light_heavyweight): dates, venue, bracket, scores
- Wikipedia, ["Muhammad Ali"](https://en.wikipedia.org/wiki/Muhammad_Ali): amateur career and 1996 replacement medal
"""
EX=f"""## The exile: the draft, the stripped title and *Clay v. United States*

### Timeline
- **1960:** Clay registers for the draft on his 18th birthday. He's classified 1-A in 1962.
- **Early 1966:** the Louisville draft board reclassifies him as 1-A. He says he will refuse to serve and considers himself a conscientious objector.
- **22 March 1967:** he knocks out Zora Folley in New York, his last fight for more than three and a half years. See also [Ali vs Terrell]({U('f28')}), the fight before it.
- **28 April 1967:** at the induction centre in Houston he refuses to step forward when his name is called. He's warned that refusing is a felony carrying up to five years and a $10,000 fine, refuses again and is arrested. **That same day** the New York State Athletic Commission suspends his licence and the WBA strips his title. Other commissions follow.
- **4 June 1967:** leading Black athletes, including Jim Brown, Bill Russell and Kareem Abdul-Jabbar (then Lew Alcindor), meet in Cleveland in support of him. This became known as the Cleveland Summit.
- **20 June 1967:** a Houston jury finds him guilty after 21 minutes. He's sentenced to five years in prison and a $10,000 fine, posts bond and stays free on appeal. His passport is taken, and he's denied a boxing licence in every state.
- **1967–1970:** the US Court of Appeals for the Fifth Circuit upholds the conviction. Ali speaks at colleges across the US.
- **11 August 1970:** the City of Atlanta Athletic Commission grants him a licence, with the case still on appeal. A federal court later forces New York to reinstate his licence.
- **26 October 1970:** [the comeback against Jerry Quarry]({U('f30')}) in Atlanta, followed by [Oscar Bonavena]({U('f31')}) in December.
- **8 March 1971:** [Fight of the Century against Joe Frazier]({U('f32')}), with the case still pending.
- **28 June 1971:** the Supreme Court overturns the conviction.

### *Clay v. United States*, 403 U.S. 698 (1971)
- **Argued:** 19 April 1971. **Decided:** 28 June 1971.
- **Vote:** 8–0, per curiam. Justice Thurgood Marshall didn't take part; he'd been Solicitor General when the case began.
- **Holding:** the Appeal Board gave no reason for refusing Ali conscientious-objector status. The Justice Department had offered three possible grounds, and the Court couldn't tell which one the Board relied on, so the conviction was reversed. The Court didn't rule on whether his beliefs were sincere. Justice Douglas wrote a concurrence, and Justice Harlan concurred in the result.

### The cost
He didn't box from March 1967 until October 1970, when he was aged 25 to 28. Many people see those as his peak years.

**Discuss:** Was it the defining stand of his life? How good would the 1967–70 Ali have been?

**Sources**
- Wikipedia, ["Muhammad Ali"](https://en.wikipedia.org/wiki/Muhammad_Ali), sections on draft resistance and the exile
- Wikipedia, ["Clay v. United States"](https://en.wikipedia.org/wiki/Clay_v._United_States)
- Opinion text: [Cornell LII, 403 U.S. 698](https://www.law.cornell.edu/supremecourt/text/403/698)
- Fight dates: [complete professional record]({U('record')})
"""
topic("olympics1960","Rome 1960: Cassius Clay's Olympic Gold (Light Heavyweight)",OLY,6)
topic("exile","The Exile: Refusing the Draft, the Stripped Title and Clay v. United States",EX,6)
OTD=f"""## On This Day in Muhammad Ali's life

A calendar of key dates, all checked against Wikipedia and our [complete fight record]({U('record')}). Spotted a missing date or a mistake? Reply with a source.

| Date | Year | Event |
|---|---|---|
| 17 Jan | 1942 | Born Cassius Marcellus Clay Jr. in Louisville, Kentucky |
| 6 Feb | 1967 | [Beats Ernie Terrell in Houston ("What's my name?")]({U('f28')}) |
| 15 Feb | 1978 | [Loses the title to Leon Spinks (split decision)]({U('f58,59')}) |
| 25 Feb | 1964 | [Wins the heavyweight title from Sonny Liston in Miami Beach]({U('f20')}) |
| 8 Mar | 1971 | [Fight of the Century: loses to Joe Frazier at Madison Square Garden]({U('f32')}) |
| 22 Mar | 1967 | Knocks out Zora Folley, his last fight before the exile |
| 31 Mar | 1973 | [Loses to Ken Norton in San Diego, breaking his jaw]({U('f43,44')}) |
| 28 Apr | 1967 | [Refuses induction in Houston and is stripped of his title]({U('exile')}) |
| 21 May | 1966 | [Stops Henry Cooper in their London rematch]({U('f24')}) |
| 25 May | 1965 | [Liston II, the "Phantom Punch", in Lewiston, Maine]({U('f21')}) |
| 3 Jun | 2016 | Dies in Scottsdale, Arizona, aged 74 |
| 18 Jun | 1963 | [Beats Henry Cooper at Wembley after being floored]({U('f19')}) |
| 20 Jun | 1967 | [Convicted of refusing induction]({U('exile')}) |
| 28 Jun | 1971 | [Supreme Court overturns his conviction 8–0 (*Clay v. United States*)]({U('exile')}) |
| 19 Jul | 1996 | Lights the Olympic flame in Atlanta |
| 27 Jul | 2012 | Carries the Olympic flag at the London 2012 opening ceremony |
| 11 Aug | 1970 | [Granted a boxing licence in Atlanta]({U('exile')}) |
| 5 Sep | 1960 | [Wins Olympic light-heavyweight gold in Rome]({U('olympics1960')}) |
| 10 Sep | 1973 | [Avenges Norton defeat]({U('f43,44')}) |
| 15 Sep | 1978 | [Regains the title from Leon Spinks, becoming the first man to win the heavyweight title three times]({U('f58,59')}) |
| 28 Sep | 1976 | [Beats Ken Norton for the third time at Yankee Stadium]({U('f55')}) |
| 1 Oct | 1975 | [Thrilla in Manila: Frazier retires after round 14]({U('f51')}) |
| 2 Oct | 1980 | [Loses to Larry Holmes after retiring after round 10]({U('f60')}) |
| 26 Oct | 1970 | [Comeback against Jerry Quarry in Atlanta]({U('f30')}) |
| 29 Oct | 1960 | Pro debut: beats Tunney Hunsaker in Louisville |
| 30 Oct | 1974 | [Rumble in the Jungle: knocks out George Foreman in round 8 to regain the title]({U('f47')}) |
| 14 Nov | 1966 | [Stops Cleveland Williams at the Houston Astrodome]({U('f27')}) |
| 15 Nov | 1962 | [Stops Archie Moore in Los Angeles]({U('f16')}) |
| 22 Nov | 1965 | [Stops Floyd Patterson in Las Vegas]({U('f22')}) |
| 7 Dec | 1970 | [Stops Oscar Bonavena in round 15]({U('f31')}) |
| 11 Dec | 1981 | [Last fight: loses to Trevor Berbick in Nassau]({U('f61')}) |

**More:** [Famous fights hub]({U('hub')}) · [Famous quotes]({U('qhub')})

**Sources**
- Wikipedia, ["Muhammad Ali"](https://en.wikipedia.org/wiki/Muhammad_Ali): birth, death, the draft case, the Olympic honours
- Wikipedia, ["Boxing career of Muhammad Ali"](https://en.wikipedia.org/wiki/Boxing_career_of_Muhammad_Ali): fight dates, also in our [record table]({U('record')})
- Wikipedia, ["Clay v. United States"](https://en.wikipedia.org/wiki/Clay_v._United_States)
"""
topic("onthisday","On This Day: Muhammad Ali Calendar of Key Dates",OTD,10)
for k in ["olympics1960","exile","onthisday"]: print(k,log[k])
