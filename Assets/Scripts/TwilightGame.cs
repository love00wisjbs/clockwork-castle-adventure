using UnityEngine;
using static UnityEngine.Mathf;
using static Twilight.Studio;

namespace Twilight {
// 游戏主入口。多个文件用 partial 拆开同一个控制器，共用关卡、角色和计时数据。
// 阅读顺序：Begin 进入关卡 → Update 接收操作 → StepRun 判定玩法 → World 更新画面。
public partial class TwilightGame:MonoBehaviour {
    public Shader stone,translucent;
    public Camera lens;
    public Light keyLight;
    public AudioClip music;
    public AudioClip[] effects;
    enum Mode {Title,Journey,Brief,Down,Clear,End,Guide,Pause,Settings,Ready}
    Mode mode,back;
    Figure hero,guard;
    AudioSource bg,sfx;
    const float X=-3.25f;
    const float speed=2.47f,launch=3.68f,gravity=9.05f;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    static float Step(float f)=>SmoothStep(0,1,Clamp01(f));
    static bool Near(Vector3 a,Vector3 b,float radius)=>Flat(a-b).sqrMagnitude<=radius*radius;
    static readonly string[] names={"钟楼木头人","云端飞轮","王冠大逃脱"};
    public static string TrialName(int index)=>names[index];
    static readonly string[] number={"一","二","三"};
    [SerializeField,HideInInspector] Transform[] stages=new Transform[3],pickups=new Transform[9];
    // 三关各占 3 位。第二关的第一颗星对应第 3 位（从 0 开始），存档直接保存这个整数。
    int starMask;
    int FirstStar => stage * 3;
    bool Collected(int slot) => (starMask & (1 << slot)) != 0;
    Transform shadow,landing;
    Material landingInk;
    bool landingInvalid,hasDashed,starting;
    float dashTip;
    readonly float[] starY=new float[9];
    int stage,deaths,mark,levelFalls,starsWon;
    float gait,refill,readyPop;
    bool movingFoot;
    static void Visible(Transform t,bool value){if(t.gameObject.activeSelf!=value)t.gameObject.SetActive(value);}
    bool Front=>mode==Mode.Title||((mode==Mode.Guide||mode==Mode.Settings)&&back==Mode.Title);
    // gameTime 累计整局操作时间，roundTime 从进关起累计，timer 每次切换界面都归零。
    float gameTime,roundTime,clock,timer,noticeLife,face,vert,coyote,buffer,boost,recharge,land,lookY,viewX,viewZ,record;
    bool air,personal;
    Vector3 position,velocity,dash;
    string notice="",cause="",trialLabel;
    void Awake(){
        Application.targetFrameRate=75;QualitySettings.vSyncCount=0;
        lens.nearClipPlane=.032f;lens.farClipPlane=190;lens.allowHDR=false;
        Init(stone,translucent);
        SetupReplay();LoadType();Layout();
        bg=gameObject.AddComponent<AudioSource>();sfx=gameObject.AddComponent<AudioSource>();
        bg.clip=music;bg.loop=true;
        ReadOptions();bg.Play();
        hero=new Figure(false);guard=new Figure(true);
        shadow=Shape(null,PrimitiveType.Quad,Vector3.zero,Vector3.one*.56f,Air("1F2A5C",.55f,true));
        shadow.localRotation=Quaternion.Euler(90,0,0);
        landingInk=Air("167FD6",.98f);landingInk.SetFloat("_Soft",2);
        landing=Shape(null,PrimitiveType.Quad,Vector3.zero,Vector3.one*.78f,landingInk);
        landing.localRotation=shadow.localRotation;
        var rider=GameObject.Find("05 旅人 · 马、骑士与步行动画");
        if(rider)rider.SetActive(false);
        BuildStage();FitWardrobe();
        Rest();
        Debug.Log("TRIALS loaded. Single player.");
    }
    bool Key(KeyCode key)=>Input.GetKeyDown(key);
    void SetMode(Mode value){
        if(card){ReleaseCard();lens.fieldOfView=59;}
        mode=value;timer=0;focusRow=0;oldMouse=Pointer;pressed=-1;resultSkip=false;
        if(mode==Mode.Title)ReadCheckpoint();
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=!replay&&mode!=Mode.Journey;
        ApplyVolume();
    }
    void Rest(){
        SetGear(GearState.Empty);
        Visible(particles,false);
        SetMode(Mode.Title);clock=0;stage=0;noticeLife=0;
        foreach(var s in stages)Visible(s,false);
        Visible(guard.root,true);Visible(shadow,false);Visible(landing,false);
        Visible(podium,true);hero.root.localScale=Vector3.one*.575f;
        guard.root.localScale=Vector3.one*.474f;
        hero.root.SetPositionAndRotation(pedestal,Quaternion.Euler(0,198,0));
        guard.root.SetPositionAndRotation(pedestal+V(.792f,0,.412f),Quaternion.Euler(0,202,0));
        hero.Play("Idle",0,1);guard.Play("Idle",0,1);guard.Alert(0);
        crown.SetParent(stages[2],true);Visible(trail,false);
        Lighting(.03f);CameraPose(1);
    }
    void Sound(int index,float volume=1){
        if(index<effects.Length&&effects[index])sfx.PlayOneShot(effects[index],volume);
        RecordSound(index,volume);
    }
    void Say(string words,float t=1.7f){notice=words;noticeLife=t;}
    // 自动演示不读写玩家进度。正常游玩按关卡和旗帜恢复，不保存空中坐标或临时装备。
    bool HasSave => !replay && PlayerPrefs.HasKey("cw05.trial");
    void SaveRun(){
        if (replay) return;
        PlayerPrefs.SetInt("cw05.trial", stage);
        PlayerPrefs.SetInt("cw05.flag", mark);
        PlayerPrefs.SetInt("cw05.stars", starMask);
        PlayerPrefs.SetInt("cw05.deaths", deaths);
        PlayerPrefs.SetFloat("cw05.time", gameTime);
        PlayerPrefs.Save();
    }
    void StartRun(bool resume=false){
        deaths=starsWon=starMask=0;gameTime=0;personal=false;
        if(resume&&HasSave){
            starMask=PlayerPrefs.GetInt("cw05.stars");
            for(int i=0;i<pickups.Length;i++)if(Collected(i))starsWon++;
            gameTime=PlayerPrefs.GetFloat("cw05.time");deaths=PlayerPrefs.GetInt("cw05.deaths");
            Begin(Clamp(PlayerPrefs.GetInt("cw05.trial"),0,2),PlayerPrefs.GetInt("cw05.flag"));return;
        }
        Begin(0);
    }
    void Begin(int index,int checkpoint=0){
        stage=index;mark=Clamp(checkpoint,0,index==0?3:index==1?10:0);roundTime=0;levelFalls=0;clock=0;
        trialLabel="试炼 "+(stage+1)+"/3  "+names[stage];
        for(int i=0;i<3;i++){
            Visible(stages[i],i==stage);
            int slot=FirstStar+i;
            Visible(pickups[slot],!Collected(slot));
        }
        hero.root.localScale=Vector3.one*(stage==2?.61f:.39f);
        guard.root.localScale=Vector3.one*1.64f;Visible(guard.root,stage==0);Visible(podium,false);
        starting=true;hasDashed=false;introBell=false;
        SetMode(Mode.Brief);LoadCard();ResetActor();SaveRun();Sound(2,.68f);
        Debug.Log("BEGIN "+stage);
    }
    void ResetActor(){
        SetGear(GearState.Empty);
        // 重试和「再来一次」都可能跳过标题页，在这里把王冠从头部挂回第三关。
        if (crown.parent == hero.head) crown.SetParent(stages[2], true);
        if (stage == 0) ResetSignal();
        if (stage == 1) ResetGears();
        if (stage == 2) ResetBoard();
        Visible(particles,false);sparkLife=0;
        velocity=dash=Vector3.zero;
        landingInvalid=false;landingInk.SetFloat("_Soft",2);
        dashTip=gait=readyPop=refill=face=vert=boost=recharge=land=buffer=noticeLife=0;
        air=false;coyote=.1f;
        hero.Play("Idle",0,1);movingFoot=false;
        viewX=position.x;viewZ=position.z;lookY=position.y;
        World(0);CameraPose(1);
    }
    void ResumePoint(){
        starting=false;ResetActor();SetMode(Mode.Journey);
        SaveRun();Sound(8,.66f);Say("试炼"+number[stage]+" · 重来！",.6f);
        Debug.Log("RETURN stage="+stage+" mark="+mark);
    }
    void Fall(string reason){
        if(mode!=Mode.Journey)return;
        Burst(position+V(0,.38f,0),1.2f,true);
        SetGear(GearState.Empty);deaths++;levelFalls++;cause=reason;SaveRun();SetMode(Mode.Down);Sound(4,.71f);
        Debug.Log("FALL stage="+stage+" at="+position.ToString("F2")+" cause="+cause+" mark="+mark+" t="+roundTime);
    }
    void ClearStage(){
        Burst(position+V(0,.47f,0),1.69f,false);
        SetGear(GearState.Empty);Sound(7);SetMode(Mode.Clear);
        Debug.Log("CLEAR stage="+stage+" time="+roundTime+" falls="+levelFalls+" stars="+starsWon);
    }
    void Next(){
        if(stage<2){Begin(stage+1);return;}
        if(!replay){
            personal=record<=0||gameTime<record;
            if(personal){record=gameTime;PlayerPrefs.SetFloat("cw05.trialTime",record);}
            PlayerPrefs.DeleteKey("cw05.trial");PlayerPrefs.Save();
        }
        SetMode(Mode.End);Sound(3);
        Debug.Log("FINISH time="+gameTime+" stars="+starsWon+" falls="+deaths);
    }
    void Update(){
        Layout();Meter();VibrationFrame();
        if(demo){
            if(Key(KeyCode.Escape)||Key(KeyCode.Return)||Input.GetMouseButtonDown(1)||mode==Mode.End&&timer>3.8f){StopDemo();return;}
            accum+=Time.unscaledDeltaTime;
            if(accum<1f/30)return;
            accum=Min(.1f,accum-1f/30);
        }
        // 回放每步固定为 1/30 秒。实玩限制单帧推进量，避免短暂卡顿让角色突然跨出平台。
        float dt=replay?1f/30:Min(.055f,Time.unscaledDeltaTime);
        timer+=dt;
        if(reel){MotionStudy(dt);return;}
        if(replay)ReplayFrame(dt);else Controls(dt);
        // 暂停时仍接收菜单操作，但不再推进场景动画与镜头。
        if(Paused)return;
        if(Overview&&stage==0&&!introBell&&timer>=.90f){introBell=true;Sound(6,.42f);}
        clock+=dt;noticeLife-=dt;dashTip=Max(0,dashTip-dt);
        Shader.SetGlobalFloat(skyTime,reduced?0:clock);
        refill=Max(0,refill-dt);readyPop=Max(0,readyPop-dt);
        if(Front){
            float t=Repeat(clock,6);
            if(t<1.43f&&!reduced)hero.Play("Wave",t/1.43f,dt);
            else hero.Play("Idle",Repeat(clock/2.4f,1),dt);
            guard.Play("Idle",Repeat(clock/2.4f,1),dt);
            guard.root.position=pedestal+V(.815f,.035f+(reduced?0:.016f*Sin(clock*2.09f)),.454f);
            hero.root.localEulerAngles=V(0,198+(reduced?0:Sin(clock*.89f)*8),0);
        }else World(dt);
        CameraPose(dt);
    }
    void StepRun(Vector3 input,bool jump,bool burst,float delta,bool useGear=false){
        if(useGear)UseGear();
        var dir=Vector3.ClampMagnitude(input,1);
        if(jump&&stage!=0&&!Slingshot&&!Flying)buffer=.14f;
        if(burst&&!Slingshot&&recharge<=0&&dir.sqrMagnitude>.01f&&(stage!=0||signal!=2||Cloaked)){
            if(stage>0&&!hasDashed){dashTip=2.4f;hasDashed=true;}
            boost=.195f;recharge=1.7f;dash=dir.normalized;Sound(1,.36f);
        }
        // 一帧拆成若干小步，每步最多 1/90 秒，减少高速移动时越过窄判定区的机会。
        int steps = CeilToInt(delta * 90);
        float dt = delta / steps;
        for (int k = 0; k < steps && mode == Mode.Journey; k++){
            roundTime += dt;
            gameTime += dt;
            if(recharge>0&&recharge<=dt)readyPop=.4f;
            boost=Max(0,boost-dt);recharge=Max(0,recharge-dt);land=Max(0,land-dt*6.1f);
            // buffer 记住落地前稍早按下的跳跃，coyote 允许刚离开台沿时补跳。
            if(buffer>0&&(!air||coyote>0)&&stage!=0){
                vert=launch;Sound(5,.62f);
                buffer=coyote=0;air=true;
            }
            buffer-=dt;coyote-=dt;
            bool wasAir=air;
            var target=dir*(Flying?speed*1.28f:speed);
            if(!Slingshot)velocity=boost>0?dash*5.21f:stage==0?target:Vector3.MoveTowards(velocity,target,dt*(air?16:27));
            if(velocity.sqrMagnitude>.03f)face=MoveTowardsAngle(face,Atan2(velocity.x,velocity.z)*Rad2Deg,dt*790);
            Vector3 old=position;
            if(Slingshot)FlySpring(dt);
            else{
                position+=velocity*dt;
                if(stage!=0){vert-=gravity*dt;position.y+=vert*dt;air=true;}
                // 关卡编号从 0 开始，每一步只执行当前关卡的规则。
                if (stage == 0) SignalStep(dt);
                else if (stage == 1) GearStep(old, dt, wasAir);
                else BoardStep(old, dt);
            }
            if(!air){
                coyote=.109f;
                if(wasAir){land=1;Sound(0,.6f);}
                float pace=velocity.magnitude;
                if(boost<=0&&pace>.08f){
                    float cycle=(pace<1.42f?1.30f:2.71f)*hero.root.localScale.x;
                    // 用移动距离推动步态，脚步声与左右脚换步同步。
                    gait=Repeat(gait+pace*dt/cycle,1);
                    bool foot=gait>=.5f;
                    if(foot!=movingFoot){movingFoot=foot;Sound(0,.24f);}
                }
            }
            if(mode!=Mode.Journey)break;
            for(int slot=FirstStar;slot<FirstStar+3;slot++){
                if(Collected(slot))continue;
                var star=pickups[slot];
                var p=star.position;
                if(Abs(position.y+.32f-p.y)>.79f||!Near(position,p,.466f))continue;
                Burst(p,.94f,false);
                // 只点亮这颗星对应的一位，保留其他关的记录，同时恢复冲刺。
                starMask |= 1 << slot;
                starsWon++;
                star.gameObject.SetActive(false);
                recharge = 0;
                dashTip=0;refill=1.1f;readyPop=.4f;Sound(3,.7f);
            }
        }
    }
    float TimeToFloor(float y)=>Max(0,(vert+Sqrt(Max(0,vert*vert+2*gravity*(position.y-y))))/gravity);
    void Ground(float y){position.y=y;vert=0;air=false;}
    // 奖励和失误共用一张动态网格，24 个碎片只改顶点和材质，无需逐个创建物体。
    Transform particles;
    Mesh flares;
    MeshRenderer sparkRenderer;
    Material lostSpark,wonSpark;
    readonly Vector3[] flecks=new Vector3[96];
    float sparkLife,sparkSize;
    void MakeMotes(){
        particles=Node("Stardust",null,Vector3.zero);
        var indices=new int[144];
        for(int i=0;i<24;i++){
            int a=i*4,b=i*6;
            indices[b]=a;indices[b+1]=a+1;indices[b+2]=a+2;
            indices[b+3]=a;indices[b+4]=a+2;indices[b+5]=a+3;
        }
        flares=new Mesh{name="Stardust",vertices=flecks,triangles=indices};
        flares.MarkDynamic();flares.bounds=new Bounds(Vector3.zero,Vector3.one*8);
        particles.gameObject.AddComponent<MeshFilter>().sharedMesh=flares;
        sparkRenderer=particles.gameObject.AddComponent<MeshRenderer>();
        lostSpark=Paint("78F8FF",1.65f);wonSpark=Paint("FFD05A",1.65f);
        sparkRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void Burst(Vector3 center,float size,bool lost){
        particles.position=center;Visible(particles,true);
        sparkRenderer.sharedMaterial=lost?lostSpark:wonSpark;
        sparkLife=1;sparkSize=size;
    }
    void SparkFrame(float dt){
        if(sparkLife<=0)return;
        sparkLife=Max(0,sparkLife-dt*1.47f);
        if(sparkLife<=0){particles.gameObject.SetActive(false);return;}
        float t=1-sparkLife;
        var u=lens.transform.right*.021f*sparkLife*sparkSize;
        var v=lens.transform.up*.057f*sparkLife*sparkSize;
        float radius=.11f+.83f*(1-sparkLife*sparkLife);
        var fall=Vector3.up*t*t*.71f;
        for(int i=0;i<24;i++){
            float a=2.4f*i+.21f*t;
            var dir=V(Sin(a),.22f+(i%5)*.214f,Cos(a));
            var p=sparkSize*(radius*(.66f+.13f*(i%4))*dir-fall);
            int k=i*4;flecks[k]=p+u;flecks[k+1]=p+v;flecks[k+2]=p-u;flecks[k+3]=p-v;
        }
        flares.vertices=flecks;
    }
    static readonly int skyTime=Shader.PropertyToID("_SkyTime"),dusk=Shader.PropertyToID("_Dusk");
    float lastLight=-1;
    void Lighting(float n){
        if(lastLight==n)return;
        lastLight=n;
        Shader.SetGlobalFloat(dusk,n);
        keyLight.transform.rotation=Quaternion.Euler(42+n*10,-38-37*n,0);
    }
    void PoseHero(float dt){
        if(mode==Mode.Down)hero.Play("Tumble",Clamp01(timer/.51f),dt);
        else if(mode==Mode.Clear||mode==Mode.End)hero.Play("Wave",Repeat(timer/1.46f,1),dt);
        else if(boost>0)hero.Play("Dash",1-boost/.195f,dt);
        else if(air)hero.Play("Jump",Slingshot?1-abilityLeft/springTime:Clamp01(.5f-.5f*vert/launch),dt);
        else if(land>0)hero.Play("Land",1-land,dt);
        else if(velocity.sqrMagnitude>.02f)hero.Play(velocity.sqrMagnitude<2.02f?"Walk":"Run",gait,dt);
        else hero.Play("Idle",Repeat(clock/2.4f,1),dt);
    }
    void World(float dt){
        bool down=mode==Mode.Down;
        SparkFrame(dt);
        // 飞轮中心略微凸起。只抬高显示模型，落脚判定仍使用原来的平台高度。
        var footOffset=stage==1?.022f:0;
        hero.root.SetPositionAndRotation(position+Vector3.up*footOffset,Quaternion.Euler(0,mode==Mode.Clear?180:face,0));
        PoseHero(dt);AnimateGear();
        Visible(trail,(boost>0||Flying)&&!down&&!reduced);
        if(trail.gameObject.activeSelf){
            var tail=boost>0?dash:hero.root.forward;
            trail.SetPositionAndRotation(position+V(0,Flying?.09f:.27f,0)-tail*.35f,Quaternion.LookRotation(tail));
        }
        float floor=stage==0?walkY:stage==1?Footing():boardY;
        Visible(shadow,floor>-3&&position.y>=floor-.05f&&!down);
        shadow.position=V(position.x,floor+.033f,position.z);
        bool airborne=air&&!down&&stage>0;
        if(airborne){
            bool predict;
            float y=stage==2?boardY:PlatformY(Min(wheels,onGear+1));
            float flight=Flying||Slingshot?0:TimeToFloor(y);
            var target=position+velocity*flight;
            if(stage==2){
                int cell=Under(target);
                float delay=Flying?.46f:flight;
                bool impact=Warned(cell)&&(Flying?strikeAt-survival<.66f:strikeAt-survival<=flight+.12f);
                predict=cell>=0&&!impact&&(cracks[cell]==0||cracks[cell]+delay<crumble);
            }else if(Slingshot){target=springEnd;y=target.y;predict=true;}
            else{
                predict=false;
                for(int g=Max(0,onGear-1);g<=Min(wheels,onGear+2);g++){
                    float drop=vert*vert+2*gravity*(position.y-PlatformY(g));
                    if(drop<0)continue;
                    float sec=(vert+Sqrt(drop))/gravity;
                    if(sec<0)continue;
                    // 同时预测兔子与飞轮在落地时的位置，避免把光圈画在飞轮当前的位置。
                    var at=position+velocity*sec;
                    if(!Near(at,GearAt(g,mechanics+sec),Radius(g)+.05f))continue;
                    target=at;y=PlatformY(g);predict=true;break;
                }
            }
            if(landingInvalid==predict){
                landingInvalid=!predict;
                landingInk.SetFloat("_Soft",predict?2:stage==2?-.5f:-1);
            }
            target.y=y+.045f;landing.position=target;
            float distance=Vector3.Dot(lens.transform.forward,target-lens.transform.position);
            float span=distance*2*Tan(lens.fieldOfView*Deg2Rad*.5f);
            landing.localScale=Vector3.one*Clamp(span*.159f,.56f,1.12f);
        }
        Visible(landing,airborne);
        for(int i=0;i<3;i++){
            int slot=FirstStar+i;
            if(Collected(slot))continue;
            var t=pickups[slot];
            Vector3 p=t.localPosition;p.y=starY[slot]+(reduced?0:.057f*Sin(3*clock+i));
            t.SetLocalPositionAndRotation(p,Quaternion.Euler(0,reduced?0:clock*97+i*39,7*Sin(clock*2+i)));
        }
        if(stage==0)SignalArt(dt);
        if(stage==1){UpdateGears();Lighting(.45f);}
        if(stage==2)BoardArt();
    }
    void CameraPose(float dt){
        if(Front){
            lens.transform.position=pedestal+V(-.815f+(reduced?0:Sin(clock*.22f)*.075f),.91f,-2.135f);
            lens.transform.LookAt(pedestal+V(-.391f,.662f,.42f));lens.fieldOfView=44;
            return;
        }
        if(Overview){PreviewCamera();return;}
        if(stage==2){
            lens.transform.position=arena+V(0,11.27f,-7.34f);
            lens.transform.LookAt(arena+V(0,0,-.26f));lens.fieldOfView=57.35f;return;
        }
        float f=1-Exp(-11*dt),h=stage==0?walkY:PlatformY(onGear);
        viewX=Lerp(viewX,position.x,f);viewZ=Lerp(viewZ,position.z,f);
        lookY=Lerp(lookY,h,1-Exp(-7*dt));
        float approach=stage==0?Step(InverseLerp(end-14,end,viewZ)):0;
        float distance=stage==0?2.36f+1.43f*approach:3.16f;
        float angle=stage==0?12.15f-13f*approach:32.8f;
        var pivot=V(stage==0?Lerp(viewX,X,.22f):viewX,lookY+(stage==0?.59f+.46f*approach:.832f),viewZ+(stage==0?.69f:.928f));
        if(Slingshot){
            float lift=Sin(PI*abilityLeft/springTime);
            pivot.y+=lift*.91f;
            distance+=lift*.52f;
        }
        var rot=Quaternion.Euler(angle,0,0);
        lens.transform.SetPositionAndRotation(pivot+rot*Vector3.back*distance,rot);
        lens.fieldOfView=Lerp(lens.fieldOfView,(stage==0?57+approach*4:59)+(boost>0&&!reduced?4:0),card||mode==Mode.Brief?1:Min(1,dt*9));
    }
    void OnApplicationFocus(bool f){if(!f&&(mode==Mode.Journey||mode==Mode.Ready)&&!replay){SaveRun();SetMode(Mode.Pause);}}
}
}
