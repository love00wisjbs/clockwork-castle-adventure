"""Build an original courier, clock owl, their actions and the course.
Blender -b --factory-startup -P Tools/atelier.py -- <preview directory>
Blender -b SourceArt/Atelier.blend -P Tools/atelier.py -- --publish
Coordinates in patterns are right, up and forward. Blender is Z up.
"""
import bpy, bmesh, sys, struct, json, gzip
from math import sin,cos,pi,tau,sqrt,atan2,acos,radians
from mathutils import Vector, Euler, Matrix, Quaternion
from pathlib import Path
P=Path(__file__).resolve().parents[1]
BLEND=P/'SourceArt'/'Atelier.blend'
DATA=P/'Assets/Resources'/'Atelier.bytes'
publish='--publish' in sys.argv
if not publish:bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
assets={}
swatch={}
def lin(c):return (c/255/12.92 if c<=10 else ((c/255+.055)/1.055)**2.4)
def dye(name,code,tag=255):
    if publish:return bpy.data.materials.get(name)
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    c=tuple(map(lin,bytes.fromhex(code)))+(1,)
    m.diffuse_color=c
    p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs
    p['Base Color'].default_value=c
    p['Roughness'].default_value=.29 if tag==172 else .57
    if tag==120:
        p['Emission Color'].default_value=c
        p['Emission Strength'].default_value=.67
    m['finish']=tag
    return m
milk=dye('Marshmallow','FFF8E7')
snow=dye('White piping','FFFEFB')
black=dye('Ink','18142C')
coffee=dye('Espresso','451F35')
plum=dye('Plum','6F425D')
blush=dye('Peach','FF9082')
pink=dye('Strawberry','FF5A5F')
scarlet=dye('Poppy','DE3B3A')
orange=dye('Tangerine','FF8A3D')
honey=dye('Honey','FFAB25',172)
sun=dye('Sunflower','FFC93C')
pale=dye('Vanilla','FFF2AD')
shine=dye('Glint','FFFCEB',120)
teal=dye('Flight cap','11BAB8')
sky=dye('Azure','2096E6')
mint=dye('Seafoam','8DF6D4')
aqua=dye('Fluorescent aqua','46F9E3',120)
denim=dye('Marine','1F64AA')
blue=dye('Storm','1F2A5C')
night=dye('Blueberry','232448')
light=dye('Periwinkle','A98BFF')
felt=dye('Iris','6559BE')
bronze=dye('Butterscotch','B75B2D')
lens=dye('Glass','24628D',172)
def B(p):return Vector((p[0],-p[2],p[1]))
def C(p):return (p[0],p[2],-p[1])
def asset(name,loc=(0,0,0),scale=1,angle=0):
    global parts,col,root
    col=bpy.data.collections.new(name)
    sc.collection.children.link(col)
    root=bpy.data.objects.new(name,None)
    root.empty_display_type='PLAIN_AXES'
    col.objects.link(root)
    root.empty_display_size=.06
    root.location=B(loc)
    root.rotation_euler.z=angle
    root.scale=(scale,)*3
    parts={}
    part('Root')
def part(name,p=(0,0,0),parent=None,tail=None):
    global joint
    joint=name
    parts[name]=(B(p),parent,B(tail) if tail else B(p)+Vector((0,0,.126)))
def surface(name,mat,verts,faces,smooth=True,closed=False,bevel=0):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([B(q) for q in verts],[],faces)
    mesh.materials.append(mat)
    if closed:
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
    mesh.update()
    if smooth: mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
    obj=bpy.data.objects.new(name,mesh)
    col.objects.link(obj)
    obj.parent=root
    obj.vertex_groups.new(name=joint).add(list(range(len(verts))),1.,'REPLACE')
    if bevel:
        bd=obj.modifiers.new('Polished edge','BEVEL')
        bd.width=bevel
        bd.segments=3
        bd.limit_method='ANGLE'
        bd.harden_normals=True
    return obj
def grid(name,m,rows,wrap=False,caps=False,smooth=True):
    w=len(rows[0])
    v=sum(rows,[])
    f=[]
    for j in range(len(rows)-1):
        for i in range(w if wrap else w-1):
            a=j*w+i
            b=j*w+(i+1)%w
            f.append((a,b,b+w,a+w))
    if caps: f.extend([tuple(reversed(range(w))),tuple(range(len(v)-w,len(v)))])
    return surface(name,m,v,f,smooth,caps)
def form(name,m,rings,n=20,x=0,warp=None,smooth=True):
    rows=[]
    for j,r in enumerate(rings):
        y,a,b,*other=r
        z,h=(other+[0,0])[:2]
        row=[]
        for i in range(n):
            t=tau*i/n
            pt=(x+h+a*sin(t),y,z+b*cos(t))
            row.append(warp(pt,t,j) if warp else pt)
        rows.append(row)
    return grid(name,m,rows,True,True,smooth)
def ball(name,m,p,r,n=12,k=7):
    x,y,z=p
    rings=[]
    for i in range(k+1):
        a=(i/k-.5)*(pi-.08)
        rings.append((y+sin(a)*r[1],cos(a)*r[0],cos(a)*r[2],z))
    return form(name,m,rings,n,x)
def cyl(name,m,p,r,h,n=24,soft=False):
    x,y,z=p
    return form(name,m,[(y-h/2,r,r,z),(y+h/2,r,r,z)],n,x,smooth=soft)
def line(name,m,path,w=.005,n=6,loop=False):
    points=list(map(Vector,path))
    rows=[]
    prev=None
    for i,p in enumerate(points):
        a=points[(i-1)%len(points)] if i or loop else p
        b=points[(i+1)%len(points)] if i<len(points)-1 or loop else p
        ax=(b-a).normalized()
        up=prev if prev is not None else (Vector((0,0,1)) if abs(ax.z)<.85 else Vector((0,1,0)))
        v=ax.cross(up).normalized()
        u=v.cross(ax)
        prev=u
        r=w[i] if isinstance(w,list) else w
        rows.append([p+(u*cos(tau*j/n)+v*sin(tau*j/n))*r for j in range(n)])
    if loop: rows.append(rows[0])
    return grid(name,m,rows,True,not loop)
def hoop(name,m,p,r,w,flat=False,ratio=1,n=32,tube=6):
    x,y,z=p
    return line(name,m,[(x+r*sin(a),y+(0 if flat else r*ratio*cos(a)),z+(r*ratio*cos(a) if flat else 0)) for a in [i*tau/n for i in range(n)]],w,tube,True)
def slab(name,m,poly,lo,hi,flat=False,bev=0):
    p=[(x,h,y) if flat else (x,y,h) for h in (lo,hi) for x,y in poly]
    n=len(poly)
    f=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]+[tuple(range(n)),tuple(reversed(range(n,2*n)))]
    return surface(name,m,p,f,False,True,bev)
def box(name,m,p,size,a=0,bev=0):
    x,y,z=p
    w,h,d=[k*.5 for k in size]
    return slab(name,m,[(x+u*cos(a)-v*sin(a),z+u*sin(a)+v*cos(a)) for u,v in ((-w,-d),(w,-d),(w,d),(-w,d))],y-h,y+h,True,bev)
def jewel(name,m,p,r,ratio=1,spokes=4,inner=.53,thick=.012,flat=False,rot=0):
    x,y,z=p
    q=[]
    for j in range(spokes*2):
        t=pi*j/spokes+rot
        w=r*(inner if j%2 else 1)
        q.append((x+w*sin(t),y if flat else y+ratio*w*cos(t),z+ratio*w*cos(t) if flat else z))
    n=len(q)
    q+=[(x,y+thick if flat else y,z if flat else z+thick),(x,y-thick if flat else y,z if flat else z-thick)]
    return surface(name,m,q,[(i,(i+1)%n,k) for i in range(n) for k in (n,n+1)],False,True)

def strap(name,m,x,y,z,width,depth,height):
    return form(name,m,[(y+v*height,width*r,depth*r,z) for v,r in [(-.5,.87),(-.38,.99),(0,1),(.38,.99),(.5,.87)]],22,x)
def dot(m,x,y,z,r,d=None,name="Stud"):
    ball(name,m,(x,y,z),(r,r if d is None else d,r*.54),12,8)
def rabbit():
    asset("Pip",(-.87,0,0),1,-.24)
    part('Pelvis',(0,.598,0),'Root',(0,.81,0))
    ball('Flight pants',denim,(0,.622,0),(.249,.173,.207),24,12)
    part('Spine',(0,.68,0),'Pelvis',(0,1.02,0))
    form("Bomber jacket",teal,[(.58,.184,.171),(.635,.248,.212),(.73,.284,.232),(.839,.26,.215),(.942,.214,.191),(1.034,.114,.118)],28)
    strap('Waist band',blue,0,.637,0,.254,.223,.078)
    for d in (-1,1):
        x=d*.131
        line('Harness',night,[(d*.158,.676,.167),(d*.17,.826,.175),(d*.151,.985,.083),(d*.151,.973,-.091),(d*.128,.75,-.18)],.032,8)
        box('Buckle',honey,(d*.16,.782,.201),(.069,.067,.038),d*-.1,.009)
        box('Buckle inset',blue,(d*.16,.782,.22),(.042,.029,.012),0,.004)
    line("Zip",pale,[(0,.675,.224),(0,.742,.234),(0,.842,.222),(0,.94,.189)],.008)
    ball('Zip pull',honey,(0,.856,.226),(.026,.041,.016))
    box("Parcel pack",blue,(0,.793,-.212),(.424,.377,.233),0,.08)
    box("Satchel",orange,(0,.796,-.273),(.394,.333,.19),0,.062)
    box("Lid",honey,(0,.865,-.305),(.386,.153,.151),0,.04)
    box('Postcard',milk,(0,.759,-.368),(.232,.132,.026),0,.013)
    for d in (-1,1):
        line('Envelope',scarlet,[(d*.109,.814,-.386),(0,.746,-.387)],.008,6)
    ball('Wax seal',scarlet,(0,.747,-.388),(.026,.026,.009))
    for i in range(2):
        ball('Flight collar',orange if i else scarlet,(0,.99+.041*i,-.007),(.297-.018*i,.087,.254-.012*i),28,12)
    ball('Loop',orange,(.185,.998,-.227),(.09,.083,.084),16,10)
    part('Ribbon',(.203,1,-.222),'Spine',(.414,.946,-.534))
    line("Scarf tail",orange,[(.188,1,-.216),(.265,.985,-.315),(.318,.986,-.416),(.409,.942,-.533)],[.043,.07,.055,.071],7)
    line("Short tail",scarlet,[(.177,1,-.216),(.278,.969,-.29),(.353,.948,-.355),(.449,.959,-.395)],[.035,.056,.047,.059],7)
    part('Bob',(0,.546,-.175),'Pelvis',(0,.566,-.33))
    ball("Cotton tail",snow,(0,.546,-.242),(.111,.113,.111),18,12)
    part('Head',(0,1.026,0),'Spine',(0,1.59,0))
    # Broad cheeks, a curved eye line and a flight cap with an exposed face.
    ball('Leather shell',teal,(0,1.373,-.051),(.441,.402,.373),40,22)
    form('Cheeks',milk,[(1.004,.126,.173,.062),(1.043,.247,.266,.059),(1.117,.364,.333,.069),(1.217,.412,.368,.062),(1.31,.404,.362,.063),(1.427,.366,.324,.075),(1.529,.309,.232,.065),(1.575,.158,.124,.08)],38)
    for d in (-1,1):
        ball("Headset",blue,(d*.405,1.285,-.012),(.074,.151,.147),18,12)
        ball("Ear cup",honey,(d*.45,1.293,-.007),(.054,.118,.117),18,10)
        ball("Ear cup jewel",pale,(d*.486,1.293,-.007),(.028,.066,.065),16,8)
        line("Hat seam",mint,[(d*.10,1.72,-.196),(d*.177,1.63,-.301),(d*.227,1.499,-.36),(d*.241,1.345,-.364),(d*.226,1.227,-.322)],.009,6)
        dot(blush,d*.281,1.187,.326,.075,.035,"Rouge")
        line("Brow",coffee,[(d*.109,1.404,.386),(d*.168,1.427,.364),(d*.221,1.413,.336)],[.007,.016,.005],7)
    dot(coffee,0,1.228,.432,.032,.02,'Velvet nose')
    ball("Smile",coffee,(0,1.157,.417),(.065,.054,.016),20,12)
    dot(pink,0,1.138,.433,.038,.024,'Tongue')
    for d in [-1,1]:
        line('Muzzle',coffee,[(0,1.215,.432),(d*.028,1.193,.432),(d*.064,1.185,.422),(d*.085,1.203,.421)],[.011,.011,.011,.005],6)
    # Aviator goggles sit above the brow, clear of the eyes.
    strap('Goggle ribbon',night,0,1.53,-.043,.43,.366,.086)
    box("Nose bridge",bronze,(0,1.578,.34),(.133,.057,.053),0,.016)
    for d in [-1,1]:
        x=d*.169
        ball("Goggle frame",bronze,(x,1.563,.281),(.182,.16,.079),22,14)
        hoop("Gold rims",honey,(x,1.579,.34),.144,.032,False,.876,32,8)
        ball("Turquoise glass",lens,(x,1.578,.342),(.13,.112,.052),26,14)
        line("Reflection",mint,[(x-.084,1.582,.383),(x-.045,1.633,.387),(x+.018,1.65,.381)],[.009,.016,.005],8)
        dot(shine,x+.059,1.535,.384,.015)
    box("Cap patch",blue,(0,1.39,-.421),(.202,.123,.039),0,.035)
    jewel("Airmail star",sun,(0,1.398,-.447),.062,1,5,.508,.016)
    for d in (-1,1):
        for j in range(3):
            x=.073+j*.046
            line('Wings',pale,[(d*x,1.374+j*.01,-.428+j*.009),(d*(x+.058),1.419+j*.009,-.422+j*.009)],[.014,.005],6)
    part("Blink",(0,1.302,.358),"Head")
    for d in (-1,1):
        x=d*.168
        ball("Eye",black,(x,1.293,.394),(.064,.093,.036),22,14)
        dot(lens,x,1.251,.417,.047,.036,'Iris')
        dot(shine,x-.017,1.333,.426,.026,.029,'Catchlight')
        dot(shine,x+.022,1.282,.43,.011)
    for d,k in [(-1,'L'),(1,'R')]:
        x=.219*d
        part('Ear'+k,(x,1.614,-.09),'Head',(.349*d,2.106,-.15))
        for m,rad,z,w in [(milk,1,-.076,0),(blush,.62,-.024,.058)]:
            form('Inner ear' if w else 'Rabbit ear',m,[(y+(1.90-y)*w*3,a*rad,b*rad,z+dz,v*d) for y,a,b,dz,v in [
            (1.616,.074,.069,0,.198),(1.792,.099,.074,-.006,.237),(1.992,.111,.076,-.023,.282),(2.133,.094,.067,-.027,.317),(2.198,.062,.045,-.017,.33),(2.226,.013,.013,-.009,.327)]],20)
        x=d*.238
        part('Arm'+k,(x,.918,0),'Spine',(d*.309,.737,0))
        form('Sleeve',teal,[(.682,.077,.087,.012,d*.322),(.746,.095,.095,0,d*.315),(.832,.114,.117,0,d*.281),(.939,.076,.078,0,d*.233)],18)
        part("Hand"+k,(d*.316,.736,0),'Arm'+k,(d*.365,.555,.045))
        strap("Sleeve cuff",denim,d*.332,.705,.004,.093,.096,.084)
        strap("Trim",pale,d*.342,.677,.018,.093,.096,.029)
        ball("Glove",milk,(d*.355,.59,.044),(.099,.116,.109),18,12)
        ball("Thumb",milk,(d*.317,.611,.118),(.062,.065,.057),14,8)
        x=.128*d
        part('Thigh'+k,(x,.61,0),'Pelvis',(x,.359,0))
        form('Leg',denim,[(.301,.096,.096),(.361,.106,.107),(.449,.118,.124),(.573,.119,.127),(.618,.097,.098)],18,x)
        part("Knee"+k,(x,.359,0),'Thigh'+k,(x,.108,0))
        ball("Stocking",snow,(x,.263,.001),(.094,.157,.096),18,12)
        strap("Sock band",mint,x,.299,.002,.098,.101,.033)
        part("Foot"+k,(x,.108,0),'Knee'+k,(x,.064,.163))
        form('Boot',orange,[(.032,.115,.164,.051),(.066,.122,.173,.053),(.115,.117,.171,.055),(.157,.103,.137,.038),(.208,.098,.106,0)],20,x)
        strap('Sole',night,x,.023,.055,.122,.177,.046)
        strap('Welt',pale,x,.054,.055,.122,.177,.03)
        strap("Boot cuff",scarlet,x,.189,0,.108,.112,.073)
        ball("Toecap",honey,(x,.098,.146),(.101,.065,.089),18,9)
    rig()

def owl():
    asset("Tock",(.85,0,-.1),1.22,.22)
    part('Body',(0,.229,0),'Root',(0,.91,0))
    ball("Belly",blue,(0,.654,-.026),(.53,.567,.394),28,18)
    ball("Waistcoat",milk,(0,.665,.069),(.458,.51,.367),24,16)
    # Pocket watch with two hands and individually placed enamel markers.
    dot(blue,0,.571,.37,.288,.288,'Case')
    hoop('Bezel',honey,(0,.568,.486),.245,.041)
    ball("Dial",pale,(0,.567,.488),(.231,.231,.034),24,10)
    for i in range(12):
        t=tau*i/12
        dot(blue,.183*sin(t),.568+.183*cos(t),.52,.018 if i%3==0 else .01)
    line("Hands",blue,[(-.096,.627,.532),(0,.568,.533),(.065,.696,.532)],.016)
    dot(scarlet,0,.568,.544,.03)
    for d in [-1,1]:
        ball("Spats",honey,(d*.212,.138,.071),(.181,.124,.178),18,10)
        for j in range(3):ball("Toe",orange,(d*.212+(j-1)*.088,.071,.163),(.061,.07,.119),12,7)
        ball('Bow',scarlet,(d*.112,.889,.426),(.123,.091,.056),16,10)
    dot(honey,0,.889,.47,.067)
    part('Head',(0,.955,0),'Body',(0,1.529,0))
    form("Cowl",blue,[(.875,.278,.301),(.933,.473,.391),(1.045,.584,.451),(1.269,.615,.481),(1.465,.607,.462),(1.582,.549,.412),(1.678,.382,.321),(1.73,.144,.126)],36)
    for d in [-1,1]:
        form("Tuft",blue,[(1.36,.191,.187,-.066,d*.423),(1.541,.161,.169,-.078,d*.491),(1.689,.117,.118,-.091,d*.558),(1.885,.021,.024,-.049,d*.614)],16)
        x=d*.241
        ball('Face ruff',milk,(x,1.278,.347),(.32,.339,.155),28,16)
        ball('Iris',honey,(x,1.285,.475),(.211,.218,.074),24,14)
        ball("Pupil",night,(x,1.281,.52),(.155,.173,.064),24,14)
        dot(shine,x-.048,1.345,.578,.053)
        dot(milk,x+.054,1.226,.575,.019)
        line('Brows',felt,[(0,1.4,.476),(d*.179,1.483,.51),(d*.398,1.554,.44),(d*.576,1.664,.288)],[.033,.079,.071,.01],9)
        dot(blush,d*.398,1.118,.461,.071,.033)
        ball("Side cog",honey,(d*.589,1.301,.018),(.09,.196,.195),18,10)
        ball("Bolt",orange,(d*.65,1.301,.023),(.063,.103,.117),16,8)
    form("Beak",orange,[(1.034,.015,.014,.522),(1.179,.114,.114,.514),(1.231,.093,.093,.485),(1.267,.026,.029,.486)],16)
    strap("Hat brim",night,0,1.664,0,.42,.351,.086)
    strap("Cap",teal,0,1.756,0,.347,.297,.19)
    strap("Cap tape",honey,0,1.707,0,.357,.304,.048)
    jewel("Captain",sun,(0,1.769,.304),.104,1,5,.542,.029)
    part("Key",(0,1.2,-.434),"Head",(0,1.2,-.705))
    line("Key",bronze,[(0,1.2,-.413),(0,1.2,-.696)],.081,12)
    for d in [-1,1]:hoop("Key handle",honey,(d*.132,1.2,-.697),.129,.046,n=18)
    for d,k in [(-1,'L'),(1,'R')]:
        part("Wing"+k,(d*.416,.91,.024),"Body",(d*.661,.288,.116))
        for j in range(3):
            z=.14-j*.164
            line('Wing',felt if j==0 else blue,[(d*.432,.887,z),(d*.576,.671,z),(d*(.597+j*.06),.366-j*.018,z-.01),(d*(.612+j*.066),.25-j*.02,z-.028)],[.101,.147,.098,.029],12)
            dot(light,d*(.548+.056*j),.667-.05*j,.264-.018*j,.037,.059)
    rig()

def rig():
    a=bpy.data.armatures.new(root.name+' Rig')
    ob=bpy.data.objects.new(root.name+' Rig',a)
    col.objects.link(ob)
    ob.parent=root
    a.display_type='OCTAHEDRAL'
    bpy.context.view_layer.objects.active=ob
    bpy.ops.object.mode_set(mode='EDIT')
    for name,(head,parent,tail) in parts.items():
        b=a.edit_bones.new(name)
        b.head=head
        b.tail=tail
        if parent:b.parent=a.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for mesh in col.objects:
        if mesh.type!='MESH':continue
        key=mesh.vertex_groups[0].name
        # Gradual falloff across knee and elbow on cloth, rigid soles and buckles.
        if key.startswith('Thigh') or key.startswith('Arm'):
            knee=key.startswith('Thigh')
            g=mesh.vertex_groups.new(name=('Knee' if knee else 'Hand')+key[-1])
            for v in mesh.data.vertices:
                w=max(0,min(.84,((.428 if knee else .807)-v.co.z)/.145))
                if w:
                    mesh.vertex_groups[0].add([v.index],1-w,'REPLACE')
                    g.add([v.index],w,'REPLACE')
        mesh.parent=ob
        mod=mesh.modifiers.new('Deform','ARMATURE')
        mod.object=ob
    sc.frame_set(1)
    ob.animation_data_create()
    for act,count in (owl_moves if root.name=='Tock' else moves).items():
        a=bpy.data.actions.new(root.name+'_'+act)
        a.use_fake_user=True
        ob.animation_data.action=a
        previous={}
        for frame in range(count+1):
            phase=frame/count
            pose=gesture(act,phase,root.name=='Tock')
            for pb in ob.pose.bones:
                d,rot,scale=pose.get(pb.name,((0,0,0),(0,0,0),1))
                r=pb.bone.matrix_local.to_quaternion()
                q=Euler(tuple(map(radians,rot)),'XYZ').to_quaternion()
                local=r.inverted()@Quaternion((q.w,q.x,-q.z,q.y))@r
                if pb.name in previous and previous[pb.name].dot(local)<0:local.negate()
                previous[pb.name]=local.copy()
                pb.rotation_mode='QUATERNION'
                pb.rotation_quaternion=local
                pb.location=r.inverted()@B(d)
                if pb.name=='Blink':pb.scale=(1,scale,1)
                pb.keyframe_insert('rotation_quaternion',frame=frame+1,group=pb.name)
                if pb.name in ('Body','Pelvis'):
                    pb.keyframe_insert('location',frame=frame+1,group=pb.name)
                if pb.name=='Blink':pb.keyframe_insert('scale',frame=frame+1,group=pb.name)
        ob.animation_data.action=None
    ob.animation_data.action=bpy.data.actions[root.name+'_Idle']
    sc.frame_set(1)

moves={'Idle':72,'Walk':26,'Run':14,'Jump':24,'Land':6,'Dash':9,'Wave':43,'Tumble':26}
owl_moves={'Idle':72,'Alert':26}
def saturate(t):return min(1,max(0,t))
def smooth(t):
    x=saturate(t)
    return x*x*(3-2*x)
def gesture(clip,t,watcher):
    pose={}
    def set_(name,x=0,y=0,z=0,d=(0,0,0),scale=1):
        pose[name]=(d,(x,y,z),scale)
    w=sin(t*tau)
    if watcher:
        alert=clip=='Alert'
        s=smooth(t) if alert else 0
        set_('Body',-7*s+2*w,0,0,(0,.023*w+.039*s,0))
        set_('Head',13*s-w,0 if alert else 9*sin(t*tau),0)
        for side,k in [(-1,'L'),(1,'R')]:set_('Wing'+k,-8*s,0,side*(4+68*s+5*w))
        set_('Key',0,0,-162*s if alert else -360*t)
        return pose
    run=clip=='Run'
    moving=clip in ('Run','Walk')
    air=clip=='Jump'
    land=clip=='Land'
    dash=clip=='Dash'
    wave=clip=='Wave'
    down=clip=='Tumble'
    idle=clip=='Idle'
    s=sin(pi*t)
    bend=(.13*s if land else .073 if dash else .18*smooth(t*2) if down else 0)
    if moving:
        # Lowest at weight transfer, highest at mid-flight.
        bob=(-.082-.061*cos(4*pi*(t-.122))) if run else (-.063-.021*cos(4*pi*(t-.10)))
    else:bob=-.021-bend+(.014*w if idle or wave else 0)
    hip=.61+bob
    stride=cos(t*tau) if moving else 0
    lean=17 if run else 6 if moving else 23*s if land else 31 if dash else 9*s if air else -7 if wave else 24*smooth(t*2) if down else 1.5*w
    set_('Pelvis',0,0,0,((.024 if moving else .006)*w,bob,0))
    set_('Spine',lean,-stride*9,4*stride if moving else -6*s if wave else 0)
    set_('Head',-lean*.69+(-6+12*t if air else 0),5*stride if moving else 7*w if idle else 0,6*w if idle else 6*s if wave else 0)
    set_('Blink',scale=.08 if down else 1-.93*max(0,1-abs(t-.642)*34) if idle or wave else 1)
    set_('Bob',9*w+13*stride)
    set_('Ribbon',-22*int(moving)-26*int(air)-29*int(dash)+12*w,9*w,9*stride)
    for side,k in [(1,'R'),(-1,'L')]:
        u=(t+(0 if side==1 else .5))%1
        a=u*tau
        # Two-segment analytic IK. Planted feet retract by the travelled distance.
        if moving:
            plant=.211 if run else .393
            span=2.71 if run else 1.30
            e=plant*span*.5
            if u<plant:
                z=e-span*u
                y=.108
                pitch=0
            else:
                f=(u-plant)/(1-plant)
                z=e*(smooth(f)*2-1)-(.13 if run else .034)*sin(f*tau)
                y=.108+(.293 if run else .125)*sin(f*pi)**1.4*(1.36-.72*f)
                pitch=(58 if run else 24)*sin(f*tau)*sin(f*pi)+9*sin(f*pi)
            arm=cos(a-.47)*(52 if run else 25)
            elbow=-47 if run else -21
            spread=8 if run else 4
        else:
            y=.108;z=.024*side;pitch=0
            arm=-4+4*w if idle else 0
            elbow=-12
            spread=5
            if air:
                z=.235*side*s
                y+=s*(.24 if side==1 else .14)
                pitch=s*(34 if side<0 else -6)
                arm=-8-31*side*s
                spread=13+69*s
            if land:arm=29*s;spread=12+23*s
            if dash:
                z=.31*side;y=.20 if side==1 else .245
                arm=39+9*s;elbow=-8;pitch=21 if side<0 else 4
            if down:arm=-47*smooth(t*2);spread=18
            if wave and side==1:
                arm=-12;elbow=-12;spread=5+smooth(t*6)*smooth((1-t)*6)*(75+10*sin(t*6*pi))
        angle=atan2(-z,hip-y)
        knee=acos(max(.01,min(1,sqrt(z*z+(hip-y)**2)/.502)))
        thigh=(angle-knee)*180/pi
        shin=2*knee*180/pi
        set_('Thigh'+k,thigh)
        set_('Knee'+k,shin)
        set_('Foot'+k,pitch-thigh-shin,side*4)
        set_('Arm'+k,arm,side*3,spread*side)
        set_('Hand'+k,elbow,0,((15+13*sin(t*6*pi))*smooth(t*6)*smooth((1-t)*6) if wave and side==1 else 0))
        set_('Ear'+k,-(31+13*sin(a-.72) if moving else 48 if dash else 21*s if air else 8+4*side*w)+21*s*int(land),0,-side*(8+6*w+(13 if k=='L' else 0)))
    return pose

def clockworks():
    asset('Gear',(-1.44,.29,-20.7),.9)
    teeth=[]
    for i in range(12):
        for t,r in [(-.43,.923),(-.32,.923),(-.225,1.07),(.225,1.07),(.32,.923)]:
            a=tau*(i+t)/12
            teeth.append((r*sin(a),r*cos(a)))
    slab('Sun wheel',orange,teeth,-.216,-.028,True,.022)
    cyl('Marine band',blue,(0,-.194,0),.94,.09,36)
    cyl('Enamel',sun,(0,-.072,0),.93,.119,36)
    cyl('Porcelain',milk,(0,-.021,0),.835,.038,40)
    for r,m,w in [(.828,snow,.026),(.658,honey,.012),(.242,orange,.016)]:
        hoop('Track',m,(0,0,0),r,w,True,n=40,tube=5)
    for j in range(12):
        t=tau*j/12
        box('Tread',teal if j%3==0 else honey,(.733*sin(t),.004,.733*cos(t)),(.093 if j%3==0 else .044,.01,.089),-t)
    jewel('Hub',sun,(0,.008,0),.205,1,5,.62,.014,True)
    asset('Crown',(-.04,.099,-19.42),1.45)
    strap('Headband',orange,0,.078,0,.266,.24,.124)
    strap('Band',sun,0,.104,0,.271,.25,.073)
    for i in range(6):
        a=tau*i/6
        def at(w,y,u=0):return (w*sin(a+u),y,w*cos(a+u))
        rows=[]
        for j in range(4):
            t=j/3
            rows.append([at(.24+.046*t,.123+t*(.22 if i%3==0 else .161),.54*(1-t*.986)*k/3) for k in range(-3,4)])
        grid('Point',sun,rows)
        ball('Pom',pale,rows[-1][3],(.043,.043,.043),10,6)
        ball('Stone',pink,at(.263,.121),(.041,.058,.041),10,6)
    asset('Star',(-.01,1.12,-20.4),2.28)
    pts=[]
    for j in range(10):
        a=pi*j/5
        r=.099 if j%2 else .188
        pts.append((r*sin(a),r*cos(a)))
    slab('Candy star',honey,pts,-.052,.052,False,.023)
    slab('Icing',sun,[(x*.9,y*.9) for x,y in pts],-.06,.06,False,.016)
    for d in [-1,1]:
        for k in [-1,1]:
            dot(blue,k*.034,.011,d*.059,.012,.029)
            dot(shine,k*.034,.024,d*.065,.006)
        line('Smile',blue,[(-.018,-.019,d*.061),(0,-.03,d*.061),(.018,-.019,d*.061)],.004)
    jewel('Twinkle',shine,(.156,.126,0),.039,1.32)
    asset('Pennon',(-2.02,.15,-19.52),.94)
    cyl('Pole',blue,(0,.507,0),.026,1.014,9)
    cyl('Socket',teal,(0,.048,0),.107,.096,12)
    ball('Cap',sun,(0,1.037,0),(.069,.074,.069))
    slab('Bunting',teal,[(0,.95),(.551,.95),(.426,.778),(.551,.591),(0,.591)],-.013,.013,False,.01)
    jewel('Mark',milk,(.211,.777,0),.131,1,5,.574,.027)
    asset('Tile',(-1.04,.235,-19.29),.76)
    box('Chunk',teal,(0,-.15,0),(.959,.197,.959),bev=.046)
    box('Keyline',snow,(0,-.067,0),(.978,.109,.978),bev=.036)
    box('Board',milk,(0,-.028,0),(.909,.056,.909),bev=.021)
    for d in [-1,1]:
        for k in [-1,1]:
            cyl('Peg',honey,(.356*d,.002,.356*k),.027,.009,8)
    asset('Quay',(.966,.166,-19.48),.89)
    box('Plinth',denim,(0,-.19,0),(.999,.203,.999))
    box('Edge',snow,(0,-.063,0),(.999,.121,.999),bev=.018)
    box('Slip',milk,(0,-.025,0),(.945,.05,.945))
    for d in [-1,1]:
        box('Forward',pale,(d*.068,.002,.133),(.175,.005,.059),-d*.61)
    asset('Gate',(1.263,.011,-20.97),.918)
    for w,r,m,z in [(.136,.93,denim,0),(.093,.897,sun,.06),(.042,.787,aqua,.055)]:
        hoop('Cloud tunnel',m,(0,.797,z),r,w,n=36,tube=8)
    for d in [-1,1]:
        for j in range(3):
            line('Wing',milk,[(.77*d,1.174-j*.096,.112),(d*(1.07-.082*j),1.211-j*.107,.092),(d*(1.34-.112*j),1.466-j*.138,.082)],[.075,.086,.01],9)
        box('Foot',teal,(d*.684,.091,0),(.537,.206,.426),bev=.061)
    jewel('Keystone',sun,(0,1.73,0),.331,1,5,.559,.222)
    asset('Bell',(1.921,.106,-19.69),1.12)
    hoop('Eye',blue,(0,.618,0),.081,.024,n=14)
    form('Bell',sun,[(.106,.273,.273),(.174,.251,.251),(.244,.183,.183),(.424,.163,.163),(.514,.121,.121),(.546,.059,.059)],18)
    hoop('Lip',orange,(0,.134,0),.261,.025,True,n=18)
    ball('Ding',scarlet,(0,.096,0),(.088,.083,.083))

def set_studio():
    studio=bpy.data.collections.new('Studio')
    sc.collection.children.link(studio)
    def aim(ob,at):
        ob.rotation_euler=(B(at)-ob.location).to_track_quat('-Z','Y').to_euler()
    def area(key,p,power,size,color):
        l=bpy.data.lights.new(key,'AREA')
        l.energy=power
        l.shape='DISK'
        l.size=size
        l.color=color
        ob=bpy.data.objects.new(key,l)
        studio.objects.link(ob)
        ob.location=B(p)
        aim(ob,(0,1,0))
    area('Softbox',(-3.6,4,3.3),420,3,(1,.8,.64))
    area('Side light',(3.3,2,2.7),205,3,(.54,.76,1))
    area('Sunset',(1,4,-2.5),520,2.6,(1,.77,.53))
    area('Velvet rim',(-2.7,2,-1.7),260,1.7,(.45,.62,1))
    bpy.ops.mesh.primitive_plane_add(size=120,location=(0,0,-.003))
    ground=bpy.context.object
    ground.name='Cyclorama'
    ground.data.materials.append(dye('Blue skies','84CBEE'))
    for src in list(studio.objects):
        if src.type=='LIGHT':
            duplicate=src.copy()
            duplicate.location.y+=20.3
            studio.objects.link(duplicate)
    cam=bpy.data.objects.new('Portrait',bpy.data.cameras.new('Portrait'))
    studio.objects.link(cam)
    sc.camera=cam
    cam.data.type='ORTHO'
    cam.data.ortho_scale=4.08
    cam.location=B((.04,2.28,9))
    aim(cam,(.04,1.12,0))
    sc.render.resolution_x=1800
    sc.render.resolution_y=1200

    sc.world=bpy.data.worlds.new('Daylight')
    sc.world.color=(.43,.56,.71)
    sc.render.engine='CYCLES'
    sc.cycles.samples=12
    sc.cycles.use_denoising=True
    sc.render.fps=30
    sc.frame_end=72
    sc.view_settings.view_transform='AgX'
    sc.view_settings.look='AgX - Medium High Contrast'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=bpy.data.objects['Pip Rig']
    for a in bpy.context.screen.areas:
        if a.type=='VIEW_3D':
            v=a.spaces.active
            v.region_3d.view_perspective='CAMERA'
            v.region_3d.view_camera_zoom=12
            v.overlay.show_overlays=False
            v.shading.color_type='MATERIAL'
            v.shading.show_cavity=True
            v.shading.show_shadows=True
    alt=cam.copy()
    alt.data=cam.data.copy()
    alt.name='Workshop'
    studio.objects.link(alt)
    alt.location=B((0,5.6,-15.0))
    aim(alt,(0,.44,-20.3))
    alt.data.ortho_scale=5.32
def render():
    set_studio()
    if 'draft' not in sys.argv:
        bpy.context.preferences.filepaths.save_version=0
        bpy.context.preferences.filepaths.file_preview_type='NONE'
        bpy.ops.wm.save_as_mainfile(filepath=str(BLEND),compress=True)
    if '--' not in sys.argv:return
    if 'draft' in sys.argv:
        sc.cycles.samples=4
        sc.render.resolution_percentage=58
    dest=Path(sys.argv[sys.argv.index('--')+1])
    sc.render.filepath=str(dest/'Pip.png')
    bpy.ops.render.render(write_still=True)
    if 'Gear' in bpy.data.objects:
        sc.camera=bpy.data.objects['Workshop']
        sc.render.filepath=str(dest/'Clockworks.png')
        bpy.ops.render.render(write_still=True)

def export(names=None,data=DATA,report=P/'SourceArt/mesh-counts.json'):
    if not bpy.data.filepath:raise RuntimeError("Open Atelier.blend first")
    def channel(v):return round(255*max(0,min(1,12.92*v if v<.0031308 else 1.055*v**(1/2.4)-.055)))
    for m in bpy.data.materials:
        node=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if m.node_tree else None
        rgb=node.inputs['Base Color'].default_value if node else m.diffuse_color
        swatch[m.name]=bytes(map(channel,rgb[:3]))+bytes([m.get('finish',255)])
    names=names or ['Pip','Tock','Gear','Crown','Star','Pennon','Tile','Quay','Gate','Bell']
    dg=bpy.context.evaluated_depsgraph_get()
    stats={}
    def pack(fmt,*args): stream.write(struct.pack('<'+fmt,*args))
    def label(name):
        b=name.encode()
        pack('B',len(b))
        stream.write(b)
    with open(data,'wb') as raw, gzip.GzipFile('',mode='wb',fileobj=raw,mtime=0,compresslevel=6) as stream:
        stream.write(b'TLC3')
        pack('i',len(names))
        for name in names:
            rt=bpy.data.objects.get(name+' Rig') or bpy.data.objects[name]
            skinned=rt.type=='ARMATURE'
            if skinned:rt.data.pose_position='REST'
            bpy.context.view_layer.update()
            bones=list(rt.data.bones) if skinned else []
            order=[b.name for b in bones] or ['Root']
            label(name)
            pack('i',len(order))
            for b in bones:
                label(b.name)
                pack('i3f',order.index(b.parent.name) if b.parent else -1,*C(b.head_local))
            if not bones:
                label('Root')
                pack('i3f',-1,0,0,0)
            lookup={}
            verts=[]
            ids=[]
            def weights(v):
                if not bones:return bytes(3)
                groups=sorted(((w.weight,order.index(obj.vertex_groups[w.group].name)) for w in v.groups if w.weight>0),reverse=True)
                assert 1<=len(groups)<=2,(obj.name,v.index)
                w,j=groups[0]
                r,k=groups[1] if len(groups)==2 else (0,0)
                return bytes([j,k,round(255*r/(w+r))])
            for obj in sorted(rt.children,key=lambda k:k.name):
                if obj.type!='MESH':continue
                ev=obj.evaluated_get(dg)
                me=ev.to_mesh()
                me.calc_loop_triangles()
                matrix=rt.matrix_world.inverted()@ev.matrix_world
                rot=matrix.to_3x3().inverted().transposed()
                wt=[weights(q) for q in me.vertices]
                v=[struct.pack('<3f',*C(matrix@q.co)) for q in me.vertices]
                normals=[struct.pack('<3h',*(round(k*32767) for k in C((rot@q.vector).normalized()))) for q in me.corner_normals]
                colors=[swatch[m.name] for m in me.materials]
                for t in me.loop_triangles:
                    if t.area<1e-10:continue
                    for vi,lo in zip(t.vertices,t.loops):
                        key=v[vi]+normals[lo]+colors[t.material_index]+wt[vi]
                        if key not in lookup:
                            lookup[key]=len(verts)
                            verts.append(key)
                        ids.append(lookup[key])
                ev.to_mesh_clear()
            pack('ii',len(verts),len(ids))
            stream.write(b''.join(verts))
            stream.write(struct.pack('<%di'%len(ids),*ids))
            clips=moves if name=='Pip' else owl_moves if name=='Tock' else {}
            stats[name]={'bones':len(bones),'vertices':len(verts),'triangles':len(ids)//3,'actions':clips}
            pack('i',len(clips))
            if not bones:continue
            rt.data.pose_position='POSE'
            for key,n in clips.items():
                rt.animation_data.action=bpy.data.actions[name+'_'+key]
                label(key)
                pack('i',n)
                for f in range(n+1):
                    sc.frame_set(f+1)
                    # Rebake oriented Blender bones into parent-relative transforms on neutral Unity axes.
                    skin={b.name:rt.pose.bones[b.name].matrix@b.matrix_local.inverted() for b in bones}
                    for b in bones:
                        rel=skin[b.name]@Matrix.Translation(b.head_local)
                        if b.parent:rel=Matrix.Translation(-b.parent.head_local)@skin[b.parent.name].inverted()@rel
                        q=rel.to_quaternion()
                        pack('8f',*C(rel.translation),q.x,q.z,-q.y,q.w,rel.to_scale().z)
    print('EXPORT',stats,data.stat().st_size)
    report.write_text(json.dumps(stats,indent=2)+'\n')
if __name__=='__main__':
    if publish:export()
    else:
        rabbit()
        owl()
        clockworks()
        render()
