import json,requests,io
from PIL import Image,ImageDraw,ImageFont
F='/usr/share/fonts/truetype/sand-box/google/Oswald/Oswald-VariableFont_wght.ttf'
def font(s,w='Bold'):
    f=ImageFont.truetype(F,s)
    try:f.set_variation_by_name(w)
    except Exception:pass
    return f
tiles={73:("JONES '63","1963","FIGHT OF THE YEAR"),74:("CHUVALO '66","1966","17 DAYS' NOTICE"),75:("FOLLEY '67","1967","BEFORE THE EXILE"),
76:("BUGNER '73 & '75","1975","VEGAS · KUALA LUMPUR"),77:("WEPNER '75","1975","THE BAYONNE BLEEDER"),78:("LYLE '75","1975","ROUND 11"),
79:("SHAVERS '77","1977","LAST-ROUND RALLY"),67:("ALI IN NUMBERS","1981","56 WINS · 37 INSIDE THE DISTANCE"),68:("RECORD EXPLORER","1960","FILTER ALL 61 FIGHTS"),
69:("RIVALS","1975","FRAZIER · NORTON · REMATCHES"),70:("THE BIG POLL","1974","WHAT WAS HIS GREATEST WIN?"),71:("GLOSSARY","1964","KO · RTD · ROPE-A-DOPE"),
72:("START HERE","1942","WELCOME TO ALI ARCHIVE"),80:("BADGES","2026","EARN YOUR STRIPES"),81:("THE QUIZ","1960","10 QUESTIONS · NO PEEKING"),
64:("ROME 1960","1960","OLYMPIC GOLD"),65:("THE EXILE","1967","CLAY v. UNITED STATES"),66:("ON THIS DAY","1942","CALENDAR OF KEY DATES")}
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
