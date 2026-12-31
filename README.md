# 鲸鱼娘 · 上证指数桌宠（dsh-pet-stock）

DSH 插件显示名为 **鲸鱼娘 · 上证指数桌宠**；包名和插件 id 仍为 `dsh-pet-stock`。这是一只由 DSH 插件启动和管理的 **Windows 桌面悬浮鲸鱼娘**，常驻桌面并始终置顶。**双击**弹出上证指数最新点位；DeepSeek Harness 最小化或关闭到后台时，**单击**即可把主窗口弹回前台，并保持原来的最大化/全屏。

插件不再在 DSH 页面内绘制桌宠；DSH 的 Host 负责拉起并看管一个独立的原生透明窗口，因此桌宠不依赖页面是否最小化。

## 安装

- 在 DSH 插件市场搜索「鲸鱼娘 · 上证指数桌宠」或 `dsh-pet-stock` 一键安装。
- 也可以从 GitHub Releases 获取 `dsh-pet-stock-1.1.4.tgz`，在 DSH 插件页按本地包/插件包安装；有 DSH CLI 时可执行：`dsh plugin --profile desktop add https://github.com/lxin97/dsh-pet-stock/releases/download/v1.1.4/dsh-pet-stock-1.1.4.tgz`
- 本地开发目录可直接在 DSH 插件页添加。

目前仅支持 Windows 桌面版，且需要在 Windows 上运行 DSH。

## 交互

| 操作 | 效果 |
| --- | --- |
| 平时 | 桌面上只有一只 Q 版鲸鱼娘，始终置顶；每隔 3.2–5.6 秒自然眨眼一次。没有面板、按钮、文字或浮层 |
| 鼠标悬停 | 不显示任何文字或提示；光标不在角色区域时窗口鼠标穿透，不会阻挡下方桌面和其他窗口 |
| **单击** | 开始播放 12 帧挥手动画（同一段动画尚未播完时不会重播；不显示数字）。若 DSH 主窗口已最小化或隐藏，则在系统双击判定间隔结束后通过 DSH 桌面程序自己的系统托盘“打开”回调唤回并前置 DeepSeek Harness 主窗口，并保留原有最大化/全屏状态；DSH 可见时只挥手，不移动或唤回窗口 |
| **双击** | 不重播挥手动画；只在头顶上方以**纯数字**显示指数点位（如 `3610.97`），向上飘并在 **1.5 秒**内渐隐移除。再次双击会替换当前数字，不会叠加多个。无可用行情时显示 `--`；DSH 最小化时双击也只显示数字，不会唤回窗口 |
| 按住并拖动 | 移动超过 5px 后切换为图集里的“被拎起”举手帧 `jump-13`，跟随鼠标移动，并随水平位移倾斜（最多 ±9°）；松手后播放落地帧站好，不产生数字 |
| 位置 | 默认在屏幕右下角，可拖动到任意位置；DSH 退出或插件重新启用后回到右下角（不持久化位置） |

每次单击都会立即挥手，所以单次点击不是静默的；只有 DSH 最小化或隐藏时的“唤回窗口”会等待系统双击时间（Windows 默认约 500ms，以系统设置为准），避免把双击误判为单击。双击判定还要求第二次鼠标按下紧邻第一次点击的位置（实现中保留 Windows 双击区域并至少有 ±8px 容差）；唤回与否以第一次点击时的 DSH 窗口状态为准。双击不会重播挥手动画；连续快速点击时，正在播放的挥手动画不会从头重启，数字浮层也始终只保留最新一个。双击在 DSH 最小化时也有效，并且**不会**顺带展开 DSH。插件显示名包含“上证指数”，但桌宠画面上只浮出纯数字，不显示名称标签。

## 启用与停用

`dsh-pet-stock` 是 DSH Host 插件 bundle（`package.json` 的 `dsh.bundle`）。在 DSH 插件页启用后，Host 会启动 `native/PetStock.exe`；停用插件或卸载后，Host 会结束桌宠进程并停止行情轮询。退出 DSH 时桌宠也会随之关闭。

本插件要求 DSH `^0.4.0-rc.2`，当前针对 Windows 10/11 x64 桌面版验证。桌宠窗口使用 Windows 自带的 .NET Framework 4.x WPF；没有额外运行时安装步骤。

## 数据与隐私

- 指数点位来自腾讯公开行情接口（`https://qt.gtimg.cn/q=sh000001`，固定查询上证指数 `sh000001`），由 DSH Host 使用 Node 内置 `node:https` 请求。
- 插件启用期间，Host 约每 **5 秒**刷新一次，**即使 DSH 主窗口最小化也继续**；宿主缓存为 2 秒。
- Host 将最新的 `1|价格|涨跌幅`（无可用行情时为 `0||`）写入本地临时缓存 `%LOCALAPPDATA%\dsh-pet-stock\quote-<Host PID>.txt`，桌宠窗口只读取这个本地文件；桌面宠物本身不访问网络。每个 DSH Host 使用独立的缓存文件，互不覆盖。
- 停用插件会结束桌宠进程并停止轮询，同时删除行情缓存。宿主不会向行情提供方发送本地文件、对话内容或账号信息；直接请求会让行情提供方收到常规网络信息（如 IP 地址）。
- 排错日志位于 `%LOCALAPPDATA%\dsh-pet-stock\pet-<Host PID>.log`，记录启动、单击/双击、恢复事件、错误，以及当前浮出的纯数字点位（公开行情数值）；在启动 DSH 前设置环境变量 `DSH_PET_STOCK_DEBUG=1` 时还会记录拖拽调试事件。日志不记录对话内容或界面正文。
- 本插件不注册工具、不发模型请求、不提供投资建议。

## 形象与素材许可

角色是社区同人形象 **DeepSeek 鲸鱼娘**（社区昵称“大肥鱼”）。

- 角色原型：**上善无形**「溟月」
- 蓝白女仆二设：**ZipZipPipe**
- 社区图集：[DeepSeek 鲸鱼娘 · 角色图集](https://iphsiibl.github.io/deepseek-whale-girl-gallery/)（仓库：[Iphsiibl/deepseek-whale-girl-gallery](https://github.com/Iphsiibl/deepseek-whale-girl-gallery)）
- 桌宠动作素材：**YunYueSama** 的 [codex-deepseek-pet](https://github.com/YunYueSama/codex-deepseek-pet)

必须保留的素材署名：

```text
作者：YunYueSama
仓库：https://github.com/YunYueSama/codex-deepseek-pet
```

本插件使用上述仓库中的 21 张动作帧，由源图集裁切缩放后转为 212×256 透明 PNG（`assets/pet-png/`）：待机/眨眼 `idle-0`–`idle-2`，挥手 12 帧，拎起/落地 `jump-13`、`jump-19`–`jump-31` 等 6 帧。图标由 `idle-front-512.webp` 第 0 帧头部裁切、缩放为透明 PNG。**素材已作修改**，但没有重画角色，也未复制 YunYueSama 仓库的源代码。详细署名、来源帧和许可边界见 [NOTICE.md](NOTICE.md)。

角色形象按 **CC BY-NC-SA 4.0** 授权：需要署名、**不得用于商业用途**、改编作品须以相同方式共享。本插件及其派生素材按该许可提供，与深度求索（DeepSeek）官方无隶属或背书关系。完整许可文本随包保存在 [`licenses/`](licenses/)；YunYueSama 对其有权授权的新增贡献适用《大肥鱼项目署名许可 1.0》，其与底层角色设计的权利边界见 [`licenses/YunYueSama-ASSET_LICENSE.md`](licenses/YunYueSama-ASSET_LICENSE.md)。

## 技术说明

- Host 半：`index.js` 启动 `native/PetStock.exe`，把帧目录、行情缓存文件、Host PID、DSH 主进程 PID 和日志路径传给桌宠；进程退出时会按退避策略自动重启；插件卸载时结束桌宠进程。`quote.js` 负责腾讯公开行情的请求、解析、2 秒缓存与并发去重，不引入第三方依赖。
- 桌宠窗：`native/PetStock.cs` 编译为约 29KB 的 Windows WPF 可执行文件（`/target:winexe`，只依赖系统自带的 .NET Framework 4.x）。窗口为透明无边框、始终置顶、不进入任务栏、不抢焦点；通过 `user32` 接口按 PID 定位 DeepSeek Harness 主窗口，并在第一次单击时记录它是否已最小化或隐藏。一次单击的计时结束时，如果窗口仍处于隐藏/最小化状态，桌宠用 `Shell_NotifyIconGetRect` 找到 DSH 的系统托盘图标，再向 DSH 的 `Electron_NotifyIconHostWindow` 发送 Electron 的托盘点击回调消息（`WM_APP + 1`，`WM_LBUTTONDOWN`），等同于用户点击托盘图标，由 DSH 自己的 `focusPrimaryWindow()` 执行 `window.restore()/show()/focus()`。这样不会绕过 Electron 的隐藏/显示状态：页面输入保持正常，并且窗口原有的最大化/全屏状态会被保留。窗口带 `WS_EX_TRANSPARENT` 鼠标穿透切换，只在光标位于角色矩形区域时接收鼠标事件。
- 交互节奏沿用原桌面版：待机眨眼为 85/95/65/180ms，单击立即开始播放 12 帧挥手动画，正在播放时不会因连续点击从头重启；双击只弹出数字浮层，不重播挥手动画；拖拽使用 `jump-13`，落地为 19→21→23→27→31。数字浮层由 16ms 的 DispatcherTimer 驱动上飘与淡出，1.5 秒后从画布移除；新数字会立即替换旧数字。
- 原生桌宠源码随包提供（`native/PetStock.cs`）。维护者可在 Windows PowerShell 5.1 下运行 `scripts/build-native.ps1` 重新编译。

## 已知边界

- 仅支持 Windows 桌面版；DSH 页面里的 Web 覆盖层已被移除，浏览器单独访问 DSH Web UI 不会看到桌宠。
- 桌宠位置不跨 DSH 进程持久化；每次启用从右下角开始。拖拽范围限制在当前虚拟桌面内。
- 如果 DSH 主进程的主窗口无法被找到（例如由特殊包装器启动），桌宠仍会显示，但最小化时的单击唤回不会生效。
- Windows 的前台窗口规则可能让恢复后的 DSH 窗口只显示而无法置前；正常情况下单击后主窗口会恢复并获得前台。
- 最小化/后台唤回依赖 DSH 的系统托盘图标。如果 DSH 使用了不创建托盘图标的启动方式，或主进程没有 `Electron_NotifyIconHostWindow`，单击唤回不会生效；Windows 桌面版 DSH 默认会创建该托盘图标。
- 桌宠可执行文件未做代码签名；部分安全软件可能要求放行。程序只存在于插件目录内，由 DSH Host 直接启动。
- 行情来自第三方公开接口，可用性和数值准确性受上游影响；无可用行情时显示 `--`。
- 角色素材仅适合个人、非商业使用；商用需先取得角色原作者及素材权利人的授权。
