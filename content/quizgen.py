import csv,random,json
random.seed(1942)
R=list(csv.DictReader(open('ali-fight-record.csv')))
yr=lambda x:x['date'][-4:]
MN={'KO':'Knockout (KO)','TKO':'Technical knockout (TKO)','RTD':'Retired in the corner (RTD)','UD':'Unanimous decision','SD':'Split decision'}
def opts(correct,pool):
    pool=[p for p in dict.fromkeys(pool) if p!=correct]; o=random.sample(pool,3)+[correct]; random.shuffle(o); return o,o.index(correct)
def q_opp(x,rows):
    o,a=opts(x['opponent'],[r['opponent'] for r in rows]); return {"q":f"Who did Ali fight on {x['date']} at {x['venue']}, {x['city']}?","o":o,"a":a,"e":f"{x['opponent']}: Ali {'won' if x['result']=='W' else 'lost'} by {x['method']} (fight no. {x['no']})."}
def q_meth(x,rows):
    o,a=opts(MN[x['method']],list(MN.values())); return {"q":f"How did Ali's {yr(x)} fight against {x['opponent']} end?" if sum(r['opponent']==x['opponent'] for r in R)==1 else f"How did Ali's {x['date']} fight against {x['opponent']} end?","o":o,"a":a,"e":f"{'Ali won' if x['result']=='W' else 'Ali lost'}, {x['method']} in round {x['round'].split('/')[0]}."}
def q_city(x,rows):
    o,a=opts(x['city'],[r['city'] for r in R]); return {"q":f"Where did Ali fight {x['opponent']} on {x['date']}?","o":o,"a":a,"e":f"{x['venue']}, {x['city']}, {x['country']}."}
def q_year(x,rows):
    y=int(yr(x)); c=str(y); pool=[str(y+d) for d in(-3,-2,-1,1,2,3) if 1960<=y+d<=1981]
    o=sorted(random.sample(pool,3)+[c]); a=o.index(c); nm=x['nickname'] or f"{x['fighting_as'].split()[-1]} vs {x['opponent']}"; return {"q":f"In which year did '{nm}' take place?","o":o,"a":a,"e":f"{x['date']}, {x['city']}."}
def q_rec(x,rows):
    w,l=map(int,x['record_after'].split('-')); c=x['record_after']; pool=[f"{w+d}-{l}" for d in(-2,-1,1,2)]+[f"{w}-{l+1}"] if l==0 else [f"{w+d}-{l}" for d in(-2,-1,1,2)]+[f"{w}-{l-1}",f"{w}-{l+1}"]
    o,a=opts(c,pool); return {"q":f"What was Ali's professional record straight after the {x['date']} fight against {x['opponent']}?","o":o,"a":a,"e":f"{c} after fight no. {x['no']}."}
T=[q_opp,q_meth,q_city,q_year,q_rec]
def gen(rows,n,used):
    out=[]; rs=rows[:]; random.shuffle(rs); i=0
    while len(out)<n:
        x=rs[i%len(rs)]; f=T[(i//len(rs)+i)%len(T)]; i+=1
        if f==q_year and not x['nickname'] and i%2: continue
        k=(x['no'],f.__name__)
        if k in used: continue
        used.add(k); q=f(x,rows); q["s"]="record"; out.append(q)
    return out
def H(q,o,a,e,s):
    o=o[:]
    if not all(x.replace('–','').isdigit() for x in o) and not o[0].endswith('times') and not o[0]=='Once': random.shuffle(o)
    return {"q":q,"o":o,"a":o.index(a),"e":e,"s":s}
REC="record"
hand={
"beginner":[
H("In which city was Cassius Clay born?",["Chicago","Louisville","Miami","Philadelphia"],"Louisville","Louisville, Kentucky, 1942.","onthisday"),
H("Which Olympic Games did Clay win gold at?",["Melbourne 1956","Rome 1960","Tokyo 1964","Mexico City 1968"],"Rome 1960","Light heavyweight gold, Rome 1960.","olympics1960"),
H("How many professional fights did Ali have?",["51","56","61","66"],"61","61 fights, 1960–1981.","numbers"),
H("How many professional fights did Ali lose?",["2","3","5","7"],"5","Frazier, Norton, Spinks, Holmes and Berbick.","numbers"),
H("Who did Ali beat in the 'Rumble in the Jungle'?",["Joe Frazier","George Foreman","Ken Norton","Sonny Liston"],"George Foreman","Kinshasa, Zaire, 1974.","f47"),
H("Where was the 'Thrilla in Manila' held?",["Manila's Rizal Stadium","Philippine Coliseum, Quezon City","Araneta Arena, Cebu","Madison Square Garden"],"Philippine Coliseum, Quezon City","The Philippine Coliseum, Quezon City, 1 October 1975.","f51"),
H("Who gave Ali his first professional defeat?",["Ken Norton","Joe Frazier","Leon Spinks","Larry Holmes"],"Joe Frazier","Fight of the Century, 8 March 1971.","f32"),
H("How many times did Ali win the world heavyweight title?",["Once","Twice","Three times","Four times"],"Three times","Liston 1964, Foreman 1974, Spinks 1978.","numbers"),
H("What was Ali's tactic of leaning on the ropes to tire Foreman called?",["The Ali shuffle","Rope-a-dope","The phantom punch","Float and sting"],"Rope-a-dope","See the glossary.","glossary"),
H("Who was Ali's last professional opponent, in 1981?",["Larry Holmes","Trevor Berbick","Leon Spinks","Earnie Shavers"],"Trevor Berbick","Nassau, Bahamas, 11 Dec 1981.","f61")],
"clay":[
H("Who did Clay beat in the 1960 Olympic final?",["Tony Madigan","Gennady Shatkov","Zbigniew Pietrzykowski","Yvon Becaus"],"Zbigniew Pietrzykowski","Won 5–0 on 5 Sep 1960.","olympics1960"),
H("In which weight class did Clay win Olympic gold?",["Middleweight","Light heavyweight","Heavyweight","Super heavyweight"],"Light heavyweight","Up to 81 kg.","olympics1960"),
H("Who was Clay's first professional opponent?",["Herb Siler","Tunney Hunsaker","Tony Esperti","Jim Robinson"],"Tunney Hunsaker","29 Oct 1960, Louisville.","record"),
H("Which 1963 Clay fight did The Ring name Fight of the Year?",["Henry Cooper","Doug Jones","Archie Moore","Charlie Powell"],"Doug Jones","Madison Square Garden, 13 Mar 1963.","f18"),
H("Which British heavyweight floored Clay at Wembley in 1963?",["Brian London","Joe Bugner","Henry Cooper","Richard Dunn"],"Henry Cooper","Knocked down at the end of round 4.","f19"),
H("How many professional fights did Ali have as Cassius Clay?",["15","20","25","29"],"20","All 20 were wins.","numbers")],
"seventies":[
H("In which city did Ali make his 1970 comeback against Jerry Quarry?",["New York","Atlanta","Houston","Las Vegas"],"Atlanta","26 Oct 1970.","f30"),
H("In 1971 the US Supreme Court overturned Ali's conviction by what vote?",["5–4","6–3","7–1","8–0"],"8–0","Clay v. United States, 28 June 1971.","exile"),
H("Which opponent broke Ali's jaw in 1973?",["Joe Bugner","Ken Norton","Joe Frazier","Jimmy Ellis"],"Ken Norton","San Diego, 31 Mar 1973.","f43,44"),
H("In which round was Chuck Wepner credited with knocking Ali down?",["Round 3","Round 9","Round 12","Round 15"],"Round 9","Ali said Wepner stepped on his foot.","f48"),
H("Which country hosted Ali vs Bugner II, its only world heavyweight title fight?",["Indonesia","Malaysia","Japan","Philippines"],"Malaysia","Kuala Lumpur, 1975.","f42,50"),
H("Ali was behind on two scorecards before stopping which opponent in round 11?",["Ron Lyle","Earnie Shavers","Jimmy Young","Chuck Wepner"],"Ron Lyle","Las Vegas, 16 May 1975.","f49"),
H("Which film is the Ali vs Wepner fight widely credited with inspiring?",["Raging Bull","Rocky","The Champ","Fat City"],"Rocky","Sylvester Stallone's 1976 film.","f48")],
"rivals":[
H("How many times did Ali fight Joe Frazier?",["Twice","Three times","Four times","Once"],"Three times","1971, 1974, 1975: Ali won 2–1.","rivals"),
H("Where was the third Ali–Norton fight held?",["Madison Square Garden","Yankee Stadium","The Forum","Caesars Palace"],"Yankee Stadium","28 Sep 1976.","f55"),
H("How many different opponents did Ali fight more than once?",["5","7","9","11"],"9","Frazier, Norton, Liston, Spinks, Cooper, Patterson, Chuvalo, Quarry, Bugner.","rivals"),
H("The Liston rematch ended with what nickname for the winning punch?",["The anchor punch","The phantom punch","The Louisville lightning","The ghost hook"],"The phantom punch","Lewiston, Maine, 1965.","f21"),
H("Which loss did Ali NOT get a rematch to avenge?",["Joe Frazier","Ken Norton","Leon Spinks","Larry Holmes"],"Larry Holmes","Ali avenged Frazier, Norton and Spinks.","rivals")],
"expert":[
H("What does RTD stand for on a fight record?",["Ruled technical draw","Retired","Referee terminated decision","Round-ten decision"],"Retired","The fighter or corner ended it between rounds.","glossary"),
H("On what date did Ali refuse induction in Houston?",["28 April 1967","22 March 1967","20 June 1967","4 June 1967"],"28 April 1967","Stripped of his title the same day.","exile"),
H("Which athletic commission first granted Ali a licence in 1970?",["Nevada","City of Atlanta","New York State","Texas"],"City of Atlanta","11 Aug 1970.","exile"),
H("How much more did Ali weigh than Shavers in 1977, roughly?",["5 lb","15 lb","25 lb","35 lb"],"15 lb","Ali 225 lb.","f57"),
H("At how many days' notice did Chuvalo take the 1966 Toronto fight?",["7","10","17","30"],"17","After the Terrell fight was declared illegal in Illinois.","f23"),
H("Whose gift was Ali's 'People's Choice' robe against Bugner in 1973?",["Frank Sinatra","Elvis Presley","James Brown","Sam Cooke"],"Elvis Presley","Las Vegas, 14 Feb 1973.","f42,50")]}
used=set()
rows_clay=[x for x in R if x['fighting_as']=='Cassius Clay']
rows_70=[x for x in R if '1970'<=yr(x)<='1979']
opp2={o for o in [x['opponent'] for x in R] if sum(r['opponent']==o for r in R)>1}
rows_riv=[x for x in R if x['opponent'] in opp2]
Q={"beginner":hand["beginner"],
"clay":hand["clay"]+gen(rows_clay,4,used),
"seventies":hand["seventies"]+gen(rows_70,13,used),
"rivals":hand["rivals"]+gen(rows_riv,15,used),
"expert":hand["expert"]+gen(R,24,used)}
for k in Q: random.shuffle(Q[k]); print(k,len(Q[k]))
json.dump(Q,open('quizzes.json','w'),indent=1,ensure_ascii=False)
