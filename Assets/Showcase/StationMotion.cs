using UnityEngine;
using static UnityEngine.Mathf;

namespace Twilight {
    // 每关开场只加载本关机关。飞轮和木板的演示动作与独立展台共用。
    public sealed class StationMotion : MonoBehaviour {
        public Transform owl,bellPivot;
        public Transform[] wheels,stars;
        public Transform[] tiles;
        public Transform sweep,crown,glow;
        public Material normalTile,warningTile,crackedTile;
        public GameObject[] fissures;
        Vector3[] home;
        Renderer[] surfaces;
        void Awake(){
            if(!sweep)return;
            home=new Vector3[tiles.Length];surfaces=new Renderer[tiles.Length];
            for(int i=0;i<tiles.Length;i++){
                home[i]=tiles[i].localPosition;
                surfaces[i]=tiles[i].GetComponent<Renderer>();
            }
        }
        public void Pose(float t){
            // 开场的猫头鹰只演示一次转身。独立展台则调用 Watch 循环演示。
            if(owl){
                float phase=Clamp01((t-.90f)/.669f);
                owl.localRotation=Quaternion.Euler(0,180*SmoothStep(0,1,phase),0);
                bellPivot.localRotation=Quaternion.Euler(0,0,Sin(phase*PI*4)*29*Sin(phase*PI));
            }
            else if(sweep)Board(t,tiles,home,surfaces,fissures,normalTile,warningTile,crackedTile,sweep,crown,glow);
            else Wheels(t,wheels,stars);
        }
        public static void Watch(float t,Transform owl,Transform bellPivot){
            float u=Repeat(t+2.15f,5.4f);
            float turn=SmoothStep(0,1,(u-1.44f)/.67f)-SmoothStep(0,1,(u-3.93f)/.65f);
            owl.localRotation=Quaternion.Euler(0,180*turn,0);
            bellPivot.localRotation=Quaternion.Euler(0,0,Sin(14*u)*32*Clamp01(1-Abs(u-1.65f)/.73f));
        }
        public static void Wheels(float t,Transform[] wheels,Transform[] stars){
            for(int i=0;i<wheels.Length;i++)
                wheels[i].localRotation=Quaternion.Euler(0,t*(i==0?36:i==1?-49:59),0);
            for(int i=0;i<stars.Length;i++)
                stars[i].localRotation=Quaternion.Euler(0,180+52*Sin(2.45f*t+i),Sin(t*3+i)*12);
        }
        public static void Board(float t,Transform[] tiles,Vector3[] home,Renderer[] surfaces,GameObject[] fissures,
            Material normalTile,Material warningTile,Material crackedTile,Transform sweep,Transform crown,Transform glow){
            for(int i=0;i<tiles.Length;i++){
                // 展台用时间差轮流演示开裂和掉落，实际踩踏判定在 Moonwalk 的 BoardStep 中。
                float age=Repeat(t+.625f-i*1.74f,4.4f);
                bool shake=age>.58f&&age<1.18f;
                float fall=SmoothStep(0,1,(age-1.18f)/.52f)-SmoothStep(0,1,(age-2.38f)/.52f);
                tiles[i].SetLocalPositionAndRotation(home[i]+new Vector3(shake?.038f*Sin(age*40):0,-.64f*fall,0),
                    Quaternion.Euler(fall*32,0,-12*fall));
                tiles[i].localScale=Vector3.one*(1.044f*(1-.99f*SmoothStep(0,1,(fall-.38f)/.5f)));
                Material color=age>1.78f?normalTile:age>.58f?crackedTile:warningTile;
                if(surfaces[i].sharedMaterial!=color)surfaces[i].sharedMaterial=color;
                if(fissures[i].activeSelf!=shake)fissures[i].SetActive(shake);
            }
            sweep.localPosition=new Vector3(0,.36f,-.302f+1.08f*Sin(t*1.62f-.8f));
            crown.SetLocalPositionAndRotation(new Vector3(.45f,.84f+.09f*Sin(t*3),-.26f),Quaternion.Euler(-7,t*57,0));
            glow.localScale=Vector3.one*(2.23f+.14f*Sin(t*2));
        }
    }
}
