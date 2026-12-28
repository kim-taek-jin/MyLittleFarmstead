import sys, math; sys.path.insert(0,'Tools/pixelart')
from PIL import Image, ImageDraw, ImageFont
import kvillage as K, store as ST
from pixel import seeded
S='Docs/concept/ondol/'; F='Assets/Resources/Fonts/'
B=ST.BAYER

# ---- 글자: 구들돌을 맞춰 쌓은 모양
def R(d,x0,y0,x1,y1): d.rectangle((x0,y0,x1,y1),fill=1)
def ring(d,cx,cy,rx,ry,t):
    d.ellipse((cx-rx,cy-ry,cx+rx,cy+ry),fill=1); d.ellipse((cx-rx+t,cy-ry+t-1,cx+rx-t,cy+ry-t+1),fill=0)
def korean():
    m=Image.new('1',(134,80)); d=ImageDraw.Draw(m)
    d.ellipse((13,0,47,31),fill=1); d.ellipse((22,8,38,23),fill=0)                       # 온
    R(d,25,30,35,41); R(d,0,40,60,48); R(d,7,54,16,78); R(d,7,70,54,78)
    o=72
    R(d,o+7,0,o+54,7); R(d,o+7,0,o+16,22); R(d,o+7,15,o+54,22)                           # 돌
    R(d,o+25,22,o+35,32); R(d,o,31,o+60,38)
    R(d,o+7,44,o+54,50); R(d,o+45,44,o+54,64); R(d,o+7,58,o+54,64); R(d,o+7,58,o+16,78); R(d,o+7,72,o+54,78)
    return m
def english():
    m=Image.new('1',(200,50)); d=ImageDraw.Draw(m); T=10; H=49
    def O(x): d.rounded_rectangle((x,0,x+35,H),10,fill=1); d.rounded_rectangle((x+T,T-1,x+35-T,H-T+1),4,fill=0)
    def D(x):
        d.rounded_rectangle((x,0,x+35,H),14,fill=1); R(d,x,0,x+14,H); d.rounded_rectangle((x+T,T-1,x+35-T,H-T+1),6,fill=0); d.rectangle((x+T,T-1,x+T+6,H-T+1),fill=0)
    O(0); x=41; R(d,x,0,x+9,H); R(d,x+26,0,x+35,H); d.polygon([(x,0),(x+11,0),(x+35,H),(x+24,H)],fill=1)
    D(82); O(123); R(d,164,0,173,H); R(d,164,H-9,196,H)
    return m
def stones(m,seed):
    w,h=m.size; rnd=seeded(seed); pad=6
    pts=[(gx*13+(6 if gy%2 else 0)+rnd.uniform(-3,3),gy*8+rnd.uniform(-1.5,1.5),rnd.uniform(-.06,.06)) for gy in range(-1,h//8+2) for gx in range(-1,w//13+2)]
    im=Image.new('RGBA',(w+pad*2,h+pad*2)); px=im.load(); on=lambda x,y:0<=x<w and 0<=y<h and m.getpixel((x,y))
    cell={}
    for y in range(h):
        for x in range(w):
            if on(x,y): cell[x,y]=min(range(len(pts)),key=lambda i:((x-pts[i][0])/1.5)**2+(y-pts[i][1])**2)
    ramp=[(120,128,150),(132,132,146),(150,134,130),(184,130,98),(224,132,64),(250,164,66),(255,206,104)]
    for (x,y) in cell:                                    # 어두운 테두리
        for dx in range(-2,3):
            for dy in range(-2,4): px[x+dx+pad,y+dy+pad]=(34,22,28,255)
    for (x,y),c in cell.items():
        t=(y/h)**1.3*.97+pts[c][2]; v=max(0,min(.999,t))*(len(ramp)-1); i=int(v)
        col=ramp[i+1 if (v-i)*16>B[y%4][x%4] else i]
        joint=any(cell.get((x+a,y+b),c)!=c for a,b in((1,0),(0,1)))
        light=cell.get((x,y-1))!=c or cell.get((x-1,y))!=c
        if joint: col=(70,58,68) if t<.45 else (196,62,28) if t<.72 else (255,244,184)          # 틈으로 새는 불빛
        elif light: col=tuple(min(255,int(k*1.13+8)) for k in col)
        px[x+pad,y+pad]=col+(255,)
    for (x,y) in cell:                                    # 위쪽 획에만 눈
        if y<h*.5 and not on(x,y-1):
            n=2+(x*7//5)%2 if y<4 else 1
            for k in range(-1 if y<4 else 0,n):
                if on(x,y+k) or k<0: px[x+pad,y+k+pad]=(250,252,255,255) if k<n-1 else (204,216,236,255)
    return im

# ---- 배경: 눈 온 밤, 불 땐 집 하나
W,H=480,270
def back():
    im=Image.new('RGBA',(W,H)); px=im.load(); rnd=seeded(9); g=196; hx=352
    sky=[(16,20,40),(24,30,56),(38,46,76),(62,68,100)]
    for y in range(g):
        for x in range(W): ST.ladder(px,x,y,y/(g-20),sky)
    for _ in range(90):
        x,y=rnd.randrange(W),rnd.randrange(120); px[x,y]=(150,164,204,255) if rnd.random()<.7 else (232,238,255,255)
    for k,(base,amp,c) in enumerate(((g-46,30,(40,48,76)),(g-22,20,(30,37,60)))):
        for x in range(W):
            top=int(base-amp*(.6*math.sin(x/61+k*2+1)+.3*math.sin(x/23+k)))
            for y in range(top,g): px[x,y]=((92,104,140) if y<top+2 else c)+(255,)
    for y in range(g-12,H):
        for x in range(W):
            n=rnd.random(); px[x,y]=((112,126,164) if n>.97 else (82,94,132) if n<.03 else (96,109,147))+(255,)
    def far(x,y,w,h):
        for yy in range(h):                               # 눈 덮인 지붕
            inset=(h-yy)//2
            for xx in range(-3+inset,w+3-inset): px[x+xx,y+yy]=(150,162,198,255) if yy<2 else (112,124,162,255)
        for yy in range(h,h+7):
            for xx in range(w): px[x+xx,y+yy]=(44,50,76,255)
        for xx in (4,w-8):
            for a in range(4):
                for b in range(3): px[x+xx+a,y+h+2+b]=(28,32,54,255)
    for a in ((168,167,24,7),(206,163,20,6),(140,171,18,6),(226,169,22,7)): far(*a)
    for x in (128,196):
        for y in range(138,184): px[x,y]=(30,34,56,255)
        for a in range(-4,5): px[x+a,141]=(30,34,56,255)
    for x in range(128,196):
        px[x,int(142+7*math.sin((x-128)/68*math.pi))]=(30,34,56,255)
    def night(s,k=(.44,.48,.70)):
        q=s.copy(); p=q.load()
        for y in range(q.height):
            for x in range(q.width):
                r,gg,b,a=p[x,y]
                if a: p[x,y]=(int(r*k[0]),int(gg*k[1]),int(b*k[2]),a)
        return q
    def put(s,x,feet): 
        b=s.getbbox(); im.alpha_composite(s,(max(0,int(x-s.width/2)),max(0,int(feet-b[3]))))
    pine=ST.art('World/tree_winter')
    for i,x in enumerate(range(236,476,23)): put(night(pine,(.3,.35,.55)),x,g-8+(i*5)%6)
    wall=night(ST.canvas_image(K.stone_wall_h(96,3)))
    # 집 둘레만 눈이 녹음: 따뜻한 땅
    for y in range(g-14,H):
        for x in range(W):
            d=math.hypot((x-hx)/118,(y-(g+20))/38)
            lv=(1-d)*22
            if lv>B[y%4][x%4]: px[x,y]=((150,104,74) if (x*7+y*13)%29 else (174,124,84))+(255,)
            elif lv+9>B[y%4][x%4]: px[x,y]=(150,140,158,255)
    put(wall,250,g+4)
    h=ST.art('World/cottage_color_winter'); hn=night(h,(.52,.50,.66)); hp=h.load(); np=hn.load()
    for y in range(50,82):                                 # 창호지에 불
        for x in range(h.width):
            r,gg,b,a=hp[x,y]
            if a and r>190 and gg>180 and b>150: np[x,y]=(255,214,120,255) if y>58 else (250,188,88,255)
            elif a and 16<x<124 and 54<y<80 and r>gg>b and r-b>30: np[x,y]=(150,82,40,255)
    put(hn,hx,g+18); hy=g+18
    ox=hx-70
    put(ST.art('World/agungi_fire') if False else night(ST.canvas_image(K.jangdokdae()),(.62,.52,.58)),hx+100,g+20)
    # 창에서 마당으로 떨어지는 빛
    for y in range(hy+1,hy+34):
        k=(y-hy)/34
        for x in range(hx-80,hx+80):
            u=(x-hx)/(1+k*.42)
            pane=any(a<u<b for a,b in((-52,-31),(-26,-3),(2,25),(30,51)))
            if pane and (1-k)*12.5>B[y%4][x%4]: px[x,y]=(240,176,98,255) if k<.45 else (206,144,92,255)
    # 굴뚝 연기
    sx,sy=hx+54,hy-104
    for i in range(46):
        t=i/45; cx=sx-t*42+math.sin(i/5)*4; cy=sy-t*62; r=2.5+t*7
        for yy in range(int(cy-r),int(cy+r)+1):
            for xx in range(int(cx-r),int(cx+r)+1):
                if 0<=xx<W and 0<=yy<H and math.hypot(xx-cx,yy-cy)<r and (1-t)*15+1>B[yy%4][xx%4]: px[xx,yy]=(150,156,186,255) if t<.5 else (110,118,154,255)
    for _ in range(150):                                   # 눈발
        x,y=rnd.randrange(W),rnd.randrange(H); px[x,y]=(226,234,250,255)
    # 대문 쪽에서 온 발자국
    for i in range(17):
        x,y=int(6+i*16.5),int(262-i*1.55-(i%2)*4)
        for a,b in((0,0),(1,0),(2,0),(0,1),(1,1),(2,1)): px[x+a,y+b]=(62,72,108,255) if x<250 else (110,84,84,255)
    import opening
    me=ST.art('Player/player_side_0'); 
    case=night(ST.canvas_image(opening._suitcase()),(.72,.62,.66))
    im.alpha_composite(night(me,(.86,.74,.76)),(276,212)); im.alpha_composite(case,(262,241-case.getbbox()[3]))
    # 집에서 멀수록 색이 빠짐: 회색 마을에 이 집부터 색이 돌아옴
    for y in range(H):
        for x in range(W):
            d=math.hypot(x-hx,(y-170)*1.15); s=max(.22,min(1,1.32-d/235)); s=round(s*8+(B[y%4][x%4]/16-.5))/8
            p=px[x,y]; l=.3*p[0]+.59*p[1]+.11*p[2]; px[x,y]=tuple(int(l+(c-l)*s) for c in p[:3])+(255,)
    return im

def text(im,s,xy,size,col,font,anchor='lm'):
    d=ImageDraw.Draw(im); d.fontmode='1'; f=ImageFont.truetype(F+font,size)
    d.text((xy[0]+3,xy[1]+3),s,font=f,fill=(16,14,26),anchor=anchor); d.text(xy,s,font=f,fill=col,anchor=anchor)

bg=back(); ko=stones(korean(),4); en=stones(english(),6)
for lang,lg,sub,menu,at in (('ko',ko,'천천히 따뜻해지는 마을',['시작하기','설정','언어: 한국어','끝내기'],(34,20)),('en',en,'A Slow Warm Year',['Start','Settings','Language: English','Quit'],(20,38))):
    im=bg.copy(); im.alpha_composite(lg,at)
    out=im.resize((W*4,H*4),0).convert('RGB'); x=(at[0]+8)*4; y=(at[1]+lg.height)*4
    font='Galmuri11.ttf' if lang=='ko' else 'PixelifySans-Regular.ttf'
    text(out,sub,(x,y+36),48 if lang=='ko' else 52,(255,226,164),font)
    for i,s in enumerate(menu): text(out,s,(x+34,(620 if lang=='ko' else 600)+i*66),36 if lang=='ko' else 42,(255,216,74) if i==0 else (226,230,244),font)
    text(out,'>',(x,620 if lang=='ko' else 600),36,(255,216,74),font)
    out.save(S+f'ondol_title_{lang}.png')
    # 스팀 작은 그림 (920x430): 글자는 왼쪽, 불 켜진 집은 오른쪽
    if lang=='ko':
        c=bg.crop((133,98,440,242)); c.alpha_composite(lg,(6,20)); k=3
    else:
        c=bg.crop((173,52,480,196)); c.alpha_composite(lg,(22,3)); k=3
    c.resize((307*k,144*k),0).crop((0,0,920,430)).convert('RGB').save(S+f'ondol_capsule_{lang}.png')
