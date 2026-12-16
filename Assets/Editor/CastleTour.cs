using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Twilight;
using static Twilight.CourseViews;

[InitializeOnLoad]
public static class CastleTour {
    const string Path="Assets/Dusk.unity";
    static readonly string[] Titles={"全景",TwilightGame.TrialName(0),TwilightGame.TrialName(1),TwilightGame.TrialName(2),"城堡"};
    static readonly int Fog=Shader.PropertyToID("_CourseMap");
    static int current;
    static bool collapsed;
    static SceneView flying,presenting;
    static float oldFov;
    static bool grid;
    static double started;
    static bool IsMap=>!EditorApplication.isPlayingOrWillChangePlaymode&&SceneManager.GetActiveScene().path==Path;

    // 只接管 Dusk 的场景视图。切换场景、进入播放或重载脚本前，先恢复原来的视图设置。
    static CastleTour(){
        if(Application.isBatchMode)return;
        SceneView.duringSceneGui+=Draw;
        Camera.onPreCull+=BeforeCamera;
        Camera.onPostRender+=AfterCamera;
        EditorApplication.playModeStateChanged+=_=>{Restore();Shader.SetGlobalFloat(Fog,0);};
        EditorSceneManager.activeSceneChangedInEditMode+=(a,b)=>Restore();
        AssemblyReloadEvents.beforeAssemblyReload+=Restore;
        EditorApplication.quitting+=Restore;
        EditorSceneManager.sceneOpened+=(scene,mode)=>{
            Stop();
            if(scene.path==Path)EditorApplication.delayCall+=InitialView;
        };
        EditorApplication.delayCall+=InitialView;
    }
    // 临时调整全景展示的雾效，场景相机画完后立即还原，避免影响游戏镜头。
    static void BeforeCamera(Camera cam){
        if(cam.cameraType==CameraType.SceneView&&IsMap)Shader.SetGlobalFloat(Fog,1);
    }
    static void AfterCamera(Camera cam){
        if(cam.cameraType==CameraType.SceneView)Shader.SetGlobalFloat(Fog,0);
    }
    static void InitialView(){
        if(!IsMap||SessionState.GetBool("Clockwork.DuskTourShown",false))return;
        var v=SceneView.lastActiveSceneView;
        if(!v)return;
        SessionState.SetBool("Clockwork.DuskTourShown",true);
        Show(v,0);
    }

    [MenuItem("发条城大冒险/关卡实景/城堡与三关全景",false,1)] public static void All()=>Open(0);
    [MenuItem("发条城大冒险/关卡实景/钟楼木头人",false,2)] static void First()=>Open(1);
    [MenuItem("发条城大冒险/关卡实景/云端飞轮",false,3)] static void Second()=>Open(2);
    [MenuItem("发条城大冒险/关卡实景/王冠大逃脱",false,4)] static void Third()=>Open(3);
    [MenuItem("发条城大冒险/关卡实景/城堡",false,5)] static void Castle()=>Open(4);

    static void Open(int n){
        if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.Log("停止播放后可以在 Scene 里查看完整关卡。");return;}
        if(!IsMap){
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(Path);
        }
        var view=EditorWindow.GetWindow<SceneView>();
        collapsed=false;
        SessionState.SetBool("Clockwork.DuskTourShown",true);
        Show(view,n);
        view.Focus();
    }

    static void Restore(){
        Stop();
        if(presenting){
            presenting.cameraSettings.fieldOfView=oldFov;
            presenting.showGrid=grid;
            presenting.Repaint();
        }
        presenting=null;
    }
    static void Prepare(SceneView v){
        if(presenting!=v){
            Restore();
            presenting=v;oldFov=v.cameraSettings.fieldOfView;grid=v.showGrid;
        }
        v.in2DMode=false;
        v.cameraSettings.fieldOfView=42;
        v.showGrid=false;
    }
    static void Apply(SceneView v,Shot shot){
        float framing=Mathf.Max(1,1.54f/Mathf.Max(.6f,v.camera.aspect));
        v.LookAt(shot.aim,shot.Rotation,shot.Distance*Mathf.Sin(21*Mathf.Deg2Rad)*framing,false,true);
        v.Repaint();
    }
    static void Show(SceneView v,int n){
        Stop();current=n;
        Prepare(v);
        Apply(v,Angles[n]);
    }

    static void Stop(){
        EditorApplication.update-=Tick;flying=null;
    }
    static void Fly(SceneView v){
        if(flying){Stop();return;}
        Prepare(v);
        flying=v;started=EditorApplication.timeSinceStartup;
        EditorApplication.update+=Tick;
    }
    static void Tick(){
        if(!flying||!IsMap){Stop();return;}
        var t=(float)(EditorApplication.timeSinceStartup-started);
        if(t>=Duration){Show(flying,0);return;}
        Apply(flying,Sample(t,out current));
    }
    public const float Duration=31;
    public static Shot Sample(float t,out int section){
        section=t<3?0:t<12?1:t<21?2:t<27?3:4;
        if(section==0||section==4)return Angles[section];
        float u=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-(section==1?3.6f:section==2?12.6f:21.5f))/(section==3?4.4f:7.2f)));
        var a=Angles[section];var b=Angles[section+4];
        var p=new Shot{from=Vector3.Lerp(a.from,b.from,u),aim=Vector3.Lerp(a.aim,b.aim,u)};
        return p;
    }
    static void Draw(SceneView v){
        if(!IsMap)return;
        var e=Event.current;
        if(flying==v&&(e.type==EventType.KeyDown||e.type==EventType.ScrollWheel||e.type==EventType.MouseDrag))Stop();
        Handles.BeginGUI();
        bool compact=v.position.width<560;
        float w=collapsed?75:compact?339:510;
        var rect=new Rect(Mathf.Max(8,(v.position.width-w)/2f),v.position.height-(compact&&!collapsed?99:69),w,compact&&!collapsed?60:32);
        GUILayout.BeginArea(rect,EditorStyles.helpBox);
        GUILayout.BeginHorizontal();
        var old=GUI.backgroundColor;
        if(collapsed){
            if(GUILayout.Button("关卡视角",GUILayout.Height(23))){collapsed=false;Show(v,current);}
        }else{
            for(int i=0;i<Titles.Length;i++){
                if(compact&&i==4){GUILayout.EndHorizontal();GUILayout.BeginHorizontal();}
                GUI.backgroundColor=current==i?new Color(1,.77f,.21f):old;
                if(GUILayout.Button(Titles[i],GUILayout.Height(23)))Show(v,i);
            }
            GUI.backgroundColor=old;
            if(GUILayout.Button(flying==v?"停止":"自动漫游",GUILayout.Height(23)))Fly(v);
            if(GUILayout.Button("还原",GUILayout.Height(23))){Restore();collapsed=true;}
        }
        GUI.backgroundColor=old;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        Handles.EndGUI();
    }
}
