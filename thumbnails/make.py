import json,requests,io
from PIL import Image,ImageDraw,ImageFont
F='/usr/share/fonts/truetype/sand-box/google/Oswald/Oswald-VariableFont_wght.ttf'
def font(s,w='Bold'):
    f=ImageFont.truetype(F,s)
    try:f.set_variation_by_name(w)
    except Exception:pass
    return f
tiles={22:("ALL 61 FIGHTS","1960–1981","THE COMPLETE RECORD"),23:("MOORE '62","1962","THE OLD MONGOOSE"),24:("COOPER '63","1963","ENRY'S 'AMMER"),
25:("LISTON '64","1964","I SHOOK UP THE WORLD"),26:("LISTON '65","1965","THE PHANTOM PUNCH"),27:("PATTERSON '65","1965","THE RABBIT HUNT"),
30:("QUARRY '70","1970","THE COMEBACK"),31:("FRAZIER '71","1971","FIGHT OF THE CENTURY"),32:("NORTON '73","1973","THE BROKEN JAW"),
33:("FRAZIER '74","1974","SUPER FIGHT II"),34:("FOREMAN '74","1974","RUMBLE IN THE JUNGLE"),36:("NORTON '76","1976","YANKEE STADIUM"),
37:("SPINKS '78","1978","THIRD TITLE"),38:("HOLMES '80","1980","THE LAST HURRAH"),39:("BERBICK '81","1981","DRAMA IN BAHAMA"),
40:("THE GREATEST FIGHTS","1960–1981","THE FAMOUS FIGHTS HUB"),48:("WILLIAMS '66","1966","THE CAT"),49:("BONAVENA '70","1970","THE COMEBACK")}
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
H={'User-Agent':'AliArchiveFanForum/1.0 (https://aliarchive.org; damon@aliarchive.org) python-requests'}
P='https://commons.wikimedia.org/wiki/Special:FilePath/';photos={29:P+'Muhammad_Ali_NYWTS.jpg?width=1200',28:P+'Muhammad_Ali_1966.jpg?width=1200',35:P+'Muhammad_Ali_1975_(cropped).jpg?width=1200'}
for tid,u in photos.items():
    im=Image.open(io.BytesIO(requests.get(u,headers=H).content)).convert('RGB');w,h=im.size
    t=3/2
    if w/h>t: nw=int(h*t);im=im.crop(((w-nw)//2,0,(w-nw)//2+nw,h))
    else: nh=int(w/t);im=im.crop((0,int((h-nh)*0.25),w,int((h-nh)*0.25)+nh))
    im.resize((600,400),Image.LANCZOS).save(f'photo-{tid}.jpg',quality=80,optimize=True,progressive=True)
