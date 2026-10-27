from r8 import tile
from aa_post import *
REC=U('record'); QH=U('quizhub')
SRC=f"\n\n**Sources:** every fight fact comes from our [complete record]({REC}) (built from Wikipedia and cross-checked with [BoxRec](https://boxrec.com/en/box-pro/180))."
PRIV="\n\n*Your streak and best score are saved only in this browser. Nothing is sent anywhere. Sound is off unless you turn it on.*"
G={}
G['game_fotd']=("Ali Fight of the Day: a daily guess-the-opponent puzzle","FIGHT OF THE DAY","1964","DAILY PUZZLE · GUESS THE OPPONENT",
"A new fight from Ali's 61 professional bouts every day (UK time), the same for everyone. Guess the opponent from the clues, keep your streak going and share your grid.\n\n[wrap=aa-game id=fotd]\nLoading the puzzle…\n[/wrap]\n\n**Post your grid below** (use the Copy result button). No spoilers in the first line, please!"+SRC)
G['game_hilo']=("Higher or Lower: which Ali fight came first?","HIGHER OR LOWER","1974","WHICH CAME FIRST · MORE ROUNDS",
"Two of Ali's fights side by side. Which came first, or which went more rounds? How long a run can you build?\n\n[wrap=aa-game id=hilo]\nLoading the game…\n[/wrap]\n\n**Post your best run below.**"+SRC)
G['game_who']=("Who said it? Real Ali quotes vs misattributed lines","WHO SAID IT?","1967","REAL ALI OR MISATTRIBUTED",
"Lots of lines get credited to Muhammad Ali. Some he really said; others belong to someone else. Can you tell which?\n\n[wrap=aa-game id=who]\nLoading the game…\n[/wrap]\n\n**Sources:** only short lines from our quote research are used, each with a source link. Lines we class as disputed are left out. For the full story, see [Did Ali really say that?](/t/41) and the Quotes category.")
if __name__=="__main__":
  for k,(t,nm,yr,nick,raw) in G.items():
    if log().get(k,{}).get('url'): continue
    topic(k,t,tile(k,nm,yr,nick)+raw+PRIV+f"\n\n**More games:** [Games hub](/t/0) · [Quizzes]({QH})",11)
  links=" · ".join(f"[{G[k][0].split(':')[0]}]({U(k)})" for k in G)
  hub=f"""Play Ali Archive's games. They're free, work on your phone and need no account.

| Game | What you do |
|---|---|
| :calendar: **[Ali Fight of the Day]({U('game_fotd')})** | A new daily puzzle. Guess the opponent from clues and keep a streak. |
| :arrow_up_down: **[Higher or Lower]({U('game_hilo')})** | Which fight came first, or which went more rounds? Build a run. |
| :speech_balloon: **[Who said it?]({U('game_who')})** | Real Ali quotes versus lines that are misattributed to him. |

Prefer straight questions? Try the **[Quizzes]({QH})**: 10, 20 and 30 questions.

Your streaks and best scores stay in your browser. Nothing is sent anywhere, and sound is off by default.

**Got an idea for a game?** Reply below."""
  if not log().get('gameshub',{}).get('url'): topic('gameshub',"Games: daily Ali puzzle, Higher or Lower and Who said it?",tile('gameshub','GAMES','1960','DAILY PUZZLE · HIGHER OR LOWER · QUOTES')+hub,11)
  for k,(t,nm,yr,nick,raw) in G.items():
    edit(k,S.get(f"{B}/posts/{log()[k]['post']}.json").json()['raw'].replace(FOOT,'').replace('/t/0',U('gameshub').split('sslip.io')[1])); hide_revs(k)
  print({k:U(k) for k in list(G)+['gameshub']})
