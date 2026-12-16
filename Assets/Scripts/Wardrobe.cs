using UnityEngine;
using static UnityEngine.Mathf;

namespace Twilight {
public partial class TwilightGame {
    // 场景里的拾取物也是穿戴模型的来源。初始化时挂到骨骼上，之后只切换显示。
    Transform cape;
    readonly Transform[] shoes=new Transform[4];
    SkinnedMeshRenderer body;
    Mesh baseSuit,withoutBoots,withoutRibbon;
    Material[] normalSuit,ghostSuit;
    MeshRenderer mantle;
    Material cloth,ghostCloth;
    void FitWardrobe(){
        body=hero.skin;
        baseSuit=body.sharedMesh;normalSuit=body.sharedMaterials;
        int l=hero.Index("FootL"),r=hero.Index("FootR"),ribbon=hero.Index("Ribbon"),spine=hero.Index("Spine");
        if(l<0||r<0||ribbon<0||spine<0)throw new System.InvalidOperationException("Pip rig missing wardrobe joints");
        var weights=baseSuit.boneWeights;
        var faces=baseSuit.triangles;
        var kept=new int[faces.Length];
        // 按三角形首个顶点的主骨骼筛选面，预制去鞋和去飘带两套网格，避免新旧服饰重叠。
        Mesh Tailor(int a,int b){
            int count=0;
            for(int i=0;i<faces.Length;i+=3){
                int joint=weights[faces[i]].boneIndex0;
                if(joint==a||joint==b)continue;
                kept[count++]=faces[i];kept[count++]=faces[i+1];kept[count++]=faces[i+2];
            }
            var copy=Instantiate(baseSuit);copy.SetTriangles(kept,0,count,0,false);
            return copy;
        }
        withoutBoots=Tailor(l,r);withoutRibbon=Tailor(ribbon,ribbon);
        Transform Piece(Transform model,Transform joint){
            var piece=Instantiate(model,joint,false);
            piece.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            piece.localScale=Vector3.one;Visible(piece,false);
            return piece;
        }
        cape = Piece(cloaks[0], hero.Joint(spine));
        mantle=cape.GetComponent<MeshRenderer>();cloth=mantle.sharedMaterial;
        // 前两只是弹簧靴，后两只是飞行靴。偶数挂左脚，奇数挂右脚。
        for (int i = 0; i < 4; i++)
            shoes[i] = Piece((i < 2 ? springs[0] : boot).GetChild(i % 2),
                             hero.Joint(i % 2 == 0 ? l : r));
        ghostSuit=new[]{new Material(Resources.Load<Shader>("MoonGhost"))};
        ghostCloth=new Material(ghostSuit[0]){renderQueue=2999};
    }
    void WearGear(){
        // 穿戴时替换原装，清空时恢复。发动技能沿用已经穿好的模型。
        if (gear != GearState.Active){
            int outfit = gear == GearState.Worn ? stage : -1;
            body.sharedMesh = outfit == 0 ? withoutRibbon : outfit > 0 ? withoutBoots : baseSuit;
            Visible(cape, outfit == 0);
            for (int i = 0; i < shoes.Length; i++) Visible(shoes[i], outfit == 1 + i / 2);
            if(outfit==2)shoes[2].localRotation=shoes[3].localRotation=Quaternion.identity;
        }
        // 隐身时本体和斗篷一起变透明，技能结束或重试时恢复原材质。
        if (Cloaked || gear == GearState.Empty){
            body.sharedMaterials = Cloaked ? ghostSuit : normalSuit;
            mantle.sharedMaterial = Cloaked ? ghostCloth : cloth;
        }
    }
    void AnimateGear(){
        if(gear==GearState.Empty)return;
        if(stage==0){
            float run=Clamp01(velocity.magnitude/3);
            var q=Quaternion.Euler(reduced?0:run*(13+4*Sin(clock*11)),0,0);
            // 补偿旋转造成的位移，领口始终贴着脖子，只有下摆扬起。
            var collar=V(0,.31f,-.18f);
            cape.SetLocalPositionAndRotation(collar-q*collar,q);
        }else if(Flying){
            float lift=reduced?0:Sin(clock*15)*10;
            for(int i=0;i<2;i++)shoes[2+i].localRotation=Quaternion.Euler(0,0,(i==0?-1:1)*lift);
        }
    }
}
}
