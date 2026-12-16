using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using System.IO;
using System.IO.Compression;

namespace Twilight {
public static class Studio {
    public static Shader lit,veil;
    static Dictionary<(string,float),Material> cache;
    public static void Init(Shader l, Shader v){ lit=l;veil=v;cache=new Dictionary<(string,float),Material>();Atelier.Load(); }
    public static Color Dye(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
    // 相同颜色与发光强度的零件共用材质。需要独立改色时应复制材质。
    public static Material Paint(string hex,float glow=0){
        if(cache.TryGetValue((hex,glow),out var m))return m;
        m=new Material(lit){color=Dye(hex),name=hex};m.SetFloat("_Shine",glow);
        return cache[(hex,glow)]=m;
    }
    public static Material Air(string hex,float a,bool soft=false){
        var c=Dye(hex);c.a=a;var m=new Material(veil){color=c};m.SetFloat("_Soft",soft?1:0);return m;
    }
    public static Transform Node(string name,Transform parent,Vector3 pos){
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
    }
    public static Transform MeshPart(string name,Transform parent,Vector3 at,Vector3 size,Mesh mesh,Material mat){
        var t=Node(name,parent,at);t.localScale=size;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return t;
    }
    public static Transform Shape(Transform root,PrimitiveType type,Vector3 p,Vector3 size,Material m)
        =>MeshPart(type.ToString(),root,p,size,Primitive(type),m);
    public static Mesh Primitive(PrimitiveType type){
        return Resources.GetBuiltinResource<Mesh>(type+".fbx");
    }
    public static Transform Box(Transform t,Vector3 p,Vector3 size,Material m)=>Shape(t,PrimitiveType.Cube,p,size,m);
    public static Transform Bar(Transform parent,Vector3 from,Vector3 to,float width,Material m){
        var o=Shape(parent,PrimitiveType.Cylinder,(from+to)*.5f,new Vector3(width,(to-from).magnitude*.5f,width),m);
        o.localRotation=Quaternion.FromToRotation(Vector3.up,(to-from).normalized);
        return o;
    }
}
// 读取由 Blender 导出的网格、骨骼层级和动作采样。每个角色用一套骨骼驱动蒙皮。
public static class Atelier {
    public struct KeyFrame {
        public Vector3 pos;
        public Quaternion rot;
        public float height;
    }
    public class Pattern {
        public Dictionary<string,KeyFrame[]> actions=new Dictionary<string,KeyFrame[]>();
        public Mesh mesh;
        public Vector3[] pivot;
        public string[] names;
        public int[] parent;
    }
    static Dictionary<string,Pattern> assets;
    static Material finish;
    static Vector3 ReadV(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    public static void Load(){
        assets=new Dictionary<string,Pattern>();
        finish=Studio.Paint("FFFFFF",0);finish.SetFloat("_Atelier",1);
        LoadSet("Atelier");
#if UNITY_EDITOR
        if(!Application.isPlaying)LoadSet("TravelGear");
#endif
    }
    static void LoadSet(string source){
        var blob=Resources.Load<TextAsset>(source);
        if(!blob)throw new InvalidDataException("Missing "+source+".bytes");
        using(var s=new GZipStream(new MemoryStream(blob.bytes),CompressionMode.Decompress))
        using(var r=new BinaryReader(s)){
            if(new string(r.ReadChars(4))!="TLC3")throw new InvalidDataException();
            for(int count=r.ReadInt32();count>0;count--){
                string name=r.ReadString();
                int n=r.ReadInt32();
                var item=new Pattern{mesh=new Mesh{name=name},pivot=new Vector3[n],parent=new int[n],names=new string[n]};
                assets.Add(name,item);
                var pose=new Matrix4x4[n];
                for(int i=0;i<n;i++){
                    item.names[i]=r.ReadString();item.parent[i]=r.ReadInt32();item.pivot[i]=ReadV(r);
                    pose[i]=Matrix4x4.Translate(-item.pivot[i]);
                }
                int nv=r.ReadInt32(),nt=r.ReadInt32();
                var v=new Vector3[nv];var normal=new Vector3[nv];var colors=new Color32[nv];
                var weights=n>1?new BoneWeight[nv]:null;
                var faces=new int[nt];
                for(int i=0;i<nv;i++){
                    v[i]=ReadV(r);
                    normal[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())/32767f;
                    colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                    // 每个顶点最多受两根骨骼影响，文件只保存第二根的权重。
                    int j=r.ReadByte(),k=r.ReadByte();
                    float t=r.ReadByte()/255f;
                    if(n>1)weights[i]=new BoneWeight{boneIndex0=j,boneIndex1=k,weight0=1-t,weight1=t};
                }
                for(int i=0;i<nt;i++)faces[i]=r.ReadInt32();
                var m=item.mesh;
                m.vertices=v;m.normals=normal;m.colors32=colors;m.triangles=faces;
                if(n>1){m.bindposes=pose;m.boneWeights=weights;}
                m.RecalculateBounds();
                for(int left=r.ReadInt32();left>0;left--){
                    string key=r.ReadString();
                    var samples=new KeyFrame[(1+r.ReadInt32())*n];
                    for(int i=0;i<samples.Length;i++){
                        samples[i].pos=ReadV(r);
                        samples[i].rot=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        samples[i].height=r.ReadSingle();
                    }
                    item.actions.Add(key,samples);
                }
            }
        }
        Resources.UnloadAsset(blob);
    }
    public static Mesh MeshOf(string name)=>assets[name].mesh;
    public static Material Finish=>finish;
    public static Transform Prop(string name,Transform parent,Vector3 position,float scale=1,Material mat=null)
        =>Studio.MeshPart(name,parent,position,Vector3.one*scale,MeshOf(name),mat?mat:finish);
    public static Pattern PatternOf(string key)=>assets[key];
}
public sealed class Figure {
    readonly Atelier.Pattern rig;
    readonly Transform[] bones;
    readonly int blink;
    readonly Material ink;
    public readonly Transform root,head;
    public readonly SkinnedMeshRenderer skin;
    public int Index(string name)=>System.Array.IndexOf(rig.names,name);
    public Transform Joint(int i)=>bones[i];
    string last;
    float blend;
    public Figure(bool owl){
        rig=Atelier.PatternOf(owl?"Tock":"Pip");
        root=Studio.Node(rig.mesh.name,null,Vector3.zero);
        bones=new Transform[rig.names.Length];
        blink=Index("Blink");
        for(int i=0;i<bones.Length;i++){
            int j=rig.parent[i];
            bones[i]=Studio.Node(rig.names[i],j<0?root:bones[j],rig.pivot[i]-(j<0?Vector3.zero:rig.pivot[j]));
            if(rig.names[i]=="Head")head=bones[i];
        }
        skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
        ink=new Material(Atelier.Finish);
        ink.SetFloat("_Atelier",owl?3:2);
        skin.sharedMesh=rig.mesh;skin.sharedMaterial=ink;skin.bones=bones;skin.rootBone=bones[0];
        if(!owl){
            var line=Studio.Air("1F2A5C",1);line.SetFloat("_Soft",5);
            skin.sharedMaterials=new[]{ink,line};
        }
        skin.quality=SkinQuality.Bone2;
        skin.localBounds=new Bounds(Vector3.up,Vector3.one*3.9f);
        Play("Idle",0,1);
    }
    public void Alert(float amount){ink.SetFloat("_Alert",amount);}
    // phase 是动作进度（0 到 1）。切换动作后的前 90 毫秒内，逐渐混入新的姿势。
    public void Play(string motion,float phase,float dt){
        if(last!=motion){last=motion;blend=.09f;}
        var keys=rig.actions[motion];
        int n=bones.Length;
        float f=Clamp01(phase)*(keys.Length/n-1);
        // 每帧连续存放 n 根骨骼。a、b 定位相邻两帧，最后一帧停止向后取样。
        int a=FloorToInt(f)*n,b=Min(a+n,keys.Length-n);
        float t=f-Floor(f),k=blend>dt?Min(1,3*dt/blend):1;
        blend=Max(0,blend-dt);
        for(int i=0;i<n;i++){
            // 位置沿直线过渡，旋转用四元数球面插值，避免关节在两帧之间突然翻转。
            var x = keys[a + i];
            var y = keys[b + i];
            var p = Vector3.LerpUnclamped(x.pos, y.pos, t);
            var q = Quaternion.SlerpUnclamped(x.rot, y.rot, t);
            var bone = bones[i];
            if (k < 1){
                p = Vector3.Lerp(bone.localPosition, p, k);
                q = Quaternion.Slerp(bone.localRotation, q, k);
            }
            bone.SetLocalPositionAndRotation(p, q);
            if(i==blink)bone.localScale=new Vector3(1,Lerp(x.height,y.height,t),1);
        }
    }
}
}
