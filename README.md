**English** · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md)

# Big Watch

[Install](#installation) · [Controls](#five-pages-on-your-wrist) · [Customisation](#make-it-yours) · [History](#your-records) · [Build](#build-from-source)

![Big Watch on a raised wrist in Big Walk](docs/images/en/00-Big-Watch.png)

How far did you walk to get here? Hold **G** to raise your left wrist in *Big Walk*. Turn the mouse wheel to spin the crown, check the climb on this walk, or look back at yesterday's steps. Let go to lower your arm.

## Installation

**[Download Big Watch 0.4.11 on Nexus Mods](https://www.nexusmods.com/bigwalk/mods/65?tab=files)** · Windows x64 · BepInEx 6 IL2CPP · Client-side

Tested with Big Walk 1.6.0 and [BepInExPack IL2CPP](https://thunderstore.io/c/big-walk/p/BepInEx/BepInExPack_IL2CPP/) 6.0.755 on Windows x64. Only the player wearing the watch needs the mod.

1. Install BepInEx 6 for Unity IL2CPP x64. Start the game once with the loader, then quit.
2. On Nexus Mods, choose **Manual download** under **Main files**.
3. Extract `BigWatch-0.4.11-win-x64.zip` into the game folder or active mod profile, merging the `BepInEx` folders. The plugin belongs at `BepInEx/plugins/BigWatch/BigWatch.dll`.
4. Start the game, join a room and hold **G** with your hands free. The first wake-up animation takes up to one second.
5. Release **G** and press **F8** to open Big Watch Settings. Preview your changes and click **Apply**.

GitHub's **Download ZIP** contains source code. To make the installable package yourself, see [Build from source](#build-from-source).

## While you explore

Big Watch counts your steps and tracks distance, elevation gain and active time even when your arm is down. The overview shows how close you are to today's goals. Scroll down one notch to **This walk** to check your speed and distance for this outing.

<p align="center">
  <a href="docs/images/en/01-in-game-150.png"><img src="docs/images/en/01-in-game-150.png" width="49%" alt="The Coral watch in game at 150%"></a>
  <a href="docs/images/en/02-in-game-125.png"><img src="docs/images/en/02-in-game-125.png" width="49%" alt="The same watch in daylight at 125%"></a>
</p>

## Five pages on your wrist

![Overview, This walk, Energy, History and Achievements with sample activity](docs/images/en/03-watch-pages.png)

| Default control | What it does |
| --- | --- |
| Hold **G** | Raise your wrist. You can switch to toggle mode in Controls. |
| Scroll down / up | Next / previous page. The watch remembers your page when lowered. |
| Click the wheel on History | Scroll through dates. Click again to return to page navigation. |
| **1** to **5** while raised | Change the outer ring, middle ring, lower left, lower right or inner ring, respectively. |
| **F8** or **Esc → Big Watch Settings** | Open the live preview and settings. |

The overview tracks today's goals. **This walk** shows distance, steps, active time, speed and cadence. **Energy** breaks down walking, running and climbing. The last two pages show daily records and six long-term achievements, from 100 steps to a cumulative marathon.

The watch yields to grabbing, pointing, waving, text chat and menus. If it stays down, release any object and close open menus. The interface follows the game's Simplified or Traditional Chinese setting and uses English for other languages.

## Make it yours

![Midnight, Coral, Mint, Ocean and Cream](docs/images/en/05-watch-colours.png)

Start with a preset or set the dial, case, band, crown and three rings separately. Drag the preview to rotate it. In **Fit**, adjust size (60–160%), distance and tilt. Select **Apply** to keep the changes.

To match the screenshots, choose **Coral** and set **Fit** to 38 cm and 0° tilt. The left image uses 150% (174 mm) and the right uses 125% (145 mm). The default is 100% (116 mm). Widths refer to the in-game case, excluding the crown. [Compare case sizes](docs/images/en/04-watch-sizes.png) · [See the colour controls](docs/images/en/07-appearance.png)

To put steps in the centre, press **1** to move steps off the outer ring, then press **5** until steps appear. The watch skips metrics already in use. Seconds are exclusive to the inner ring.

## Your records

**All rooms** adds up your activity on this PC. When you host, **This save** also keeps a separate total for that save. Switching views never merges the two. Guests use local history. [View the history screen](docs/images/en/12-records.png)

- Settings live in `BepInEx/config/io.github.himeragiyukina.bigwatch.cfg`.
- Daily totals and achievement dates live in `BepInEx/config/BigWatch/history.json`. Back up this folder when moving profiles.
- To uninstall, close the game and remove `BepInEx/plugins/BigWatch/`. Keep the configuration and history to resume later.

Steps use foot motion and fall back to stride estimates when needed. **≈** marks an estimate. Calories describe the avatar's activity in the game. The five-page collage and settings screenshots use sample data.

## Build from source

Use Windows, PowerShell 7 and a .NET SDK with the .NET 6 targeting pack. The tests target .NET 9. Launch Big Walk once with BepInEx so that its `interop` directory exists. From the repository root, point the script to your own loader folder.

```powershell
./build.ps1 -BepDir 'PATH_TO_BEPINEX'
dotnet run --project tests/Tests.csproj -c Release
```

The installable ZIP is written to `dist/`. It contains BigWatch and its licence. Game assemblies and the loader stay on your machine.

## Licence

[MIT](LICENSE) · HimeragiYukina. Big Watch is an unofficial mod. Big Walk and the game artwork shown in screenshots belong to their respective owners.
