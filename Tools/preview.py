"""Mux captured Unity frames and the same game's timed music and cues."""
from pathlib import Path
import sys, csv, wave, subprocess, numpy as np, imageio_ffmpeg
root=Path(__file__).resolve().parents[1]
frames=Path(sys.argv[1])
dest=Path(sys.argv[2])
dest.mkdir(exist_ok=True,parents=True)
files=sorted(frames.glob('?????.jpg'))
if not len(files) or int(files[-1].stem)!=len(files):raise ValueError('Missing frames')
names=['step','night','dawn','found','alarm','tick','bell','open','note0','note1','note2','note3']
data=root/'Assets'/'Audio'
rate=32000
def wav(s):
    with wave.open(str(data/(s+'.wav')),'rb') as w:
        assert w.getframerate()==rate
        return np.frombuffer(w.readframes(w.getnframes()),np.int16).astype('f')/32768
effects=list(map(wav,names))
music=wav('Twilight')
times=[]
with (frames/'sound.csv').open(encoding='utf-8-sig') as f:
    for row in list(csv.reader(f))[1:]:
        times.append((int(row[0]),int(row[1]),float(row[2])))
def encode(name,spans):
    count=sum(n for first,n in spans)
    length=round(count*rate/30)
    samples=np.resize(music,length)*.39
    start=0
    for first,n in spans:
        for index,fx,g in times:
            if not first<=index<first+n:continue
            offset=round((start+index-first)*rate/30);part=effects[fx][:length-offset]*g
            samples[offset:offset+len(part)]+=part
        start+=n
    samples[:rate//3]*=np.linspace(0,1,rate//3);samples[-rate:]*=np.linspace(1,0,rate)
    audio=frames/(name+'.wav')
    with wave.open(str(audio),'wb') as w:
        w.setparams((1,2,rate,0,'NONE',''))
        w.writeframes(np.int16(np.tanh(samples*1.55)*31800).tobytes())
    args=[imageio_ffmpeg.get_ffmpeg_exe(),'-nostdin','-loglevel','error','-y','-f','image2pipe','-framerate','30','-vcodec','mjpeg','-i','pipe:0','-i',str(audio),'-vf','scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p','-c:v','libx264','-threads','8','-crf','17','-preset','veryfast','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-c:a','aac','-b:a','160k','-movflags','+faststart',str(dest/(name+'.mp4'))]
    with subprocess.Popen(args,stdin=subprocess.PIPE) as p:
        for first,n in spans:
            for j in range(first,first+n):p.stdin.write(files[j-1].read_bytes())
        p.stdin.close()
        if p.wait():raise RuntimeError('Encoding failed')
    print(name,count,round(count/30,2),flush=True)
# Real-time cuts from the keyboard route. Keep the complete run as well.
if len(files)==360:
    encode('Pip-Motion',[(1,360)])
else:
    if len(files)==3488:
        encode('Crown-Highlights',[(1,83),(205,202),(1168,253),(1512,244),
            (1850,202),(2242,196),(2659,221),(3149,233),(3383,106)])
    encode('Crown-Full',[(1,len(files))])
