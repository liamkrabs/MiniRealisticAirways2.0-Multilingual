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

> Requires the Steam Mod branch of **Mini Airways** with **BepInEx 5** installed.

1. Download the latest release from the [Releases](https://github.com/liamkrabs/MiniRealisticAirways2.0-Multilingual/releases/) page.
2. Exit the game, extract the archive, and merge the `BepInEx` folder into your game's root directory (or replace `BepInEx/plugins/MiniRealisticAirways.dll`, keeping any backup outside `plugins`).
3. Launch the game. Toggle **Wind**, **Events**, and **TCAS & GPWS** anytime in **Options** (or via launch flags `-disableWind`, `-disableEvents`, `-disableTCAS`).

## Gameplay

- **Altitude**: Three levels (**Low**, **Normal**, **High**). Arrivals enter at High and land at Low; departures take off at Low and exit at Normal or High. High-altitude flights clear red terrain (yellow restricted zones still apply).
  - Default controls: **`W` / `S`** or **mouse wheel** on an aircraft or waypoint (supports queuing levels and presetting during takeoff roll or pause).
- **Speed**: Three levels (**Slow**, **Normal**, **Fast**). Light aircraft max out at Normal and must land at Slow; Medium and Heavy aircraft land at Slow or Normal. Touching down too high or too fast triggers a go-around.
  - Default controls: **`D` / `A`** on an aircraft or waypoint.
- **Aircraft Types & Fuel**: Light (3 days fuel, 50% faster turns), Medium (3.5 days), and Heavy (4 days). The fuel-can icon blinks at ≤40% and flashes faster at ≤20%; running out of fuel ends the game.
- **TCAS & GPWS**: Predicts traffic and terrain conflicts 12 in-game seconds ahead and issues automatic avoidance climbs/descents; manual altitude input takes over immediately.
- **Wind**: Displayed in the top-left corner. Tailwinds significantly increase rejected takeoff and go-around probabilities (crosswinds ≤90° have no penalty; lighter planes are more sensitive).
- **Rare Events** (~every 6 days): Emergency low-fuel diversions, runway closures, storm weather cells, and engine-failure return-to-field emergencies.
- **QoL & Controls**: Press **`Tab`** to toggle aircraft detail labels; press **`Space`** while placing or hovering over any waypoint (or corridor segment) to rename it. All keybinds are customizable in **Options**, and full rules are available in the in-game manual.

## Credits

- Based on [ericpzh/MiniRealisticAirways](https://github.com/ericpzh/MiniRealisticAirways).

---

<h2 id="迷你真实空管">迷你真实空管</h2>

> 为《迷你空管》Mod 分支加入拟真管制玩法与 15 种界面语言支持，需要 **BepInEx 5**。

### 预览

| 设置界面 | 航点与走廊命名 |
| :---: | :---: |
| ![设置界面](./img/settings_cn.png) | ![航点与走廊命名](./img/waypoint_name_cn.png) |

### 安装

1. 前往 [Releases](https://github.com/liamkrabs/MiniRealisticAirways2.0-Multilingual/releases/) 页面下载最新版 Mod。
2. 退出游戏，解压压缩包并将 `BepInEx` 文件夹合并到游戏根目录（或直接替换 `BepInEx/plugins/MiniRealisticAirways.dll`，旧文件备份请放在 `plugins` 目录之外）。
3. 启动游戏即可游玩。可在 **选项** 中随时开关 **风向影响**、**特情** 与 **TCAS 与 GPWS**（也可使用启动参数 `-disableWind`、`-disableEvents`、`-disableTCAS`）。

### 玩法介绍

- **高度系统**：分为 **低 / 中 / 高** 三档。进场飞机默认高空进场、仅低空可降落；离场飞机低空起飞、需中空或高空离开离场点。高空可越过红色地形（黄色禁飞区仍生效）。
  - 默认按键：指向或指挥飞机/航点时按 **`W` / `S`** 或 **滚动滚轮**（支持连按跨级、滑跑或暂停时预设）。
- **速度系统**：分为 **慢 / 中 / 快** 三档。轻型机最高中速且仅慢速可降落，中/重型机需慢速或中速降落；接地前高度或速度不达标会自动复飞。
  - 默认按键：指向或指挥飞机/航点时按 **`D` / `A`**。
- **机型与燃油**：分为轻型（3 天油量、转向快 50%）、中型（3.5 天）、重型（4 天）。油桶图标在油量 ≤40% 时闪烁、≤20% 时加速闪烁，耗尽即结束游戏。
- **TCAS 与 GPWS**：提前 12 个游戏秒预测空中冲突与撞山风险并自动避让，手动调高度即可随时接管。
- **风向系统**：左上角显示实时风向。顺风会显著提高中断起飞与复飞概率（90° 及以下侧风无影响，轻型机受影响更明显）。
- **随机特情**（平均每 6 天触发一次）：低油量紧急备降、跑道临时关闭、恶劣天气区（闯入计禁飞区违规）、离场单发失效返场。
- **实用交互**：按 **`Tab`** 隐藏/显示飞机下方详情文字；放置或悬停在任意航点（或空中走廊分段）上按 **`Space`** 即可改名。全部键位均可在选项中自定义，详细规则内置于游戏手册。

### 致谢

- 原作基于 [ericpzh/MiniRealisticAirways](https://github.com/ericpzh/MiniRealisticAirways)。
