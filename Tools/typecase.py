"""Bake only labels and numerals used in the game. Pillow supplies FreeType masks.
Run with the Google Fonts OFL originals in the type directory; see README.
"""
import re,string,sys,struct,gzip
from pathlib import Path
from PIL import ImageFont
import numpy as np
P=Path(__file__).resolve().parents[1]
folder=Path(sys.argv[1])
def face(path,size,w=None):
    f=ImageFont.truetype(str(path),size)
    if w:f.set_variation_by_axes([w])
    return f
regular=face(sys.argv[2] if len(sys.argv)>2 else 'C:/Windows/Fonts/NotoSansSC-VF.ttf',80,765)
play=folder/'zcoolkuaile-ZCOOLKuaiLe-Regular.ttf'
large=face(play,176)
number=face(folder/'baloo2-Baloo2wght.ttf',156,800)
source=''.join(p.read_text(encoding='utf-8-sig') for p in (P/'Assets/Scripts').glob('*.cs'))
chars=sorted(set(re.findall('[\u4e00-\u9fff！…·，。：（）「」]',source)+list(string.ascii_letters+string.digits+"-+/.:!<>%? ()")))
glyphs=[]
def glyph(c,f,id,stroke=0):
    sz=f.size
    m,_=f.getmask2(c,mode='L',stroke_width=stroke,stroke_filled=True)
    w,h=m.size
    if not h:return
    pix=np.asarray(m,np.uint8).reshape(h,w)
    adv=f.getlength(c)
    if f==number:adv=.608*sz if c.isdigit() else .308*sz
    if c in '！·，…：。':adv*=.74
    if f==large:adv=sz*.935
    y=.28 if c in '。，.' else .17 if c=='…' else 0
    if f==regular and c.isascii() and c.islower():y=.055
    glyphs.append((id*65536+ord(c),pix,sz,adv/sz,y))
for c in chars:glyph(c,regular,0)
title='发条城大冒险'
for c in sorted(set(title+'走！要回头就了啦…停别动预备出发通关哎呀暂停操作说明设置试炼一二三齿轮跳王冠大逃脱新纪录再来次成功稳住钟楼木头人云端飞轮王冠大逃脱松开按键不动走！')):
    # Keep the original counters in dense glyphs such as 冒. Outline on a separate layer.
    glyph(c,large,1,0 if c in title else 3)
    if c in title:glyph(c,large,3,11)
for c in '0123456789.:/':glyph(c,number,2)
# Custom icons in a 128-unit grid. Geometry is rasterized once, never per frame.
Y,X=np.mgrid[-64:64,-64:64]+.5
def circ(a,b,r):return np.hypot(X-a,Y-b)-r
def segment(a,b,c,d,r):
    u=np.clip(((X-a)*(c-a)+(Y-b)*(d-b))/((c-a)**2+(d-b)**2),0,1)
    return np.hypot(X-a-u*(c-a),Y-b-u*(d-b))-r
def union(*p):return np.minimum.reduce(p)
def path(points,r):return union(*(segment(*a,*b,r) for a,b in zip(points,points[1:])))
def icon(i,q):
    glyphs.append((300000+i,np.uint8(np.clip(.5-q,0,1)*255),128,1,0))
ang=np.arctan2(X,-Y)
r=np.hypot(X,Y)
pts=[(np.sin(j*np.pi/5)*s,-np.cos(j*np.pi/5)*s) for j,s in enumerate([47,25]*5)]
A=np.abs((ang+np.pi/5)%(np.pi*2/5)-np.pi/5)
line=47*25*np.sin(np.pi/5)/(47*np.sin(A)+25*np.sin(np.pi/5-A))
star=np.minimum(r-line,path(pts+[pts[0]],6))
icon(0,star)
g=np.abs((ang+np.pi/6)%(np.pi/3)-np.pi/6)
gear=np.minimum(r-39,np.maximum(r*np.sin(g)-11,r*np.cos(g)-54))
icon(1,np.maximum(gear,17-r))
icon(2,union(*(path([(a,-30),(a+26,0),(a,30)],9) for a in [-33,4])))
icon(3,union(segment(-17,-31,-17,31,9),segment(17,-31,17,31,9)))
icon(4,union(np.maximum(np.abs(r-36)-8,-X-Y-19),path([(-40,-22),(-9,-18),(-8,-49)],8)))
icon(5,union(circ(0,15,32),*(segment(a,7,a,b,7) for a,b in [(-24,-31),(-8,-43),(8,-38),(24,-24)]),segment(-27,22,-48,0,9)))
icon(6,union(np.abs(np.hypot(X*.69,Y)-27)-6,circ(0,0,15)))
icon(7,union(path([(-35,2),(-10,27),(36,-26)],10)))
icon(8,union(segment(-28,-28,28,28,10),segment(-28,28,28,-28,10)))
icon(9,union(np.abs(r-38)-6,path([(0,-21),(0,0),(17,10)],5),segment(-39,-35,-25,-47,6),segment(39,-35,25,-47,6)))
icon(10,union(path([(-44,-14),(-31,28),(31,28),(44,-14),(22,0),(0,-33),(-22,0),(-44,-14)],7),segment(-28,13,28,13,9)))
icon(11,union(circ(-12,-31,9),circ(5,-38,7),circ(19,-31,5),segment(-5,-10,6,2,16),circ(11,29,11)))
icon(12,np.maximum(np.abs(X)*.96+np.abs(Y)*.48-57,np.abs(Y)-52))
icon(13,circ(-13,-21,8))
# Rings, portal, flag and a pair of inward-pointing gap markers.
icon(14,np.abs(r-52)-4)
icon(15,union(path([(-34,36),(-34,-9),(-32,-24),(-20,-37),(0,-43),(20,-37),(32,-24),(34,-9),(34,36)],7),path([(-12,8),(12,8),(0,-4),(12,8),(0,20)],5)))
icon(16,union(segment(-28,45,-28,-43,6),np.maximum.reduce([np.abs(Y+18)+.32*(X+28)-25,-28-X,X-43])))
icon(17,path([(-12,-30),(16,0),(-12,30)],8))
icon(18,union(np.maximum(np.abs(X)-32,np.abs(Y-18)-24),np.maximum(np.abs(np.hypot(X,Y+10)-22)-6,Y+10)))
icon(19,np.abs(r-52)-8)
for i in range(51):
    icon(20+i,np.maximum(np.abs(r-51)-8,(ang%(2*np.pi)-2*np.pi*i/50)*100))
# Negative-space gear for the transition between two trials.
y0,x0=np.mgrid[-256:256,-256:256]+.5
theta=np.abs((np.arctan2(x0,y0)+np.pi/6)%(np.pi/3)-np.pi/6)
rad=np.hypot(x0,y0)
cut=np.minimum(rad-185,np.maximum(rad*np.sin(theta)-58,rad*np.cos(theta)-242))
glyphs.append((300080,np.uint8(np.clip(cut+.5,0,1)*255),512,1,0))
# Tight rows, two pixels of padding against linear filtering.
W=2048
atlas=np.zeros((4096,W),np.uint8)
meta=[]
x=y=4
row=0
for key,pix,size,advance,dy in sorted(glyphs,key=lambda k:-k[1].shape[0]):
    h,w=pix.shape
    if x+w+4>W:
        x=4;y+=row+6;row=0
    assert y+h+4<=atlas.shape[0], "Type atlas overflow"
    atlas[y:y+h,x:x+w]=pix
    meta.append(struct.pack('<6i2f',key,x,y,w,h,size,advance,dy))
    x+=w+6
    row=max(row,h)
H=y+row+4
out=P/'Assets/Resources/Type.bytes'
rgba=np.full((H,W,4),255,np.uint8)
rgba[:,:,3]=atlas[:H][::-1]
data=struct.pack('<3i',W,H,len(meta))+b''.join(meta)+rgba.tobytes()
out.write_bytes(gzip.compress(data,mtime=0))
print(len(meta),'glyphs',W,H,out.stat().st_size)
