using UnityEngine;
using static UnityEngine.Mathf;
namespace Twilight {
public partial class TwilightGame {
    bool lean,monitor,demo;
    int fps,ticks;
    float elapsed,accum;
    // 精简画质缩短阴影距离、提前切到低精度模型，并降低开场机关相机的开销。
    void Quality(bool economy){
        lean=economy;
        QualitySettings.shadowDistance=lean?16:36;
        QualitySettings.lodBias=lean?.56f:.85f;
        QualitySettings.shadowCascades=lean?0:2;
        QualitySettings.shadowResolution=lean?ShadowResolution.Medium:ShadowResolution.High;
        QualitySettings.shadows=lean?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.antiAliasing=lean?0:4;
    }
    void Meter(){
        if(Key(KeyCode.P))monitor=!monitor;
        if(!monitor)return;
        ticks++;elapsed+=Time.unscaledDeltaTime;
        if(elapsed>=.5f){fps=Mathf.RoundToInt(ticks/elapsed);ticks=0;elapsed=0;}
    }
    void Demo(){
        // 标题页按 V，从第一帧开始模拟八方向操作。
        demo = true;
        digital = true;
        showcase = true;
        replay = true;
        frame = 0;
        accum = 0;
        SetMode(Mode.Title);
    }
    void StopDemo(){
        demo=false;showcase=false;replay=false;Rest();ReadOptions();
    }

    bool reduced,contrast,rumble,resultSkip,hasPad;
    int musicLevel,effectLevel,uiSize,focusRow,pressed=-1;
    float pressTime,buzzEnd,focusTime;
    Vector2 oldMouse;
    int rows=>mode==Mode.Title?(CanContinue?5:4):mode==Mode.Settings?8:mode==Mode.Pause?5:mode==Mode.Guide?1:2;
    static readonly string[] menu={"开始游戏","继续游戏","操作说明","设置","退出游戏"};
    static readonly string[] paused={"继续","重开本关","操作说明","设置","回到标题"};
    static readonly string[] options={"音乐音量","音效音量","界面大小","减少动态效果","高对比度模式","手柄震动","精简画质","返回"};
    static readonly string[] sizes={"小","中","大"};
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct Motors{public ushort left,right;}
    [System.Runtime.InteropServices.DllImport("xinput1_4.dll")]
    static extern int XInputSetState(uint index,ref Motors motors);
    void Buzz(ushort force,float duration){
        if(!hasPad||!rumble||replay)return;
        var m=new Motors{left=force,right=force};
        try{XInputSetState(0,ref m);buzzEnd=force==0?0:Time.unscaledTime+duration;}
        catch(System.DllNotFoundException){hasPad=false;}
    }
    void VibrationFrame(){if(buzzEnd>0&&Time.unscaledTime>=buzzEnd)Buzz(0,0);}
    void OnDisable(){if(buzzEnd>0)Buzz(0,0);}
    void ReadOptions(){
        int Read(string key,int d=0)=>replay?d:PlayerPrefs.GetInt(key,d);
        musicLevel=Read("bg",6);effectLevel=Read("fx",9);uiSize=Read("size",1);
        reduced=Read("reduce")>0;contrast=Read("contrast")>0;rumble=Read("rumble")>0;
        hasPad=Input.GetJoystickNames().Length>0;
        Quality(Read("lean")>0);
        record=replay?0:PlayerPrefs.GetFloat("cw05.trialTime",0);
        ApplyVolume();
    }
    // 从暂停页进入设置或说明时也冻结关卡，返回后等倒数结束才恢复操作。
    bool Paused=>mode==Mode.Pause||mode==Mode.Ready||back==Mode.Pause&&(mode==Mode.Guide||mode==Mode.Settings);
    void ApplyVolume(){
        bg.volume=musicLevel*(Paused?.024f:.065f);
        sfx.volume=effectLevel*.1f;
    }
    void Change(int by){
        switch(focusRow){
            case 0:musicLevel=Clamp(musicLevel+by,0,10);break;
            case 1:effectLevel=Clamp(effectLevel+by,0,10);break;
            case 2:uiSize=(uiSize+by+3)%3;break;
            case 3:reduced=!reduced;break;
            case 4:contrast=!contrast;break;
            case 5:if(rumble)Buzz(0,0);rumble=!rumble;hasPad=Input.GetJoystickNames().Length>0;Buzz(11000,.17f);break;
            case 6:Quality(!lean);break;
            default:SetMode(back);return;
        }
        PlayerPrefs.SetInt("bg",musicLevel);PlayerPrefs.SetInt("fx",effectLevel);
        PlayerPrefs.SetInt("size",uiSize);PlayerPrefs.SetInt("lean",lean?1:0);
        PlayerPrefs.SetInt("reduce",reduced?1:0);PlayerPrefs.SetInt("contrast",contrast?1:0);
        PlayerPrefs.SetInt("rumble",rumble?1:0);PlayerPrefs.Save();ApplyVolume();Sound(9,.47f);
    }
    int Item(int i){
        if(mode!=Mode.Title)return i;
        if(!CanContinue)return i==0?0:i+1;
        return i<2?1-i:i;
    }
    // 开场共 3.3 秒。至少看过 0.8 秒才允许跳过。
    const float IntroLength = 3.3f, SkipFrom = .8f;
    bool EnterPlay(bool skip){
        if (timer + 1e-5f < IntroLength && !(timer >= SkipFrom && skip))
            return false;
        SetMode(Mode.Journey);
        return true;
    }
    void SelectItem(int i){
        if(mode==Mode.Guide){SetMode(back);return;}
        if(mode==Mode.Settings){Change(1);return;}
        if(mode==Mode.End||mode==Mode.Down){
            if(i!=0)Rest();else if(mode==Mode.End)StartRun();else ResumePoint();
            return;
        }
        int id=Item(i);
        if(id==2||id==3){back=mode;SetMode(id==2?Mode.Guide:Mode.Settings);return;}
        if(mode==Mode.Title){
            if(id==4)Application.Quit();else StartRun(id==1);
        }else if(mode==Mode.Pause){
            if(id==4)Rest();
            else if(id==0)SetMode(Mode.Ready);
            else{deaths++;mark=0;ResumePoint();}
        }
    }
    void Controls(float dt){
        bool esc=Key(KeyCode.Escape),jump=Key(KeyCode.Space);
        bool go=jump||Key(KeyCode.Return)||Key(KeyCode.KeypadEnter);
        bool click=Input.GetMouseButtonDown(0);
        bool consumed = false;
        if (mode == Mode.Brief){
            if (esc){ Rest(); return; }
            // 提前跳过时吃掉这次输入，避免同一次空格让角色起跳。
            consumed = timer + 1e-5f < IntroLength;
            if (!EnterPlay(go || click)) return;
        }
        if(mode==Mode.Journey){
            if(esc||!consumed&&click&&PauseChip.Contains(Pointer)){SaveRun();SetMode(Mode.Pause);return;}
            if(Key(KeyCode.H)){back=Mode.Pause;SetMode(Mode.Guide);return;}
            if(Key(KeyCode.R)||!consumed&&click&&RetryChip.Contains(Pointer)){deaths++;ResumePoint();return;}
            var axis=V(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
            if(Input.GetKey(KeyCode.LeftControl))axis=Vector3.ClampMagnitude(axis,1)*.49f;
            StepRun(axis, !consumed && jump,
                    Key(KeyCode.LeftShift) || Key(KeyCode.RightShift),
                    dt, !consumed && Key(KeyCode.E));
            return;
        }
        if(mode==Mode.Ready){if(esc)SetMode(Mode.Pause);else if(timer>=.9f)SetMode(Mode.Journey);return;}
        if(mode==Mode.Clear){if(go||timer>1.95f)Next();return;}
        if(mode==Mode.Down&&Key(KeyCode.R)){ResumePoint();return;}
        if(mode==Mode.Title&&Key(KeyCode.V)){Demo();return;}
        if((mode==Mode.Title||mode==Mode.Pause)&&Key(KeyCode.H)){back=mode;SetMode(Mode.Guide);return;}
        if(esc){
            if(mode==Mode.Guide||mode==Mode.Settings)SetMode(back);
            else if(mode==Mode.Pause)SetMode(Mode.Ready);
            else if(mode!=Mode.Title)Rest();
            return;
        }
        if(mode==Mode.End&&!resultSkip&&!reduced&&timer<2.2f){
            if(go||click)resultSkip=true;
            return;
        }
        if(pressed>=0){if(Time.unscaledTime-pressTime>=.08f)SelectItem(pressed);return;}
        int prev=focusRow;
        if(Key(KeyCode.W)||Key(KeyCode.UpArrow))focusRow=(focusRow+rows-1)%rows;
        if(Key(KeyCode.S)||Key(KeyCode.DownArrow))focusRow=(focusRow+1)%rows;
        int direction=Key(KeyCode.LeftArrow)||Key(KeyCode.A)?-1:Key(KeyCode.RightArrow)||Key(KeyCode.D)?1:0;
        var pointer=Pointer;
        if(pointer!=oldMouse||click){
            for(int i=0;i<rows;i++)if(Row(i).Contains(pointer)){
                focusRow=i;
                if(click&&mode==Mode.Settings&&i<7)direction=pointer.x<Half?-1:1;
                else if(click&&(mode!=Mode.Down||timer>.5f))go=true;
            }
            oldMouse=pointer;
        }
        if(prev!=focusRow){focusTime=Time.unscaledTime;Sound(8,.29f);}
        if(mode==Mode.Settings&&direction!=0&&focusRow<7){Change(direction);return;}
        if(go){pressed=focusRow;pressTime=Time.unscaledTime;Sound(9,.38f);}
    }
}
}
