# 发条城大冒险 · Clockwork Castle Adventure

**Windows x64 · 单人 3D 平台闯关 · 简体中文 · v0.7.1**

钟声一响，猫头鹰就要回头。你可以停在桥上等它转身，也可以披上斗篷，趁这三秒冲过下一道围栏。带着兔子飞行员穿过高桥、跳上飞轮、逃离坍塌的棋盘，最后戴着王冠跑出城堡。

**[下载 Windows 游戏](https://github.com/love00wisjbs/clockwork-castle-adventure/releases/download/v0.7.1/Clockwork-Castle-Windows-x64-v0.7.1.zip)** · [下载 Unity 工程与完整 Blender 模型](https://github.com/love00wisjbs/clockwork-castle-adventure/releases/download/v0.7.1/Clockwork-Castle-Unity-v0.7.1.zip) · [发布说明与校验值](https://github.com/love00wisjbs/clockwork-castle-adventure/releases/tag/v0.7.1)

解压 Windows 游戏包，打开 `Game/发条城大冒险.exe`。标题页按 **V** 看三关演示，按 **Esc** 退出演示，再选「开始游戏」或「继续游戏」。

[运行工程](#运行工程) · [操作](#操作) · [代码导览](#代码导览) · [玩法与制作指南](GUIDE.md) · [版本与测试](#版本与测试)

![发条城大冒险主菜单，兔子飞行员和发条猫头鹰站在城堡前](docs/images/title.jpg)

## 三关，三件装备

| 钟楼木头人 | 云端飞轮 | 王冠大逃脱 |
| :--- | :--- | :--- |
| ![猫头鹰回头，玩家在围栏前停步](docs/images/owl.jpg) | ![旋转平台和下一座存档旗](docs/images/flywheel.jpg) | ![旋转激光和摆锤同时出现](docs/images/crown.jpg) |
| 听钟松开方向键，穿过八道围栏的绿色缺口。第一关不能跳。 | 从 0 号平台出发，在 5、10 号旗存档，跳到 16 号终点。 | 在 9×9 棋盘上坚持 **45 秒**。跳过激光、躲开落锤，拿到王冠后穿门。 |
| ![月牙斗篷](docs/images/cloak.jpg) | ![弹簧靴](docs/images/spring-boots.jpg) | ![飞行靴](docs/images/wing-boots.jpg) |
| **隐身斗篷**让兔子半透明，3 秒内可以躲过猫头鹰的视线。围栏仍会挡路。 | **弹簧靴**出现在 6、11 号平台。站稳发动，最多前进两座平台，遇到旗帜或终点会提前落下。 | **飞行靴**可飞 4 秒，能越过缺口和激光，但仍要躲开摆锤。每次挑战最多起飞两次。 |

**捡到就穿，按 E 才发动。** 一次只能携带一件。装备会跟随角色骨骼运动，技能结束、失败或重试时恢复原装。斗篷和飞行靴剩下最后一秒会有视觉和声音提示。

每关有三颗星，拾取立即恢复冲刺。通关可得一枚齿轮徽章，收集六颗星可得两枚。九星全收集且重试不超过两次，获得三枚。

## 运行工程

使用 **Unity 2022.3.53f1c1**，版本记录见 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)。工程已包含可运行的城堡、角色动作、装备、字图和音频，无需先安装 Blender 或 Python。

```bash
git lfs install
git clone https://github.com/love00wisjbs/clockwork-castle-adventure.git
cd clockwork-castle-adventure
git lfs pull
```

1. 在 Unity Hub 中添加包含 `Assets`、`Packages`、`ProjectSettings` 的仓库根目录。
2. 打开 [Assets/Dusk.unity](Assets/Dusk.unity)，按 **Play**。首次运行选「开始游戏」。想先看三关流程，在标题页按 **V**。
3. 要构建 Windows 版，安装对应版本的 Windows 构建支持，选择「发条城大冒险 → 打包 Windows」。保留 `Builds` 下的配套文件，再运行 `发条城大冒险.exe`。

只有 [SourceArt](SourceArt) 中的两个 Blender 源文件使用 Git LFS。如果下载的源码 ZIP 里出现很小的指针文件，请用上面的命令获取可编辑模型。Unity 运行时直接读取工程内的网格和动作数据。

## 操作

| 按键 | 功能 |
| --- | --- |
| W A S D / 方向键 | 移动，按住左 Ctrl 慢走 |
| 空格 | 跳跃，菜单中确认，开场 0.8 秒后可跳过 |
| 方向键或 WASD + Shift | 冲刺，冷却 1.7 秒 |
| E | 发动当前装备 |
| R | 从本关最近的旗帜或起点重试 |
| Esc / H | 暂停或返回 / 查看操作说明 |
| V / P | 标题页启动自动演示 / 切换帧率显示 |

游戏按关卡和旗帜保存进度。自动演示使用同一套操作判定，退出演示不会覆盖玩家存档。设置中可切换精简画质、减少动态效果、高对比度模式和界面大小。

<details>
<summary><b>在 Unity 里查看完整城堡、三关和独立机关</b></summary>

打开主场景，退出播放模式，在层级中展开「游戏关卡」。场景底部可以切换城堡和三关机位，或观看 31 秒自动漫游。游戏开场先显示实际路线和本关动态机关，再把镜头交回玩家。预览不占用第三关的生存时间。

![第三关开场，左侧是机关模型，右侧是棋盘实景](docs/images/trial-preview.jpg)

单独研究模型可打开 [Mechanisms.unity](Assets/Mechanisms.unity)。播放后按 1、2、3 切换展台，按 0 返回全景，空格定格。鼠标左键拖动旋转，滚轮缩放。

</details>

## 代码导览

将 [代码展示.html](代码展示.html) 下载到本地并用浏览器打开。这个独立页面包含 **10 个主题、30 段代码、28 张实机截图**及全部 20 个 C# 脚本。按 **F** 全屏，左右键翻页，上下键换片段，**Z** 放大代码，**N** 显示讲解词。页面保存的是本版源码快照。

![展示页把斗篷穿戴效果与 SetGear 的计时逻辑放在一起](docs/images/code-tour.png)

| 想了解的问题 | 对应实现 |
| --- | --- |
| 关卡、重试、存档如何衔接？ | [TwilightGame.cs](Assets/Scripts/TwilightGame.cs) 的 `Begin`、`StepRun`、`ResetActor` 和 `SaveRun`。九颗星使用同一份位标记。 |
| 为什么捡到道具还能等一会再用？ | [ClockworkToys.cs](Assets/Scripts/ClockworkToys.cs) 把空槽、穿戴、发动分开，[Wardrobe.cs](Assets/Scripts/Wardrobe.cs) 在状态改变时切换服装和材质。 |
| 角色和装备怎样一起动？ | [Figure.cs](Assets/Scripts/Figure.cs) 读取骨骼权重并在相邻关键帧之间插值，左右脚分别挂载靴子。 |
| 飞轮在移动，落点怎样预测？ | [Bridge.cs](Assets/Scripts/Bridge.cs) 的 `GearAt` 同时用于当前坐标和未来落点。弹簧靴提前计算 1.18 秒后的目标。 |
| 飞行靴刷在哪里，摆锤砸哪些板？ | [Moonwalk.cs](Assets/Scripts/Moonwalk.cs) 的 `DropSite` 从脚下向外搜索最多四格，`HammerStep` 锁定目标后，预警和碎板共用格子列表。 |
| 怎样减少棋盘的重复计算？ | `BoardArt` 复用静止木板的变换。支持实例化时，`DrawBoard` 把木板按材质分成最多四批。 |
| 如何预览关卡、验证通关路线？ | [TrialPreview.cs](Assets/Scripts/TrialPreview.cs) 驱动开场镜头，[Interface.cs](Assets/Scripts/Interface.cs) 绘制界面，[Playback.cs](Assets/Scripts/Playback.cs) 提供回放输入。 |

## 模型、音频与字体

- **角色和装备**使用 Blender 5.3.1 制作。[Atelier.blend](SourceArt/Atelier.blend) 包含兔子、猫头鹰和场景道具，[TravelGear.blend](SourceArt/TravelGear.blend) 包含斗篷和两双靴子。兔子使用 19 根骨骼和 8 个动作，猫头鹰使用 6 根骨骼和 2 个动作。详见 [网格统计](SourceArt/mesh-counts.json) 和 [装备统计](SourceArt/travel-gear.json)。
- **城堡**以 [Valley.aerie](Assets/Art/Valley.aerie) 和 [Pass.aerie](Assets/Art/Pass.aerie) 形式提供，由 [ValleyImporter.cs](Assets/Editor/ValleyImporter.cs) 导入。主场景保留 12 组可选中的城堡部件。仓库没有单独的城堡 Blender 原文件。
- **音乐与音效**由 [chimes.py](Tools/chimes.py) 合成。模型导出、关卡编辑、字图更新和演示录制步骤见 [制作指南](GUIDE.md)。
- **字体**使用站酷快乐体、Noto Sans SC 和 Baloo 2。对应许可文件保留在 [SourceArt/Fonts](SourceArt/Fonts)。本仓库暂未为其余代码和美术资源指定开源许可证。

## 版本与测试

v0.7.1 统一了道具计时与星星存储，减少静止木板的重复计算，修复重新开始时王冠可能留在角色头上的问题。该版提供中文源码注释和离线代码展示。

| Windows 自动输入路线 | 结果 | 游戏内操作用时 |
| --- | --- | ---: |
| 主动使用装备 | 九星通关 | 96.10 秒 |
| 全程不发动装备 | 九星通关 | 105.98 秒 |
| 四次失误后重试 | 九星通关 | 105.04 秒 |

用时来自自动回放，不代表首次游玩的时长。六轮 1080p 批处理对照中，新旧版本的帧耗时有波动，尚未观察到稳定的帧率提升。复测参数见 [构建与检查](GUIDE.md#构建与检查)。
