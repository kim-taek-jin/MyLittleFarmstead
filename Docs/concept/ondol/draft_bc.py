import math
src=open('Docs/concept/ondol/draft_a.py',encoding='utf-8').read().split('bg=back()')[0]
exec(src)
def soft(m,ramp,edge,hi,snow=False,out=3):
    """매끈한 글자: 두꺼운 테두리, 위에 밝은 줄"""
    w,h=m.size; p=8; im=Image.new('RGBA',(w+p*2,h+p*2)); px=im.load(); on=lambda x,y:0<=x<w and 0<=y<h and m.getpixel((x,y))
    pts=[(x,y) for y in range(h) for x in range(w) if on(x,y)]
    for x,y in pts:
        for dx in range(-out,out+1):
            for dy in range(-out,out+3):
                if dx*dx+min(dy,out)**2<=out*out+2: px[x+dx+p,y+dy+p]=edge+(255,)
    for x,y in pts:
        t=y/h; v=min(.999,t)*(len(ramp)-1); i=int(v); c=ramp[i+1 if (v-i)*16>B[y%4][x%4] else i]
        if not on(x,y-1) : c=hi
        elif not on(x,y+1) or not on(x,y+2): c=tuple(int(k*.8) for k in c)
        px[x+p,y+p]=c+(255,)
    return im
def rounded(m):
    q=m.copy(); w,h=m.size; g=lambda x,y:0<=x<w and 0<=y<h and m.getpixel((x,y))
    for y in range(h):
        for x in range(w):
            if m.getpixel((x,y)):
                for dx,dy in((1,1),(1,-1),(-1,1),(-1,-1)):
                    if not g(x-dx,y) and not g(x,y-dy):
                        for a,b in((0,0),(1,0),(0,1),(2,0),(0,2)):
                            if g(x+dx*a,y+dy*b): q.putpixel((x+dx*a,y+dy*b),0)
    return q
def finish(im,k,name,sub,menu,sx,sy,mx,my,cols,center=False):
    out=im.resize((im.width*k,im.height*k),0).convert('RGB').crop((0,0,1920,1080)); f='Galmuri11.ttf'
    text(out,sub,(sx,sy),48,cols[0],f,'mm' if center else 'lm')
    if center:
        x=mx
        for i,s in enumerate(menu): text(out,s,(x,my),36,cols[1] if i==0 else cols[2],f,'mm'); x+=330
    else:
        for i,s in enumerate(menu): text(out,s,(mx,my+i*66),36,cols[1] if i==0 else cols[2],f)
    out.save(S+name)
M=['시작하기','설정','언어: 한국어','끝내기']; SUB='천천히 따뜻해지는 마을'
def text(im,s,xy,size,col,font,anchor='lm'):          # 어두운 테두리를 둘러 밝은 바탕에서도 읽히게
    d=ImageDraw.Draw(im); d.fontmode='1'; f=ImageFont.truetype(F+font,size)
    for a in (-4,0,4):
        for b in (-4,0,4,7): d.text((xy[0]+a,xy[1]+b),s,font=f,fill=(44,26,24),anchor=anchor)
    d.text(xy,s,font=f,fill=col,anchor=anchor)
def rounded2(m):
    q=rounded(m); q.paste(m.crop((12,0,49,31)),(12,0)); return q
b=ST.key(40).crop((62,72,542,342)).convert('RGBA')
lg=soft(rounded2(korean()),[(255,252,242),(255,240,206),(255,206,110),(244,146,52)],(58,30,24),(255,255,255))
b.alpha_composite(lg,(14,8)); finish(b,4,'ondol_b.png',SUB,M,90,424,124,790,((255,244,214),(255,216,74),(244,242,238)))
R1=ST.art('World/bg_home'); im=Image.new('RGBA',(320,180),(40,26,22,255)); im.alpha_composite(R1,(32,9)); px=im.load()
def person(rel,x,feet):
    s=ST.art(rel); bb=s.getbbox(); im.alpha_composite(s,(int(x-s.width/2),int(feet-bb[3])))
tx=226
for rel,x,f in (('Villagers/theo_sit_3',tx-52,132),('Villagers/rosa_sit_3',tx-19,122),('Villagers/mayor_sit_3',tx+15,122),('Villagers/myeong_sit_3',tx+50,132)): person(rel,x,f)
person('World/home_table',tx-2,141); person('Villagers/mina_sit_3',tx-28,157); person('Player/player_sit',tx+26,157)
for y in range(180):
    for x in range(320):
        d=math.hypot((x-tx)/170,(y-126)/112); v=d+(B[y%4][x%4]/16-.5)*.09
        k=1.06 if v<.40 else .94 if v<.58 else .76 if v<.76 else .56 if v<.94 else .38 if v<1.14 else .25
        r,g,bb,_=px[x,y]; px[x,y]=(min(255,int(r*k*1.03)),min(255,int(g*k)),min(255,int(bb*k*(.92 if k>.8 else 1.05))),255)
lg=soft(rounded2(korean()),[(255,236,170),(250,200,96),(236,146,52),(206,84,34)],(38,18,16),(255,250,220))
im.alpha_composite(lg,(10,12)); finish(im,6,'ondol_c.png',SUB,M,108,672,142,800,((255,230,170),(255,216,74),(236,224,210)))
# 비교판
W3=Image.new('RGB',(1280,1520),(24,22,28)); 
for i,n in enumerate(('ondol_title_ko.png','ondol_b.png','ondol_c.png')): W3.paste(Image.open(S+n).resize((890,500),Image.LANCZOS),(0,i*506))
W3.crop((0,0,890,1512)).save(S+'c.png')
