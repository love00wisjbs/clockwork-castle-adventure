using UnityEngine;
using static UnityEngine.Mathf;

namespace Twilight {
public partial class TwilightGame {
    [SerializeField,HideInInspector] Transform[] cloaks=new Transform[2],springs=new Transform[2];
    // 一关只有一种道具，stage 决定道具种类。单槽依次经过空手、穿戴、发动，再回到空手。
    enum GearState { Empty, Worn, Active }
    const float cloakDuration = 3f, springTime = 1.18f, flightTime = 4f;
    GearState gear;
    float abilityLeft,equippedAt;
    int springTarget;
    Vector3 springEnd;
    bool Cloaked=>stage==0&&gear==GearState.Active;
    bool Slingshot=>stage==1&&gear==GearState.Active;
    bool Flying=>stage==2&&gear==GearState.Active;
    float AbilityDuration=>stage==0?cloakDuration:stage==1?springTime:flightTime;

    void SetGear(GearState next){
        if (gear == next) return;
        gear = next;
        // 拾取时只换装，发动后才开始倒计时。
        abilityLeft = gear == GearState.Active ? AbilityDuration : 0;
        WearGear();
    }
    void Equip(Transform item){
        SetGear(GearState.Worn);
        equippedAt = roundTime;
        Visible(item, false);
        Sound(9,.7f);Burst(item.position,.49f,false);
        Debug.Log("EQUIP stage="+stage+" frame="+frame+" t="+roundTime);
    }
    void UseGear(){
        // 先验证使用条件。空中按 E 不会消耗弹簧靴。
        if (gear != GearState.Worn || mode != Mode.Journey) return;
        if (stage == 1 && air){
            Say("站稳后按 E 飞跃", .85f);
            return;
        }
        if (stage == 2 && (unlocked || position.y < boardY - .2f)) return;
        SetGear(GearState.Active);
        if(Cloaked)Sound(2,.65f);
        else if(Slingshot)LaunchSpring();
        else LaunchFlight();
        Debug.Log("ACTIVATE stage="+stage+" frame="+frame+" t="+roundTime);
    }
    void TickPower(float dt){
        // 斗篷和飞行靴只在跨过阈值时提醒一次，即使某帧刚好跳过 1 秒也能响铃。
        float before = abilityLeft;
        abilityLeft -= dt;
        if (before > 1 && abilityLeft <= 1){ Sound(10, .58f); Buzz(8000, .078f); }
        if (before > .45f && abilityLeft <= .45f) Sound(8, .68f);
        if (abilityLeft <= 0) SetGear(GearState.Empty);
    }
    void CloakStep(float dt){
        if (Cloaked) TickPower(dt);
        // 红灯亮起后留 0.2 秒松键。斗篷只避开视线，围栏仍由 SignalStep 检查。
        if (signal == 2 && !Cloaked && window - bellTime > .20f
            && velocity.sqrMagnitude > .08f){
            Fall("动了！猫头鹰看到你了");
            return;
        }
        // 槽位已占用时不捡第二件，也不会刷新当前时长。
        if (gear != GearState.Empty) return;
        foreach (var item in cloaks){
            if (!item.gameObject.activeSelf || !Near(position, item.position, .59f))
                continue;
            Equip(item);
            break;
        }
    }
    void FloatItem(Transform item,float height){
        if(!item.gameObject.activeSelf)return;
        var p=item.localPosition;
        p.y=height+(reduced?0:.061f*Sin(clock*3));
        item.localPosition=p;
        item.rotation=Quaternion.Euler(0,reduced?0:23*Sin(clock*2),0);
    }
    static bool Spring(int i)=>i==6||i==11;
    bool CanGrabSpring=>!air&&Spring(onGear)&&springs[(onGear-6)/5].gameObject.activeSelf;
    void LaunchSpring(){
        // 最多前进两座，不能越过 10 号旗或终点。
        springTarget = Min(onGear + 2, onGear < 10 ? 10 : wheels);
        // 飞轮还会移动，要瞄准 1.18 秒后的位置。
        float t = mechanics + springTime;
        springEnd = GearAt(springTarget, t);
        if (springTarget == 8 || springTarget == 13)
            springEnd += Quaternion.Euler(0, Spin(springTarget) * t, 0) * Vector3.right * .255f;
        air=true;buffer=coyote=0;
        // 水平速度由距离决定，竖直初速还要补偿重力和两座平台的高度差。
        velocity = Flat(springEnd - position) / springTime;
        vert = .5f * gravity * springTime + (springEnd.y - position.y) / springTime;
        boost=0;Sound(11,.92f);Buzz(11500,.1f);
        Debug.Log("SPRING "+onGear+" -> "+springTarget);
    }
    void FlySpring(float dt){
        // 最后一步只推进剩余飞行时间，随后按目标平台结算落地和存档。
        float h=Min(dt,abilityLeft);
        position+=velocity*h+Vector3.up*(vert-.5f*gravity*h)*h;
        vert-=gravity*h;abilityLeft-=h;mechanics+=h;
        if(abilityLeft>0)return;
        SetGear(GearState.Empty);
        position=springEnd;velocity=Vector3.zero;LandGear(springTarget);
    }
}
}
