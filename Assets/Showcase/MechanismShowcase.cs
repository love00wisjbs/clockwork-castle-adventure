using UnityEngine;
using static UnityEngine.Mathf;

namespace Twilight {
    // 独立机关展台。模型和初始姿势保存在场景里，这里只管展示动画和相机操作。
    public sealed class MechanismShowcase : MonoBehaviour {
        public Camera lens;
        public Transform[] stations, wheels, stars, tiles;
        public Transform owl, bellPivot, sweep, crown;
        public Material normalTile, warningTile, crackedTile;
        public GameObject[] fissures;
        public Transform glow;
        readonly string[] names = { "发条城大冒险  ·  机关展台", "警钟与条纹围栏", "旋转齿轮台", "塌落棋盘与光束" };
        readonly string[] descriptions = { "1 – 3  单独查看       0  全景       空格  定格       H  隐藏界面",
            "钟响松开方向键    /    等猫头鹰背过身再跑",
            "齿轮反向转动    /    踩准落点    /    星星补充冲刺",
            "木板开裂下坠    /    跳过光束    /    夺冠穿过拱门" };
        Vector3[] home;
        Renderer[] surfaces;
        float clock, yaw, pitch, zoom;
        int selection;
        bool frozen, noUI;
        GUIStyle words;
        readonly Color ink=Studio.Dye("1F2A5C"), milk=Studio.Dye("FFF8E7"), yellow=Studio.Dye("FFC93C");
        readonly Color[] accents={Studio.Dye("FFC93C"),Studio.Dye("53E0BA"),Studio.Dye("FFC93C"),Studio.Dye("FF9584")};
        void Awake(){
            home=new Vector3[tiles.Length];surfaces=new Renderer[tiles.Length];
            for(int i=0;i<tiles.Length;i++){
                home[i]=tiles[i].localPosition;
                surfaces[i]=tiles[i].GetComponent<Renderer>();
            }
            Application.targetFrameRate=60;
            SelectView(0);
        }
        public void SelectView(int id){
            selection=Clamp(id,0,3);
            for(int i=0;i<3;i++)stations[i].gameObject.SetActive(selection==0||selection==i+1);
            yaw=0;pitch=selection==1?17:selection==2?30:selection==3?34:24;
            zoom=1;
            Frame();
        }
        void Frame(){
            Vector3 aim=selection==0?Vector3.zero:stations[selection-1].position;
            aim.y=selection==1?.65f:selection==2?.60f:selection==3?.50f:.38f;
            var q=Quaternion.Euler(pitch,yaw,0);
            lens.transform.SetPositionAndRotation(aim+q*Vector3.back*12,q);
            lens.orthographicSize=zoom*(selection==0?Max(3.5f,7.48f/lens.aspect):Max(2.83f,3.1f/lens.aspect));
        }
        void Update(){
            for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha0+i)||Input.GetKeyDown(KeyCode.Keypad0+i))SelectView(i);
            if(Input.GetKeyDown(KeyCode.RightArrow))SelectView((selection+1)%4);
            if(Input.GetKeyDown(KeyCode.LeftArrow))SelectView((selection+3)%4);
            if(Input.GetKeyDown(KeyCode.Space))frozen=!frozen;
            if(Input.GetKeyDown(KeyCode.H))noUI=!noUI;
            if(Input.GetKeyDown(KeyCode.Escape))SelectView(0);
            if(selection>0&&Input.GetMouseButton(0)&&!Input.GetMouseButtonDown(0)){
                yaw-=Input.GetAxis("Mouse X")*4;
                pitch=Clamp(pitch+Input.GetAxis("Mouse Y")*3,-12,82);
            }
            zoom=selection==0?1:Clamp(zoom*Exp(-Input.mouseScrollDelta.y*.092f),.46f,1.5f);
            Frame();
            // 定格只暂停动画时钟，观众仍能旋转和缩放镜头。
            if(!frozen)clock+=Time.unscaledDeltaTime;
            Animate(clock);
        }
        public void Animate(float t){
            StationMotion.Watch(t,owl,bellPivot);
            StationMotion.Wheels(t,wheels,stars);
            StationMotion.Board(t,tiles,home,surfaces,fissures,normalTile,warningTile,crackedTile,sweep,crown,glow);
        }
        float ratio=>Min(Screen.width/1600f,Screen.height/900f);
        float center=>Screen.width/ratio*.5f;
        Rect Tab(int i){
            float step=selection==0?4.84f*Screen.height/ratio/(lens.orthographicSize*2):336;
            step=Clamp(step,310,532);
            return new Rect(center+step*(i-2)-147,Screen.height/ratio-184,294,69);
        }
        void Panel(Rect r,Color c){
            var lip=new Rect(r.x,r.y+5,r.width,r.height);
            GUI.DrawTexture(lip,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ink,0,32);
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ink,0,32);
            GUI.DrawTexture(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,30);
        }
        void Text(Rect r,string s,int px,Color c){
            words.fontSize=px;
            words.normal.textColor=c;
            GUI.Label(r,s,words);
        }
        void OnGUI(){
            if(noUI)return;
            if(words==null){
                words=new GUIStyle(GUI.skin.label){font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Noto Sans SC","SimHei"},40),
                    fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false,richText=false};
            }
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(ratio,ratio,1));
            var ev=Event.current;
            var head=new Rect(center-282,34,564,83);
            if(ev.type==EventType.MouseDown&&ev.button==0){
                if(head.Contains(ev.mousePosition)){SelectView(0);ev.Use();}
                for(int i=1;i<=3;i++)if(Tab(i).Contains(ev.mousePosition)){
                    SelectView(i==selection?0:i);ev.Use();break;
                }
            }
            if(ev.type==EventType.Repaint){
                Panel(head,accents[selection]);Text(head,names[selection],44,ink);
                for(int i=1;i<=3;i++){
                    var r=Tab(i);Panel(r,selection==i?yellow:milk);
                    var tag=new Rect(r.x+13,r.y+10,49,49);
                    GUI.DrawTexture(tag,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ink,0,25);
                    Text(tag,i.ToString(),27,accents[i]);
                    Text(new Rect(r.x+62,r.y,r.width-68,r.height),TwilightGame.TrialName(i-1),31,ink);
                }
                var footer=new Rect(center-409,Screen.height/ratio-89,818,52);
                GUI.DrawTexture(footer,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ink,0,26);
                string hint=frozen?"已定格    ·    空格继续    ·    拖动旋转    ·    滚轮缩放    ·    0 全景":descriptions[selection];
                Text(footer,hint,24,milk);
            }
            GUI.matrix=old;
        }
    }
}
