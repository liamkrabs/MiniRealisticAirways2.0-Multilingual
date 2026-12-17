# MiniRealisticAirways 2.0 (Multilingual)

[中文](#迷你真实空管)

This is a mini yet realistic air traffic control mod for Mini Airways.

# v2.0 Code Changes

- **Multilingual support:** Supports 15 languages. The in-game manual, settings, aircraft and waypoint information, and emergency dialogue follow the selected game language without requiring a restart.
- **Altitude commands** — Repeated inputs in the same direction change the target altitude without restarting the current step. Each level takes 5 in-game seconds. Aircraft follow the preset altitude each time they pass a waypoint. You can set a target during the takeoff roll or take over an automatic avoidance maneuver by changing altitude manually.
- **Display ordering:** Aircraft, their attached text and gauges, and waypoints use a consistent drawing order. Aircraft are sorted by actual altitude, while all waypoints and their attached information remain behind the complete aircraft visual groups.
- **Waypoint interaction:** You can rename turning, takeoff, auto-landing, inbound and holding waypoints during placement or by hovering over them, even while paused. With Mini Airways Base Mod, you can also name individual air corridor segments.
- **Interface and artwork:** A fuel-can icon shows remaining fuel, retaining fuel-level shading and low-fuel blinking. The wind indicator uses an arrow inside a ring, aircraft and waypoint altitude/speed levels use solid blocks, and the related interface layouts have been adjusted.
- **Code improvements and refactoring:** Splits the original large files into separate components and patches, and improves TCAS conflict assessment, resource management, and runtime stability.

# Installation

- Use the Mini Airways Mono mod branch (`mod_feat`) with BepInEx 5 installed.
- Quit the game, download [MiniRealisticAirways.dll for v2.0.6](https://github.com/liamkrabs/MiniRealisticAirways2.0-Multilingual/releases/download/v2.0.6/MiniRealisticAirways.dll), and replace `BepInEx/plugins/MiniRealisticAirways.dll` in your game directory. Keep the old DLL backup outside `plugins`.
- This GitHub release does not automatically update the version bundled with the Steam branch.
- If you want to switch back to the older mod, download the [original MiniRealisticAirways.dll](https://github.com/ericpzh/MiniRealisticAirways/releases/download/Public/MiniRealisticAirways.dll) and replace the same file.

# Tips

Use `Tab` to close text display on altitude, speed, type and fuel level below the aircraft.

<img src="img/detail.png" width=20% height=20%> 

<img src="img/nodetail.png" width=20% height=20%>

To disable wind, use `Enable Wind` toggle in `Options` menu or add `-disableWind` to launch options. To disable events, use `Enable Events` toggle in `Options` menu or add `-disableEvents` to launch options. To disable TCAS & GPWS, use `Enable TCAS & GPWS` toggle in `Options` menu or add `-disableTCAS` to launch options.

<img src="img/settings.png" width=50% height=50%>

# Altitude

Aircraft may be in one of the three altitudes, low <img src="img/low.png" width=2% height=2%>, normal <img src="img/mid.png" width=2% height=2%>, and high <img src="img/high.png" width=2% height=2%>. The current altitude of an aircraft is displayed on the left of aircraft icon and is displayed below the aircraft as: `ALT: ■`.
Aircraft and upgrades interact with altitude in the following ways:
- Arrival aircraft arrives at high <img src="img/high.png" width=2% height=2%> altitude.
- Arrival aircraft can only land at low <img src="img/low.png" width=2% height=2%> altitude.
- Departure aircraft will start at low <img src="img/low.png" width=2% height=2%> altitude after take-off sequence finishes.
- Departure aircraft will only be able to reach departure (colored) waypoint at normal <img src="img/mid.png" width=2% height=2%> or high <img src="img/high.png" width=2% height=2%> altitude.
- A landing clearance sets the target altitude to low <img src="img/low.png" width=2% height=2%> and the aircraft descends automatically.
- Terrain (Red) will not affect aircraft in high <img src="img/high.png" width=2% height=2%> altitude. Restricted area (yellow), however, will.

<img src="img/terrain.png" width=20% height=20%>

- TCAS checks for conflicts up to 12 in-game seconds ahead and can change the altitude of one or both aircraft.
- GPWS checks for terrain conflicts up to 12 in-game seconds ahead and can command a climb.
- Aircraft on approach keep their assigned altitude target during avoidance. A same-runway conflict can trigger a go-around.

Default controls for the aircraft’s target altitude
- Press `W` to raise the target by one level.
- Press `S` to lower the target by one level.
- Scroll up over the aircraft to raise the target.
- Scroll down over the aircraft to lower the target.

Default altitude controls for waypoints and takeoff waypoints
- Press `W` or scroll up to raise the preset altitude.
- Press `S` or scroll down to lower the preset altitude.

<img src="img/waypoint.png" width=10% height=10%>

# Speed

Aircraft may be in one of the three speeds, slow <img src="img/slow.png" width=2% height=2%>, normal <img src="img/norm.png" width=2% height=2%>, and fast <img src="img/fast.png" width=2% height=2%>. The current speed of an aircraft is displayed on the right of aircraft icon and is displayed below the aircraft as: `SPD: ■`.
Speed limits and landing rules
- Arrival aircraft arrives at normal <img src="img/norm.png" width=2% height=2%> speed.
- Medium and heavy aircraft can land at slow <img src="img/slow.png" width=2% height=2%> or normal <img src="img/norm.png" width=2% height=2%> speed.
- On a go-around, light aircraft target slow speed. Medium and heavy aircraft target normal <img src="img/norm.png" width=2% height=2%> speed.
- Departure aircraft default to normal <img src="img/norm.png" width=2% height=2%> speed after take-off sequence finishes.
- A landing clearance sets the target speed to slow for light aircraft and normal for other aircraft. If the aircraft is still too fast at touchdown, it goes around.

Default aircraft speed controls
- Press `D` while hovering over or directing the aircraft to increase its target speed.
- Press `A` while hovering over or directing the aircraft to decrease its target speed.

Default speed controls for waypoints and takeoff waypoints
- Press `D` to increase the preset speed.
- Press `A` to decrease the preset speed.

<img src="img/waypoint.png" width=10% height=10%>

# Aircraft Type

Aircraft will have the following three types: light<img src="img/light.png" width=5% height=5%>, medium<img src="img/nodetail.png" width=6.5% height=6.5%>, and heavy<img src="img/heavy.png" width=6% height=6%>.

<img src="img/apronsize.png" width=20% height=20%>

Fuel capacity depends on aircraft type. Running out of fuel in the air ends the game. The fuel gauge is at the top right of each arriving aircraft. The gauge blinks at 40% fuel or less and flashes faster at 20% or less.

<img src="img/fuel-icon.png" width=10% height=10%>

Light aircraft have the following behavior:
- Plane icon size is small.
- Will only have speed of slow <img src="img/slow.png" width=2% height=2%>, normal <img src="img/norm.png" width=2% height=2%>. If passing through a waypoint with fast <img src="img/fast.png" width=2% height=2%>, it will only go up to normal <img src="img/norm.png" width=2% height=2%>.
- Light aircraft can only land with slow <img src="img/slow.png" width=2% height=2%>, when instructed to land, will slow down to slow <img src="img/slow.png" width=2% height=2%> automatically.
- A landing clearance automatically sets a light aircraft’s target speed to slow <img src="img/slow.png" width=2% height=2%>.
- Light aircraft has 50% faster turning speed.
- 2.5% of all random aircraft (arrival & departure) spawn.
- Light aircraft has 3 in-game days worth of fuel.

Heavy aircraft have the following behavior:
- Plane icon size is large.
- 30% of all random aircraft (arrival & departure) spawn.
- Heavy aircraft has 4 in-game days worth of fuel.

Medium aircraft have the following behavior:
- Medium aircraft has 3.5 in-game days worth of fuel.

# Wind

Wind can affect aircraft's takeoff / landing performance. When aircraft are landing in a tailwind, the go-around chance increases significantly. When aircraft takes off in a tailwind, the reject takeoff chance increases significantly. Wind direction is displayed as the arrow direction on the top-left corner of the screen.

<img src="img/windsock.png" width=20% height=20%>

The reject takeoff / go-around probability has the following behavior:
- When aircraft are landing with a full tailwind, the go-around probability is very high.
- When aircraft are taking off with a full tailwind, the reject takeoff probability is very high.
- Reject takeoff / go-around probability drops to 0% when the wind direction is at or below 90 degrees of the runway (full cross-wind).
- The probabilities are not linear between full tail-wind and full cross-wind.
- Lighter aircraft are more susceptible to wind conditions.

# Rare Events

Sometimes, accidents do happen. These rare events show up on average every 6 days:
- Aircraft may arrive with emergency fuel, diverted from a nearby airport, and they need to land immediately.

<img src="img/fuel.png" width=20% height=20%>

- A closed runway blocks new takeoffs and approaches. Aircraft still on approach to that runway go around. Aircraft that have touched down or started their takeoff roll continue.

<img src="img/runway.png" width=20% height=20%>

- Entering a weather cell counts as a restricted-area violation. Outside final approach, automatic avoidance can command a climb to high <img src="img/high.png" width=2% height=2%> altitude.

<img src="img/weather.png" width=20% height=20%>

- Aircraft had suffered from an engine failure, you need to bring it back to the field immediately.

<img src="img/return.png" width=20% height=20%>

<img src="img/return2.png" width=20% height=20%>

# Other Changes
- Outside Sandbox, you start with three extra parking stands.
- You now get upgrades twice as fast.
- Flying out of bounds uses up one restricted-area violation. If it is your last one, the game ends.
- While placing or pointing at a waypoint or corridor segment, press your rename key (default `Space`).

<img src="img/waypoint_name.png" width=100% height=100%>

***

# 迷你真实空管

这是一个既迷你又真实的迷你空管Mod。

# v2.0 代码变化

- **多语言支持：** 支持 15 种语言，游戏手册、设置、飞机及航点信息、特情对白跟随游戏语言切换，无需重启。
- **高度调度逻辑**　连续输入可调整目标高度，每升降一档需要 5 个游戏秒，同向追加指令不会重置进度。飞机每次经过航点都会接收预设高度。起飞滑跑时可预设高度，自动避让时可手动调高或调低来接管。
- **显示排序：** 统一管理飞机、附属文字、仪表与航点的遮挡关系。飞机按实际高度排序，所有航点及其附属信息始终显示在飞机整组下方。
- **航点交互：** 转向、起飞、自动降落、进场和盘旋航点在放置时或鼠标悬停时都能改名，暂停时也可以。联装基础 MOD 后，空中走廊可分段命名。
- **界面与美术：** 使用油桶图标显示剩余燃油，保留油量变化和低油量闪烁；风向标改为带圆环的箭头，飞机和航点的高度、速度等级使用实心方块，并调整相关界面布局。
- **代码优化与重构：** 将原有大文件拆分为独立组件和补丁，改进 TCAS 冲突判断、资源管理与运行稳定性。

# 安装

- 使用已配置 BepInEx 5 的 Mini Airways Mono mod 分支（`mod_feat`）。
- 退出游戏，下载 [v2.0.6 的 MiniRealisticAirways.dll](https://github.com/liamkrabs/MiniRealisticAirways2.0-Multilingual/releases/download/v2.0.6/MiniRealisticAirways.dll)，替换游戏目录中的 `BepInEx/plugins/MiniRealisticAirways.dll`。旧 DLL 请备份到 `plugins` 目录之外。
- 本次 GitHub 发布不会自动更新 Steam 分支中的内置版本。
- 如果想替换回旧版，可以下载[最初版本的 MiniRealisticAirways.dll](https://github.com/ericpzh/MiniRealisticAirways/releases/download/Public/MiniRealisticAirways.dll)，替换同一文件。

# 提示

使用`Tab`可以关闭高度、速度、机型和燃料的具体数值。

<img src="img/detail_cn.png" width=20% height=20%> 

<img src="img/nodetail.png" width=20% height=20%>

可通过选项菜单里的`启用风向影响`或在游戏启动项内用 `-disableWind` 关闭风向系统，通过选项菜单里的`启用特情`或在游戏启动项内用 `-disableEvents` 关闭特情系统，通过选项菜单里的`启用 TCAS 与 GPWS`或在游戏启动项内用 `-disableTCAS` 关闭TCAS和GPWS。

<img src="img/settings_cn.png" width=50% height=50%>

# 高度系统

飞机会处于以下三种高度：低<img src="img/low.png" width=2% height=2%>、中<img src="img/mid.png" width=2% height=2%>和高<img src="img/high.png" width=2% height=2%>。飞机的当前高度会在飞机图标左下方显示，信息区用方块表示高度等级。飞机有以下的高度特性：
- 屏幕外进场的飞机会以高<img src="img/high.png" width=2% height=2%>进场。
- 进场的飞机只有在低<img src="img/low.png" width=2% height=2%>时才能降落。
- 离场飞机将从低<img src="img/low.png" width=2% height=2%>起飞。
- 离场飞机只有中<img src="img/mid.png" width=2% height=2%>或高<img src="img/high.png" width=2% height=2%>到达离场（彩色）航点时触发离场。
- 收到降落许可后，飞机会自动下降到低<img src="img/low.png" width=2% height=2%>。
- 地形（红色区域）不会影响高<img src="img/high.png" width=2% height=2%>的飞机。但是，禁飞区（黄色区域）会影响。
<img src="img/terrain.png" width=20% height=20%>
- TCAS 会预测未来 12 个游戏秒内的空中冲突，必要时调整一架或两架飞机的高度。
- GPWS 会预测未来 12 个游戏秒内的地形冲突，必要时指令飞机爬升。
- TCAS 和 GPWS 不会改动进近飞机的目标高度。同跑道进近冲突可能触发复飞。

飞机目标高度的默认操作
- 指挥飞机或将鼠标指向飞机时，按 `W` 或向上滚动滚轮，调高一档目标高度。
- 指挥飞机或将鼠标指向飞机时，按 `S` 或向下滚动滚轮，调低一档目标高度。

航点和起飞航点的默认高度操作
- 按 `W` 或向上滚动滚轮，调高预设高度。
- 按 `S` 或向下滚动滚轮，调低预设高度。

<img src="img/waypoint.png" width=10% height=10%>

# 速度系统

飞机会处于以下三种速度：慢<img src="img/slow.png" width=2% height=2%>、中<img src="img/norm.png" width=2% height=2%>和快<img src="img/fast.png" width=2% height=2%>。飞机的当前速度会在飞机图标右下方显示，信息区用方块表示速度等级。飞机有以下的速度特性：
- 屏幕外进场的飞机会以中<img src="img/norm.png" width=2% height=2%>进场。
- 中型机和重型机只有在慢<img src="img/slow.png" width=2% height=2%>或中<img src="img/norm.png" width=2% height=2%>时才能降落。
- 复飞时，轻型机的目标速度为慢，中型机和重型机的目标速度为中<img src="img/norm.png" width=2% height=2%>。
- 离场飞机默认以中<img src="img/norm.png" width=2% height=2%>起飞。
- 收到降落许可后，轻型机的目标速度设为慢速，其他机型设为中速。触地前速度仍过快就会复飞。

飞机目标速度的默认操作
- 指挥飞机或将鼠标指向飞机时，按 `D` 提高目标速度。
- 指挥飞机或将鼠标指向飞机时，按 `A` 降低目标速度。

航点和起飞航点的默认速度操作
- 按 `D` 提高预设速度。
- 按 `A` 降低预设速度。
  
<img src="img/waypoint.png" width=10% height=10%>

# 机型系统

飞机会属于以下三种机型：轻<img src="img/light.png" width=5% height=5%>、中<img src="img/nodetail.png" width=6.5% height=6.5%>、重<img src="img/heavy.png" width=6% height=6%>。

<img src="img/apronsize.png" width=20% height=20%>

进场飞机的油量显示在飞机右上方的油桶图标中。落地前燃油耗尽会结束游戏。油量降至 40% 时图标开始闪烁，降至 20% 时加快闪烁。

<img src="img/fuel-icon.png" width=10% height=10%>

轻型飞机拥有以下特性:
- 最大速度为中<img src="img/norm.png" width=2% height=2%>。如果通过具有快<img src="img/fast.png" width=2% height=2%>的航点，速度也只会变为中<img src="img/norm.png" width=2% height=2%>。
- 只有在速度为慢<img src="img/slow.png" width=2% height=2%>时才能降落，引导到跑道时会自动减速到慢<img src="img/slow.png" width=2% height=2%>，通过降落航点时也会减速到慢<img src="img/slow.png" width=2% height=2%>。
- 转弯速度比其他类型快50%。
- 进场时携带游戏内3天的燃料。
- 占所有飞机的2.5%。

重型飞机具有以下特性：
- 进场时携带游戏内4天的燃料。
- 占所有飞机的30%。

中型飞机具有以下特性：
- 进场时携带游戏内3.5天的燃料。

# 风向系统

风向会影响飞机的起降性能。当飞机在顺风中降落时，复飞几率会提高。当飞机在顺风中起飞时，拒绝起飞几率也会提高。你可以在屏幕左上角查看当前风向。

<img src="img/windsock_cn.png" width=20% height=20%>

起飞降落具有以下特性:
- 当飞机在顺风中着陆时，复飞概率将变得非常高。
- 当飞机在顺风中起飞时，拒绝起飞概率也变得非常高。
- 当风向与跑道成 90 度（侧风）或以下时，风向不会导致中断起飞或复飞。
- 顺风和侧风之间的复飞概率是非线性的。
- 较轻的飞机更容易受到风向影响。

# 特情
以下特殊事件平均每6天发生一次：
- 一架低油量飞机备降到本场，需要优先安排降落。

<img src="img/fuel_cn.png" width=20% height=20%>

- 跑道关闭后，不能再安排新的起飞和进近。正在进近且尚未接地的飞机会复飞，已接地或已经开始起飞滑跑的飞机继续滑跑。

<img src="img/runway.png" width=20% height=20%>

- 进入恶劣天气区域按闯入禁飞区处理。未在进近的飞机可自动爬升到高<img src="img/high.png" width=2% height=2%>。

<img src="img/weather.png" width=20% height=20%>

- 一架离场飞机遭遇引擎故障，需要立即返场。

<img src="img/return.png" width=20% height=20%>

<img src="img/return2.png" width=20% height=20%>

# 其他特性
- 除沙盒模式外，开局额外获得 3 个停机位。
- 升级间隔减半。
- 飞出地图边界会扣一次禁飞区违规次数。若只剩最后一次，游戏结束。
- 放置或指向航点、空中走廊时，按当前绑定的重命名键（默认 `Space`）即可改名。

<img src="img/waypoint_name_cn.png" width=100% height=100%>
