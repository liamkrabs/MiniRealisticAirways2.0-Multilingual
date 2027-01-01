<h1 align="center">Mini Realistic Airways</h1>

<h4 align="center">
Adds realistic air traffic control mechanics and 15-language support to the Mini Airways Mod branch.
</h4>

<p align="center">
  <a href="#preview">English</a> ·
  <a href="#迷你真实空管">简体中文</a>
</p>

## Preview

| Settings | Waypoint & Corridor Naming |
| :---: | :---: |
| ![Settings](./img/settings.png) | ![Waypoint & Corridor Naming](./img/waypoint_name.png) |

## Installation

> Requires the Steam `mod_feat` branch of **Mini Airways** and **BepInEx 5**.

1. If **Realistic** is on the mode screen, select it to play. To use these rules elsewhere, turn on **Realism in other modes** in **Options** before starting a new game.
2. To install or update manually, download [MiniRealisticAirways-2.0.8.zip](https://github.com/liamkrabs/MiniRealisticAirways2.0-Multilingual/releases/download/v2.0.8/MiniRealisticAirways-2.0.8.zip). Exit the game and merge the `BepInEx` folder into your game directory. Keep only one `MiniRealisticAirways.dll` in `BepInEx/plugins/`.
3. Toggle **Wind**, **Events** and **TCAS & GPWS** in **Options**, or use `-disableWind`, `-disableEvents` or `-disableTCAS` at launch.

## Gameplay

- **Altitude & speed** · The arrows below each aircraft show altitude on the left and speed on the right. Point at an aircraft or waypoint and use **`W` / `S`** or the **mouse wheel** for altitude and **`D` / `A`** for speed. Press **`Tab`** for details. High altitude clears red terrain, but yellow restricted zones still apply.
- **Takeoff & landing** · During the takeoff roll, set altitude and speed and choose a heading or waypoint for the aircraft to follow after liftoff. Departures must reach Normal or High altitude to exit. Arrivals start at High. Drag them onto a runway to start descending. They’ll go around if they’re too high or too fast at touchdown.
- **Aircraft types** · Light aircraft turn 50% faster, top out at Normal speed and must land at Slow. Medium and Heavy aircraft can also land at Normal speed. All aircraft must be at Low altitude to land.
- **Fuel** · A full tank lasts 3, 3.5 or 4 days for Light, Medium or Heavy aircraft. The fuel icon turns orange at 40%. At 5%, the aircraft and its frame flash red. At 0%, you have 9 to 12 game seconds to touch down, depending on aircraft type.
- **Emergencies** · Look for **EM** (emergency), **FU** (low fuel) or **EG** (engine failure) at the upper left of the aircraft. Give these flights priority. Where stopovers are available, outbound and transit flights with **FU** can land, refuel and depart again.
- **Wind & runways** · Check the wind arrow at the top left of the screen. Tailwinds increase the risk of a rejected takeoff or go-around. Emergency flights and aircraft with 20% fuel or less can use a normally restricted runway direction. Avoid storm cells. Runways closed by an incident or high tide remain off limits.
- **TCAS & GPWS** · These systems look 12 game seconds ahead for traffic and terrain conflicts. Change altitude manually to take over. Aircraft cruising in an air corridor share one level. Separate them by speed or route and preset their exit altitude with **`W` / `S`**.
- **Waypoints** · Press **`Space`** while placing or hovering over a waypoint or corridor segment to name it. Customize the controls in **Options** and see the in-game manual for the full rules.

## Credits

- Based on [ericpzh/MiniRealisticAirways](https://github.com/ericpzh/MiniRealisticAirways).

---

<h2 id="迷你真实空管">迷你真实空管</h2>

> 为《迷你空管》Mod 分支加入拟真管制玩法与 15 种界面语言支持。

### 预览

| 设置界面 | 航点与走廊命名 |
| :---: | :---: |
| ![设置界面](./img/settings_cn.png) | ![航点与走廊命名](./img/waypoint_name_cn.png) |

### 安装

> 需要 Steam 版《迷你空管》的 `mod_feat` 分支和 **BepInEx 5**。

1. 模式选择页已有 **拟真** 时，直接选择即可游玩。想在其他模式中使用同一套规则，可在 **选项** 中打开 **在其他模式中启用拟真**，新开一局后生效。
2. 手动安装或更新时，下载 [MiniRealisticAirways-2.0.8.zip](https://github.com/liamkrabs/MiniRealisticAirways2.0-Multilingual/releases/download/v2.0.8/MiniRealisticAirways-2.0.8.zip)。退出游戏，将压缩包里的 `BepInEx` 文件夹合并到游戏根目录。`BepInEx/plugins/` 中只保留一份 `MiniRealisticAirways.dll`。
3. 可在 **选项** 中开关 **风向影响**、**特情** 和 **TCAS 与 GPWS**，也可用启动参数 `-disableWind`、`-disableEvents`、`-disableTCAS` 关闭。

### 玩法介绍

- **高度与速度** · 飞机左下角的箭头表示高度，右下角表示速度。指向飞机或航点，用 **`W` / `S`** 或 **滚轮** 调整高度，用 **`D` / `A`** 调整速度。按 **`Tab`** 查看详情。高空可飞越红色地形，黄色禁飞区仍须绕行。
- **起飞与降落** · 滑跑时就能预设离地后的航向或直飞航点，也能调整高度和速度。离场前须爬升至中空或高空。进场飞机默认在高空，拖向跑道即可自动下降。接地前仍然过高或过快，飞机就会复飞。
- **机型** · 轻型机转向快 50%，最高中速，只能慢速降落。中型机和重型机也能以中速降落。所有飞机都须降至低空才能接地。
- **燃油** · 轻、中、重型机满油分别可飞 3 天、3.5 天和 4 天。余油降至 40% 时油箱变橙，降至 5% 时机身和外框闪红。显示 0% 后还有 9 到 12 个游戏秒可以落地，具体取决于机型。
- **飞机特情** · 飞机左上角的 **EM** 表示紧急情况，**FU** 表示燃油不足，**EG** 表示引擎故障。请优先安排这些航班降落。机场支持经停时，触发 **FU** 的离场或过境航班可以落地补给后再次起飞。
- **风向与跑道** · 屏幕左上角显示风向。顺风会增加中断起飞和复飞的概率。特情航班和余油不超过 20% 的飞机可以使用平时受限的跑道方向，遇到恶劣天气须绕行，临时关闭或因涨潮停用的跑道仍无法使用。
- **TCAS 与 GPWS** · 提前 12 个游戏秒预测空中冲突和撞山风险，手动调整高度即可接管。空中走廊内的巡航飞机共用同一高度层，需靠调速或改航保持间距。按 **`W` / `S`** 可预设出廊高度。
- **航点命名** · 放置或指向航点、走廊分段时按 **`Space`** 即可改名。可在 **选项** 中自定义按键，完整规则见游戏内手册。

### 致谢

- 原作基于 [ericpzh/MiniRealisticAirways](https://github.com/ericpzh/MiniRealisticAirways)。
