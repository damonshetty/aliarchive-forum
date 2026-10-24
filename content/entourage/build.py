import json,os,io,time,requests,sys
sys.path.insert(0,'.');from people import P,PHOTO
from PIL import Image,ImageDraw,ImageFont
F='/usr/share/fonts/truetype/sand-box/google/Oswald/Oswald-VariableFont_wght.ttf'
def font(s,w='Bold'):
    f=ImageFont.truetype(F,s)
    try:f.set_variation_by_name(w)
    except Exception:pass
    return f
def tile(name,sub,out):
    W,H=600,400;im=Image.new('RGB',(W,H),(26,26,26));d=ImageDraw.Draw(im)
    d.text((W-20,H+30),"ALI",font=font(260),fill=(36,36,36),anchor='rd')
    d.rectangle([0,0,W,10],fill=(201,162,39));d.rectangle([0,H-10,W,H],fill=(178,34,34))
    s=110
    while font(s).getlength(name)>W-60:s-=4
    d.text((30,150),name,font=font(s),fill=(201,162,39),anchor='ls')
    d.rectangle([30,180,130,186],fill=(178,34,34))
    d.text((30,240),sub,font=font(40,'Medium'),fill=(240,240,240),anchor='ls')
    d.text((30,H-40),"ALI ARCHIVE · THE INNER CIRCLE",font=font(22,'Light'),fill=(150,150,150),anchor='ls')
    im.save(out,quality=82,optimize=True,progressive=True)
UA={'User-Agent':'AliArchiveFanForum/1.0 (https://aliarchive.org; damon@aliarchive.org) python-requests'}
os.makedirs('img',exist_ok=True)
for p in P:
    k=p['k']
    if k in PHOTO:
        im=Image.open(io.BytesIO(requests.get(PHOTO[k][0],headers=UA).content)).convert('RGB');w,h=im.size;t=3/2
        if w/h>t: nw=int(h*t);im=im.crop(((w-nw)//2,0,(w-nw)//2+nw,h))
        else: nh=int(w/t);im=im.crop((0,int((h-nh)*0.2),w,int((h-nh)*0.2)+nh))
        im.resize((600,400),Image.LANCZOS).save(f'img/{k}.jpg',quality=80,optimize=True,progressive=True)
    else: tile(*p['tile'],f'img/{k}.jpg')
tile("INNER CIRCLE","ALI'S ENTOURAGE",'img/hub.jpg')
