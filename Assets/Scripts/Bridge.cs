using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Twilight.Studio;
using static Twilight.Atelier;

namespace Twilight {
public partial class TwilightGame {
    Transform podium,trail;
    [SerializeField,HideInInspector] Transform handbell;
    readonly Vector3 pedestal=V(3.32f,3.45f,-22.25f);
    const float walkY=1.03f,start=-60,end=-9.3f,opening=.96f;
    // 同一索引表示同一道围栏。bars 记录前后位置，slots 记录缺口相对桥中心的左右偏移。
    readonly float[] bars={-54,-48.8f,-42.3f,-35.9f,-29.2f,-23.8f,-17.41f,-12.9f};
    readonly float[] slots={-1.31f,.27f,1.31f,-1.32f,0,1.38f,-1.28f,.61f};
    readonly float[] stops={start,-46,-33,-21};

    int signal,cycle;
    float bellTime,window;
#if UNITY_EDITOR
    Material warning,curtain,lightRim,safe;
    static CombineInstance Place(string key,Vector3 pos,Vector3 size,float yaw=0){
        return new CombineInstance{mesh=MeshOf(key),transform=Matrix4x4.TRS(pos,Quaternion.Euler(0,yaw,0),size)};
    }
    // 在编辑器里按区域合并静态零件。警钟、星星等会动的物体保留独立节点。
    void Weld(string label,Transform t,List<CombineInstance> items,Material m=null){
        var joined=new Mesh{name=label,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        joined.CombineMeshes(items.ToArray(),true,true);items.Clear();
        MeshPart(label,t,Vector3.zero,Vector3.one,joined,m?m:Finish);
    }
    void Collect(int level,int index,Vector3 pos,Transform parent=null){
        var star=Prop("Star",parent?parent:stages[level],pos,1.3f);
        star.name="充能星星 "+(index+1);
        pickups[level*3+index]=star;
    }
#endif
    void BuildStage(){
        // 场景展示时棋盘移到一旁，避免遮住前两关。开玩前要移回判定使用的坐标。
        stages[0].parent.gameObject.SetActive(true);
        stages[2].localPosition=Vector3.zero;
#if UNITY_EDITOR
        foreach(var course in stages){
            var preview=course.Find(PreviewOnly);
            if(preview)preview.gameObject.SetActive(false);
        }
#endif
        for(int i=0;i<pickups.Length;i++)starY[i]=pickups[i].localPosition.y;
        BoardMaterials();
        windowProps=new MaterialPropertyBlock();
        pressSurface=press.GetComponent<Renderer>();
        targetSurface=marks[0].GetComponent<Renderer>();
        gateSurface=gate.GetComponent<Renderer>();
        openGate=gateSurface.sharedMaterial;
        closedGate=new Material(openGate){color=Dye("757AA0")};
        var beam=Air("FF4149",1);beam.SetFloat("_Soft",-2);
        var band=ray.Find("Cube");
        band.GetComponent<Renderer>().sharedMaterial=beam;
        band.localScale=V(10.18f,.09f,.31f);
        ray.Find("Cylinder").gameObject.SetActive(false);
        podium=Prop("Gear",null,pedestal+V(.39f,-.015f,.24f),1.81f);
        trail=Node("Comet",null,Vector3.zero);
        var streak=Air("7BE8FF",.55f,true);
        for(int i=-1;i<=1;i++)Shape(trail,PrimitiveType.Quad,V(i*.093f,0,-.24f),V(.219f,1.01f,1),streak).localEulerAngles=V(90,0,0);
        MakeMotes();
    }
#if UNITY_EDITOR
    void MakeCauseway(){
        var t=stages[0];var a=new List<CombineInstance>();
        for(int j=0;j<42;j++){
            float z=start-2.05f+j*1.39f;
            for(int k=-1;k<=1;k++)
                a.Add(Place("Quay",V(X+k*1.84f,walkY,z),V(1.841f,1.07f,1.391f)));
            if(j%3==0){
                a.Add(Place("Pennon",V(X+2.697f,walkY,z),Vector3.one*.68f));
                a.Add(Place("Pennon",V(X-2.697f,walkY,z),Vector3.one*.68f,180));
            }
        }
        Weld("高桥 · 三列桥面与沿途旗帜",t,a);
        var block=new List<CombineInstance>();var route=new List<CombineInstance>();var veil=new List<CombineInstance>();
        CombineInstance Beam(Vector3 from,Vector3 to,float w){
            var rot=Quaternion.FromToRotation(Vector3.up,(to-from).normalized);
            return new CombineInstance{mesh=Primitive(PrimitiveType.Cylinder),transform=Matrix4x4.TRS((from+to)*.5f,rot,V(w,(to-from).magnitude*.5f,w))};
        }
        for(int i=0;i<bars.Length;i++){
            float z=bars[i],gap=X+slots[i];
            for(int d=-1;d<=1;d+=2){
                float edge=gap+d*opening;
                var from=V(edge,walkY+.31f,z);var to=V(X+d*2.74f,walkY+.31f,z);
                var pole=V(edge,walkY+.008f,z);
                a.Add(Place("Tile",pole,V(.23f,1.64f,.23f)));
                a.Add(Place("Bell",pole+V(0,.529f,0),Vector3.one*.314f));
                block.Add(Beam(pole,pole+V(0,.59f,0),.05f));
                block.Add(Beam(from,to,.033f));
                veil.Add(new CombineInstance{mesh=Primitive(PrimitiveType.Quad),transform=Matrix4x4.TRS((from+to)*.5f,Quaternion.identity,V(Abs(from.x-to.x),.579f,1))});
            }
            route.Add(Beam(V(gap-opening,walkY+.024f,z),V(gap+opening,walkY+.024f,z),.038f));
        }
        for(int i=1;i<stops.Length;i++){
            float z=stops[i];
            for(int d=-1;d<=1;d+=2)a.Add(Place("Pennon",V(X+d*2.417f,walkY,z),Vector3.one*1.04f,d==1?0:180));
            route.Add(Beam(V(X-2.55f,walkY+.036f,z),V(X+2.55f,walkY+.036f,z),.047f));
        }
        a.Add(Place("Gear",V(X,walkY+.31f,end+2.39f),Vector3.one*2.08f));
        Weld("围栏立柱、警铃与守望台",t,a);
        var hook=V(X+2.13f,walkY+3.53f,end+2.5f);
        var oak=Paint("5A3340");var bronze=Paint("DA9A54",.19f);
        handbell=Node("Bell hinge",t,hook);
        Prop("Bell",handbell,V(0,-.987f,0),1.54f);
        var wood=Node("钟架",t,Vector3.zero);
        Box(wood,hook+V(.521f,-1.76f,0),V(.146f,3.58f,.174f),oak).name="竖柱";
        Box(wood,hook+V(.184f,.142f,0),V(1.06f,.147f,.183f),oak).name="横梁";
        Bar(wood,hook+V(.03f,.126f,0),hook+V(.51f,-.634f,0),.067f,bronze).name="斜撑";
        Bar(wood,hook+V(0,0,-.16f),hook+V(0,0,.16f),.084f,bronze).name="转轴";
        Prop("Star",wood,hook+V(.521f,.14f,-.12f),1.22f).name="装饰星";
        route.Add(Beam(V(X-2.7f,walkY+.052f,end),V(X+2.7f,walkY+.052f,end),.092f));
        Weld("八道栏杆",t,block,warning);Weld("安全缺口与存档线",t,route,lightRim);
        curtain.SetFloat("_Soft",3);Weld("条纹围栏",t,veil,curtain);
        for(int i=0;i<3;i++)Collect(0,i,V(X+new[]{1.94f,-1.9f,1.74f}[i],walkY+.374f,new[]{-51,-39.56f,-19.3f}[i]));
    }
#endif
    void ResetSignal(){
        position=V(X,walkY,stops[mark]);
        foreach(var item in cloaks)Visible(item,item.position.z>position.z);
        signal=cycle=0;window=bellTime=3.31f;
        guard.root.position=V(X,walkY+.426f,end+2.27f);
    }
    void SignalStep(float dt){
        position.x=Clamp(position.x,X-2.49f,X+2.49f);position.z=Max(position.z,start-.83f);
        bellTime-=dt;
        if(bellTime<=0){
            // 0 放行 → 1 响铃预警 → 2 停步。模型转身、界面提示和移动判定都读 signal。
            signal = (signal + 1) % 3;
            if (signal == 0){
                cycle++;
                window = 2.22f + 1.32f * Repeat(.32f + cycle * .618f + mark * .31f, 1);
                Sound(10, .81f);
            }else if (signal == 1){
                window = .669f;
                Sound(6);
                Buzz(11000, .18f);
            }else{
                window = 1.52f + .57f * Repeat(.19f + cycle * .372f, 1);
                Sound(8);
                Buzz(24000, .16f);
            }
            bellTime = window;
        }
        CloakStep(dt);if(mode!=Mode.Journey)return;
        for(int i=0;i<bars.Length;i++)if(Abs(position.z-bars[i])<.12f&&Abs(position.x-X-slots[i])>opening-.084f){
            Fall("碰到围栏啦，走薄荷绿缺口");return;
        }
        if(mark+1<stops.Length&&position.z>=stops[mark+1]){
            mark++;SaveRun();Say("旗帜已点亮   ·   "+mark+" / 3");Sound(9,.54f);
        }
        if(position.z>=end)ClearStage();
    }
    void SignalArt(float dt){
        foreach(var item in cloaks)FloatItem(item,walkY+.47f);
        float turn=signal==0?(cycle==0?0:1-Step((window-bellTime)*3.3f)):signal==1?Step(1-bellTime/window):1;
        guard.root.localEulerAngles=V(0,turn*180,0);
        guard.Play(turn>0?"Alert":"Idle",turn>0?turn:Overview?0:Repeat(clock/2.4f,1),dt);
        guard.Alert(signal==2?1:signal==1&&turn>.55f&&turn<.79f?.88f:0);
        handbell.localEulerAngles=V(0,0,signal==1?Sin(16*clock)*24:0);
        Lighting(.075f+turn*.48f);
    }
    // 第二关用圆形落脚区代替逐个轮齿的碰撞体。0 和 16 是起终点，5、10 是存档平台。
    const int wheels=16;
    const float stride=2.79f;
    const float gearZ=-51;
    [SerializeField,HideInInspector] Transform[] gears=new Transform[wheels+1];
    readonly float[] lane={0,.26f,.96f,1.45f,.65f,-.22f,-.81f,-1.32f,-.20f,.82f,1.33f,.47f,-.42f,-1.27f,-.38f,.3f,0};
    readonly float[] drift={0,0,0,0,.48f,0,.58f,.62f,0,.65f,0,.45f,.55f,.63f,.27f,.38f,0};
    float mechanics;
    int onGear;
    static bool Mooring(int j)=>j==0||j==5||j==10||j==wheels;
    static float Radius(int j)=>Mooring(j)?1.282f:(j<5?1.08f:.986f);
    static readonly float[] heights=new float[wheels+1];
    static TwilightGame(){
        for(int i=0;i<=wheels;i++)heights[i]=1.4f+.149f*i+.115f*Sin(i*1.51f);
    }
    static float PlatformY(int j)=>heights[j];
    static float Spin(int j)=>Mooring(j)?0:(j%2==0?1:-1)*(27+3.14f*j);
    // 同一条轨迹同时用于绘制、落地判定和预测。给 sec 传未来时刻就能瞄准移动中的飞轮。
    Vector3 GearAt(int j,float sec){
        return V(2.53f+lane[j]+drift[j]*Sin(sec*(1.11f+.012f*j)+j),PlatformY(j),gearZ+j*stride);
    }
#if UNITY_EDITOR
    void MakeGears(){
        var t=stages[1];
        for(int j=0;j<=wheels;j++){
            var q=gears[j]=Prop("Gear",t,GearAt(j,0),Radius(j),Mooring(j)?safe:null);
            if(Mooring(j)&&j!=wheels){
                Prop("Pennon",q,V(.779f,0,0),.57f,safe);
                Prop("Pennon",q,V(-.779f,0,0),.57f,safe).localEulerAngles=V(0,180,0);
            }
        }
        Prop("Gate",gears[wheels],V(0,.051f,.24f),.81f);
        for(int i=0;i<3;i++)Collect(1,i,V(.64f,.39f,0),gears[3+5*i]);
    }
#endif
    void ResetGears(){
        for(int i=0;i<springs.Length;i++)Visible(springs[i],mark<=6+5*i);
        onGear=mark;mechanics=0;position=GearAt(onGear,0);
    }
    void UpdateGears(){
        float t=Overview&&!reduced?timer:mechanics;
        for(int j=1;j<wheels;j++){
            if(Mooring(j))continue;
            gears[j].SetPositionAndRotation(GearAt(j,t),Quaternion.Euler(0,t*Spin(j),0));
        }
        foreach(var item in springs)FloatItem(item,.39f);
    }
    float Footing(){
        for(int i=Max(onGear-1,0);i<=Min(wheels,onGear+2);i++)
            if(Flat(position-gears[i].position).sqrMagnitude<Radius(i)*Radius(i))return PlatformY(i);
        return -10;
    }
    void LandGear(int i){
        Ground(PlatformY(i));onGear=i;
        if(Mooring(i)&&i>mark&&i<wheels){
            mark=i;SaveRun();Sound(9);Say("旗帜已点亮   ·   "+i+" / "+wheels);
        }
        if(i==wheels)ClearStage();
    }
    void GearStep(Vector3 prev,float dt,bool wasAir){
        float before=mechanics;
        mechanics+=dt;
        // 脚接触飞轮时，角色同时跟随圆心平移和轮面转动。离地后不再跟随。
        if (!wasAir && !Mooring(onGear)){
            var center = GearAt(onGear, before);
            var offset = Flat(prev - center);
            var rotated = Quaternion.Euler(0, Spin(onGear) * dt, 0) * offset;
            position += GearAt(onGear, mechanics) - center + rotated - offset;
        }
        // 只检查附近的平台。先确认角色向下穿过台面高度，再检查脚是否在圆内。
        for(int i=Max(0,onGear-1);vert<=0&&i<=Min(wheels,onGear+2);i++){
            float top=PlatformY(i);
            if(prev.y<top-.009f||position.y>top+.001f)continue;
            var center=GearAt(i,mechanics);
            if(!Near(position,center,Radius(i)+.021f))continue;
            LandGear(i);
            if(gear==GearState.Empty&&CanGrabSpring&&Near(position,center,.81f))
                Equip(springs[(i-6)/5]);
            break;
        }
        if(position.y<PlatformY(onGear)-1.34f)Fall("踩空啦");
    }
}
}
