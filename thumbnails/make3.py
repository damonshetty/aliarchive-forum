import json,requests,io
from PIL import Image,ImageDraw,ImageFont
F='/usr/share/fonts/truetype/sand-box/google/Oswald/Oswald-VariableFont_wght.ttf'
def font(s,w='Bold'):
    f=ImageFont.truetype(F,s)
    try:f.set_variation_by_name(w)
    except Exception:pass
    return f
tiles={82:("BEGINNER QUIZ","1960","10 QUESTIONS"),83:("THE CLAY YEARS","1962","10 QUESTIONS · 1960–64"),84:("THE 1970s QUIZ","1975","20 QUESTIONS"),
85:("RIVALS QUIZ","1971","20 QUESTIONS · REMATCHES"),86:("ULTIMATE EXPERT","1981","30 QUESTIONS"),87:("QUIZZES","1942","10 · 20 · 30 QUESTIONS")}
for tid,(name,yr,nick) in tiles.items():
    W,H=600,400;im=Image.new('RGB',(W,H),(17,17,17));d=ImageDraw.Draw(im)
    d.rectangle([0,0,W,H],fill=(26,26,26));d.text((W-20,H+30),yr[:4],font=font(260),fill=(36,36,36),anchor='rd')
    d.rectangle([0,0,W,10],fill=(201,162,39));d.rectangle([0,H-10,W,H],fill=(178,34,34))
    s=110
    while font(s).getlength(name)>W-60:s-=4
    d.text((30,150),name,font=font(s),fill=(201,162,39),anchor='ls')
    d.rectangle([30,180,130,186],fill=(178,34,34))
    d.text((30,240),nick,font=font(40,'Medium'),fill=(240,240,240),anchor='ls')
    d.text((30,H-40),"ALI ARCHIVE · FAN FORUM",font=font(22,'Light'),fill=(150,150,150),anchor='ls')
    im.save(f'tile-{tid}.jpg',quality=82,optimize=True,progressive=True)
