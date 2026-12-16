# 发条城大冒险 · 玩法与制作指南

[返回项目首页](README.md)

单人 Windows 完整版 v0.7.1。用 Unity 2022.3.53f1c1 打开解压后的工程，打开 [Dusk](Assets/Dusk.unity) 后按 Play。发行包解压至可写文件夹，保留 Game 全部文件，双击 Game/发条城大冒险.exe。

## 上台讲代码

双击工程根目录的 [代码展示.html](代码展示.html) 即可离线使用。按 F 全屏，左右键翻页，上下键切换同一主题的画面和代码。按 N 显示讲解词，按 Z 放大代码，按 M 打开目录。点「定位源码」可以查看高亮行的上下文，也能输入方法名或行号（例如 #23）查找本文件中的代码。

页面内嵌 v0.7.1 注释版的 20 个 C# 脚本和 Unity 截图，可单独拷到展示电脑。它是这次交付时的快照，后续修改脚本时请以 Assets 内的文件为准。截图包含专门检查穿戴和机关的近景，不同画面的星星数量和时间可能来自不同场次。

| 上台演示 | 直接打开源码 |
| --- | --- |
| 看清预览何时结束、计时何时开始 | [DisplayOptions.cs](Assets/Scripts/DisplayOptions.cs) 的 EnterPlay 和 [TwilightGame.cs](Assets/Scripts/TwilightGame.cs) 的 StepRun |
| 对照兔子捡到斗篷、按 E 和恢复原装的画面 | [ClockworkToys.cs](Assets/Scripts/ClockworkToys.cs) 的 SetGear、UseGear 和 [Wardrobe.cs](Assets/Scripts/Wardrobe.cs) 的 WearGear |
| 观察弹簧靴如何落在移动中的飞轮上 | [ClockworkToys.cs](Assets/Scripts/ClockworkToys.cs) 的 LaunchSpring 和 [Bridge.cs](Assets/Scripts/Bridge.cs) 的 GearAt |
| 讲飞行靴选点、预警碎板和绘制优化 | [Moonwalk.cs](Assets/Scripts/Moonwalk.cs) 的 DropSite、HammerStep、BoardArt 和 DrawBoard |

## 每关开场自动展示

没有存档时选「开始游戏」。有存档时默认选中「继续游戏」，可先核对关名和旗帜位置。每一关先展示实际路线，左边的立体模型演示这关的机关。随后画面切回兔子，出现「出发！」后进入实玩。每关开场持续 3.3 秒。0.8 秒后可以按空格、回车或单击鼠标立即跳过，跳过用的空格不会让兔子误跳，Esc 返回标题。继续游戏也能看到本关开场，失败按 R 重试会直接回到操作。

预览期间不计游玩时间，不判定碰撞，第三关的 45 秒从实玩开始。主菜单按 V 可看三关连续自动游玩。在设置中开启减少动态效果会使用静态全景。

[TrialPreview.cs](Assets/Scripts/TrialPreview.cs) 负责开场。三张卡分别引用 [Trial1](Assets/Showcase/Trial1.prefab)、[Trial2](Assets/Showcase/Trial2.prefab)、[Trial3](Assets/Showcase/Trial3.prefab)，同一时刻只启用一个模型。画面切回角色时释放预览相机和图像缓冲。卡片与独立展台共用 [StationMotion.cs](Assets/Showcase/StationMotion.cs) 的机关动作。开场猫头鹰用缩短的示范动作配合钟声，实玩预警仍持续 0.669 秒。

## Unity 场景里的完整关卡

用 Unity 打开 [Dusk.unity](Assets/Dusk.unity)，在层级面板展开“游戏关卡”。高桥、飞轮和棋盘与城堡同场，停止播放时也能看。场景底部点“全景”、三个关名或“城堡”切换视角。点“自动漫游”按顺序浏览 31 秒，点“停止”或拖动鼠标即可中断。“还原”会恢复编辑器原来的视野角度和网格显示。鼠标移到场景中按 Shift + 空格可以放大当前面板，再按一次恢复。也可以在菜单“发条城大冒险 → 关卡实景”中切换。

- 钟楼木头人有三列桥面、八道围栏、安全缺口、旗帜、警钟、两件隐身斗篷和猫头鹰。
- 云端飞轮从 00 起点到 16 终点，共 17 座平台，第 5、第 10 座可存档，第 6 和第 11 座放着弹簧靴。
- 王冠大逃脱有 9×9 块木板、旋转激光、长柄摆锤、红色靶心和黄色裂板、飞行靴、王冠和出口。展示时把整组棋盘平移到右侧以免挡住两关终点，王冠、出口和光束同时可见。按 Play 后棋盘回到游玩位置，生存 45 秒后出现王冠，捡起后开启出口。

桥、齿轮、星星、光束和出口直接使用主场景的物体。编辑预览组只展示角色站位和独立木板，运行时使用骨骼角色与分批绘制的地面。移动机关时需同步检查脚本中的碰撞位置、跳跃轨迹和计时。“生成样章场景”会从脚本参数重建场景与合并网格，请先另存手工调整。

## 单独展示机关模型

演示时用菜单“发条城大冒险 / 查看机关模型”或打开 [Mechanisms.unity](Assets/Mechanisms.unity)。不播放也可以展开层级选取模型，在场景视图按 F 聚焦。12 个预制件放在 [Showcase/Prefabs](Assets/Showcase/Prefabs)，原始网格放在 [Showcase/Meshes](Assets/Showcase/Meshes)。

播放展台后，按 1、2、3 进入各关特写，0 返回全景。单独查看时按住鼠标左键拖动旋转，滚轮缩放。空格暂停或恢复机关动作，H 隐藏或显示界面。点底部关名也能切换。

展台里的模型取自游戏网格，围栏与光束根据游戏组件组合。展台用缩小的关卡示意动作和原理，兔子与猫头鹰用展示姿势。只改展台不会改动正式关卡。演示后停播，双击 [Dusk.unity](Assets/Dusk.unity) 返回游戏。游戏构建列表只包含 Dusk。

## 第一次玩

用 W、S 或方向键选择，空格或回车确定，Esc 返回。主菜单按 V 观看游戏内的三关演示，Esc 或回车退出演示。演示不更改存档和纪录。

| 关卡 | 玩法 |
| --- | --- |
| 钟楼木头人 | 在条纹围栏的薄荷绿缺口间跑。平时钟响松开方向键。拿到斗篷就能看见背后的月牙，按 E 后兔子变成半透明。3 秒内可以在红灯时跑动，隐身时仍要走缺口。只披着斗篷时仍须停步。猫头鹰正面朝向你时，红色六边形和手掌都表示停。第一关只跑动和冲刺。开场光圈标出远处真正的看守，双箭头指向下一处安全缺口。 |
| 云端飞轮 | 从齿轮前沿起跳，空中调整方向。蓝圈估算当前速度下的落点，红色虚线叉表示尚未找到安全落点。顶部是平台编号，起点为 0，终点为 16。第 5、第 10 座有旗帜，可从那里重试。到 6 和 11 号中心换上弹簧靴。在平台上按 E 向前飞跃，落地换回原鞋。最远前进两座，在旗帜或终点会提前落下。空格始终普通跳，空中按 E 不消耗。 |
| 王冠大逃脱 | 不断换格，避开出现裂纹的地板。红色激光靠近脚边时用空格跳过，或迎着激光冲刺。看到红色靶心就离开，邻近的黄格随后会塌。拾取飞行靴后按 E 起飞。撑过 45 秒，拿王冠，再过拱门。 |

### 王冠大逃脱的节奏

| 生存计时 | 玩法 |
| --- | --- |
| 0 至约 10 秒 | 纵横两道激光，熟悉跳跃与木板裂纹。 |
| 约 10 至 22 秒 | 摆锤分四次落下，每次预警约 1.48 秒。砸中红色靶心后，周围黄格再撑 0.29 秒。每次最多碎 5 格，飞行时也要躲开锤头。 |
| 22 至约 32 秒 | 激光绕场心转动并逐渐加速。确认移动方向，迎着激光跳。 |
| 约 32 至 45 秒 | 激光继续转动，四次摆锤再加入。计时结束后危险停止，棋盘复原。 |

第 9 秒左右开始在前方寻找能走到的完整木板。飞行靴会主动避开危险格和星星。错过后会换位置再试，临近结束时停止刷新。

三关共用同一种操作，接触道具立即穿戴，一次只能装备一件。斗篷和飞行靴在最后 1 秒显示黄色倒计时并响两声，效果结束或重试时还原装束。

飞行靴带有白色羽翼，按 **E** 起飞，WASD 操作，持续 4 秒。蓝圈标出脚下位置，红叉提醒避开即将塌落的板子。飞行能越过缺口和激光，无法躲避锤头。星星只给冲刺回充。每次挑战最多起飞两次，第二双最早约第 30 秒出现。背包已满、正在飞行时均不刷新。重试会清空背包。

- WASD 移动，左 Ctrl 放慢，空格跳，方向加 Shift 冲刺。冲刺冷却 1.7 秒，收星立即充能。
- R 从本关最近的旗帜重试。Esc 暂停，可选重开本关。第三关重试会重置木板和生存计时。恢复游戏前有 0.9 秒倒数。
- 每关 3 颗星。通关获得 1 枚齿轮徽章。6 颗星升至 2 枚。全收集且重试不超过 2 次获得 3 枚。关卡失败和主动重试均计数。计时只计算实际操作，包括失败的尝试。
- v0.7.1 沿用 v0.5 至 v0.7 的进度、最佳用时和设置。游戏在进关、抵达旗帜、暂停和失败时保存。选“继续游戏”恢复本关旗帜、已保存的星数和时间。选“新游戏”开启新一局并替换旧进度。通关清除本局存档，保留最佳用时。
- H 打开帮助，P 显示帧率。在设置中用 A/D、左右方向键或点箭头调整音量、提示大小和效果。卡顿时先开精简画质。手柄震动使用 Windows XInput 的第一个手柄。菜单和操作按键以键盘为主。

## 编辑

[城堡](Assets/Art/Pass.aerie) 来自原有的《出拱见塔》场景。建筑按十二组、远近两级网格导入。保留 [初次导出](Assets/Art/Valley.aerie) 供回溯。城堡是关卡舞台，游玩区域为桥、齿轮和棋盘。

[角色和道具](SourceArt/Atelier.blend) 使用 Blender 5.3.1 制作。Portrait 和 Workshop 是角色与道具相机。选择 Pip Rig 或 Tock Rig，在动作编辑器切换同名前缀的动作，例如 Pip_Run。兔子有 19 根骨骼，猫头鹰有 6 根。用实体材质色，无外部贴图依赖。调整时保留骨骼名、动作名、网格所属层级及顶点组。帧范围在 [atelier.py](Tools/atelier.py) 的 moves 和 owl_moves 中定义，末帧含循环端点。

在工程根目录执行下面命令，可从已编辑的模型重新导出 [运行时数据](Assets/Resources/Atelier.bytes) 和 [网格统计](SourceArt/mesh-counts.json)。不传 --publish 将重新建模并覆盖源文件，手改模型前请另存。

```powershell
blender -b SourceArt/Atelier.blend --python-exit-code 1 -P Tools/atelier.py -- --publish
```

[独立装备文件](SourceArt/TravelGear.blend) 包含斗篷和两双靴子，修改时保留五个根节点和各自的挂点。运行以下命令后打开 Dusk，点「发条城大冒险 / 更新斗篷和靴子模型」。关卡里的拾取物和 [穿戴模型](Assets/Scripts/Wardrobe.cs) 共享同一组网格，挂点为 Spine、FootL、FootR。原鞋和围巾飘带按装备切换，隐身时使用 [半透明材质](Assets/Resources/MoonGhost.shader)。

```powershell
blender -b SourceArt/TravelGear.blend --python-exit-code 1 -P Tools/wardrobe.py -- --publish
```

[Figure.cs](Assets/Scripts/Figure.cs) 读取双骨骼权重和烘焙关键帧，每个角色各用一个蒙皮渲染器。脚步按移动距离驱动。桥面、栏杆和路线各自合批，齿轮用圆形落脚区，81 块地板按四种状态分组绘制。修改 [Bridge.cs](Assets/Scripts/Bridge.cs) 可改路线和停走节奏，[Moonwalk.cs](Assets/Scripts/Moonwalk.cs) 管理木板、激光、摆锤、道具刷新、飞行、计时和王冠。道具和弹簧逻辑见 [ClockworkToys.cs](Assets/Scripts/ClockworkToys.cs)。[ToyModels.cs](Assets/Scripts/ToyModels.cs) 在编辑器内生成并合并彩色网格，成品放在 Assets/Courses。

[Interface.cs](Assets/Scripts/Interface.cs) 以 1920×1080 为参考绘制菜单和 HUD。为方便离线开箱，工程使用 Unity IMGUI 与按需烘焙的静态字图。新增文案时可执行 `python Tools/typecase.py <字体目录> <NotoSansSC-VF.ttf路径>`，依赖 Pillow 和 NumPy。标题使用[站酷快乐体](https://github.com/google/fonts/tree/main/ofl/zcoolkuaile)，正文使用 [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc)，数字使用 [Baloo 2](https://github.com/google/fonts/tree/main/ofl/baloo2)。将标题和数字的原始字体分别命名为 zcoolkuaile-ZCOOLKuaiLe-Regular.ttf、baloo2-Baloo2wght.ttf。字体许可见 [Fonts](SourceArt/Fonts)。音乐与音效由 [chimes.py](Tools/chimes.py) 合成。

## 构建与检查

菜单“发条城大冒险 / 打包 Windows”构建游戏。“单独打包机关展台”生成独立的机关演示程序，正式游戏会在每关开头自动展示对应机关。“生成样章场景”会重建 Dusk，请先保存自定义场景副本。

- 发条城大冒险.exe -walk <空目录> -show -keys 自动按八方向输入通关，并间隔保存画面。加 -standard 走不发动隐身、弹簧和飞行的普通路线。加 -trial 测试被看见、踩空、木板塌落和光束失误。加 -bench 测无帧率上限时的帧耗时。
- 加 -film 逐帧保存。另用 -show -reel -film 可录动作展示。执行 `python Tools/preview.py <帧目录> <输出目录>` 合成视频，依赖 NumPy 和 imageio-ffmpeg。影片声音由同一套音乐和游戏事件重新混合。
