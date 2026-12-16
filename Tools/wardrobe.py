"""Separate courier wardrobe. Local origins match Spine, FootL and FootR in Atelier.blend.
Create only from a clean background process. Use --publish on the edited wardrobe to export.
"""
import sys, math
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import atelier as a
from atelier import (bpy, P, sc, B, Vector, Matrix, sin, cos, tau, pi, asset, dye, line,
                     slab, grid, ball, jewel, hoop, strap, form, blue, milk, shine, night,
                     honey, orange, sun, sky, teal, mint, aqua, pink, light, felt, scarlet)
names=['MoonCloak','SpringL','SpringR','WingL','WingR']
jade=dye('Lagoon satin','087E89')
emerald=dye('Moon pool','05C799')
ink=dye('Midnight edging','142B58')
royal=dye('Violet candy','7538C2')
orchid=dye('Orchid enamel','BF88FF',172)
ruby=dye('Hot vermilion','E54426')
metal=dye('Brass braid','FFE171',172)
def finish(origin,anchor):
    a.root['attach_to']=anchor
    a.root['bind_point_xyz']=list(origin)
    for obj in a.root.children:
        obj.data.transform(Matrix.Translation(-B(origin)))

def cloak():
    asset('MoonCloak',(1.41,.57,0),1.16,-.14)
    def point(u,t,extra=0):
        w=.218+.228*t+.071*sin(pi*t)
        pleat=.027*cos(3*pi*u)*(.28+.72*t)
        z=.343+.326*t+.045*sin(pi*t)-.19*u*u+pleat+extra
        y=1.047-.742*t+.112*u*u*t+.033*t**4*(1-cos(pi*3*u))
        return (w*u,y,-z)
    def strip(name,mat,start,end,steps,offset):
        grid(name,mat,[[point(i/18-1,start+(end-start)*j/steps,offset) for i in range(37)] for j in range(steps+1)])
    strip('01 • Swept silk',jade,0,.97,14,0)
    strip('02 • Scalloped hem',ink,.907,1,4,.004)
    strip('03 • Mint hem',mint,.922,.959,2,.009)
    strip('04 • Gold seam',metal,.874,.893,1,.009)
    for d in (-1,1):
        line('Fold piping',metal,[point(d,i/20,.008) for i in range(21)],.012)
        line('Outer pleat',emerald,[point(d*.794,i/20,.011) for i in range(1,18)],.009)
    # Soft gathered hood, raised clasp and braided cords. A hollow neck fits over the scarf.
    for i,(col,r,y,z) in enumerate([(ink,.331,.946,-.048),(emerald,.337,.988,-.06),(mint,.319,1.035,-.052)]):
        hoop('Gathered neck '+str(i),col,(0,y,z),r,.048 if i<2 else .032,True,.92,32,8)
    for j in range(2):
        line('Hood fold',emerald if j==0 else teal,
            [(.301*sin(v),1.005+.043*j-(.148-.038*j)*cos(v),-.19-.239*cos(v)) for v in [i*pi/26 for i in range(-13,14)]],.047 if j==0 else .037,8)
    # Crescent follows the curved back instead of floating on a flat billboard.
    def stitch(x,y):return point(x/.426,.51-y/.742,.036)
    rows=[]
    for j in range(19):
        s=j/18
        u=1.073+4.137*s
        outer=(.151*cos(u),.152*sin(u))
        inner=(.072-.143*sin(pi*s),.133*cos(pi*s))
        rows.append([stitch(outer[0],outer[1]),stitch(inner[0],inner[1])])
    grid('Embroidered moon',metal,rows)
    for x,y,r in [(.079,.045,.055),(.16,.147,.028),(-.246,.085,.025),(.22,-.069,.021),(-.176,-.119,.019)]:
        jewel('Star stitch',shine,stitch(x,y),r,1.36,4,.36,.009)
    ball('Clasp socket',ink,(0,.89,-.453),(.085,.087,.036))
    ball('Brass clasp',honey,(0,.89,-.473),(.066,.066,.031))
    jewel('Clasp crystal',aqua,(0,.89,-.504),.046,1,5)
    for u in [-1,-.665,0,.665,1]:
        ball('Dewdrop',metal,point(u,1,.012),(.019,.028,.019),10,6)
    finish((0,.68,0),'Spine')

def boot(wing,d):
    foot='R' if d>0 else 'L'
    asset(('Wing' if wing else 'Spring')+foot,((-1.494 if wing else .186)+d*.244,.41,.015),1.29 if wing else 1.53,-.36+d*.09)
    base,trim,edge=(royal,orchid,aqua) if wing else (ruby,orange,sun)
    h=.026 if wing else .132
    if not wing:
        strap('Non-slip base',ink,0,.019,.035,.123,.182,.038)
        strap('Brass seat',honey,0,.046,.034,.119,.175,.024)
        for z in (-.053,.115):
            path=[]
            for i in range(45):
                q=i/44
                path.append((.080*sin(q*5*pi),.055+.077*q,z+.067*cos(q*5*pi)))
            line('Twin heel springs',metal,path,.014,6)
        line('Rear welt',metal,[(-.055,.147,-.119),(0,.15,-.143),(.055,.147,-.119)],.008,6)
    strap('Tread',ink,0,h+.008,.05,.121,.194,.041)
    strap('Edge light',edge,0,h+.036,.05,.123,.195,.022)
    form('Slipper',base,[(h+.04,.12,.19,.05),(h+.073,.121,.191,.05),
          (h+.123,.111,.155,.032),(h+.151,.109,.111,-.003),(.316 if wing else .33,.105,.11,-.002)],20)
    ball('Toe shell',trim,(0,h+.092,.145),(.114,.074,.102),16,8)
    strap('Collar',trim,0,.307 if wing else .333,-.004,.125,.13,.082)
    strap('Piping',metal,0,.341 if wing else .366,-.004,.126,.13,.021)
    ball('Lining',ink,(0,.357 if wing else .381,-.004),(.093,.009,.098),20,5)
    for i in range(2):
        line('Laces',milk,[(-.076,h+.131+.027*i,.127-.022*i),(0,h+.155+.024*i,.151-.023*i),(.076,h+.131+.027*i,.127-.022*i)],.011)
    p=(d*.112,.198 if wing else .242,-.056)
    if wing:
        # Three rounded primaries with a blue underwing. Kept clear of the inner ankles.
        for j in range(3):
            length=.623-.097*j
            y=.202-.037*j
            for layer in range(2):
                tip=.352-.107*j
                thick=.067-.014*layer
                rows=[]
                for k in range(13):
                    t=k/12
                    x=d*(.086+t*length)
                    centre=y+tip*t**1.5-.019*sin(pi*t)-.026*(1-layer)
                    z=-.064-.29*t+.024*j-.032*layer
                    w=thick*(.23+.8*sin(pi*t)**.55)
                    rows.append([(x,centre+w*cos(i*pi/4),z+.041*sin(i*pi/4)) for i in range(8)])
                grid('Feather '+str(j+1),[sky,milk if j!=1 else mint][layer],rows,True,True)
        jewel('Wing star',honey,(.177*d,.225,-.131),.063,1,5,.5,.013)
        line('Heel wing',edge,[(0,.088,-.149),(d*.09,.117,-.119),(d*.145,.156,-.073)],.014,6)
    else:
        for j in [0,1]:
            y=.197+.062*j
            slab('Booster fin',sun if j else orange,[(d*.097,y),(d*.223,y+.089),(d*.194,y+.007),(d*.111,y-.042)],-.09,-.052,False,.008)
        ball('Copper heel',orange,(0,.207,-.118),(.086,.067,.038))
        line('Up arrow',milk,[(-.05,.205,-.158),(0,.249,-.158),(.05,.205,-.158)],.013)
    ball('Ankle buckle',ink,p,(.031,.058,.056))
    ball('Button',edge,(d*.135,p[1],p[2]),(.023,.039,.039))
    finish((0,.108,0),'Foot'+foot)

def studio():
    c=bpy.data.collections.new('Studio')
    sc.collection.children.link(c)
    def place(obj,pos):
        c.objects.link(obj)
        obj.location=B(pos)
        obj.rotation_euler=(B((0,.534,0))-obj.location).to_track_quat('-Z','Y').to_euler()
        return obj
    cam=place(bpy.data.objects.new('Wardrobe',bpy.data.cameras.new('Wardrobe')),(0,2.42,-6.7))
    cam.data.type='ORTHO';cam.data.ortho_scale=5.88;sc.camera=cam
    for name,p,energy,sz in [('Key',(-3,4,-3),380,4),('Sky',(3,3,-2),210,3),('Rim',(1,4,3),425,3)]:
        data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.shape='DISK';data.size=sz
        place(bpy.data.objects.new(name,data),p)
    sc.world=bpy.data.worlds.new('Daylight');sc.world.use_nodes=True
    env=sc.world.node_tree.nodes.get('Background');env.inputs[0].default_value=(.47,.724,.99,1);env.inputs[1].default_value=.84
    sc.render.engine='CYCLES';sc.cycles.samples=12;sc.cycles.use_denoising=True
    sc.render.resolution_x=1680;sc.render.resolution_y=538;sc.render.resolution_percentage=100
    sc.view_settings.view_transform='AgX'
    sc.render.image_settings.file_format='PNG'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type!='VIEW_3D':continue
            space=area.spaces.active;space.overlay.show_overlays=False
            space.region_3d.view_perspective='CAMERA'
            space.shading.type='SOLID';space.shading.color_type='MATERIAL'

def publish():
    a.export(names,P/'Assets/Resources/TravelGear.bytes',P/'SourceArt/travel-gear.json')
if __name__=='__main__':
    if '--publish' in sys.argv:
        publish()
    else:
        cloak()
        for iswing in [False,True]:
            pair=bpy.data.collections.new('Flight pair' if iswing else 'Spring pair');sc.collection.children.link(pair)
            for d in [-1,1]:
                boot(iswing,d)
                pair.children.link(a.col);sc.collection.children.unlink(a.col)
        studio()
        bpy.context.view_layer.update()
        bpy.context.preferences.filepaths.save_version=0
        bpy.ops.wm.save_as_mainfile(filepath=str(P/'SourceArt/TravelGear.blend'),compress=True)
        publish()
        if '--poster' in sys.argv:
            sc.render.filepath=sys.argv[sys.argv.index('--poster')+1]
            bpy.ops.render.render(write_still=True)
