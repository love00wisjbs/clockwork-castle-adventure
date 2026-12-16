#if UNITY_EDITOR
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Twilight.Studio;
using static Twilight.Atelier;

namespace Twilight {
public partial class TwilightGame {
    // 将零件颜色存到顶点上，再合并成一张网格，让各色零件共用材质。
    sealed class ToyMould {
        readonly List<CombineInstance> parts=new List<CombineInstance>();
        readonly List<Color32> paint=new List<Color32>();
        public const string blue="202D63",gold="FFBF2C",white="FFF9DF";
        public void Piece(Mesh shape,string tint,Vector3 at,Vector3 scale,float roll=0,float yaw=0){
            parts.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(at,Quaternion.Euler(0,yaw,roll),scale)});
            Color32 color=Dye(tint);color.a=172;
            for(int i=0;i<shape.vertexCount;i++)paint.Add(color);
        }
        public void Round(string tint,Vector3 p,Vector3 size,float rot=0){
            Piece(Primitive(PrimitiveType.Sphere),tint,p,size,rot);
        }
        public Mesh Bake(string id){
            var mesh=new Mesh{name=id};mesh.CombineMeshes(parts.ToArray(),true,true);
            mesh.SetColors(paint);mesh.RecalculateBounds();return mesh;
        }
    }
    static Mesh HammerMould(){
        var m=new ToyMould();
        // 原点在锤面中心，与 PoseMallet 的接触点一致。每对轮廓参数依次表示轴向位置和半径。
        const string ink=ToyMould.blue, brass=ToyMould.gold, cream=ToyMould.white;
        const float axle=.72f;
        void Turn(string dye,Vector3 centre,float roll,params float[] contour){
            const int sides=24;
            var v=new Vector3[sides*contour.Length/2];
            var tri=new int[6*(v.Length-sides)];
            for(int j=0;j<contour.Length/2;j++){
                for(int k=0;k<sides;k++){
                    int k0=j*sides+k;
                    float a=2*PI*k/sides,r=contour[j*2+1];
                    v[k0]=V(r*Cos(a),contour[j*2],r*Sin(a));
                    if(j==0)continue;
                    int k1=j*sides+(k+1)%sides,index=(k0-sides)*6;
                    tri[index]=k0-sides;tri[index+1]=k0;tri[index+2]=k1;
                    tri[index+3]=k0-sides;tri[index+4]=k1;tri[index+5]=k1-sides;
                }
            }
            var part=new Mesh{vertices=v,triangles=tri};part.RecalculateNormals();
            m.Piece(part,dye,centre,Vector3.one,roll);
        }
        void Head(string dye,params float[] profile)=>Turn(dye,Vector3.zero,0,profile);
        void Grip(string dye,params float[] profile)=>Turn(dye,V(0,axle,0),90,profile);
        // 绕轴生成锤面、锤身和金属箍，圆周分段数由 Turn 中的 sides 控制。
        Head(ink,0,0,0,.41f,.033f,.482f,.095f,.5f,.18f,.477f,.19f,0);
        Head("EF354F",.109f,.46f,.14f,.515f,.25f,.515f,.3f,.42f,1.14f,.42f,1.2f,.515f,1.31f,.515f,1.36f,.49f);
        Head(ink,1.337f,.48f,1.35f,.508f,1.416f,.503f,1.45f,.444f,1.45f,0);
        foreach(float y in new[]{.2f,1.25f})Head(cream,y-.027f,.517f,y+.027f,.517f);
        foreach(float y in new[]{.357f,1.093f}){
            Head(ink,y-.097f,.414f,y-.077f,.474f,y+.077f,.474f,y+.097f,.414f);
            Head(brass,y-.067f,.472f,y-.046f,.495f,y+.046f,.495f,y+.067f,.472f);
        }
        Grip(ink,.27f,.212f,.49f,.204f,.66f,.157f,1.5f,.137f,2.18f,.188f,2.24f,.164f,2.25f,0);
        Grip("B25E32",.53f,.17f,.7f,.139f,1.43f,.121f);
        Grip(brass,.42f,.22f,.51f,.227f,.592f,.189f,.625f,.145f);
        Grip("32CEC1",1.34f,.156f,1.42f,.18f,1.96f,.18f,2.05f,.15f);
        foreach(float x in new[]{1.38f,2.075f})Grip(brass,x-.061f,.173f,x-.032f,.201f,x+.032f,.201f,x+.061f,.167f);
        for(int i=0;i<4;i++){
            float x=1.502f+i*.132f;
            Grip("257394",x,.181f,x+.038f,.181f);
        }
        // 俯视时能看见锤顶的刻度，正面特写则能看到钟盘。
        Head(brass,1.445f,.36f,1.468f,.358f,1.49f,.321f,1.49f,0);
        Head("DF3643",1.49f,.282f,1.499f,.282f,1.499f,0);
        for(int i=0;i<5;i++){
            float a=72*i;
            var d=Quaternion.Euler(0,a,0)*Vector3.forward;
            m.Piece(Primitive(PrimitiveType.Cube),cream,V(0,1.511f,0)+d*.096f,V(.108f,.036f,.205f),0,a);
        }
        m.Round(ink,V(0,axle,-.396f),V(.605f,.601f,.12f));
        m.Round(cream,V(0,axle,-.42f),V(.48f,.48f,.109f));
        m.Piece(Primitive(PrimitiveType.Cube),ink,V(.048f,axle+.055f,-.479f),V(.05f,.184f,.03f),-37);
        m.Piece(Primitive(PrimitiveType.Cube),ink,V(-.059f,axle,-.479f),V(.145f,.05f,.03f));
        m.Round(brass,V(0,axle,-.5f),Vector3.one*.097f);
        return m.Bake("ClockPress");
    }
    void CreateWearables(){
        cloaks[0]=Prop("MoonCloak",stages[0],V(X-.73f,walkY+.47f,-44.55f),.79f);
        cloaks[1]=Prop("MoonCloak",stages[0],V(X+1.46f,walkY+.47f,-26.81f),.79f);
        // 左脚必须排在右脚前面，换装时 Wardrobe 按子节点的顺序绑定脚骨。
        Transform Pair(string key,string label,Transform mount,Vector3 p,float scale){
            var pair=Node(label,mount,p);
            Prop(key+"L",pair,V(-.16f,0,0));
            Prop(key+"R",pair,V(.16f,0,0));
            pair.localScale=Vector3.one*scale;
            return pair;
        }
        for(int i=0;i<2;i++){
            cloaks[i].name="隐身斗篷 "+(i+1);
            springs[i]=Pair("Spring","弹簧靴 "+(i+1),gears[6+i*5],V(0,.39f,0),1.16f);
        }
        boot=Pair("Wing","飞行靴",stages[2],BootDisplay,.95f);
    }
    public void CreateToys(){
        CreateWearables();
        press=MeshPart("发条摆锤",stages[2],Vector3.zero,Vector3.one,HammerMould(),Finish);
        PoseMallet(Center(51),.5f,1);
        var warningInk=Air("FF4848",1);warningInk.SetFloat("_Soft",-4);
        for(int i=0;i<marks.Length;i++){
            var q=Shape(stages[2],PrimitiveType.Quad,Center(51+cross[i])+Vector3.up*.066f,Vector3.one*unitTile,warningInk);
            q.localRotation=Quaternion.Euler(90,0,0);q.name="落锤预警 "+(i+1);marks[i]=q;
        }
    }
}
}
#endif
