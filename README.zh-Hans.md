[English](README.md) · **简体中文** · [繁體中文](README.zh-Hant.md)

# Big Watch

**[项目主页 · 在线试戴](https://himeragiyukina.github.io/#/mods/big-watch)**

[安装](#安装) · [操作](#抬腕就能看的五个页面) · [外观](#调成你喜欢的样子) · [记录](#运动记录保存在本机) · [构建](#从源码构建)

**下载** · [Nexus Mods](https://www.nexusmods.com/bigwalk/mods/65?tab=files) · [Thunderstore](https://thunderstore.io/c/big-walk/p/OolongLatte/BigWatch/) · [GitHub Releases](https://github.com/HimeragiYukina/BigWatch/releases/latest)

![Big Watch 运动手表与实机表盘特写](docs/images/zh-Hans/00-Big-Watch.png)

从出发到这里，走了多少步？在《Big Walk》里按住 **G** 抬起左腕，滚动鼠标滚轮，表冠就会跟着转。你可以看这一路爬了多高，也可以翻到昨天的运动记录。松开按键，手臂自然放下。

## 安装

想戴表的玩家自行安装即可，队友无需安装。以下两种方式**任选一种**，避免重复加载。已在 Windows x64、《Big Walk》1.6.0 和 BepInExPack IL2CPP 6.0.755 上测试。

### 用模组管理器安装

1. 打开 Thunderstore Mod Manager 或 r2modman，选中 **Big Walk**，再打开或新建一个配置。
2. 在 [BigWatch 页面](https://thunderstore.io/c/big-walk/p/OolongLatte/BigWatch/)点击 **Install with App**，安装 OolongLatte 发布的 BigWatch 和所需的 BepInEx。
3. 在管理器里启动带模组的游戏（**Start modded**），然后按下方说明试戴。

### 手动安装

1. 在 Steam 库中右键点击 **Big Walk**，选择「管理 → 浏览本地文件」。找到游戏目录中的 `Big Walk.exe`。
2. 已装 BepInEx 6 IL2CPP 可跳到第 3 步。首次安装请在 [BepInExPack IL2CPP 6.0.755](https://thunderstore.io/c/big-walk/p/BepInEx/BepInExPack_IL2CPP/v/6.0.755/) 页面点击 **Download**。解压后，把 `BepInExPack` **里面的全部内容**复制到 `Big Walk.exe` 所在目录。启动一次游戏，到主菜单后退出。
3. 在 [Nexus Mods](https://www.nexusmods.com/bigwalk/mods/65?tab=files) 的 **Main files** 下点击 **Manual download**（如提示选择速度，可选 **Slow download**），或从 GitHub 直接下载 [BigWatch-0.4.11-win-x64.zip](https://github.com/HimeragiYukina/BigWatch/releases/download/v0.4.11/BigWatch-0.4.11-win-x64.zip)。GitHub 的 **Code → Download ZIP** 用于下载[源码](#从源码构建)。
4. 将模组压缩包解压到游戏目录，合并同名的 `BepInEx` 文件夹。确认能找到 `BepInEx/plugins/BigWatch/BigWatch.dll`，再从 Steam 启动游戏。

### 试戴手表

1. 进入房间，双手空闲时按住 **G** 抬腕。第一次抬腕会播放最长一秒的开机动画。滚动鼠标滚轮翻页。
2. 松开 **G**，按 **F8** 打开「Big Watch 设置」，预览改动后点击「应用」。

## 沿途记录

放下手腕后，手表仍会记录步数、路程、累计爬升和活动时间。抬腕看总览，能知道离今天的目标还差多少。向下滚动一格，切到「本次徒步」就能看到这一趟走了多远、走得多快。

<p align="center">
  <a href="docs/images/zh-Hans/01-in-game-150.png"><img src="docs/images/zh-Hans/01-in-game-150.png" width="49%" alt="珊瑚色手表，150% 完整实机画面"></a>
  <a href="docs/images/zh-Hans/02-in-game-125.png"><img src="docs/images/zh-Hans/02-in-game-125.png" width="49%" alt="同一机位的白天实拍，手表大小为 125%"></a>
</p>

## 抬腕就能看的五个页面

![总览、本次徒步、能量消耗、运动历史与长期成就，使用示例数据](docs/images/zh-Hans/03-watch-pages.png)

| 默认操作 | 功能 |
| --- | --- |
| 按住 **G** | 抬腕。在「操作」中可以改为按一下切换。 |
| 滚轮向下 / 向上 | 下一页 / 上一页。放下手腕后记住当前页面。 |
| 在运动历史页按鼠标中键 | 滚动选择日期，再按一次恢复翻页。 |
| 抬腕时按 **1** 到 **5** | 依次切换外圈、中圈、左下、右下、内圈的显示指标。 |
| **F8** 或 **Esc → Big Watch 设置** | 打开设置和实时预览。 |

总览显示今天的目标进度。「本次徒步」记录路程、步数、活动时间、速度和步频。「能量消耗」分别展示步行、跑步和爬升的贡献。最后两页可以回看每日记录，查看从走满 100 步到累计完成马拉松距离的六项成就。

拿着物品、指向、挥手、打字或打开菜单时，抬腕会暂停。若手表没有出现，先放下手中的物品并关闭菜单。界面跟随游戏的简体中文和繁体中文设置，其他语言显示英文。

## 调成你喜欢的样子

![午夜、珊瑚、薄荷、海洋、奶油白五款配色](docs/images/zh-Hans/05-watch-colours.png)

可以直接套用预设，也可以分别调整表盘、表壳、表带、表冠和三圈颜色。拖动预览中的手表即可旋转查看。在「佩戴」中调整大小（60%–160%）、抬腕距离和倾角，点「应用」保存。

想调出实机图中的效果，可以选择「珊瑚」配色，在「佩戴」里把抬腕距离设为 38 cm，倾角设为 0°。左图为 150%（174 mm），右图为 125%（145 mm），默认大小为 100%（116 mm）。毫米数表示游戏内的表壳宽度，不含表冠。[对比表壳大小](docs/images/zh-Hans/04-watch-sizes.png) · [查看调色界面](docs/images/zh-Hans/07-appearance.png)

想把步数放在表盘中央？先按 **1** 让外圈改用其他指标，再按 **5** 切到步数。切换时会跳过已占用的指标，秒数只有内圈可选。

## 运动记录保存在本机

「本机累计」汇总你在各个房间的活动。自己当房主时，还会按存档单独记录。切换到「当前存档」只改变显示范围，两份进度分别保留。加入别人的房间时只累计到本机。[查看记录页面](docs/images/zh-Hans/12-records.png)

- 个人设置保存在 `BepInEx/config/io.github.himeragiyukina.bigwatch.cfg`。
- 每日统计和成就日期保存在 `BepInEx/config/BigWatch/history.json`。更换模组配置时，建议备份这个文件夹。
- 卸载时退出游戏，移除 `BepInEx/plugins/BigWatch/` 即可。保留配置和历史文件，之后装回就能继续累计。

计步会优先读取脚部动作，必要时根据步长估算，并用 **≈** 标记。热量只反映游戏角色的估算消耗。五页拼图和设置截图使用示例数据。

## 从源码构建

使用 Windows、PowerShell 7 和带 .NET 6 目标包的 .NET SDK。测试项目使用 .NET 9。先用 BepInEx 启动一次游戏，生成 `interop` 目录，再从仓库根目录执行下列命令。将占位符替换为本机的 BepInEx 目录。

```powershell
./build.ps1 -BepDir 'PATH_TO_BEPINEX'
dotnet run --project tests/Tests.csproj -c Release
```

安装包生成在 `dist/`，只包含 BigWatch 插件和许可证。游戏程序集和加载器留在本机。

## 许可

[MIT](LICENSE) · HimeragiYukina。Big Watch 是非官方模组。《Big Walk》及截图中的游戏美术归各自权利人所有。
