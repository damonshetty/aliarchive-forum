from aa_post import *
import json
Q=json.load(open('quizzes.json'))
META=[("beginner","Beginner","Quiz: Beginner — 10 questions on Muhammad Ali","The essentials: Olympic gold, the big fights, the record. A good place to start."),
("clay","The Clay Years","Quiz: The Clay Years — 10 questions on 1960–1964","Rome 1960, the early pro fights and the road to Liston, when he still fought as Cassius Clay."),
("seventies","The 1970s","Quiz: The 1970s — 20 questions on Ali's comeback decade","The comeback, the Supreme Court, Frazier, Norton, Foreman, Wepner, Lyle and Shavers."),
("rivals","Rivals & Rematches","Quiz: Rivals & Rematches — 20 questions","Frazier, Norton, Liston, Spinks and every man Ali fought more than once."),
("expert","Ultimate Expert","Quiz: Ultimate Expert — 30 questions for the real fans","Dates, venues, records after each fight and the small details. Good luck.")]
urls={}
for k,name,title,blurb in META:
    raw=f"""## {name} quiz ({len(Q[k])} questions)

{blurb} Pick an answer for each question: you'll see straight away if you're right, with a link to the source. Your score and rank appear at the end.

[wrap=aa-quiz id={k}]
*Loading the quiz… If it doesn't appear, refresh the page (JavaScript is needed).*
[/wrap]

**Post your score below** (use the "Copy my score" button) and say which question caught you out.

**More quizzes:** [All quizzes]({{HUB}})

**Sources:** every answer comes from our [complete record]({U('record')}) (built from Wikipedia and cross-checked with [BoxRec](https://boxrec.com/en/box-pro/180)) or the sourced topics each answer links to. Spotted a mistake? Tell us in Site Feedback and earn the Phantom Punch badge."""
    t=topic('quiz_'+k,title,raw.replace('{HUB}','#'),11); urls[k]=(t,raw,name)
HUBR=f"""## Ali Archive quizzes

Test what you know. Each quiz marks you as you go and gives you a score and a rank at the end, from "Back to the gym" to "The Greatest!".

| Quiz | Questions | Level |
|---|---|---|
""" + "\n".join(f"| [{n}]({t['url']}) | {len(Q[k])} | {lv} |" for (k,(t,_,n)),lv in zip(urls.items(),["Easy","Easy–medium","Medium","Medium–hard","Hard"])) + f"""
| [The original quiz: Ali's record]({U('quiz1')}) | 10 | Easy–medium (answers hidden, click to reveal) |

**Tips:** the [Fight Record Explorer]({U('explorer')}), [Ali in numbers]({U('numbers')}) and the [Rivals hub]({U('rivals')}) cover nearly every answer. No peeking!

**Post your best scores below, and suggest a theme for the next quiz.**"""
h=topic('quizhub','Quizzes: test your Muhammad Ali knowledge (10, 20 and 30 questions)',HUBR,11)
for k,(t,raw,n) in urls.items(): edit('quiz_'+k,raw.replace('{HUB}',h['url'])); hide_revs('quiz_'+k)
# link hub from old quiz + start here
for key,anchor in [('quiz1','**Sources:**'),('starthere','### House rules')]:
    p=log()[key]['post']; raw=S.get(f"{B}/posts/{p}.json").json()['raw']
    if 'All quizzes' in raw: continue
    line=f"**More quizzes:** [All quizzes, 10 to 30 questions]({h['url']})\n\n"
    new=raw.replace(anchor,line+anchor,1); print(key,S.put(f"{B}/posts/{p}.json",json={"post":{"raw":new}}).status_code); hide_revs(key)
print(h['url'])
