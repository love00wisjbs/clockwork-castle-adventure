"""Blender background export. Evaluate the actual scene, preserving the twelve castle groups."""
import bpy, numpy as np, gzip, struct, os, collections, json, hashlib, sys
from pathlib import Path
from mathutils import Matrix
s=bpy.context.scene
s.frame_set(140)
out=Path(__file__).resolve().parent.parent
dg=bpy.context.evaluated_depsgraph_get()
records=collections.defaultdict(list)
lookup={}
for coll in s.collection.children:
    if coll.name.startswith('01 '):
        for sub in coll.children:
            for o in sub.all_objects:lookup[o.name]='Castle/'+sub.name
    else:
        for o in coll.all_objects:lookup[o.name]=coll.name
def tint(m):
    if not m:return [173,145,126,0]
    n=m.name
    v=(np.array(m.diffuse_color[:3])**.50*235)
    tag=0
    if 'slate' in n.lower() or '瓦｜' in n:
        if '褐红' in n or 'Brown' in n or '陶棕' in n:v=[165,82,63]
        elif 'blue-black' in n.lower():v=[48,77,103]
        else:v=[61,98,116] if '青' in n or 'Green' in n else [71,83,110]
        tag=40
    elif 'glaz' in n or '烟青' in n or 'Window well' in n:v=[37,58,78];tag=230
    elif '水｜' in n or 'water' in n:v=[56,183,191];tag=140
    elif 'grass' in n or '草甸' in n or 'pasture' in n:v=[140,171,87];tag=85
    elif '针｜' in n or '枝' in n or '杉' in n or '林' in n or 'Leaf' in n or 'Pine' in n:v=v*[.58,.97,1.22];tag=100
    elif 'mountain' in n:v=[104,145,168];tag=190
    elif 'Carved limestone' in n:v=[235,217,184]
    elif 'Coping' in n:v=[210,188,162]
    elif 'Coursed honey' in n:v=[192,163,137]
    elif 'Leadwork' in n:v=[146,119,84]
    return [*np.clip(v,2,253).astype('int32'),tag]
def read(o,mat):
    me=o.data
    v=np.empty(len(me.vertices)*3,'f')
    me.vertices.foreach_get('co',v)
    a=np.asarray(mat,'f')
    v=(v.reshape(-1,3)@a[:3,:3].T+a[:3,3])[:,[0,2,1]]
    me.calc_loop_triangles()
    t=np.empty(len(me.loop_triangles)*3,'i')
    me.loop_triangles.foreach_get('vertices',t)
    t=t.reshape(-1,3)
    if mat.to_3x3().determinant()>0:t=t[:,::-1]
    f=np.empty(len(t),'i')
    me.loop_triangles.foreach_get('material_index',f)
    palette=np.array([tint(m.material) for m in o.material_slots] or [tint(None)],np.uint8)
    colors=palette[np.minimum(f,len(palette)-1)]
    return v,t,colors
def merge(entries):
    vs,ts,cs=[],[],[]
    count=0
    for v,t,c in entries:
        vs.append(v);ts.append(t+count);cs.append(c)
        count+=len(v)
    return np.vstack(vs),np.vstack(ts),np.vstack(cs)
def lod(item,step):
    v,t,c=item
    q=np.rint(v/step).astype(np.int64)
    code=(q[:,0]*100000+q[:,1])*100000+q[:,2]
    _,index,inv=np.unique(code,return_index=True,return_inverse=True)
    t=inv.ravel()[t]
    a,b,d=t.T
    good=(a!=b)&(b!=d)&(a!=d)
    t,c=t[good],c[good]
    a,b,d=np.sort(t,axis=1).T
    take=np.unique((a*len(index)+b)*len(index)+d,return_index=True)[1]
    return v[index],t[take].astype('i'),c[take]
def encode(item):
    v,t,c=item
    # split points at material boundaries, encode as Unity's packed Color32
    key=t.astype('int64')<<32 | c.copy().view('<u4').astype('int64')
    unique,ind=np.unique(key,return_inverse=True)
    p=v[unique>>32]
    return p.astype('<f4'),ind.reshape(-1,3).astype('<i4'),unique.astype('<u4')
proto={}
instances={}
cnt=collections.Counter()
for ins in dg.object_instances:
    o=ins.object
    if o.type!='MESH' or o.hide_render:continue
    par=ins.parent if ins.is_instance else o
    group=lookup[par.original.name]
    name=par.instance_collection.name if ins.is_instance else ''
    cnt[group]+=1
    mat=ins.matrix_world.copy()
    if name.startswith(('山坡屋','针叶树')):
        key=name[:5]
        if key not in instances:instances[key]={}
        instances[key][par.name]=par.matrix_world.copy()
        if par.name!=next(iter(instances[key])):continue
        mat=par.matrix_world.inverted()@mat
        group='Trees/'+key if '针叶' in name else 'Village/'+key
        proto[group]=key
    elif group.startswith('02 ') and ins.is_instance:
        group='Viaduct/Bay %02d'%max(1, min(15,int((mat.translation.y+61.05)/4.05)+1))
    elif group.startswith('08 '):
        group='Woods/'+o.name[:4]
    records[group].append(read(o,mat))
assert len([i for i in records if i.startswith('Castle/')])==12
assert sum(len(d) for d in instances.values())==220
report={'source':Path(bpy.data.filepath).name,'sha256':hashlib.sha256(Path(bpy.data.filepath).read_bytes()).hexdigest(),'frame':s.frame_current,'inputs':dict(cnt),'meshes':{}}
with open(out/'Assets/Art/Valley.aerie','wb') as target, gzip.GzipFile(fileobj=target,mode='wb',mtime=0,compresslevel=4) as f:
    def uint(n):f.write(struct.pack('<I',n))
    uint(len(records))
    for group,entries in sorted(records.items()):
        raw=merge(entries)
        meshes=[raw]
        if group.startswith('Trees/'):
            size=np.ptp(raw[0],axis=0).max()
            meshes=[lod(raw,size/95),lod(raw,size/26)]
        if group.startswith('Village/'):meshes=[raw,lod(raw,.102)]
        if group.startswith('Woods/') and len(raw[1])>55000:meshes=[lod(raw,.085)]
        if group.startswith('Viaduct/'):meshes=[raw,lod(raw,.056)]
        name=group.encode()
        uint(len(name));f.write(name)
        uint(len(meshes))
        info={'sourceTri':len(raw[1]),'gameTri':[]}
        for mesh in meshes:
            v,t,c=encode(mesh)
            info['gameTri'].append(len(t))
            uint(len(v));uint(len(t)*3)
            f.write(v.tobytes());f.write(c.tobytes());f.write(t.tobytes())
        mats=instances[proto[group]].values() if group in proto else [Matrix.Identity(4)]
        uint(len(mats))
        for m in mats:
            f.write(np.asarray(m,'<f4')[[0,2,1,3]][:,[0,2,1,3]].tobytes())
        info['copies']=len(mats)
        report['meshes'][group]=info
        print(group,info,flush=True)
(out/'Tools/Valley.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8')
