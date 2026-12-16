using UnityEngine;
using System.Collections;
using System.IO;
using System;
using static UnityEngine.Mathf;
namespace Twilight {
public partial class TwilightGame {
    // 自动演示只替玩家提供输入，移动、跳跃、拾取和受击都由正式玩法代码处理。
    bool replay,film,trial,benchmark,showcase,digital,standardRoute;
    System.Diagnostics.Stopwatch watch;
    System.Collections.Generic.List<double> samples;
    double stamp;
    // 动作展示让底座沿切线移动，速度匹配角色步幅，避免脚底打滑。
    bool reel;
    float belt;
    string motionName;
    void MotionStudy(float dt){
        frame++;
        float t=(frame-1)*dt;
        if(frame==1){
            Visible(guard.root,false);Visible(shadow,true);
            podium.position=pedestal+V(.99f,-.016f,0);
            podium.localScale=Vector3.one*2.03f;
            hero.root.rotation=Quaternion.Euler(0,180,0);
        }
        float v=0,y=0;
        if(t<1.5f){motionName="挥手";hero.Play("Wave",t/1.5f,dt);}
        else if(t<4.5f){
            motionName="步行";v=1.30f*hero.root.localScale.x;
            hero.Play("Walk",Repeat(t-1.5f,1),dt);
        }else if(t<7.5f){
            motionName="奔跑";v=2.71f*hero.root.localScale.x*2;
            hero.Play("Run",Repeat((t-4.5f)*2,1),dt);
        }else if(t<8.5f){
            motionName="起跳";float k=t-7.5f;v=2.71f*hero.root.localScale.x*2;
            y=2.05f*k*(1-k);
            hero.Play("Jump",k,dt);
            if(frame==226)Sound(5,.7f);
        }else if(t<8.8f){
            motionName="落地";hero.Play("Land",(t-8.5f)/.3f,dt);
            if(frame==256)Sound(0,.7f);
        }else if(t<9.4f){
            motionName="冲刺";hero.Play("Dash",(t-8.8f)/.6f,dt);v=4.32f;
            if(frame==265)Sound(1,.5f);
        }else{motionName="待机";hero.Play("Idle",Repeat((t-9.4f)/2.4f,1),dt);}
        belt+=v*dt/.99f;
        podium.localEulerAngles=V(0,belt*Rad2Deg,0);
        hero.root.position=pedestal+V(0,y,0);shadow.position=pedestal+V(0,.024f,0);
        float arc=86*Step((t-1.22f)/2.51f)*(1-Step((t-8.1f)/2.51f));
        var target=pedestal+V(0,.635f+y*.53f,0);
        lens.transform.position=target+Quaternion.Euler(0,arc,0)*V(-.21f,.154f,-2.16f);
        lens.transform.LookAt(target);
        lens.fieldOfView=43+10*Step((t-7.0f)/.57f)*(1-Step((t-8.6f)/.88f));
    }
    void Measure(){
        double now=watch.Elapsed.TotalMilliseconds;
        // 测试时排除启动阶段和结算页。这里记录的是实际帧耗时，与回放的固定时间步分开。
        if(frame>130&&mode!=Mode.End)samples.Add(now-stamp);
        stamp=now;
        if(mode==Mode.End&&timer<.016f&&samples.Count>0){
            samples.Sort();double sum=0;foreach(var d in samples)sum+=d;
            Debug.Log("BENCH n="+samples.Count+" avgFPS="+(1000*samples.Count/sum).ToString("F1")+" avgMs="+(sum/samples.Count).ToString("F2")+" p95="+samples[(int)(samples.Count*.95)].ToString("F2")+" p99="+samples[(int)(samples.Count*.99)].ToString("F2")+" size="+Screen.width+"x"+Screen.height);
        }
    }
    int frame,waypoint;
    string capture;
    Texture2D videoFrame;
    RenderTexture offscreen;
    bool CaptureThis=>film||frame%69==1||frame==16||frame==156||frame==294||frame==1200;
    void SetupReplay(){
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-walk");
        if(i<0)return;
        capture=args[i+1];Directory.CreateDirectory(capture);
        benchmark=Array.IndexOf(args,"-bench")>=0;showcase=Array.IndexOf(args,"-show")>=0;
        reel=Array.IndexOf(args,"-reel")>=0;
        if(benchmark){
            samples=new System.Collections.Generic.List<double>(4096);
            watch=System.Diagnostics.Stopwatch.StartNew();
        }
        digital=Array.IndexOf(args,"-keys")>=0;
        standardRoute=Array.IndexOf(args,"-standard")>=0;
        replay=true;film=Array.IndexOf(args,"-film")>=0;trial=Array.IndexOf(args,"-trial")>=0;
        Time.captureFramerate=30;Application.targetFrameRate=-1;Application.runInBackground=true;
        File.WriteAllText(Path.Combine(capture,"sound.csv"),"frame,index,volume\n");
        if(!showcase){
            offscreen=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32){antiAliasing=2};
            offscreen.Create();lens.targetTexture=offscreen;lens.enabled=false;
        }
        StartCoroutine(Grab());
    }
    void RecordSound(int idx,float gain){
        if(replay&&!demo&&!benchmark)File.AppendAllText(Path.Combine(capture,"sound.csv"),frame+","+idx+","+gain.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\n");
    }
    IEnumerator Grab(){
        var endFrame=new WaitForEndOfFrame();
        while(true){
            yield return endFrame;
            if(benchmark)Measure();
            else if(CaptureThis){
                RenderTexture prev=RenderTexture.active;
                if(!showcase)RenderTexture.active=offscreen;
                if(!videoFrame)videoFrame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                videoFrame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                RenderTexture.active=prev;
                File.WriteAllBytes(Path.Combine(capture,frame.ToString("D5")+".jpg"),videoFrame.EncodeToJPG(93));
            }
            if(frame%180==0)Debug.Log("RUN "+frame+" stage="+stage+" pos="+position.ToString("F2")+" mode="+mode+" gear="+onGear+" wave="+wave);
            if(reel&&frame>=360){Debug.Log("REEL complete");Application.Quit();yield break;}
            if(frame>8100||deaths>9||mode==Mode.End&&timer>3.5f){
                Debug.Log("RUN exit "+mode+" frame="+frame);Application.Quit(mode==Mode.End?0:2);yield break;
            }
        }
    }
    void PlayKeys(Vector3 direction,bool jump,bool burst,float dt){
        if(digital&&direction.sqrMagnitude>.1f){
            float a=Atan2(direction.x,direction.z)*4/PI;
            direction=Quaternion.Euler(0,Round(a)*45,0)*Vector3.forward;
        }
        // 只有穿戴后才模拟按 E。普通路线用来验证不发动道具也能通关。
        bool use=!standardRoute&&gear==GearState.Worn&&(stage==0?!(trial&&levelFalls==0)&&(signal==2||signal==1&&bellTime<.38f):
            stage==1?!air&&Spring(onGear)&&!(trial&&onGear==6)&&roundTime-equippedAt>.64f:
            survival>=(flights==0?13.55f:35.5f));
        StepRun(direction,jump,burst,dt,use);
    }
    static readonly Vector3[] route={V(-1,0,-3),V(-3,0,-3),V(-3,0,2),V(3,0,2),V(3,0,-3)};
    void ReplayFrame(float dt){
        frame++;
        if(showcase&&!demo&&Input.GetKeyDown(KeyCode.Escape)){Application.Quit();return;}
        if(frame<86)return;
        if(frame==86){StartRun();return;}
        if(mode==Mode.End)return;
        if(mode==Mode.Brief&&!EnterPlay(false))return;
        if(mode==Mode.Clear){if(timer>1.93f)Next();return;}
        if(mode==Mode.Down){
            if(timer>1.31f)ResumePoint();
            return;
        }
        if(mode!=Mode.Journey)return;
        if(stage==0){
            Vector3 goal=V(X,walkY,end+1);float z=position.z;
            for(int i=0;i<bars.Length;i++)if(z<bars[i]+.29f){
                goal=V(X+slots[i],walkY,bars[i]+.34f);break;
            }
            for(int i=0;i<3;i++)if(!Collected(i)){
                var p=pickups[i].position;
                if(p.z>z-.15f&&p.z<goal.z)goal=p;
            }
            if(!standardRoute&&gear==GearState.Empty&&!(trial&&levelFalls==0))foreach(var item in cloaks){
                var b=item.position;
                if(item.gameObject.activeSelf&&b.z>z-.06f&&b.z<goal.z)goal=b;
            }
            bool go=Cloaked&&abilityLeft>.13f||signal==0&&window-bellTime>.21f||signal==1&&window-bellTime<.21f;
            if(trial&&levelFalls==0&&mark==1)go=true;
            PlayKeys(go?Flat(goal-position).normalized:Vector3.zero,false,go&&bellTime>1&&signal==0&&cycle%2==1&&Abs(z-goal.z)>2.1f,dt);
            return;
        }
        if(stage==1){
            if(trial&&levelFalls==0&&onGear==7){PlayKeys(Vector3.right,false,false,dt);return;}
            if(Slingshot){PlayKeys(Vector3.zero,false,false,dt);return;}
            if(!standardRoute&&Spring(onGear)&&!air&&(gear==GearState.Worn||CanGrabSpring)&&!(trial&&onGear==6)){
                var toItem=Flat(GearAt(onGear,mechanics)-position);
                PlayKeys(gear==GearState.Worn?Vector3.zero:toItem.normalized,false,false,dt);return;
            }
            int target=Min(wheels,onGear+1);
            float flight=air?TimeToFloor(PlatformY(target)):.76f;
            var dest=GearAt(target,mechanics+flight);
            var aim=Flat(dest-position);
            float distance=aim.magnitude;
            bool jump=!air&&velocity.magnitude>1.8f&&(distance<2.36f||!Near(position,gears[onGear].position,Radius(onGear)-.19f)&&position.z>gears[onGear].position.z);
            bool burst=air&&distance>flight*speed+.65f&&flight>.28f;
            PlayKeys(aim.normalized,jump,burst,dt);
            return;
        }
        Vector3 goal3=unlocked?(carrying?exit:pedestalAt):arena+route[waypoint]*unitTile;
        // 不发动飞行靴时，缩短横向绕行距离。
        if(!unlocked&&standardRoute&&survival>=secondAct){
            goal3.x=arena.x+Clamp(route[waypoint].x,-2,2)*unitTile;
        }
        if(!unlocked&&Flat(position-goal3).sqrMagnitude<.30f*.30f)waypoint=(waypoint+1)%route.Length;
        var dir=Flat(goal3-position).normalized;
        if(trial&&levelFalls==0)dir=Vector3.zero;
        bool hop=false;
        if(!unlocked&&FinalAct&&!air&&survival>spinStart-.32f){
            float now=SpinDistance(position,survival);
            float soon=SpinDistance(position+dir*speed*.34f,survival+.34f);
            hop=now*soon<=0||Abs(soon)<.18f;
        }else if(!unlocked&&survival<secondAct&&wave<2&&rayTimer>=0){
            float gap=-BeamOffset;
            float closing=10.48f/SweepTime+(Across?dir.z:dir.x)*speed;
            hop=gap>=0&&closing>0&&gap<closing*.38f&&!air;
        }
        if(trial&&levelFalls==1)hop=false;
        PlayKeys(dir,hop,false,dt);
    }
}
}
