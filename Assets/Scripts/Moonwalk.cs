using UnityEngine;
using static UnityEngine.Mathf;
using static Twilight.Studio;
using static Twilight.Atelier;

namespace Twilight {
public partial class TwilightGame {
    // 王冠大逃脱。BoardStep 负责规则，BoardArt 准备画面，LateUpdate 在本帧末尾提交绘制。
    const float boardY=4.12f,unitTile=1.12f,hold=45;
    const int side=9,cells=side*side;
    static readonly Vector3 tileScale=Vector3.one*unitTile;
    readonly Matrix4x4[] restingTiles=new Matrix4x4[cells];
    const float crumble=1.18f,returnAt=5.48f;
    readonly Vector3 arena=V(X+1.92f,boardY,-10.04f);
    readonly Matrix4x4[][] matrices={new Matrix4x4[cells],new Matrix4x4[cells],new Matrix4x4[cells],new Matrix4x4[cells]};
    readonly int[] groupSizes=new int[4];
    Mesh tilePattern;
    // 每格单独记时。0 为完好，达到 crumble 后失去支撑，超过 returnAt 后复原。
    readonly float[] cracks=new float[cells];
    readonly Material[] palette=new Material[4];
    [SerializeField,HideInInspector] Transform crown,gate,seal,ray;
    float survival,rayTimer,rayPos;
    int wave;
    bool carrying,unlocked;
    bool Across=>wave==0;
    bool Vulnerable=>position.y-boardY<.234f&&boost<=0&&wingGuard<=0&&!Flying;
    float BeamOffset=>(Across?position.z-arena.z:position.x-arena.x)-rayPos;
    // 前三项是本关时间轴上的时刻。lead 是每次锁定到落锤之间的预警时长。
    const float secondAct=9.74f,spinStart=22.8f,combineAt=32.4f,lead=1.48f;
    readonly float[] strikes={10.45f,13.34f,16.24f,19.15f,combineAt,35.67f,38.89f,42.28f};
    static readonly int[] cross={0,1,-1,side,-side};
    [SerializeField,HideInInspector] Transform press,boot;
    [SerializeField,HideInInspector] Transform[] marks=new Transform[5];
    static readonly int Sight=Shader.PropertyToID("_Sight");
    static readonly int Countdown=Shader.PropertyToID("_Countdown");
    Renderer pressSurface,targetSurface;
    MaterialPropertyBlock windowProps;
    int hitIndex,lockCell;
    float strikeAt,wingGuard;
    bool smashed;
    int hammerSide;
    readonly int[] impacts=new int[cross.Length];
    bool Aiming=>lockCell>=0&&!smashed;
    bool FinalAct=>survival>=spinStart-.8f;
    Vector3 BootDisplay=>Center(20)+Vector3.up*.51f;
    static float Swivel(float time){
        float t=Max(0,time-spinStart);
        return 16-36*t-.68f*t*t;
    }
    // 向光束的法线投影，得到带正负号的垂直距离。判定和绘制共用 Swivel 的角度。
    float SpinDistance(Vector3 p,float time)=>Vector3.Dot(p-arena,Quaternion.Euler(0,Swivel(time),0)*Vector3.forward);
    static int Neighbor(int cell,int i){
        // 横向相邻还要检查列号，防止索引 8 向右越过行尾连到下一行的索引 9。
        int k=cell+cross[i];
        return k<0||k>=cells||Abs(k%side-cell%side)>1?-1:k;
    }
    Vector3 exit=>arena+V(0,0,unitTile*4);
    Vector3 pedestalAt=>arena+V(0,0,unitTile*2);
    Vector3 Center(int cell)=>arena+V(cell%side-4,0,cell/side-4)*unitTile;
    int Under(Vector3 p){
        int i=RoundToInt((p.x-arena.x)/unitTile),j=RoundToInt((p.z-arena.z)/unitTile);
        return Abs(i)>4||Abs(j)>4?-1:i+4+(j+4)*side;
    }
    Material closedGate,openGate;
    Renderer gateSurface;
    void BoardMaterials(){
        // 棋盘格的位置固定。预先算好 81 个静止姿态，晃动时只改副本。
        for (int i = 0; i < cells; i++)
            restingTiles[i] = Matrix4x4.TRS(Center(i), Quaternion.identity, tileScale);
        palette[0]=Finish;
        palette[1]=new Material(Finish){color=Dye("D0F5FF")};
        palette[2]=new Material(Finish){color=Dye("FFBF48")};
        palette[2].SetFloat("_Shine",.045f);
        palette[3]=new Material(Finish){color=Dye("FF5A5F")};palette[3].SetFloat("_Crack",1);
        tilePattern=MeshOf("Tile");
        if(SystemInfo.supportsInstancing)foreach(var mat in palette)mat.enableInstancing=true;
    }
#if UNITY_EDITOR
    void MakeBoard(){
        var t=stages[2];
        gate=Prop("Gate",t,exit+V(0,0,.36f),1.04f);
        seal=Shape(gate,PrimitiveType.Quad,V(0,.78f,0),V(2.26f,2.26f,1),Air("65E9FF",.7f,true));
        crown=Prop("Crown",t,pedestalAt+V(0,.51f,0),1.34f);
        for(int s=-1;s<=1;s+=2){
            Prop("Pennon",t,exit+V(s*2.14f,0,.28f),.92f).localEulerAngles=V(0,s<0?180:0,0);
        }
        ray=Node("Sweeping light",t,Vector3.zero);
        var core=Paint("FF5A5F",.18f);core.SetFloat("_Crack",2);
        Bar(ray,V(-5.09f,0,0),V(5.09f,0,0),.079f,core);
        Box(ray,Vector3.zero,V(10.18f,.076f,.268f),Air("FF162B",.58f));
        for(int d=-1;d<=1;d+=2)
            Prop("Star",ray,V(5.035f*d,.03f,0),1.49f,Paint("FF282C",1.56f));
        Collect(2,0,arena+V(3,.348f,-1)*unitTile);
        Collect(2,1,arena+V(-3,.348f,1)*unitTile);
        Collect(2,2,arena+V(-1,.348f,-3)*unitTile);
    }
#endif
    void ResetBoard(){
        position=arena-V(0,0,unitTile*4);
        waypoint=hitIndex=0;lockCell=-1;strikeAt=wingGuard=0;smashed=false;
        rayPos=0;
        bootCell=priorCell=-1;flights=0;nextDrop=firstDrop;spawnedAt=0;
        carrying=unlocked=false;survival=0;rayTimer=-1.58f;wave=0;
        gateSurface.sharedMaterial=closedGate;
        Visible(seal,false);
        crown.localScale=Vector3.one*1.19f;
        System.Array.Clear(cracks,0,cells);
        Visible(gate,false);Visible(crown,false);
    }
    float SweepTime=>3.55f-wave*.183f;

    // 最多发动两次飞行。到刷新时间且装备槽为空才搜索，错过拾取不扣次数。
    const float firstDrop=9.1f,lastDrop=29.9f,dropLife=4.8f;
    readonly int[] distanceTo=new int[cells],frontier=new int[cells];
    int bootCell,priorCell,flights;
    float nextDrop,spawnedAt;
    int DropSite(int from){
        if(air||cracks[from]>=crumble)return -1;
        System.Array.Fill(distanceTo,-1);
        int tail=1;frontier[0]=from;distanceTo[from]=0;
        Vector3 forward=velocity.sqrMagnitude>.01f?velocity.normalized:hero.root.forward;
        float best=float.NegativeInfinity;int choice=-1;
        // 从脚下向四周逐层搜索，最多走 4 格。入队就标记步数，避免重复访问。
        for (int head = 0; head < tail; head++){
            int i = frontier[head], steps = distanceTo[i];
            if (steps < 4) for (int j = 1; j < cross.Length; j++){
                int k = Neighbor(i, j);
                if (k < 0 || distanceTo[k] >= 0 || cracks[k] > 0 || Warned(k))
                    continue;
                frontier[tail++] = k;
                distanceTo[k] = steps + 1;
            }
            if(steps<2||i==priorCell||i%side==0||i%side==side-1||i<side||i>=cells-side)continue;
            var centre=Center(i);
            var offset=centre-position;
            float gap=offset.magnitude;
            if(gap<1.69f||gap>3.76f)continue;
            bool taken=false;
            for(int j=FirstStar;j<FirstStar+3;j++)
                if(!Collected(j)&&Near(centre,pickups[j].position,.8f)){taken=true;break;}
            if(taken)continue;
            // 用直线距离估算抵达时间，降低靴子刷在旋转光束附近的概率。
            float eta=survival+gap/speed;
            if(eta>=spinStart&&(Abs(SpinDistance(centre,eta))<.74f||Abs(SpinDistance(centre,survival))<.48f))continue;
            if(survival<secondAct&&wave==1&&rayTimer>=0&&Abs(centre.x-arena.x-rayPos)<.6f)continue;
            // 优先选择前方、距离约 2.52 个世界单位且绕路少的位置。
            float score=Vector3.Dot(forward,offset)/gap*4-Abs(gap-2.52f)-steps*.08f;
            if(score>best){choice=i;best=score;}
        }
        return choice;
    }
    void LaunchFlight(){
        // 第二双最早在 29.9 秒时出现，且与上次飞行结束至少间隔 1.5 秒。
        flights++;
        buffer = coyote = 0;
        nextDrop = Max(lastDrop, survival + flightTime + 1.5f);
        Sound(11,.95f);Burst(position+Vector3.up*.2f,.71f,false);
        Say("飞行中，别撞上锤头！",1.25f);
        Debug.Log("FLIGHT "+flights+" t="+survival);
    }
    void DropStep(int cell){
        if(gear!=GearState.Empty||flights>=2)return;
        if(bootCell>=0){
            int k=bootCell;
            if(survival-spawnedAt>=dropLife||cracks[k]>=crumble||Warned(k)){
                priorCell=k;bootCell=-1;nextDrop=survival+.8f;
                Debug.Log("EXPIRED "+k+" t="+survival);
            }else if(position.y>=boardY-.12f&&Near(position,Center(k),.57f)){
                Equip(boot);bootCell=-1;priorCell=k;
                Debug.Log("STORED "+k+" t="+survival);
            }
            return;
        }
        if(survival<nextDrop||survival>hold-3||cell<0)return;
        bootCell=DropSite(cell);
        if(bootCell<0){nextDrop=survival+.27f;return;}
        spawnedAt=survival;
        Sound(10,.44f);
        Debug.Log("DROP "+bootCell+" steps="+distanceTo[bootCell]+" t="+survival);
    }
    void BootArt(){
        Visible(boot,Overview||bootCell>=0&&!unlocked);
        if(!boot.gameObject.activeSelf)return;
        float t=reduced?0:clock;
        float fade=reduced||Overview?1:Step((survival-spawnedAt)/.2f)*Step((spawnedAt+dropLife-survival)/.26f);
        var p=Overview?BootDisplay:Center(bootCell)+Vector3.up*.51f;
        boot.localScale=Vector3.one*(.95f*fade);
        boot.SetPositionAndRotation(p+Vector3.up*(.075f*Sin(3*t)),Quaternion.Euler(0,Sin(t*2)*23,0));
    }
    void WingsStep(float dt){
        wingGuard=Max(0,wingGuard-dt);
        if(!Flying)return;
        TickPower(dt);
        if(!Flying)wingGuard=.93f;
        air=true;vert=0;position.y=MoveTowards(position.y,boardY+.98f,dt*6);
        // 限制飞行范围。落地保护只挡光束，仍要找完整木板并躲开锤头。
        float bound=unitTile*4.32f;
        position.x=Clamp(position.x,arena.x-bound,arena.x+bound);
        position.z=Clamp(position.z,arena.z-bound,arena.z+bound);
    }
    // 优先锁定脚下仍有支撑的格子，必要时找近处替代。一旦锁定，玩家移动不会带走靶心。
    int AimAt(int foot){
        if(foot>=0&&cracks[foot]<crumble&&foot!=bootCell)return foot;
        int best=-1;
        float score=4*unitTile*unitTile;
        for(int i=0;i<cells;i++){
            if(cracks[i]>=crumble||i==bootCell)continue;
            float gap=Flat(Center(i)-position).sqrMagnitude;
            if(gap>=score)continue;
            score=gap;best=i;
        }
        return best;
    }
    bool Warned(int k)=>k>=0&&Aiming&&System.Array.IndexOf(impacts,k)>=0;
    void HammerStep(int cell){
        if(hitIndex>=strikes.Length||survival<strikes[hitIndex])return;
        if(lockCell<0){
            lockCell=AimAt(cell);if(lockCell<0){hitIndex++;return;}
            hammerSide=lockCell%side<4?1:lockCell%side>4?-1:hitIndex%2==0?1:-1;
            // 提前锁定同一组格子，预警图案和实际碎板都读 impacts。
            strikeAt = survival + lead;
            smashed = false;
            for (int i = 0; i < cross.Length; i++){
                int k = Neighbor(lockCell, i);
                impacts[i] = k < 0 || cracks[k] >= crumble || k == bootCell ? -1 : k;
                if (impacts[i] >= 0) cracks[k] = 0;
            }
            Sound(6,.62f);Buzz(12000,.105f);
            Debug.Log("TARGET "+lockCell+" t="+survival);
        }
        if (survival < strikeAt) return;
        if (!smashed){
            smashed = true;
            int broken = 0;
            for (int i = 0; i < cross.Length; i++){
                int k = impacts[i];
                if (k < 0) continue;
                // 中心格立刻塌，四周有效的黄格再留 0.29 秒。
                cracks[k] = i == 0 ? crumble : crumble - .29f;
                broken++;
            }
            Burst(Center(lockCell)+Vector3.up*.14f,.92f,false);
            Sound(4,.58f);Sound(0,1);Buzz(23500,.16f);
            Debug.Log("SMASH cells="+broken+" t="+survival);
            if(cell==lockCell)Fall("被摆锤砸到了");
        }
        if(survival-strikeAt>.62f){hitIndex++;lockCell=-1;}
    }

    // 模型原点在锤面中央。用握柄末端作旋转轴，落下时锤面正好对准靶心。
    void PoseMallet(Vector3 point,float left,int direction){
        var grip=V(-2.08f,.72f,0);
        float angle=left>0?(38+17*Step((.82f-left)/.42f))*(1-Pow(1-Clamp01(left/.37f),2.4f))
            :13*Step((-left-.055f)/.16f)+37*Step((-left-.21f)/.36f);
        // 让握柄略朝向镜头，抡起时不会与锤头在画面中叠在一起。
        var yaw=Quaternion.Euler(0,direction>0?-18:198,0);
        var q=yaw*Quaternion.Euler(0,0,angle);
        float scale=reduced?1:Step((1.06f-left)/.22f)*Step((.6f+left)/.19f);
        press.localRotation=q;
        press.localScale=Vector3.one*scale;
        press.localPosition=point+yaw*grip-q*grip*scale;
    }
    void PressArt(){
        int cell=Overview?51:lockCell;
        float left=Overview?(reduced?.57f:1.92f-timer):strikeAt-survival;
        bool show=cell>=0&&!unlocked;
        bool swing=show&&left<1.06f&&left>-.6f;
        Visible(press,swing);
        if(swing){
            PoseMallet(Center(cell),left,Overview?-1:hammerSide);
            var aim=position+Vector3.up*.54f;
            windowProps.SetVector(Sight,new Vector4(aim.x,aim.y,aim.z,Overview?0:.47f));
            pressSurface.SetPropertyBlock(windowProps);
        }
        if(show&&left>0){
            windowProps.SetFloat(Countdown,Max(.01f,1-left/lead));
            targetSurface.SetPropertyBlock(windowProps);
        }
        for(int i=0;i<marks.Length;i++){
            int k=Overview?cell+cross[i]:impacts[i];
            bool alert=show&&left>0&&k>=0;
            Visible(marks[i],alert);
            if(alert)marks[i].position=Center(k)+Vector3.up*.065f;
        }
        BootArt();
    }
    void SpinArt(float at){
        var rotation=Quaternion.Euler(0,Swivel(at),0);
        var dir=rotation*Vector3.right;
        float stretch=1/Max(Abs(dir.x),Abs(dir.z));
        ray.SetPositionAndRotation(arena+Vector3.up*.188f,rotation);
        ray.localScale=V(stretch,1,1);
    }
    void BoardStep(Vector3 prev,float dt){
        if(!unlocked)WingsStep(dt);
        int cell=Under(position);
        for(int i=0;i<cells;i++){
            if(cracks[i]<=0)continue;
            cracks[i]+=dt;
            if(cracks[i]>returnAt)cracks[i]=0;
        }
        if(!Flying&&cell>=0&&cracks[cell]<crumble&&vert<=0&&prev.y>=boardY-.015f&&position.y<=boardY){
            Ground(boardY);
            // 已被摆锤锁定的板子按预警时间坍塌，不再启动踩踏计时。
            if(!unlocked&&cracks[cell]<=0&&!Warned(cell))cracks[cell]=.001f;
        }
        if(position.y<boardY-.88f){Fall(cell<0?"踩空啦":"木板塌了");return;}
        // 时间到只解锁王冠。捡到后把它挂到头部，带着它穿过出口才算通关。
        if (unlocked){
            if (!carrying && Flat(position - pedestalAt).sqrMagnitude < .65f * .65f
                && position.y >= boardY - .03f){
                gateSurface.sharedMaterial = openGate;
                Visible(seal, true);
                carrying = true;
                Burst(position + V(0, .66f, 0), 1.16f, false);
                Sound(7, .85f);
                crown.SetParent(hero.head, false);
                crown.localScale = Vector3.one * .71f;
                crown.localPosition = V(0, .684f, .041f);
                crown.localRotation = Quaternion.identity;
            }
            if (carrying && Flat(position - exit).sqrMagnitude < .76f * .76f
                && position.y >= boardY - .01f) ClearStage();
            return;
        }
        survival += dt;
        if (survival >= hold){
            // 生存阶段结束，收起机关、补齐棋盘，给玩家留一条取冠路线。
            unlocked = true;
            SetGear(GearState.Empty);
            bootCell = lockCell = -1;
            wingGuard=0;noticeLife=0;
            if (cell >= 0 && position.y < boardY) Ground(boardY);
            System.Array.Clear(cracks, 0, cracks.Length);
            Sound(7);
            Visible(crown, true);
            Visible(gate, true);
            Debug.Log("CROWN released t="+survival);return;
        }
        DropStep(cell);
        if(survival>=secondAct){
            if(survival-dt<secondAct)Say("红心会被砸，黄格随后塌",2);
            HammerStep(cell);
            if(mode!=Mode.Journey)return;
            if(FinalAct&&survival-dt<spinStart-.8f){Say("第三波  迎着旋转激光跳",2);Sound(6,.62f);}
            if(survival>=combineAt&&survival-dt<combineAt)Say("最后一波  躲锤头，跳激光",2);
            if(survival>=spinStart&&Vulnerable&&Abs(SpinDistance(position,survival))<.148f)
                Fall("被旋转激光扫到了");
            return;
        }
        if(wave>=2)return;
        float last=rayTimer;
        rayTimer+=dt;
        if(last<-.94f&&rayTimer>=-.94f)Sound(6,.57f);
        if(rayTimer<0)return;
        if(last<0)Sound(1,.66f);
        rayPos=-Lerp(-5.24f,5.24f,rayTimer/SweepTime);
        if(Vulnerable&&Abs(BeamOffset)<.134f){Fall("被光束扫到了");return;}
        if(rayTimer>SweepTime){wave++;rayTimer=-1.21f;}
    }
    // 暂停时棋盘停止计时，但绘制命令每帧都要重新提交。
    void LateUpdate(){
        if(card)RenderCard();
        DrawBoard();
        // 实例绘制命令会在帧末清空，离屏录制要在此之前渲染，否则截图会缺少木板。
        if(replay&&!showcase&&offscreen&&(benchmark||CaptureThis))lens.Render();
    }
    void DrawBoard(){
        if(stage!=2||!stages[2].gameObject.activeSelf)return;
        // 支持实例化时按材质最多提交四批木板，其他设备逐块绘制。
        for (int i = 0; i < 4; i++){
            int count = groupSizes[i];
            if (count == 0) continue;
            if (SystemInfo.supportsInstancing)
                Graphics.DrawMeshInstanced(tilePattern, 0, palette[i], matrices[i],
                    count, null, UnityEngine.Rendering.ShadowCastingMode.Off,
                    true, 0, lens, UnityEngine.Rendering.LightProbeUsage.Off);
            else for (int j = 0; j < count; j++)
                Graphics.DrawMesh(tilePattern, matrices[i][j], palette[i], 0, lens);
        }
    }
    void BoardArt(){
        Lighting(.704f);
        System.Array.Clear(groupSizes, 0, 4);
        for (int i = 0; i < cells; i++){
            float age = cracks[i];
            int group = i % 2;
            // 完好木板直接用缓存，只有正在晃动或下落的板子需要调整姿态。
            var tile = restingTiles[i];
            if (age >= crumble){
                float drop = Min((age - crumble) * 2.1f, (returnAt - age) * 3.12f);
                if (drop >= .98f) continue;
                var rotation=Quaternion.Euler((group==0?51:-66)*drop,0,16*drop);
                tile=Matrix4x4.TRS(Center(i)+Vector3.down*(5.35f*drop*drop),rotation,tileScale);
            }else if(age>0){
                group=age>crumble-.6f?3:2;
                if(!reduced&&age>.06f)tile.m13-=Abs(.034f*Sin(age*19));
                if(!reduced&&group==3)tile.m03+=.049f*Sin(age*37);
            }
            matrices[group][groupSizes[group]++]=tile;
        }
        if(unlocked&&!carrying){
            crown.position=pedestalAt+V(0,.447f+.06f*Sin(clock*2.4f),0);
            crown.localEulerAngles=V(-7,clock*62,2);
        }
        PressArt();
        if(carrying)seal.localScale=Vector3.one*(2.42f+(reduced?0:.32f*Sin(clock*2.3f)));
        bool spin=Overview||survival>=spinStart;
        bool show=!unlocked&&(spin||survival<secondAct&&wave<2&&rayTimer>=0);
        Visible(ray,show);
        if(!show)return;
        if(spin){SpinArt(Overview?spinStart+(reduced?.34f:timer):survival);return;}
        ray.localScale=Vector3.one;
        var axis=Across?Vector3.forward:Vector3.right;
        var angle=Quaternion.Euler(0,Across?0:90,0);
        ray.SetPositionAndRotation(arena+axis*rayPos+V(0,.188f,0),angle);
    }
}
}
