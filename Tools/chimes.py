"""Original score and gameplay cues. No samples required."""
from pathlib import Path
import wave
import numpy as np
s=32000
out=Path(__file__).resolve().parents[1]/'Assets/Audio'
out.mkdir(exist_ok=True)
rng=np.random.default_rng(713)
def t(d):return np.arange(round(d*s))/s
def noise(x,n=42):
    return np.interp(x,np.linspace(0,x[-1],max(3,int(x[-1]*n))),rng.standard_normal(max(3,int(x[-1]*n))))
def tone(m,d,slow=False):
    x=t(d);w=2*np.pi*440*2**((m-69)/12)
    if slow:
        a=np.sin(x*w)*.52+.26*np.sin(x*w*1.003)+.08*np.sin(x*w*2.003)
        return a*np.sin(np.pi*x/d)**1.6
    a=np.sin(w*x+.003*np.sin(x*37))+.29*np.sin(w*x*2.005)+.17*np.sin(w*x*3.01)*np.exp(-x*3)+.07*np.sin(w*x*4.16)
    return a*np.minimum(1,x*92)*np.exp(-x*4.9/d)*np.minimum(1,(d-x)*14)
def write(name,a):
    with wave.open(str(out/(name+'.wav')),'wb') as f:
        f.setparams((1,2,s,0,'NONE','not compressed'))
        f.writeframes(np.int16(np.clip(a,-1,1)*32000).tobytes())
def put(a,b,at,vol):
    idx=(np.arange(len(b))+int(at*s))%len(a)
    a[idx]+=b*vol
def reverb(a):
    return a+np.roll(a,round(s*.273))*.21+np.roll(a,round(s*.414))*.13+np.roll(a,round(s*.638))*.09
d=48
x=t(d)
a=noise(x,830)*.005+noise(x,91)*.008
chords=[(38,45,53,60),(34,41,50,57),(41,48,53,57),(36,43,52,59),(38,45,53,57),(34,41,50,53),(36,43,52,55),(33,40,49,55)]
melody=[[74,76,77,81],[79,77,74],[72,76,77,84],[83,79,76],[69,74,77,81],[82,81,77,74],[76,79,84],[81,76,73,69]]
for bar in range(16):
    chord=chords[bar%8];at=bar*3
    for j,n in enumerate(chord):put(a,tone(n,5.1,True),at-1.05+j*.035,.15 if j<2 else .084)
    for j,i in enumerate([0,1,2,3,2,1]):
        put(a,tone(chord[i]+12,2.48),at+j*.5,.094 if j%3==0 else .061)
    for j,n in enumerate(melody[bar%8]):
        if bar<8 and j==1:continue
        put(a,tone(n,2.8),at+[0,.75,1.48,2.25][j],.105 if bar>=8 else .082)
        if bar>=8:put(a,tone(n-12,1.65,True),at+j*.73,.088)
# A second voice on a spring-driven escapement. Four dotted beats in three seconds.
swing=t(.51)
drum=(np.sin(2*np.pi*(54*swing-1.72*np.exp(-29*swing)))+.22*noise(swing,270))*np.exp(-swing*10.8)
tick=t(.069)
click=(np.sin(tick*4401)*.57+noise(tick,7201)*.45)*np.exp(-tick*58)
rhythm=np.zeros_like(a)
for bar in range(16):
    chord=chords[bar%8]
    at=bar*3
    for j,n in enumerate([0,1,2,1,0,2,3,2]):
        put(rhythm,tone(chord[n],.603),at+j*.375,.087 if j%2==0 else .042)
        put(rhythm,click,at+j*.375,.064 if j%2==0 else .091)
    for off,level in [(0,.248),(1.125,.138),(1.5,.214),(2.625,.115)]:
        put(rhythm,drum,at+off,level*(1 if bar>3 else .68))
a=reverb(a)*.806+rhythm
write('Twilight',np.tanh(a*1.32))
x=t(.24);write('step',(.12*noise(x,3840)+.34*noise(x,488)+np.sin(x*690-x*x*912)*.22)*np.exp(-x*24)*np.minimum(1,x*390))
for name,notes,duration,beat in [
    ('dawn',[62,69,76,81],2.6,.13),('found',[81,86,93],1.8,.1),
    ('alarm',[44,43,37],1.27,.105),('open',[50,57,62,69,74,81],4.25,.219)]:
    x=t(duration);y=x*0
    for j,n in enumerate(notes):put(y,tone(n,x[-1]*.71),j*beat,.34 if name=='alarm' else .22)
    if name in ('dawn','open'):y+=noise(x,2540)*.036*np.exp(-((x-.53)*4.2)**2)
    write(name,reverb(y))
for i,n in enumerate([62,67,71,74]):
    write('note'+str(i),reverb(tone(n,1.16)*.46+tone(n+12,1.16)*.135))
# Three distinct envelopes for jump, burst and the keeper's warning.
x=t(.25)
write('tick',(.33*np.sin(2*np.pi*(355*x+671*x*x))+.09*noise(x,2400))*np.sin(x*np.pi/.25)**.48*np.exp(-x*8))
x=t(.45)
write('night',(.19*noise(x,1780)+.12*noise(x,276)+.14*np.sin(2*np.pi*(451*x-343*x*x)))*np.sin(x*np.pi/.45)**1.5)
x=t(2.33)
bell=sum(vol*np.sin(2*np.pi*f*x)*np.exp(-rate*x) for f,vol,rate in
         [(294,.31,1.78),(587,.249,2.87),(705,.128,2.2),(882,.112,4.3),(1175,.063,2.8),(1604,.094,4.12),(2356,.08,7.4)])
write('bell',bell*np.minimum(1,x*436)+.271*noise(x,5400)*np.exp(-93*x))
