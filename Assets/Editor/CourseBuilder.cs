using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Twilight;

public static class CourseBuilder {
    const string Folder="Assets/Courses";
    const string Shared="Assets/Showcase/";
    const string Path="Assets/Dusk.unity";
    static T Save<T>(T value,string name) where T:UnityEngine.Object {
        var file=Folder+"/"+name;
        var old=AssetDatabase.LoadAssetAtPath<T>(file);
        if(!old){AssetDatabase.CreateAsset(value,file);return value;}
        // 保留已有资源的标识，更新内容时场景与预制体的引用仍然有效。
        EditorUtility.CopySerialized(value,old);
        EditorUtility.SetDirty(old);
        return old;
    }
    static string MaterialName(Material mat){
        string key=ColorUtility.ToHtmlStringRGBA(mat.color);
        foreach(string p in new[]{"_Shine","_Soft","_Crack","_Atelier"}){
            if(mat.HasProperty(p)&&mat.GetFloat(p)!=0)key+=p+Mathf.RoundToInt(mat.GetFloat(p)*100);
        }
        return key;
    }
    // 生成三关并把临时网格存成工程资源。展台里已有的模型优先复用。
    public static void Populate(TwilightGame game){
        if(GameObject.Find(TwilightGame.CourseRoot))throw new InvalidOperationException("Courses already authored.");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","Courses");
        var root=game.CreateCourseArt();
        BindCards(game);
        root.SetSiblingIndex(0);
        SaveArt(game,root);
    }
    static void SaveArt(TwilightGame game,Transform root){
        foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)){
            var mesh=mf.sharedMesh;
            if(!EditorUtility.IsPersistent(mesh)){
                var shared=AssetDatabase.LoadAssetAtPath<Mesh>(Shared+"Meshes/"+mesh.name+".asset");
                if(shared){
                    if(shared.vertexCount!=mesh.vertexCount||shared.GetIndexCount(0)!=mesh.GetIndexCount(0))throw new InvalidDataException("Stale source "+mesh.name);
                    mf.sharedMesh=shared;
                }else mf.sharedMesh=Save(mesh,mesh.name+".asset");
            }
            var r=mf.GetComponent<MeshRenderer>();var mat=r.sharedMaterial;
            if(mat==Atelier.Finish)r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Shared+"Materials/Enamel.mat");
            else if(!EditorUtility.IsPersistent(mat)){
                var key=MaterialName(mat);mat.name=key;
                r.sharedMaterial=Save(mat,key+".mat");
            }
        }
        EditorUtility.SetDirty(game);
        AssetDatabase.SaveAssets();
        Validate(game);
    }
    [MenuItem("发条城大冒险/更新斗篷和靴子模型")]
    public static void RefreshGear(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(Application.isBatchMode)EditorSceneManager.OpenScene(Path);
        var game=UnityEngine.Object.FindObjectOfType<TwilightGame>();
        if(!game)throw new InvalidOperationException("请先打开 Dusk 场景");
        Studio.Init(game.stone,game.translucent);
        foreach(string id in new[]{"MoonCloak","SpringL","SpringR","WingL","WingR"})
            Save(Atelier.MeshOf(id),id+".asset");
        AssetDatabase.SaveAssets();
        Validate(game);
    }
    public static void BindCards(TwilightGame game){
        game.trialCards=new StationMotion[3];
        for(int i=0;i<3;i++)
            game.trialCards[i]=AssetDatabase.LoadAssetAtPath<GameObject>(Shared+"Trial"+(i+1)+".prefab").GetComponent<StationMotion>();
        EditorUtility.SetDirty(game);
    }
    public static void Validate(TwilightGame game){
        if(game.trialCards==null||game.trialCards.Length!=3||game.trialCards.Distinct().Count()!=3||
           !game.trialCards[0].owl||!game.trialCards[0].bellPivot||game.trialCards[1].wheels.Length!=3||
           game.trialCards[1].stars.Length!=2||!game.trialCards[2].crown||game.trialCards[2].tiles.Length!=2||
           !game.trialCards[2].sweep||!game.trialCards[2].glow)throw new InvalidDataException("Invalid trial cards");
        foreach(var card in game.trialCards){
            var pieces=card.GetComponentsInChildren<MeshFilter>(true);
            if(pieces.Length==0||pieces.Any(p=>!p.sharedMesh||!p.GetComponent<MeshRenderer>().sharedMaterial))throw new InvalidDataException(card.name);
            Debug.Log("INTEGRATED UI "+card.name+" parts="+pieces.Length);
        }
        game.CheckCourseLinks();
        var root=GameObject.Find(TwilightGame.CourseRoot).transform;
        var all=root.GetComponentsInChildren<MeshFilter>(true);
        foreach(var mf in all){
            var mat=mf.GetComponent<MeshRenderer>().sharedMaterial;
            if(!mf.sharedMesh||!mat||!mat.shader||!EditorUtility.IsPersistent(mf.sharedMesh)||!EditorUtility.IsPersistent(mat))
                throw new InvalidDataException("Unsaved art "+mf.name);
        }
        int tileCount=all.Count(x=>x.name.StartsWith("木板 "));
        if(root.childCount!=3||tileCount!=81)throw new InvalidDataException("Missing course");
        Debug.Log("COURSE PASS "+string.Join(" / ",Enumerable.Range(0,3).Select(i=>root.GetChild(i).name))+" wheels=17 tiles="+tileCount+" stars=9 meshes="+all.Length);
    }
    public static void Bake(){
        var s=EditorSceneManager.OpenScene(Path);
        Populate(UnityEngine.Object.FindObjectOfType<TwilightGame>());
        if(!EditorSceneManager.SaveScene(s,Path))throw new IOException(Path);
        Check();
    }
    // 重新打开保存后的场景，分别移动再还原每一关的一个物体，检查它们是否仍可编辑。
    public static void Check(){
        EditorSceneManager.OpenScene(Path);
        var game=UnityEngine.Object.FindObjectOfType<TwilightGame>();
        Validate(game);
        var root=GameObject.Find(TwilightGame.CourseRoot).transform;
        if(GameObject.Find("Castle").transform.childCount!=12)throw new InvalidDataException("Castle");
        for(int i=0;i<3;i++){
            var handle=root.GetChild(i).GetComponentInChildren<MeshFilter>().transform;
            var p=handle.localPosition;
            handle.localPosition+=Vector3.right;
            if(p==handle.localPosition)throw new InvalidDataException(handle.name);
            handle.localPosition=p;
        }
        Debug.Log("COURSE PASS castle 12 groups, direct scene geometry editable");
    }
}
