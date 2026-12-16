#if UNITY_EDITOR
using UnityEngine;
using static Twilight.Studio;
using static Twilight.Atelier;

namespace Twilight {
public partial class TwilightGame {
    const string PreviewOnly="编辑预览";
    public const string CourseRoot="游戏关卡";
    static Transform StandIn(Transform stage,Vector3 startPoint,float size){
        var t=Node(PreviewOnly,stage,Vector3.zero);
        t.tag="EditorOnly";
        Prop("Pip",t,startPoint,size).name="兔飞飞 · 起点";
        return t;
    }
    // 在编辑器里生成三关实景，与运行时判定共用路线、转轴和星星坐标。
    public Transform CreateCourseArt(){
        Init(stone,translucent);
        var root=Node(CourseRoot,null,Vector3.zero);
        for(int i=0;i<3;i++)stages[i]=Node($"0{i+1}  {names[i]}",root,Vector3.zero);
        safe=new Material(Finish){color=Dye("9DFBDB")};
        warning=Paint("FF5A5F",.13f);
        curtain=Air("FF343C",.64f);
        lightRim=Paint("3DD6A8",.15f);
        MakeCauseway();MakeGears();BoardMaterials();MakeBoard();

        var bridge=StandIn(stages[0],V(X,walkY,start),.39f);
        var watch=Prop("Tock",bridge,V(X,walkY+.426f,end+2.27f),1.64f);
        watch.name="发条猫头鹰 · 终点";watch.localEulerAngles=V(0,180,0);
        handbell.name="警钟";handbell.GetChild(0).name="钟身";
        StandIn(stages[1],GearAt(0,0),.39f);
        for(int j=0;j<=wheels;j++){
            var g=gears[j];
            string kind=j==0?"起点":j==wheels?"终点":Mooring(j)?"存档点":"飞轮";
            g.name=$"{j:00}  {kind}";
            foreach(Transform child in g){
                if(child.name=="Pennon")child.name=child.localPosition.x<0?"左旗":"右旗";
                if(child.name=="Gate")child.name="终点拱门";
            }
        }

        // 这 81 块板供编辑时逐块选中。进入游戏后隐藏预览组，改由 DrawBoard 绘制。
        var board=StandIn(stages[2],arena-V(0,0,unitTile*4),.47f);
        var tiles=Node("棋盘 · 9 × 9",board,Vector3.zero);
        for(int r=0;r<side;r++){
            var row=Node("第 "+(r+1)+" 排",tiles,Vector3.zero);
            for(int c=0;c<side;c++){
                int i=r*side+c;
                int color=(i==13||i==22)?3:(i==14||i==23)?2:i%2;
                var tile=Prop("Tile",row,Center(i),unitTile,palette[color]);
                tile.name=$"木板 {r+1} 行 {c+1} 列";
            }
        }
        gate.name="出口拱门";seal.name="传送光幕";crown.name="王冠";
        crown.localScale=Vector3.one*1.19f;
        ray.name="扫射光束";
        ray.localPosition=arena+V(0,.188f,-.76f);
        foreach(Transform child in stages[2])
            if(child.name=="Pennon")child.name=child.localPosition.x<arena.x?"左旗":"右旗";
        CreateToys();
        stages[2].localPosition=CourseViews.BoardOffset;
        return root;
    }

    // 生成和打包时检查引用与父子关系，例如弹簧靴要随第 6、11 座飞轮一起运动。
    public void CheckCourseLinks(){
        if(stages==null||stages.Length!=3||pickups.Length!=9||gears.Length!=wheels+1||
            !handbell||!crown||!gate||!seal||!ray)
            throw new System.InvalidOperationException("Invalid course links");
        for(int i=0;i<3;i++){
            if(!stages[i]||!stages[i].Find(PreviewOnly).CompareTag("EditorOnly"))
                throw new System.InvalidOperationException(names[i]);
            for(int j=0;j<3;j++)if(!pickups[3*i+j].IsChildOf(stages[i]))throw new System.InvalidOperationException("Lost star");
        }
        for(int i=0;i<=wheels;i++)if(!gears[i].IsChildOf(stages[1]))throw new System.InvalidOperationException("Lost wheel");
        if(!press||!boot||!boot.IsChildOf(stages[2])||!press.IsChildOf(stages[2])||boot.childCount!=2)throw new System.InvalidOperationException("Invalid toys");
        for(int i=0;i<2;i++)
            if(!cloaks[i].IsChildOf(stages[0])||springs[i].childCount!=2||!springs[i].IsChildOf(gears[6+5*i]))throw new System.InvalidOperationException("Missing collectible");
        foreach(var q in marks)if(!q.IsChildOf(stages[2]))throw new System.InvalidOperationException("Missing lock-on");
        if(!handbell.IsChildOf(stages[0])||!crown.IsChildOf(stages[2])||!gate.IsChildOf(stages[2])||!ray.IsChildOf(stages[2])||!seal.IsChildOf(gate))throw new System.InvalidOperationException("Invalid mechanism parent");
    }
}
}
#endif
