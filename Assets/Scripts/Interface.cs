using UnityEngine;
using static Twilight.Studio;
using static UnityEngine.Mathf;
namespace Twilight {
public partial class TwilightGame {
    float Unit,Width,Top;
    float Half=>Width*.5f;
    // 以 1920×1080 为设计尺寸。绘制和点击使用同一缩放比例，鼠标坐标还要翻转 Y 轴。
    void Layout(){
        int w=Screen.width,h=Screen.height;
        Unit=Min(h/1080f,w/1920f);Width=w/Unit;Top=(h/Unit-1080)*.5f;
    }
    Vector2 Pointer=>ScreenPoint(Input.mousePosition);
    Vector2 ScreenPoint(Vector3 p)=>new Vector2(p.x/Unit,(Screen.height-p.y)/Unit-Top);
    float Size(float small,float normal,float large)=>uiSize==0?small:uiSize==2?large:normal;
    Rect PauseChip=>CenterRect(Width-196,102,200,92);
    Rect RetryChip=>CenterRect(Width-212,977,232,88);
    static Rect CenterRect(float x,float y,float w,float h)=>new Rect(x-w*.5f,y-h*.5f,w,h);
    float Left=>Width*.224f;
    Rect Row(int i){
        switch(mode){
            case Mode.Title:return CenterRect(Left,(rows==5?440:444)+i*(rows==5?108:124),576,rows==5?96:104);
            case Mode.Pause:return CenterRect(Half,365+119*i,494,96);
            case Mode.Guide:return CenterRect(Half,871,480,96);
            case Mode.Settings:return CenterRect(Half,235+i*101,730,83);
            case Mode.Down:return CenterRect(Half+(i*2-1)*200,923,366,84);
            default:return CenterRect(Half+(i*2-1)*210,776,380,88);
        }
    }
    struct Letter {
        public Rect uv;
        public float width,height,advance,dy;
    }
    readonly System.Collections.Generic.Dictionary<int,Letter> alphabet=new System.Collections.Generic.Dictionary<int,Letter>();
    Texture2D texture;
    readonly Color cream=Dye("FFF8E7"),lip=Dye("E3D3AE"),navy=Dye("1F2A5C"),mint=Dye("3DD6A8"),yellow=Dye("FFC93C"),red=Dye("FF5A5F"),carrot=Dye("FF8A3D");
    Color Ink=>contrast?new Color(.027f,.036f,.143f):navy;
    Color Paper=>contrast?Color.white:cream;
    float opacity=1;
    static Color Alpha(Color c,float a){c.a=a;return c;}
    Color Tint(Color c){c.a*=opacity;return c;}
    // 同时载入离线烘焙的字图、图标和字间距，避免依赖展示电脑上安装的字体。
    void LoadType(){
        var blob=Resources.Load<TextAsset>("Type");
        using(var z=new System.IO.Compression.GZipStream(new System.IO.MemoryStream(blob.bytes),System.IO.Compression.CompressionMode.Decompress))
        using(var r=new System.IO.BinaryReader(z)){
            int w=r.ReadInt32(),h=r.ReadInt32(),count=r.ReadInt32();
            for(int i=0;i<count;i++){
                int id=r.ReadInt32();
                float x=r.ReadInt32(),y=r.ReadInt32(),a=r.ReadInt32(),b=r.ReadInt32(),size=r.ReadInt32();
                alphabet.Add(id,new Letter{uv=new Rect(x/w,1-(y+b)/h,a/w,b/h),width=a/size,height=b/size,advance=r.ReadSingle(),dy=r.ReadSingle()});
            }
            texture=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            texture.LoadRawTextureData(r.ReadBytes(w*h*4));texture.Apply(false,true);
        }
        Resources.UnloadAsset(blob);
    }
    Letter Glyph(char c,int face){
        if(c==' '||c=='　')return new Letter{advance=c==' '?.34f:.8f};
        if(face!=0&&alphabet.TryGetValue(face*65536+c,out var l))return l;
        return alphabet.TryGetValue(c,out var plain)?plain:alphabet['?'];
    }
    void Rotate(float degrees,Vector2 pivot){
        GUI.matrix*=Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,degrees),Vector3.one)*Matrix4x4.Translate(-pivot);
    }
    void Mark(int id,float x,float y,float size,Color c,float angle=0,float stretch=1){
        var old=GUI.matrix;
        if(angle!=0)Rotate(angle,new Vector2(x,y));
        GUI.color=Tint(c);
        GUI.DrawTextureWithTexCoords(CenterRect(x,y,size*stretch,size),texture,alphabet[300000+id].uv);
        GUI.color=Color.white;
        if(angle!=0)GUI.matrix=old;
    }
    // 先测量文字宽度，再居中绘制。两次遍历共用同一份字形数据，只有超长文本才扩容。
    Letter[] runLetters=new Letter[48];
    void Label(string s,float x,float y,float size,Color c,int face=0,float max=0){
        float len=0;
        if(s.Length>runLetters.Length)System.Array.Resize(ref runLetters,s.Length);
        for(int i=0;i<s.Length;i++){
            var glyph=Glyph(s[i],face);
            runLetters[i]=glyph;len+=glyph.advance;
        }
        if(max>0&&len*size>max)size=max/len;
        float start=x-len*size*.5f;
        GUI.color=Tint(c);
        for(int i=0;i<s.Length;i++){
            var l=runLetters[i];
            if(l.width>0)GUI.DrawTextureWithTexCoords(CenterRect(start+.5f*l.advance*size,y+l.dy*size,l.width*size,l.height*size),texture,l.uv);
            start+=l.advance*size;
        }
        GUI.color=Color.white;
    }
    void Fill(Rect r,Color c,float radius=0){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(c),0,radius);
    }
    static Rect Grow(Rect r,float d)=>new Rect(r.x-d,r.y-d,r.width+2*d,r.height+2*d);
    static Rect Move(Rect r,float y)=>new Rect(r.x,r.y+y,r.width,r.height);
    void Toy(Rect r,Color c,float radius=32,float depth=6){
        float edge=contrast?6:4;
        Fill(Move(r,5),Alpha(navy,.21f),radius);
        Fill(r,Ink,radius);
        var inset=Grow(r,-edge);
        if(depth>0){
            Fill(inset,c==Paper?lip:Color.Lerp(c,Ink,.22f),radius-edge);
            inset.height-=depth;
        }
        Fill(inset,c,radius-edge);
    }
    void Chip(string word,float x,float y,float w,float h,Color fill,float size=34){
        Toy(CenterRect(x,y,w,h),fill,h*.45f,6);
        Label(word,x,y-4,size,Ink,0,w-24);
    }
    void Star(float x,float y,float size,bool active=true){
        Mark(0,x,y,size*1.16f,Ink);
        Mark(0,x,y,size,active?yellow:lip);
        if(active)Mark(13,x,y,size,Color.white);
    }
    void Gear(float x,float y,float size,float angle=0){
        Mark(1,x,y,size*1.13f,Ink,angle);
        Mark(1,x,y,size,yellow,angle);
        Mark(1,x,y,size*.46f,Ink,angle);
        Fill(CenterRect(x,y,.213f*size,.213f*size),Paper,size);
    }
    float BackOut(float f){
        float t=Clamp01(f)-1;
        return 1+t*t*(2.15f*t+1.15f);
    }
    float Effect(float d)=>reduced?1:BackOut(d);
    void Button(int i,string text,string note=""){
        Rect r=Row(i);
        bool chosen=i==focusRow&&(mode!=Mode.End||timer>=2.2f||resultSkip||reduced);
        float f=chosen&&!reduced?Effect((Time.unscaledTime-focusTime)/.12f):0;
        float press=pressed==i?Step((Time.unscaledTime-pressTime)/.08f):0;
        r=CenterRect(r.center.x,r.center.y+press*4,r.width*(1+.018f*f),r.height);
        if(chosen){
            Fill(Grow(r,6),Ink,30);
            Fill(Grow(r,3),yellow,27);
            Gear(r.xMin-49,r.center.y-2,70,reduced?0:Time.unscaledTime*54);
        }
        Color fill=chosen?yellow:Paper;
        Toy(r,Color.Lerp(fill,Color.black,press*.10f),24,6-press*4);
        float y=r.center.y-3;
        Label(text,r.center.x,y-(note.Length>0?16:0),note.Length>0?39:43,Ink,0,r.width-42);
        if(note.Length>0)Label(note,r.center.x,y+23,28,Ink,0,r.width-32);
    }
    void Scrim(){
        opacity=Clamp01(timer/.15f);
        Fill(new Rect(0,-Top,Width,1080+Top*2),Alpha(navy,.55f));
    }
    void Card(float w,float h){
        Scrim();
        var center=new Vector2(Half,540);
        GUIUtility.ScaleAroundPivot(Vector2.one*(.94f+.06f*Effect(timer/.28f)),center);
        Toy(CenterRect(Half,540,w,h),Paper,50,14);
    }
    string saveLabel="";
    bool CanContinue=>saveLabel.Length!=0;
    void ReadCheckpoint(){
        if(!HasSave){saveLabel="";return;}
        int level=Clamp(PlayerPrefs.GetInt("cw05.trial"),0,2);
        int flag=PlayerPrefs.GetInt("cw05.flag");
        saveLabel=names[level]+" · "+(flag>0&&level!=2?flag+" 号旗":"起点");
    }
    static readonly string[] logo={"发","条","城","大","冒","险"};
    void Title(){
        float x=Left;
        for(int j=0;j<logo.Length;j++){
            float offset=j-2.5f;
            float pos=x+offset*122;
            float y=139+offset*offset*2.25f;
            var old=GUI.matrix;
            Rotate(offset*2.4f,new Vector2(pos,y));
            string ch=logo[j];
            Label(ch,pos,y+10,123,Ink,3);
            Label(ch,pos,y,123,Ink,3);
            Label(ch,pos,y,123,j<3?yellow:Paper,1);
            GUI.matrix=old;
        }
        Chip("兔子飞行员的三道试炼",x,282,515,72,Paper,36);
        for(int i=0;i<rows;i++){
            int id=Item(i);
            Button(i,id==0&&CanContinue?"新游戏":menu[id],id==1?saveLabel:id==0&&CanContinue?"将覆盖当前进度":"");
        }
        Chip("W/S 选择   空格 确认   Esc 返回   V 观看演示",x,981,751,70,Paper,30);
        Chip("v0.7.1 完整版",Width-215,981,242,70,Paper,30);
    }
    void Guide(){
        Card(878,852);
        Label("操作说明",Half,211,93,Ink,1);
        for(int j=0;j<keys.Length;j++){
            float y=318+72*j;
            Label(bindings[j],Half-242,y,40,Ink);
            Toy(CenterRect(Half+113,y,414,67),j==2?carrot:Paper,22,5);
            Label(keys[j],Half+113,y-2,34,Ink,0,380);
        }
        Star(Half-265,734,49);
        Label("吃到星星，冲刺立刻充能！",Half+27,734,36,Ink);
        Label("拾取时自动穿戴，用完恢复原装",Half,791,32,Ink);
        Button(0,"返回");
    }
    static readonly string[] keys={"W A S D · 按 Ctrl 慢走","空格","Shift（冷却 1.7 秒）","E  发动已穿戴的道具","R","Esc"};
    static readonly string[] bindings={"移动","跳跃","冲刺","装备","重试","暂停"};
    void Options(){
        Card(926,982);
        Label("设置",Half,127,90,Ink,1);
        for(int i=0;i<7;i++){
            var r=Row(i);
            float y=r.center.y-2;
            bool on=i==3?reduced:i==4?contrast:i==5?rumble:lean;
            string v=i==0?musicLevel+" / 10":i==1?effectLevel+" / 10":i==2?sizes[uiSize]:on?"开":"关";
            Toy(r,i==focusRow?yellow:Paper,24,6);
            Label(options[i],Half-94,y,36,Ink);
            Label(v,Half+179,y,36,Ink);
            Label("<",Half-304,y,41,Ink);Label(">",Half+304,y,41,Ink);
        }
        Button(7,"返回");
    }
    void Pause(){
        Card(749,793);
        Label("暂停",Half,238,92,Ink,1);
        for(int i=0;i<5;i++)Button(i,paused[i],i==1?"回到本关起点":"");
    }
    bool LaunchCue=>mode==Mode.Journey&&starting&&roundTime<.8f;
    Rect StatusSlot=>CenterRect(Half,108,504,120);
    void Signal(){
        if(Cloaked){
            Toy(StatusSlot,mint,58);
            Mark(2,Half-169,106,85,Ink);
            Label(abilityLeft<=1?"即将现身！":"隐身中，快跑！",Half+44,103,Size(38,44,48),Ink,0,337);
            return;
        }
        bool stop=signal==2,warn=signal==1;
        if(warn||stop){
            float t=window-bellTime;
            Color c=stop?red:yellow;
            float thick=stop||reduced?9:8+6*Sin(PI*Clamp01(t/.669f));
            for(int k=0;k<2;k++){
                float y=k==0?-Top:1080+Top-thick;
                float x=k==0?0:Width-thick;
                if(stop){
                    Fill(new Rect(0,y,Width,thick),c);
                    Fill(new Rect(x,-Top,thick,1080+2*Top),c);
                }else{
                    for(float i=0;i<Width;i+=85)Fill(new Rect(i,y,55,thick),c);
                    for(float j=-Top;j<1080+Top;j+=85)Fill(new Rect(x,j,thick,55),c);
                }
            }
        }
        if(stop){
            Mark(12,Half,108,147,Ink,0,3.83f);
            Mark(12,Half,108,135,red,0,4.00f);
            Mark(5,Half-166,106,80,Ink);
            Label("停住不动",Half-25,105,Size(45,51,55),Ink,1,222);
            bool still=velocity.sqrMagnitude<.08f;
            Fill(CenterRect(Half+145,105,90,79),Paper,22);
            Mark(still?7:8,Half+145,88,48,Ink);
            Label(still?"稳住":"动了",Half+145,124,28,Ink);
        }else if(warn){
            Toy(StatusSlot,yellow,30);
            Mark(20+Clamp(CeilToInt(50*bellTime/window),0,50),Half-150,105,92,Ink);
            Mark(6,Half-150,105,75,Ink);
            Label("松开方向键",Half+52,104,Size(48,54,59),Ink,0,314);
        }else{
            Toy(StatusSlot,mint,60);
            Mark(2,Half-123+(reduced?0:9*Sin(clock*5)),106,99,Ink);
            Label(LaunchCue?"出发！":"走！",Half+64,103,72,Ink,1);
        }
    }
    // 平台号和星星数只有有限种取值，预先生成文字，绘制时直接按序号读取。
    static string[] Labels(int count,System.Func<int,string> format){
        var labels=new string[count];
        for(int i=0;i<count;i++)labels[i]=format(i);
        return labels;
    }
    static readonly string[] wheelText=Labels(wheels+1,i=>"平台  "+i+" / "+wheels);
    static readonly string[] starText=Labels(10,i=>i+"/9");
    void GearStatus(){
        if(LaunchCue){Chip("出发！",Half,108,504,120,mint,63);return;}
        Toy(StatusSlot,Paper,45);
        Label(wheelText[onGear],Half,86,Size(37,43,48),Ink);
        Fill(CenterRect(Half,132,394,5),lip,2);
        if(onGear>0)Fill(new Rect(Half-196,129,24.5f*onGear,6),Ink,2);
        for(int i=0;i<=wheels;i++){
            float x=Half-196+24.5f*i;
            Color fill=i==onGear?yellow:i<onGear?mint:Spring(i)?carrot:lip;
            if(i==5||i==10){
                Fill(CenterRect(x,127,20,37),Paper,5);
                Mark(16,x+2,125,39,Ink);Mark(16,x+3,125,29,i<=onGear?mint:carrot);
            }else{
                float d=i==onGear?23:15;
                Fill(CenterRect(x,132,d,d),Ink,d);
                Fill(CenterRect(x,132,d-6,d-6),fill,d);
            }
        }
    }
    void BoardStatus(){
        if(unlocked){
            Toy(StatusSlot,carrying?mint:yellow,49);
            Mark(carrying?15:10,Half-152,104,92,Ink);
            Label(carrying?"穿过拱门":"拿王冠",Half+52,104,Size(48,55,61),Ink);
            return;
        }
        Chip(survival>=combineAt?"末波   激光与摆锤":FinalAct?"第三波   旋转激光":survival>=secondAct?"第二波   发条摆锤":"第一波   跳过激光",299,209,391,67,FinalAct?yellow:Paper,32);
        if(Aiming)Chip("快离开红心  "+Max(0,strikeAt-survival).ToString("F1"),300,294,390,68,red,33);
        bool final=hold-survival<=5;
        if(final)Fill(Grow(StatusSlot,5),red,51);
        Toy(StatusSlot,Paper,46);
        if(!final){
            Mark(9,Half-184,104,60,Ink);
            Label(LaunchCue?"出发！":"坚持",Half-100,105,Size(32,36,41),Ink);
        }
        float x=Half+(final?-19:68);
        Label(Max(0,hold-survival).ToString("F1",System.Globalization.CultureInfo.InvariantCulture),x,103,
              final?Size(73,82,92):Size(61,71,80),Ink,2,202);
        Label("秒",x+(final?118:119),106,Size(32,36,40),Ink);
    }
    static readonly string[] itemLabels={"隐身斗篷  ·  隐身","弹簧靴  ·  飞跃","飞行靴  ·  起飞"};
    void EquipmentHud(){
        if(gear==GearState.Worn){
            Toy(CenterRect(297,713,396,104),mint,41);
            Toy(CenterRect(161,711,77,70),Paper,18,4);
            Label("E",161,708,43,Ink);
            Label(itemLabels[stage],339,710,34,Ink,0,259);
        }else if (abilityLeft > 0){
            // 弹簧靴只飞 1.18 秒，最后 0.35 秒提醒落地。另两种装备提前 1 秒提醒。
            float t = abilityLeft;
            bool warn = t <= (stage == 1 ? .35f : 1f);
            string action=stage==0?(warn?"即将现身":"隐身中"):
                stage==1?(warn?"即将落地":"飞跃中"):(warn?"找整块木板降落":"飞行中");
            Chip(action+"  "+(Ceil(t*10)*.1f).ToString("F1")+" 秒",305,700,412,75,warn?yellow:mint,33);
            Fill(CenterRect(305,763,371,17),Ink,8);
            Fill(new Rect(125,759,360*t/AbilityDuration,8),warn?yellow:mint,4);
        }else if(stage==1&&CanGrabSpring)Chip("靠近弹簧靴",277,711,339,70,Paper,32);
        else if(stage==2&&!unlocked){
            if(wingGuard>0)Chip("落地保护",295,703,287,75,mint,34);
            else if(bootCell>=0)Chip("捡取飞行靴",276,711,339,70,Paper,32);
        }
    }
    void Hud(){
        CourseCues();
        if(stage==0){if(mode!=Mode.Ready)Signal();}
        else if(stage==1)GearStatus();
        else BoardStatus();
        EquipmentHud();
        Toy(CenterRect(314,105,436,96),Paper,45);
        Label(trialLabel,314,101,Size(30,36,40),Ink,0,408);
        Toy(CenterRect(Width-440,102,242,92),Paper,44);
        Star(Width-505,98,62);
        Label(starText[starsWon],Width-407,98,Size(44,51,56),Ink,2);
        Toy(PauseChip,Paper,44);
        Mark(3,Width-257,98,46,Ink);Label("Esc 暂停",Width-176,98,Size(28,32,35),Ink,0,147);
        Toy(RetryChip,Paper,44);
        Mark(4,Width-275,974,57,Ink);Label("R 重试",Width-182,974,Size(30,35,40),Ink);
        float cx=165,cy=952;
        Toy(CenterRect(306,cy,380,106),Paper,46,8);
        float d=Size(126,136,146);
        bool charged=recharge<=0;
        Toy(CenterRect(cx,cy,d,d),charged?reduced?mint:carrot:Paper,d/2,6);
        Mark(20+Clamp(RoundToInt(50*(1-recharge/1.7f)),0,50),cx,cy-3,d*.96f,Ink);
        Mark(reduced&&charged?7:2,cx,cy-3,d*.68f,Ink);
        if(!reduced&&readyPop>0){
            float f=readyPop/.4f;
            Mark(14,cx,cy-2,d*(1.52f-.31f*f),Alpha(mint,f*.76f));
        }
        Label(charged?"冲刺 就绪":"冲刺 "+recharge.ToString("F1")+" 秒",358,cy-19,Size(28,34,40),Ink,0,248);
        Label("Shift",358,cy+22,Size(28,28,32),Ink);
        if(refill>0)Chip("冲刺回满",210,835,226,61,yellow,32);
        else if(dashTip>0)Chip("吃星星，冲刺立刻回满",294,835,421,61,Paper,32);
        if(mode==Mode.Ready){
            float t=Clamp01(timer/.9f);
            Fill(new Rect(0,-Top,Width,1080+2*Top),Alpha(navy,.36f*Clamp01(1-t*3)));
            Toy(CenterRect(Half,954,288,96),yellow,44);
            Mark(20+FloorToInt(t*50),Half-88,951,77,Ink);
            Label("准备",Half+36,949,43,Ink);
        }else if(noticeLife>0||demo){
            // 演示标记避开角色双脚和落点光圈，自动演示时也能看到落脚位置。
            bool message=noticeLife>0;
            float x=stage==1?314:Half;
            float y=stage==1?214:message?954:990;
            if(message)Chip(notice,x,y,Min(554,notice.Length*34+69),74,Paper,32);
            else Chip("演示中   Esc 返回",x,y,315,61,Paper,28);
        }
    }
    void Down(){
        if(timer<.5f){
            if(Project(position+V(0,.85f,0),out var on))for(int i=0;i<3;i++){
                float ang=(reduced?0:timer*7)+i*2*PI/3;
                Star(on.x+70*Cos(ang),on.y+19*Sin(ang),42);
            }
            return;
        }
        float f=Effect((timer-.5f)/.3f);
        if(reduced)opacity=Clamp01((timer-.5f)/.15f);
        GUI.matrix*=Matrix4x4.Translate(V(0,413*(1-f),0));
        bool hint=levelFalls>=3;
        var (reason,action)=cause switch{
            "动了！猫头鹰看到你了"=>("被猫头鹰发现了",hint?"铃一响就松手，看到「走」再跑":"铃响就松开方向键"),
            "碰到围栏啦，走薄荷绿缺口"=>("撞到围栏了",hint?"提前换道，对准薄荷绿缺口":"从箭头之间穿过去"),
            "木板塌了"=>(cause,hint?"木板变黄就换格，别等裂开":"看见裂纹马上离开"),
            "被摆锤砸到了"=>(cause,"红心锁定后就离开，黄格也会塌"),
            "被旋转激光扫到了"=>(cause,"远离场心，迎着旋转激光跳"),
            "被光束扫到了"=>(cause,hint?"迎着激光冲刺，或等它靠近再跳":"激光快到脚边时跳起"),
            _=>("踩空啦",stage==2?"留在棋盘上，避开裂纹":hint?"靠近前沿再跳，空中可冲刺":"到边缘起跳，看蓝圈")
        };
        Toy(CenterRect(Half,841,922,352),Paper,38,10);
        Chip("哎呀！",Half,669,217,65,red,38);
        Label(reason,Half,756,54,Ink);
        Label((hint?"小提示：":"")+action,Half,827,37,Ink,0,828);
        Button(0,"重试 (R)",Checkpoint);
        Button(1,"返回标题 (Esc)");
    }
    string Checkpoint=>mark>0&&stage<2?"从 "+mark+" 号旗出发":"";
    string Duration(float sec)=>FloorToInt(sec/60).ToString("00")+":"+(FloorToInt(sec)%60).ToString("00")+"."+FloorToInt(Repeat(sec,1)*10);
    string BadgeTarget(){
        if(starsWon<6)return "再收 "+(6-starsWon)+" 颗星，点亮第二枚徽章";
        if(starsWon==9&&deaths<=2)return "九星集齐，三枚徽章全部点亮！";
        if(starsWon==9)return "星星已满，下次把重试控制在 2 次内";
        return "下次集齐 9 颗星，重试不超过 2 次";
    }
    void Result(){
        Card(960,656);
        float t=resultSkip||reduced?3:timer;
        Label("通关啦！",Half,270,70,Ink,1);
        int badges=starsWon==9&&deaths<=2?3:starsWon>=6?2:1;
        for(int j=0;j<3;j++){
            float x=Half+(j-1)*146;
            Mark(1,x,382,110,lip);
            if(j<badges&&t>1.5f+j*.16f)Gear(x,382,107*Effect((t-1.5f-j*.16f)/.18f));
        }
        float alpha=opacity;
        opacity*=Clamp01((t-2)/.2f);
        Label(BadgeTarget(),Half,476,35,Ink,0,827);
        opacity=alpha;
        int shown=Min(starsWon,Max(0,FloorToInt((t-.9f)/.06f)));
        Label("星星  "+shown+"/9",Half-278,552,39,Ink);
        for(int j=0;j<9;j++){
            float p=Step((t-.96f-.06f*j)/.17f);
            Star(Half-111+j*57,552,52*(1+(reduced?0:.24f*Sin(p*PI))),j<shown);
        }
        float k=Step((t-.3f)/.6f);
        for(int j=-1;j<=1;j++){
            float x=Half+j*272;
            Fill(CenterRect(x,654,251,95),Alpha(lip,.47f),23);
            Label(j<0?"用时":j>0?"重试":personal?"最佳 · 新纪录":"最佳",x,632,29,Ink);
            if(j==1)Label(RoundToInt(k*deaths)+" 次",x,676,39,Ink);
            else Label(Duration(j<0?gameTime*k:record>0?record:gameTime),x,676,43,Ink,2,232);
        }
        Button(0,"再来一次");Button(1,"回到标题");
    }
    void Iris(float f){
        float edge=Max(1,Sqrt(Width*Width+1080*1080)*1.42f*Step(f));
        if(reduced){Fill(new Rect(0,-Top,Width,1080+2*Top),Alpha(navy,Clamp01(1-3*f)));return;}
        var r=CenterRect(Half,540,edge,edge);
        if(r.x>0){
            Fill(new Rect(0,-Top,r.x+1,1080+2*Top),navy);
            Fill(new Rect(r.xMax-1,-Top,r.x+1,1080+2*Top),navy);
        }
        if(r.y+Top>0){
            Fill(new Rect(r.x,-Top,edge,r.y+Top+1),navy);
            Fill(new Rect(r.x,r.yMax-1,edge,r.y+Top+1),navy);
        }
        Mark(80,Half,540,edge,navy);
    }
    void OnGUI(){
        // 输入由 Controls 处理。这里只在重绘事件画一次，避免同一帧重复排版。
        if(Event.current.type!=EventType.Repaint)return;
        Matrix4x4 old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(V(0,Top*Unit,0),Quaternion.identity,V(Unit,Unit,1));
        opacity=1;
        if(reel)Chip(motionName,209,109,209,86,yellow,43);
        else switch(mode){
            case Mode.Title:Title();break;
            case Mode.Guide:Guide();break;
            case Mode.Settings:Options();break;
            case Mode.Pause:Pause();break;
            case Mode.Ready:
            case Mode.Journey:Hud();break;
            case Mode.Brief:Intro();break;
            case Mode.Down:Down();break;
            case Mode.Clear:Chip(stage<2?"试炼成功！":"王冠到手！",Half,237,442,124,mint,61);break;
            case Mode.End:Result();break;
        }
        opacity=1;
        if(monitor)Chip(fps+" FPS",Width-213,233,186,60,Paper,30);
        if(mode==Mode.Clear&&timer>1.5f)Iris((1.95f-timer)/.45f);
        if((mode==Mode.Brief||mode==Mode.End)&&timer<.45f)Iris(timer/.45f);
        GUI.matrix=old;
    }
}
}
