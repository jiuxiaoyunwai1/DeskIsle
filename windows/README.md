# 桌屿 · DeskIsle for Windows（WPF / .NET 8）

> 多平台总览与 macOS / Windows 平台对照见仓库根目录的 [README.md](../README.md)。

这是 [DeskIsle](https://github.com/jiuxiaoyunwai1/DeskIsle) 的 Windows 本地版：把常用应用按文件夹摆在桌面上，一键启动；另有时钟与日期组件（数字时间、模拟表盘、月历）。macOS 版用 SwiftUI + AppKit，Windows 版用 **WPF + .NET 8** 原生重写（无第三方依赖），界面、配色、尺寸与交互逻辑按 macOS 版移植，并按 Windows 的开始菜单、桌面、DPI 和托盘做了适配。

![管理窗口与桌面文件夹预览](./docs/screenshots/manager.png)

## 直接运行

从本仓库的 Releases 下载 `DeskIsle.exe`（标签 `windows-v1.0.0`；Windows 10/11 x64，单文件约 69 MB，自包含，不需要安装 .NET 运行时），双击即可运行。也可以按下方「从源码构建」自行生成 `dist\DeskIsle\DeskIsle.exe`。

- **首次启动**：桌面左上角出现一个中号「常用应用」文件夹（从开始菜单挑出的 8 个常用应用，例如 Edge、Chrome、文件资源管理器、记事本等），同时打开管理窗口。
- 关闭管理窗口后，小组件继续留在桌面运行。双击托盘图标，或右键托盘图标 →「管理小组件…」可以重新打开管理窗口。
- **退出**：托盘图标右键 →「退出桌屿」。退出时会保存布局。
- 小组件固定在所有普通窗口的**下方**（不会盖住正在使用的窗口），不出现在任务栏和 Alt+Tab 里，点击它也不会抢走其它窗口的焦点。

## 功能

| 功能 | 说明 |
| --- | --- |
| 桌面应用文件夹 | 三档尺寸：小（184×184，3×3 图标预览，超过 9 个显示 `+N`）、中（384×184，4 列×2 行，每页 8 个）、大（384×384，4 列×4 行，每页 16 个） |
| 启动应用 | 中/大号文件夹单击图标直接启动；小号单击展开面板；中/大号超出时用右上角箭头翻页，鼠标移到图标上有放大动效 |
| 查看全部应用 | 单击文件夹标题，弹出气泡面板列出全部应用；面板里的图标也可以点击启动 |
| 添加应用 | 「添加应用」打开选择器：搜索开始菜单里发现的本机应用、多选添加，或「浏览…」手动选 `.lnk` / `.exe`；也可以从资源管理器把 `.lnk` / `.exe` / `.cmd` / `.bat` / `.url` 直接拖到文件夹或管理窗口的「文件夹应用」区域 |
| 整理应用 | 管理窗口里 4 列应用网格，拖动图标调整顺序，悬停点 `×` 移除快捷方式（只移除快捷方式，不卸载应用）；列表随文件夹同步 |
| 时钟与日期 | 跟随 Windows 本地时间与时区；可切换显示秒数；小号数字时间+日期，中号增加模拟表盘，大号再增加当月月历（周一开头、圆形标记今天） |
| 外观 | 六套配色：月白、石墨、晴空、薄荷、藤紫、蜜桃（渐变背景 + 桌面半透明质感）；中/大号可隐藏应用名称 |
| 管理窗口 | 左侧组件列表 + 「添加小组件」菜单 + 锁定位置与登录时启动开关；右侧实时预览、自定义组件图标（24 款内置矢量图标 / Emoji / 本地图片）、尺寸分段控件、配色圆点、文件夹应用编辑器或时钟设置；标题可重命名；右上角「⋯」可自定义图标/重命名/重置桌面位置/删除 |
| 移动与锁定 | 按住组件**标题**拖动；锁定后所有组件不可拖动。右键组件或标题旁的 `⋯` 可切换尺寸、锁定、隐藏/显示、编辑组件 |
| 托盘常驻 | 管理小组件…、新建桌面文件夹、新建时钟与日期、锁定/解锁组件位置、登录时启动、退出；双击托盘图标打开管理窗口；单实例运行（再次启动会唤出已运行实例的管理窗口） |
| 本地配置 | `%APPDATA%\DeskIsle\widgets.json`，保存组件位置（显示器名 + 工作区偏移）、外观、应用名称/路径和顺序。损坏的配置会自动备份为 `widgets.<guid>.bak` 并回退默认，不会上传任何数据 |

## 使用提示

- **移动组件**：拖标题。位置会按「显示器 + 距工作区左上角的距离」保存；把组件拖出屏幕或换显示器后会被夹回工作区。原显示器不存在时回退到主显示器。
- **锁定**：管理窗口左下角「锁定位置」，或组件右键菜单 / 托盘菜单。锁定后标题仍可点击展开，但不会移动。
- **临时隐藏**：管理窗口标题右侧的「显示在桌面」开关，或组件右键菜单。隐藏会保留列表和外观设置；再次显示时如与其它组件重叠会自动挪到空位。
- **重置位置**：管理窗口组件列表右键 →「重置桌面位置」，会清空保存的位置并重新显示组件（与 macOS 版一致）。
- **找不到的应用**：如果快捷方式失效，启动时会提示「找不到“应用名”」。在管理窗口移除旧快捷方式后重新添加即可。

## 与 macOS 版的对应与差异

完整的平台对照表见仓库根目录的 [README.md](../README.md#平台对照)。摘要如下。

对应的部分：三档尺寸与每页容量、六套配色及渐变、分页、小文件夹 3×3 预览与 `+N`、标题拖动、锁定、隐藏/显示、重置位置、应用选择器（搜索 + 多选 + 浏览）、文件夹应用拖拽排序、时钟三档、月历、配置本地 JSON、托盘常驻、关闭管理窗口后组件继续运行。

Windows 适配 / 差异：

- 应用发现改为扫描 **开始菜单**（公共 + 当前用户 `Programs` 下的 `.lnk`），并补充常见系统应用兜底（文件资源管理器、记事本、计算器、画图、命令提示符）。扫描时会解析快捷方式目标用于去重（同一程序只出现一次）。
- 配置目录为 `%APPDATA%\DeskIsle\widgets.json`（macOS 版为 `~/Library/Application Support/DeskIsle/widgets.json`）。
- 菜单栏图标改为 **Windows 系统托盘图标**；退出、新建组件、锁定等入口在托盘菜单里。
- 窗口层级用原生 `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW` 并把窗口放到 Z 序底部（`HWND_BOTTOM`），达到「在桌面之上、普通窗口之下、不抢焦点、不进任务栏」的效果。
- 管理窗口使用 Windows 原生标题栏与边框，内部布局、配色、预览场景与 macOS 版一致；场景背景图是重新绘制的湖景图（不使用原项目的图片资源）。
- 暂不支持 macOS 的「所有桌面空间」固定；Windows 虚拟桌面切换时组件不会固定显示。Windows「显示桌面」/独占全屏应用等系统行为也可能让组件暂时被遮挡或最小化，这属于系统窗口管理行为。
- 多显示器：已按每台显示器的工作区保存/恢复位置并处理 DPI；开发机是单显示器 2560×1440、150% 缩放，多屏环境未实测。
- **开机自启（登录时启动）**：默认关闭，可在管理窗口左下角或托盘菜单手动开启；通过当前用户注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`（值名 `DeskIsle`，附带 `--login` 参数）在登录后静默恢复桌面组件，不自动弹出管理窗口。移动 `DeskIsle.exe` 位置前建议先关闭再重新开启。自定义组件图片保存在 `%APPDATA%\DeskIsle\icons\`。

## 从源码构建

需要 Windows 10/11 x64 与 .NET 8 SDK（Windows Desktop）。在 `windows\` 目录下运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会先跑核心单元测试，再发布自包含单文件 exe 到 `windows\dist\DeskIsle\DeskIsle.exe`。

（本机已装有本地 .NET SDK 时，可以把 SDK 放到 `windows\tools\dotnet`；`build.ps1` 会优先使用它，找不到时回退到 PATH 里的 `dotnet`。`tools\dotnet` 已被 `.gitignore` 忽略，不随仓库分发。）

手动命令：

```powershell
# 使用 PATH 中的 .NET 8 SDK（或先把 .NET SDK 放到 tools\dotnet 并设置 DOTNET_ROOT）
dotnet build .\DeskIsleWin\DeskIsleWin.csproj -c Debug
dotnet run --project .\DeskIsleWin.Tests\DeskIsleWin.Tests.csproj -c Debug
```

开发时可以用 `--config <路径>` 启动应用，把配置指到别处，不影响正式配置：

```powershell
dotnet .\DeskIsleWin\bin\Debug\net8.0-windows\DeskIsle.dll --config .\work\dev\widgets.json
```

## 自动化验证

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
```

- **单元测试**：`DeskIsleWin.Tests`（控制台程序，无第三方测试框架）共 **116 条断言**，覆盖分页与容量、移动语义、去重、布局夹取与空位搜索、JSON 往返、配置保存/重载/损坏备份、开始菜单目录发现与默认选应用、六套配色定义。
- **界面自检**：应用以 `--check-ui` 启动，在独立临时配置上运行 **145 条检查**，覆盖管理窗口尺寸与内容、桌面窗口样式（ToolWindow / NoActivate / 不进任务栏 / 位于管理窗口之下）、150% DPI 下的物理窗口尺寸与位置、渐变配色、分页与循环、应用启动（用无窗口的 `LaunchProbe.exe` 写标记文件，包括从弹出面板启动）、三档尺寸与配色切换、名称显示开关、显示/隐藏与重叠避让、锁定、重命名/删除对话框、应用选择器（搜索、选中、确认添加）、配置持久化与冷重载等。自检通过 `RenderTargetBitmap` 把自身窗口渲染为 PNG（`docs/screenshots/` 即出自最近一次运行），**不需要截屏/辅助功能权限，也不会抢占当前前台窗口焦点**。
- 最近一次验证结果：[docs/selfcheck-report.txt](./docs/selfcheck-report.txt)（发布后的单文件 exe 上 145 项全部通过，退出码 0）。
- 自动化未模拟真实的系统级 OLE 拖放（从资源管理器拖入、编辑器内拖动重排）；这两处通过模型层的 `WidgetStore`/`WidgetItem.Move` 测试与界面入口测试覆盖。也未发送真实全局鼠标/键盘输入（避免干扰当前桌面），启动探针点击通过 WPF 的按钮事件 + 命中测试（`VisualTreeHelper.HitTest` 确认磁贴中心命中按钮）验证。

## 项目结构

```text
windows\
  DeskIsleWin\                 应用源码（WPF，.NET 8，纯代码 UI，无 XAML 页面文件）
    Models.cs                  组件/应用/尺寸/配色/位置模型，分页与移动
    WidgetStore.cs             本地 JSON 读写、200ms 防抖保存、损坏备份
    AppCatalog.cs              开始菜单扫描、快捷方式解析、图标提取、启动
    DesktopLayer.cs            桌面窗口管理与定位（DPI 物理像素）、标题拖动
    WidgetFace.cs              组件外观：头部、文件夹网格/小号预览/空状态、拖放、菜单
    ClockFaceView.cs           数字时钟、模拟表盘、月历
    ManagerWindow.cs           管理窗口（侧栏、预览、外观、应用编辑器、时钟设置）
    AppPickerWindow.cs         应用选择器（搜索/多选/浏览）
    FolderContentsWindow.cs    应用文件夹弹出面板 + 弹窗定位
    Dialogs.cs                 重命名 / 删除确认对话框
    TrayService.cs             托盘图标与菜单
    AppController.cs           窗口/对话框/组件的协调
    Native.cs                  Win32 P/Invoke（窗口样式、显示器、DPI 等）
    Theme.cs / Icons.cs        配色、字体、矢量图标
    Program.cs                 入口、命令行参数、单实例
    SelfCheck.cs               --check-ui 自动化自检
    Assets\                    应用图标（.ico/.png）、湖景预览背景
  DeskIsleWin.Tests\           核心模型/存储/目录单元测试
  tools\LaunchProbe\           自检用的启动探针（启动时写标记文件）
  tools\make_assets.py         生成图标与湖景背景的脚本（Pillow）
  scripts\test.ps1             一键运行全部自动化验证
  build.ps1                    构建/发布脚本
  docs\screenshots\            自检渲染的应用截图
  docs\selfcheck-report.txt    最近一次界面自检报告
```

发布产物 `dist\DeskIsle\DeskIsle.exe` 由 `build.ps1` 生成，并作为 GitHub Release 附件发布，不提交进仓库。

## 隐私

- 不联网、不需要账号，不上传应用列表、图标或布局；所有数据只在本机。
- 只读取开始菜单快捷方式、应用路径与图标；启动应用通过 `Process.Start(UseShellExecute)`。
- 配置文件含本机路径与应用名称，如需公开分享配置请注意脱敏。

## 致谢

- 设计与交互源自本仓库的 macOS 版（SwiftUI + AppKit）。本目录是独立的 Windows 实现，不包含 Swift 源码的编译产物；配色数值、尺寸、文案与交互约定来自 macOS 版，其余 Windows 实现为本目录代码。
