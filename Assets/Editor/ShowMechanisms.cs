using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ShowMechanisms {
    // 此工具只打开或打包独立展台。游戏里的开场预览由 TrialPreview 加载各关预制体。
    const string Path="Assets/Mechanisms.unity";

    [MenuItem("发条城大冒险/单独打包机关展台")]
    public static void Build(){
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var args=System.Environment.GetCommandLineArgs();
        int at=System.Array.IndexOf(args,"-previewPath");
        var folder=at>=0 && at+1<args.Length ? args[at+1] : "Builds/机关展台";
        var report=BuildPipeline.BuildPlayer(new[]{Path},folder+"/机关展台.exe",BuildTarget.StandaloneWindows64,BuildOptions.CompressWithLz4);
        Debug.Log("EXHIBIT PLAYER "+report.summary.result);
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Exhibit build failed");
    }

    [MenuItem("发条城大冒险/查看机关模型")]
    public static void Open(){
        if(EditorApplication.isPlayingOrWillChangePlaymode){
            Debug.Log("请先停止播放，再打开机关展台。");return;
        }
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(Path);
        EditorApplication.delayCall+=Frame;
    }

    public static void Frame(){
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=Path)return;
        var view=SceneView.lastActiveSceneView;
        if(view!=null){
            view.LookAt(new Vector3(0,.38f,0),Quaternion.Euler(24,0,0),8.2f,true,true);
            view.Repaint();
        }
        var folder=AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Showcase/Prefabs");
        if(folder)EditorGUIUtility.PingObject(folder);
    }
}
