using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;
using System;
using System.Linq;
public static class WingsBuild {
    const string scene="Assets/Dusk.unity";
    static GameObject Check(GameObject v){
        if(!v||v.transform.Find("Castle").childCount!=12)throw new Exception("Incomplete castle");
        var ms=v.GetComponentsInChildren<MeshFilter>();
        var castle=v.transform.Find("Castle").GetComponentsInChildren<MeshFilter>().Where(m=>m.name!="Detail 1").ToArray();
        Debug.Log("TWILIGHT nodes "+ms.Length+" castle "+castle.Length+" triangles "+castle.Sum(a=>(long)a.sharedMesh.GetIndexCount(0)/3)+" colliders "+v.GetComponentsInChildren<Collider>().Length);
        foreach(var o in ms)if(!o.sharedMesh||!o.GetComponent<Renderer>().sharedMaterial)throw new Exception("Bad mesh "+o);
        return v;
    }
    // Create 会从城堡资源重新生成并保存 Dusk。只打包已编辑的场景时调用 Build。
    [MenuItem("发条城大冒险/生成样章场景")]
    public static void Create(){
        var level=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Pass.aerie");
        GameObject valley=Check((GameObject)PrefabUtility.InstantiatePrefab(prefab));
        PrefabUtility.UnpackPrefabInstance(valley,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sky.mat");
        if(!sky){
            sky=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Heavens.shader"));
            AssetDatabase.CreateAsset(sky,"Assets/Art/Sky.mat");
        }
        RenderSettings.skybox=sky;
        var sun=new GameObject("Sun and moon").AddComponent<Light>();sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(42,-38,0);sun.shadows=LightShadows.Soft;
        sun.shadowBias=.029f;sun.shadowNormalBias=.31f;sun.shadowNearPlane=.12f;
        RenderSettings.sun=sun;
        var cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.gameObject.AddComponent<AudioListener>();
        cam.transform.position=new Vector3(11,5.5f,-23);cam.transform.LookAt(new Vector3(-7,6,6));cam.fieldOfView=45;
        cam.nearClipPlane=.026f;cam.farClipPlane=185;
        var game=new GameObject("Chapter I").AddComponent<Twilight.TwilightGame>();
        game.lens=cam;game.keyLight=sun;
        game.stone=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Valley.shader");
        game.translucent=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Veil.shader");
        game.music=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Twilight.wav");
        game.effects=new[]{"step","night","dawn","found","alarm","tick","bell","open","note0","note1","note2","note3"}.Select(a=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/"+a+".wav")).ToArray();
        if(game.effects.Any(x=>!x)||!game.music||!game.stone||!game.translucent||!sky.shader)throw new Exception("Assets missing");
        PlayerSettings.productName="发条城大冒险";PlayerSettings.companyName="Fang OVO";
        PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;PlayerSettings.bundleVersion="0.7.1";
        CourseBuilder.Populate(game);
        EditorSceneManager.SaveScene(level,scene);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene,true)};AssetDatabase.SaveAssets();
    }
    public static void Make(){Create();Build();}
    [MenuItem("发条城大冒险/打包 Windows")]
    public static void Build(){
        var level=EditorSceneManager.OpenScene(scene);
        if(!Resources.Load<TextAsset>("Atelier")||!Resources.Load<TextAsset>("Type"))throw new Exception("Missing rig or font data");
        var v=Check(GameObject.Find("Castle").transform.parent.gameObject);
        // 先试移并还原右塔，再检查关卡和音效引用，发现缺件就停止打包。
        var tower=v.transform.Find("Castle/04_Right_Main_Tower");
        var p=tower.localPosition;tower.localPosition+=Vector3.right;
        if(tower.localPosition==p)throw new Exception("Tower frozen");tower.localPosition=p;
        var game=UnityEngine.Object.FindObjectOfType<Twilight.TwilightGame>();
        CourseBuilder.Validate(game);
        if(!game.lens||!game.music||game.effects.Length!=12||!game.stone||!game.translucent||!RenderSettings.skybox)throw new Exception("Unbound references");
        Debug.Log("TWILIGHT independent scene test: moved and restored east tower; audio and shaders bound");
        string path="Builds/发条城大冒险.exe";var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-destination");if(at>0)path=args[at+1]+"/发条城大冒险.exe";
        var r=BuildPipeline.BuildPlayer(new[]{scene},path,BuildTarget.StandaloneWindows64,BuildOptions.CompressWithLz4);
        Debug.Log("TWILIGHT Build result "+r.summary.result+" "+r.summary.totalSize);
        if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Build error");
    }
}
