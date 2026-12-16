using UnityEngine;
namespace Twilight {
public static class CourseViews {
    // 编辑器展示时错开棋盘和高桥。开场相机要扣除这个偏移，才能对准实玩区域。
    public static readonly Vector3 BoardOffset=new Vector3(12.32f,0,-7.84f);
    public struct Shot {
        public Vector3 from,aim;
        public Shot(float x,float y,float z,float u,float v,float w){
            from=new Vector3(x,y,z);aim=new Vector3(u,v,w);
        }
        public Quaternion Rotation=>Quaternion.LookRotation(aim-from,Vector3.up);
        public float Distance=>Vector3.Distance(from,aim);
    }
    // 前五个机位依次为全景、第一至第三关、城堡。后三个机位用于近距离漫游。
    public static readonly Shot[] Angles={
        new Shot(38,34,-81, -3,3,-31),
        new Shot(-2.3f,7.5f,-69.7f, -3.25f,1,-50.5f),
        new Shot(7.8f,9.2f,-62.5f, 2.45f,1.9f,-43.5f),
        new Shot(12.2f,15.8f,-28.9f, 11,4.25f,-18.5f),
        new Shot(15,15,-28, 0,8.2f,5),
        new Shot(-2,3.15f,-14.2f,-2.68f,2.65f,-7.4f),
        new Shot(5.7f,8.4f,-23.4f, 2.5f,3.7f,-14.2f),
        new Shot(9.7f,7.3f,-22.4f,10.96f,4.96f,-15.2f)
    };
}
}
