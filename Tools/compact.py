"""Build the playable scene from the untouched import. Keep the castle's near geometry."""
import numpy as np, gzip, struct, json
from pathlib import Path
from collections import defaultdict
out=Path(__file__).resolve().parents[1]/'Assets/Art'
def read():
    with gzip.open(out/'Valley.aerie','rb') as f:
        def uint():return struct.unpack('<I',f.read(4))[0]
        def arr(ty,n):return np.frombuffer(f.read(n*4),ty)
        for _ in range(uint()):
            name=f.read(uint()).decode()
            levels=[]
            for j in range(uint()):
                v,t=uint(),uint()
                levels.append((arr('f',v*3).reshape(-1,3),arr('I',v),arr('i',t).reshape(-1,3)))
            m=arr('f',uint()*16).reshape(-1,4,4)
            yield name,levels,m
def reduce(item,q):
    v,c,t=item
    grid=np.rint(v/q).astype('int64')
    k=(grid[:,0]*1000000+grid[:,1])*1000000+grid[:,2]
    # Weld nearly coincident positions. Keep original face material boundaries on surviving triangles.
    _,ii,j=np.unique(k,return_index=True,return_inverse=True)
    j=j.ravel()
    a,b,d=j[t].T
    ok=(a!=b)&(a!=d)&(b!=d)
    t=t[ok]
    a,b,d=np.sort(j[t],axis=1).T
    t=t[np.unique((a*len(ii)+b)*len(ii)+d,return_index=True)[1]]
    ids,remap=np.unique(t,return_inverse=True)
    return v[ii[j[ids]]],c[ids],remap.reshape(-1,3).astype('i')
def section(v,c,t,idx):
    ids,remap=np.unique(t[idx],return_inverse=True)
    return v[ids],c[ids],remap.reshape(-1,3).astype('i')
def combine(items):
    vs=[];cs=[];ts=[];count=0
    for v,c,t in items:
        vs.append(v);cs.append(c);ts.append(t+count);count+=len(v)
    return np.vstack(vs),np.hstack(cs),np.vstack(ts)
groups=defaultdict(list)
before=0
for name,levels,mats in read():
    before+=len(mats)*len(levels[0][2])
    high=levels[0]
    if name.startswith('Castle/'):
        groups[name]=[[high,reduce(high,.049 if 'Gateway' not in name else .027)]]
    elif name.startswith(('Village','Trees')):
        single=reduce(levels[-1],.123 if 'Village' in name else .102)
        for m in mats:
            x,y,z=m[:3,3]
            prefix=name.split('/')[0]
            key='%s/Cell %d %d'%(prefix,(x+8)//14,(z+4)//14)
            v,c,t=single
            groups[key].append([(v@m[:3,:3].T+m[:3,3],c,t)])
    elif name.startswith('Viaduct'):
        groups[name]=[[high,reduce(high,.122)]]
    elif name.startswith('Woods'):
        groups[name]=[[reduce(high,.18)]]
    elif name.startswith(('03 ','10 ')):
        v,c,t=high
        mid=v[t].mean(axis=1)
        if name.startswith('10 '):groups[name]=[[reduce(high,.68)]]
        else:
            bound=np.maximum(abs(mid[:,0]-4)/24,abs(mid[:,2]+18)/36)<1
            groups[name]=[[combine([section(v,c,t,bound),reduce(section(v,c,t,~bound),1.35)])]]
    else:groups[name]=[[high]]
report={}
with open(out/'Pass.aerie','wb') as target, gzip.GzipFile(fileobj=target,mode='wb',mtime=0,compresslevel=4) as f:
    def uint(n):f.write(struct.pack('<I',n))
    uint(len(groups))
    for key,values in sorted(groups.items()):
        name=key.encode()
        uint(len(name));f.write(name);uint(len(values[0]))
        report[key]=[]
        for parts in zip(*values):
            v,c,t=combine(parts)
            uint(len(v));uint(t.size)
            f.write(v.astype('f').tobytes());f.write(c.astype('I').tobytes());f.write(t.astype('i').tobytes())
            report[key].append(len(t))
        uint(1);f.write(np.eye(4,dtype='f').tobytes())
print('before',before,'near',sum(v[0] for v in report.values()),'far',sum(v[-1] for v in report.values()),'meshes',sum(map(len,report.values())))
Path(__file__).with_name('Pass.json').write_text(json.dumps(report,ensure_ascii=False,indent=1),encoding='utf8')
