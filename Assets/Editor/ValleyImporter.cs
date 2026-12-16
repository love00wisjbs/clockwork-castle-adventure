using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.AssetImporters;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Runtime.InteropServices;

[ScriptedImporter(3,"aerie")]
public class ValleyImporter : ScriptedImporter {
    static T[] Read<T>(BinaryReader b,int count,int stride) where T:struct {
        var items=new T[count];
        var raw=b.ReadBytes(count*stride);
        if(raw.Length!=count*stride)throw new EndOfStreamException();
        var pin=GCHandle.Alloc(items,GCHandleType.Pinned);
        try { Marshal.Copy(raw,0,pin.AddrOfPinnedObject(),raw.Length); } finally {pin.Free();}
        return items;
    }
    public override void OnImportAsset(AssetImportContext ctx) {
        var root=new GameObject("Valley");
        bool compact=ctx.assetPath.EndsWith("Pass.aerie");
        ctx.AddObjectToAsset("Valley",root);
        ctx.SetMainObject(root);
        var material=new Material(UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Valley.shader")){name="Limestone & slate"};
        ctx.DependsOnSourceAsset("Assets/Shaders/Valley.shader");
        ctx.AddObjectToAsset("Stone",material);
        using(var stream=new GZipStream(File.OpenRead(ctx.assetPath),CompressionMode.Decompress))
        using(var b=new BinaryReader(stream)){
            int groups=b.ReadInt32();
            for(int k=0;k<groups;k++) {
                var id=Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32()));
                var parts=id.Split('/');
                var parent=root.transform;
                if(parts.Length>1) parent=root.transform.Find(parts[0])??Make(root.transform,parts[0]);
                var meshes=new Mesh[b.ReadInt32()];
                for(int j=0;j<meshes.Length;j++){
                    int n=b.ReadInt32(),idx=b.ReadInt32();
                    var m=meshes[j]=new Mesh {name=parts[parts.Length-1]+" LOD"+j,indexFormat=n>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
                    m.vertices=Read<Vector3>(b,n,12);m.colors32=Read<Color32>(b,n,4);
                    m.triangles=Read<int>(b,idx,4);
                    m.RecalculateNormals();
                    ctx.AddObjectToAsset(id+"."+j,m);
                }
                // 每组只读一套网格，各实例用独立变换摆放，共享网格和材质。
                int count=b.ReadInt32();
                for(int i=0;i<count;i++){
                    var tr=Make(parent,parts[parts.Length-1]+(count>1?" "+(i+1):""));
                    Matrix4x4 matrix=new Matrix4x4();
                    for(int r=0;r<4;r++)for(int c=0;c<4;c++)matrix[r,c]=b.ReadSingle();
                    tr.localPosition=matrix.GetColumn(3);tr.localRotation=matrix.rotation;tr.localScale=matrix.lossyScale;
                    bool tree=id.StartsWith("Trees"),house=id.StartsWith("Village"),keep=id.StartsWith("Castle/");
                    var levels=new LOD[meshes.Length];
                    for(int j=0;j<meshes.Length;j++){
                        var model=meshes.Length>1?Make(tr,"Detail "+j):tr;
                        model.gameObject.AddComponent<MeshFilter>().sharedMesh=meshes[j];
                        var renderer=model.gameObject.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial=material;
                        renderer.shadowCastingMode=ShadowCastingMode.TwoSided;
                        renderer.lightProbeUsage=LightProbeUsage.Off;
                        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                        levels[j]=new LOD(j==0?(keep?.67f:house?.16f:tree?.18f:.31f):tree?.012f:.003f,new Renderer[]{renderer});
                    }
                    // 只有提供多档网格时才挂 LODGroup，按屏幕占比切换模型精度。
                    if(meshes.Length>1){
                        var g=tr.gameObject.AddComponent<LODGroup>();
                        g.SetLODs(levels);g.RecalculateBounds();
                    }
                    if(compact){
                        // 精简场景只给可到达的部分添加碰撞体，桥面与栏杆分开处理。
                        if(id.StartsWith("02 ")||id.StartsWith("03 ")||id.StartsWith("04 ")||id.StartsWith("09 ")||id.Contains("Gateway_Open")||id.Contains("Rounded_Terrace")||house&&meshes[0].bounds.Intersects(new Bounds(new Vector3(5,-5,-23),new Vector3(17,20,26))))
                            tr.gameObject.AddComponent<MeshCollider>().sharedMesh=meshes[0];
                    }else if(!tree&&!id.StartsWith("Woods")){
                        tr.gameObject.AddComponent<MeshCollider>().sharedMesh=meshes[house?1:0];
                    }
                }
            }
        }
    }
    static Transform Make(Transform parent,string name){
        var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
}
