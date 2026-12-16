using UnityEngine;
using static UnityEngine.Mathf;

namespace Twilight {
public partial class TwilightGame {
    // 开场先看全景，再切回兔子。两段都属于 Brief，关卡时间只在进入 Journey 后累计。
    public StationMotion[] trialCards;
    StationMotion card;
    Camera cardLens;
    RenderTexture cardTexture;
    float cardNext;
    bool introBell;
    const float CutToPlayer=2.6f;
    bool Overview=>mode==Mode.Brief&&timer<CutToPlayer;

    void LoadCard(){
        cardLens=new GameObject("开场机关相机").AddComponent<Camera>();
        cardLens.enabled=false;cardLens.allowHDR=false;
        cardLens.orthographic=true;
        cardLens.clearFlags=CameraClearFlags.SolidColor;cardLens.backgroundColor=Color.clear;
        cardLens.nearClipPlane=.1f;cardLens.farClipPlane=18;
        int w=lean?400:640;
        cardTexture=new RenderTexture(w,w*4/5,24,RenderTextureFormat.ARGB32){
            name="开场机关",antiAliasing=lean?1:4,filterMode=FilterMode.Bilinear};
        cardLens.targetTexture=cardTexture;
        // 展台放在主镜头范围之外，单独用正交相机渲染到透明纹理，叠在左侧卡片里。
        card=Instantiate(trialCards[stage],Vector3.up*450,Quaternion.identity);
        var q=Quaternion.Euler(stage==0?12:stage==1?26:30,0,0);
        var aim=card.transform.position+Vector3.up*(stage==0?.48f:stage==1?.35f:.32f);
        cardLens.transform.SetPositionAndRotation(aim+q*Vector3.back*9,q);
        cardLens.orthographicSize=stage==0?1.94f:stage==1?2.07f:2.09f;
        cardNext=0;
        Shader.SetGlobalFloat("_CourseMap",1);
    }
    void ReleaseCard(){
        // 正常切镜、跳过开场和退出场景共用这条释放路径，避免重开时残留相机或纹理。
        Shader.SetGlobalFloat("_CourseMap",0);
        if(card){card.gameObject.SetActive(false);Destroy(card.gameObject);card=null;}
        if(cardLens){cardLens.targetTexture=null;Destroy(cardLens.gameObject);cardLens=null;}
        if(cardTexture){cardTexture.Release();Destroy(cardTexture);cardTexture=null;}
    }
    void OnDestroy(){if(cardTexture)ReleaseCard();}
    void RenderCard(){
        if (!Overview){ ReleaseCard(); return; }
        if (timer < cardNext) return;
        // 减少动态效果时只画一次。其余按画质限制为每秒最多 20 或 30 次。
        cardNext = reduced ? float.PositiveInfinity
                           : timer + 1f / (lean ? 20 : 30);
        float t = reduced ? (stage == 0 ? 1.8f : 0) : timer;
        float yaw = stage == 0 ? -14 : -8 + (reduced ? 0 : 5 * Sin(t * 1.23f));
        card.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        card.Pose(t);
        cardLens.Render();
    }
    void PreviewCamera(){
        var a=CourseViews.Angles[stage+1];
        var shift=stage==2?CourseViews.BoardOffset:Vector3.zero;
        float move=reduced?0:Step(timer/CutToPlayer);
        var at=Vector3.Lerp(a.from,a.aim,.04f*move)-shift;
        float narrow=Max(1,(16f/9)/lens.aspect);
        float fov=stage==2?49:43;
        lens.fieldOfView=2*Rad2Deg*Atan(Tan(fov*.5f*Deg2Rad)*narrow);
        lens.transform.SetPositionAndRotation(at,a.Rotation*Quaternion.Euler(0,(stage==1?-13.4f:-14.3f)-Clamp01((narrow-1)*7),0));
    }
    static readonly string[] instruction={"铃一响，松开方向键","到边缘再按空格起跳","躲红心，跳激光，撑过 "+hold+" 秒"};
    static readonly string[] followUp={"披上斗篷，按 E 隐身 "+cloakDuration+" 秒","穿上弹簧靴，站稳按 E 飞跃","穿上飞行靴，按 E 起飞"};

    // 将真实目标投影到界面坐标，宽屏下也能对准围栏缺口、旗帜和出口。
    bool Project(Vector3 point,out Vector2 pixel){
        Vector3 v=lens.WorldToScreenPoint(point);
        pixel=ScreenPoint(v);
        return v.z>0&&v.x>=0&&v.x<=Screen.width&&v.y>=0&&v.y<=Screen.height;
    }
    void Ring(Vector2 p,float size,Color color,float width=1){
        Mark(19,p.x,p.y,size,Ink,0,width);
        Mark(14,p.x,p.y,size,color,0,width);
    }
    void Passage(int i,bool preview){
        var target=V(X+slots[i],walkY+.105f,bars[i]);
        if(!Project(target,out var p)||p.y<180||p.y>915||preview&&p.x<850)return;
        if(!Project(target+Vector3.right*opening,out var side))return;
        float offset=Clamp(Abs(side.x-p.x),28,preview?86:146);
        float d=Clamp(offset*.68f,36,preview?54:71);
        for(int j=-1;j<=1;j+=2){
            float x=p.x+j*offset;
            Mark(17,x,p.y,d*1.29f,Ink,j==1?180:0);
            Mark(17,x,p.y,d*.91f,mint,j==1?180:0);
        }
    }
    void CourseCues(){
        if(stage==0){
            if(!Overview){
                if(gear==GearState.Empty)foreach(var item in cloaks){
                    if(!item.gameObject.activeSelf)continue;
                    float dz=item.position.z-position.z;
                    if(dz>1&&dz<6&&Project(item.position+Vector3.up*.6f,out var p)&&p.y>228)
                        Chip("隐身斗篷",p.x,p.y,184,52,mint,29);
                }
                for(int i=0;i<bars.Length;i++)if(bars[i]>position.z+.15f){
                    if(bars[i]-position.z<9)Passage(i,false);
                    break;
                }
                return;
            }
            if((timer>=.5f||reduced)&&Project(guard.root.position+Vector3.up*1.41f,out var owl)){
                float pulse=reduced?0:Sin(PI*Clamp01((timer-.5f)/.6f));
                Ring(owl,142+18*pulse,yellow);
            }
            for(int i=0;i<3;i++)if(reduced||timer>=1.1f+.2f*i)Passage(i,true);
        }else if(stage==1){
            if(Overview){
                for(int i=1;i<=3;i++){
                    if(!reduced&&timer<.8f+.24f*i)continue;
                    if(!Project(gears[i].position+Vector3.up*.07f,out var pos)||pos.x<877)continue;
                    Ring(pos,65-6*i,mint,2.37f);
                }
            }else{
                int next=onGear<5?5:onGear<10?10:16;
                if(next!=16&&next-onGear<=2&&Project(gears[next].position+V(.94f,1.1f,0),out var flag)&&flag.y>223){
                    Chip(next==5?"5 号旗":"10 号旗",flag.x,flag.y,136,52,mint,28);
                }
            }
        }else if(!Overview&&unlocked&&Project(gate.position+Vector3.up*.66f,out var door)){
            if(!carrying){
                Mark(18,door.x,door.y,87,Ink);
                Mark(18,door.x,door.y,63,yellow);
            }else{
                Mark(2,door.x,door.y,94,Ink,-90);
                Mark(2,door.x,door.y,70,mint,-90);
            }
        }
    }
    void Intro(){
        if(Overview){
            CourseCues();
            float x=reduced?448:Lerp(-365,448,1-Pow(1-Clamp01(timer/.30f),3));
            Toy(CenterRect(x,540,704,880),Paper,38,10);
            Chip("试炼"+number[stage],x,101,212,70,yellow,38);
            Label(names[stage],x,192,72,Ink,1,600);
            if(cardTexture){
                GUI.color=Tint(Color.white);
                GUI.DrawTexture(CenterRect(x,496,640,512),cardTexture,ScaleMode.ScaleToFit,true);
                GUI.color=Color.white;
            }
            if(stage==2)Chip("示例",x+235,286,118,56,yellow,32);
            Label(instruction[stage],x,790,41,Ink,0,630);
            Label(followUp[stage],x,851,40,Ink,0,632);
            opacity=timer<SkipFrom?.47f:1;
            Chip("空格  跳过",x,926,275,62,timer<SkipFrom?Paper:yellow,32);
            opacity=1;
        }
        float distance=Abs(timer-CutToPlayer);
        if(distance<.31f)Iris(distance/.31f);
    }
}
}
