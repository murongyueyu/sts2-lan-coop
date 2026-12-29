# STS2 LAN Co-op · 局域网四人联机（正版 / 离线 / 安卓）

面向《杀戮尖塔 2》（Slay the Spire 2）的**局域网 / 地址直连四人合作 Mod**。让最多四名玩家通过实体局域网、虚拟组网（Radmin）或 UDP 穿透（樱花）进入同一个合作房间。

![license](https://img.shields.io/badge/license-GPL--3.0-blue)
![version](https://img.shields.io/badge/version-0.9.0--alpha.9-orange)
![game](https://img.shields.io/badge/game-v0.111.1%20%7C%20v0.114.0%20%7C%20v0.115.0-green)
![platform](https://img.shields.io/badge/platform-Windows-lightgrey)

> English: a LAN / direct-IP co-op mod for *Slay the Spire 2*, **game v0.111.1, v0.114.0 and public-beta v0.115.0** (0.9.0-alpha.9 was retested on v0.115.0 only, in an isolated Windows environment; older builds remain listed but were not retested), supporting both **Standard and Dread multiplayer rooms** (multi-save library, saved-role takeover, group quick reload, defeat retry/keep/delete choices, and working-save lease protection) plus **Stamethyst Android handshake compatibility (`STA-N1`)** and UTF-8 BOM fixes. All players in a room must run the same game and mod versions. Steam, offline (non-Steam) builds and Android guests are supported. Android hosting, real Android Stamethyst devices, and full cross-device Dread runs are untested on real devices. Phone hosts never distribute mods. GPL-3.0.

## 安装（下载即用）

1. **退出游戏**，备份整个游戏用户存档目录。建议先使用独立测试配置。
2. 从本页 [Releases](https://github.com/murongyueyu/sts2-lan-coop/releases) 下载，或点右上角绿色 `Code` → `Download ZIP`。
3. 解压后，把 `sts2_lan_coop` **整个文件夹**放进游戏的 `mods` 目录：
   ```
   你的游戏目录/mods/sts2_lan_coop/
   ├── sts2_lan_coop.dll       程序本体
   ├── sts2_lan_coop.json      清单
   ├── Apply-ModSync.ps1       模组同步的本地应用助手（勿删）
   ├── Organize-Workshop.ps1   工坊数字目录整理/恢复助手（Windows）
   ├── LICENSE
   └── README.md               操作说明
   ```
4. **禁用外部 QuickSL**（本版已内置快速 SL，两套同时开会冲突），然后**完整重启**游戏。
5. 进入多人菜单，点右上角「局域网 / 直连 · 4 人」。

> ⚠️ 所有参与者必须使用**同一个** Mod 版本与**同一个**游戏版本。旧版本、手机内置 LAN 无法加入本版房间。

建房、续局、换人、快速 SL 和模组同步的完整操作说明见 [sts2_lan_coop/README.md](sts2_lan_coop/README.md)。

## 用途

《杀戮尖塔 2》的多人模式依赖 Steam 网络。当朋友不在同一个 Steam 环境、想直接走局域网、或者需要跨网络联机时，原版没有可用的连接入口。

本项目补上这个入口：在游戏内提供「局域网 / 直连 · 4 人」面板，复用原版 ENet/UDP 的建房与加入流程，让 2–4 名玩家在同一个可达地址上开一局合作。

| 问题 | 本项目提供的做法 |
| --- | --- |
| 原版只有 Steam 联机 | IPv4 / 域名直连，可配置 UDP 监听端口、复制网卡与樱花外部地址、记住最近成功连接 |
| 想在手机上和朋友一起玩 | **Android（Sts2MobileLauncher / Stamethyst）**：作为客机加入（0.9.0-alpha.9 起兼容 Stamethyst `STA-N1` 握手扩展，无需关闭启动器本地联机补丁）、参与全员快速 SL、比较/下载主机模组包后手动导入；0.9.0 起**试验性支持手机做房主**（建房、续局、快速 SL，不分发模组） |
| 想在局域网开恐惧模式（Dread） | 创建房间页支持切换**恐惧模式（Dread）**（需全员已解锁），完整支持多存档库、角色接管续局、全员快速 SL、团灭失败三选一与工作槽防覆盖保护 |
| 一局结束就得重开 | 每局独立命名存档 + 「继续多人对局」列表，可重命名后接着打 |
| 朋友退坑后存档就废了 | 客机可**接替**离线朋友的角色，或彼此**互换**；进度完整保留，不需要原朋友在线 |
| 打崩了要全员重开房间 | 「快速 SL · 全员重载」：暂停菜单一键或 `Ctrl+F8`，**保留连接和当前角色**回到最近保存点 |
| 各人装的模组版本不一样，进不去房间 | **主机模组同步**：比对主机与客机的模组清单，按主机版本直传同端口版本包，退出后由助手事务式安装并可回滚 |
| 装了 Ritsu 系模组后开局黑屏/卡选角 | **Ritsu 扩展网络互通**：保留第三方扩展网络帧与接收顺序，保护旧大厅回调；不改第三方 DLL |
| 玩模组版时原版解锁进度不生效 | **共用解锁**（可选、默认关闭）：加载模组进度时合并原版解锁，保存时导出新增解锁；对局、战绩与成就记录仍然各自独立 |
| 不知道队友是谁 | 昵称随会话同步，显示当前实际操作者 |
| 游戏更新后旧 Mod 失效 | 同一 DLL 支持正式版 **v0.111.1**、测试版 **v0.114.0** 与 **v0.115.0**；同一房间内仍须使用相同游戏版本 |
| 想要原版风格的联机入口 | **Steam 联机 / 局域网 · 直连**并列页签；LAN 页提供创建房间、加入房间、继续对局与联机设置 |
| 旧存档客机角色不好接 | 独立**角色接管卡片页**：主机锁定、已占用禁选、金色选中与卡组/遗物摘要，确认前复查并由主机最终预留 |
| 单人也要快速SL和多存档 | 单人普通冒险独立**快速SL**、**单人多存档**与按局删除；每日/自定义模式保持原版 |
| 保存后工作档报冲突 | 扩展追加写入不再误报；冲突时「处理工作档冲突」**先完整备份主档、backup 与租约，再恢复**，未知数据只留备份 |
| 失败后只能重开 | 单人/LAN 失败后可**保留退出、读档重试或删除退出**；最终胜利或确认放弃时自动清理本局续玩存档 |
| 改 Mod 就绕开校验 | 保留原版版本、玩法 Mod 与模型哈希检查，不静默忽略差异 |

## 截图

![局域网 / 直连菜单](images/lan-menu.png)

![旧存档角色接管卡片](images/role-takeover.png)

![多人存档详情](images/save-details.png)

![暂停菜单快速SL](images/quick-sl.png)

![单人多存档](images/solo-saves.png)

![工作档冲突恢复确认](images/conflict-recovery.png)

![单人失败三选一](images/solo-defeat-choice.png)

![LAN 主机失败三选一](images/lan-defeat-choice.png)

## 当前状态

**alpha 开发版；Android 客机联机已支持并开放，跨网络整局与不同启动器版本仍以实际反馈为准。**

- **0.9.0-alpha.9（当前，试验版）**，包含此前未单独发布的 alpha.8：
  - **修复 0xEF / UTF-8 BOM 报错**：Windows PowerShell 5.1 同步与工坊整理助手（`Apply-ModSync.ps1`、`Organize-Workshop.ps1`）统一改写无 BOM UTF-8；Mod/Core 统一容忍磁盘遗留带 BOM 文件，损坏日志不再阻断局域网面板打开。
  - **兼容 Stamethyst 启动器握手扩展（`STA-N1`）**：主机握手不再写死 77 字节总长，兼容在 netId 后或令牌后插入的扩展字节（仍仅交前 9 字节给原版），同时彻底脱敏任意长度握手日志；安卓 Stamethyst 客机无需再关闭启动器本地联机补丁。
  - **新增恐惧模式（Dread）完整联机支持**：支持且已解锁恐惧模式的游戏版本可在局域网创建/加入恐惧模式房间，完整接入多存档库、角色接管续局、全员快速 SL、团灭失败三选一、终局自动清理与工作槽防覆盖保护；新建与续局/接管均强制校验原版恐惧模式解锁，不篡改原版连胜统计。
  - 电脑端在 v0.115.0 隔离环境通过核心 97 项、PowerShell 助手 17 项、原生 API 189 项 0 缺失、恐惧模式 4 进程全套 65 项，以及 UI+BOM、4 人联机 + 模拟 Stamethyst、快速 SL、多存档、退房恢复与 BOM 模组同步回归。准入 6 / SL 3 / 同步 2 / Schema 2 保持不变，建议全员同步更新到本版。

**尚未实测（可能有问题，请先备份存档，欢迎带日志反馈）：**

- 真实 Android Stamethyst 手机客机直接连接（本版仅在 Windows 隔离环境模拟测试了 `STA-N1` 握手包）。
- 跨设备/真机打完一整局恐惧模式（Dread）与手机房主恐惧模式。
- 手机做房主时的续局、快速 SL、失败读档重试；手机锁屏、来电、切后台、切换网络后的表现。
- 手机客机连接手机房主，包括模组不一致时的弹窗。
- 手机热点直连：唯一一次真机测试没有连上，原因未查明，建议改用樱花 UDP 隧道。
- 虚拟组网与跨网络打完整一局、真实 Steam 好友邀请、第三方模组组合。
- Blitz 模式（本版不开放）；除 v0.115.0 以外的游戏版本在本版没有重新运行测试。

- **0.9.0-alpha.7**，包含此前未单独发布的 alpha.5 与 alpha.6：
  - 加入页和设置页的按钮不可用时会写明原因，操作结果固定显示在页面下方（issue 1）。
  - 修复开局期间客机掉线时房主报错、对局可能收不到“玩家离开”的问题。
  - 手机房主不分发模组；客机与手机房主模组不一致时，弹窗列出缺少、版本不同、未启用和本机多出的玩法模组。
  - 旧格式联机存档的迁移备份在验证通过 7 天后自动回收。
  - 电脑端在 v0.115.0 隔离环境回归 27 组场景 980 项及主机模组同步通过（手机房主为电脑模拟）。全员必须使用同一 Mod 版本，不能与 alpha.4 混用。

- **0.9.0-alpha.4**：适配测试版 v0.115.0（进度存档新格式下的共用解锁）。电脑端在 v0.115.0 隔离环境完整回归：四人联机、断线恢复、存档与角色接管、快速 SL、单人存档、共用解锁、失败与结束处理共 837 项及主机模组同步通过；其他游戏版本、手机真机与跨网络未复测。安卓房主功能与 alpha.3 相同。

- **0.9.0-alpha.3**：安卓手机可做房主——建房、继续对局、快速 SL、失败读档重试；支持正式版 v0.111.1。真机仅验证过（alpha.2）经樱花隧道建房、电脑进房并开局进入战斗；**手机续局与快速 SL 未做任何运行测试**，本版只跑了核心逻辑检查与构建。手机热点直连目前可能连不上；手机房主不分发模组；切后台可能掉线。欢迎附启动器日志反馈。

- **0.8.0-alpha.11**：适配 v0.114.0，修复该版本下客机加入旧存档房间时角色接管页崩溃，共用解锁支持新进度格式；包含此前未单独发布的 v0.113.1 支持。

- **0.8.0-alpha.9**：适配 v0.113.0 的联机菜单、入房和结算；通过 Windows 四人开局、The Fool 快速 SL、失败重试和模组同步验证。v0.107.1 / v0.111.0 和 Android 真机未复测，Blitz 与 Dread 未验收。

- **0.8.0-alpha.8**：单人/LAN 失败后三选一——保留退出、读档重试、删除退出；最终胜利或确认放弃自动清理本局续玩存档。准入 6、SL 3，与 alpha.6 及更早版本不兼容，全员必须统一 alpha.8。另含 alpha.6 的 UTF-8 BOM 清单与 `v3.4.7` 依赖版本修复、alpha.4 的局内状态一致性与失步归档保护。

- **0.8.0-alpha.6**：在 alpha.3 基础上修复旧 LAN 存档的续局／快速 SL／单人加载——Ritsu 与 JmcModLib 存档文档附着缺失、章节 4/3 进度差异、开局 `settings_sync` 丢失；检测到双端失步后保留有效归档，并阻止未知工作档在重启后自动导入；修复依赖版本号带 `v` 前缀（如 `v3.4.7` 对 BaseLib）被误判为「版本不满足要求」；修复 BaseLib 等 UTF-8 BOM 模组清单被跳过导致的「未找到可核验清单」。新增最近 160 条局内诊断。核心 86 项测试通过；准入5、SL2、同步2、Schema2 保持，但全员须统一 alpha.6。

- **0.8.0-alpha.3**：原版风格 Steam/LAN 并列菜单、旧存档角色接管卡片、暂停菜单快速SL、单人快速SL与单人多存档、按局删除和终局清理；本版修复扩展保存后的工作档误报，新增显式确认的冲突恢复。核心77项、JMC/Ritsu 两进程78项、渲染UI27项通过，双版本 API 各173引用0缺失。

- 已在本机以真实引擎 + 四个独立游戏进程验证到首个 MapRoom，并覆盖满员拒绝、端口占用、取消、准备同步、存档与快速 SL。
- 主机模组同步已实现同端口版本包传输、完整文件校验、进度/取消/断点缓存、退出后事务式应用与恢复；**自动应用为 Windows 专用**，Android 客机可比较、下载主机包到本机缓存，退出后用启动器手动导入。
- 共用解锁默认关闭，只作用于当前账号同编号存档栏，关闭开关**不会撤销**已合并的进度；开启前请确保已备份。
- alpha.8 的单 DLL 双版本记录：同一份 DLL 在 v0.107.1 与 v0.111.0 上加载，运行时探测接口差异；**两个版本之间不能互联**，命名存档记录来源游戏版本，不跨版本强载载荷。
- **四个进程不等于四台设备。** 实体局域网、Radmin、樱花穿透与完整一局的跨设备、跨网络验收仍在进行；Android 客机联机已支持。
- **现已支持 Android（Sts2MobileLauncher）客机联机**：手机可查看房间、认领角色并加入 Windows 房主，参与/申请全员快速 SL，并比较、下载主机模组包后手动导入；手机端需同游戏版本与同 Mod 版本。手机建房与续局为试验功能（见上方当前版本说明）；共用解锁与模组自动应用仍仅 Windows。
- 不依赖 Steam 联机服务：正版 Steam、离线/非 Steam 构建与 Android 客机都可尝试；离线构建未逐版本验收，本 Mod 不含破解或绕过 DRM 内容。
- 快速 SL 的效果参照手动保存退出再继续：未持久化的操作可以重做，但不保证所有选项重置，也不保证随机结果改变。
- 手机模组导入包使用独立模组目录并按文件逐个核验；Windows 可整理/恢复工坊数字目录，整理前确认并备份。
- 同步改用独立短连接：等待确认、本地核验与打包不再占用同一连接；Ritsu 扩展网络互通与旧大厅回调保护已加入。

暂不支持：游戏中途加入、人数变化、房主迁移、密码房、自动搜房、自动重连、跨版本互通、独立服务器。

## 组网方式

游戏资料与 Mod 资料共用一个 UDP 端口（默认 `33771`），不需要另开端口。

- **实体局域网**：填写房主可达的局域网 IP。
- **Radmin**：加入同一虚拟网络，填写房主 Radmin IP 和监听端口。
- **樱花**：房主建 UDP 隧道并映射游戏监听端口；客机填节点域名和外部 UDP 端口。面板可保存/复制外部地址，但不会自动创建隧道。

## 从源码构建

需要 .NET 9 SDK，以及**合法拥有**的游戏安装目录（本版发布产物使用 v0.115.0 引用构建）。

```powershell
dotnet build src/Sts2LanCoop.Mod/Sts2LanCoop.Mod.csproj -c Release -p:GameDir="C:\你的游戏目录"
```

产物为 `src/Sts2LanCoop.Mod/bin/Release/net9.0/sts2_lan_coop.dll`，与 [sts2_lan_coop.json](sts2_lan_coop/sts2_lan_coop.json) 放进同一个 `sts2_lan_coop` 文件夹即可使用。

也可以在项目根目录放一个 `Game.local.props` 配置 `GameDir`（该文件已被 `.gitignore` 忽略）。构建不会自动安装到游戏，也不改防火墙。

## 目录结构

| 路径 | 内容 |
| --- | --- |
| `sts2_lan_coop/` | **可直接使用的 Mod 包**（DLL + 清单 + 同步助手 + 说明） |
| `src/Sts2LanCoop.Core` | 与游戏无关的基础逻辑：端点、配置、网卡、存档目录、控制消息与模组同步协议 |
| `src/Sts2LanCoop.Mod` | 游戏 Mod 工程：原版 ENet 与大厅接入、选角、保存归档、快速 SL、模组同步、中文 UI |
| `images/` | 截图 |

## 许可证

本项目以 [GNU General Public License v3.0](LICENSE) 发布。你可以自由使用、修改和分发，但基于本项目的衍生作品必须同样以 GPL-3.0 开源。

## 免责声明

本项目是《杀戮尖塔 2》的第三方粉丝 Mod，与 Mega Crit 及游戏发行方无任何隶属或授权关系。

- 不包含、不分发游戏本体、美术资源、音频、破解文件或授权验证绕过手段。
- 《杀戮尖塔 2》及相关商标、版权归其各自权利人所有。
- 编译源码需要你合法拥有的游戏安装副本；构建过程只引用其中的 DLL，不会复制或再分发。
- 使用本 Mod 导致的存档损坏、进度丢失或账号风险由使用者自行承担。**请务必备份存档。**
