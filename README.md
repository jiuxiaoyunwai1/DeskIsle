# 桌屿 · DeskIsle

<p align="center">
  <img src="./Bundle/AppIcon.png" width="128" alt="桌屿 DeskIsle 应用图标（25时风格）" />
</p>

桌屿是一款桌面小组件应用：把常用应用按工作、学习或娱乐分组摆在桌面上，**在中号和大号文件夹里单击图标就能启动应用**；另外提供时钟与日期组件（数字时间、模拟表盘、月历）。

**v1.1.0（macOS & Windows 双端同步）新增「登录时启动」、自定义组件图标与「世界计划 · 25时」风格新图标** · [查看更新日志、升级步骤与文件路径](./CHANGELOG.md)

桌屿目前提供 **macOS** 与 **Windows** 两个平台的原生实现，功能与交互保持一致：

| | macOS 版 | Windows 版 |
| --- | --- | --- |
| 源码位置 | 仓库根目录（`Sources/`、`Package.swift`） | [`windows/`](./windows) |
| 技术栈 | Swift 5.9+ / SwiftUI + AppKit | C# / WPF + .NET 8（无第三方依赖） |
| 系统要求 | macOS 14 或更高 | Windows 10/11 x64 |
| 构建 | `zsh ./构建.command` | `cd windows` → `powershell -ExecutionPolicy Bypass -File .\build.ps1` |
| 产物 | `桌屿.app`（本机构建） | `windows\dist\DeskIsle\DeskIsle.exe`（自包含单文件；也可从本仓库 Releases 下载） |
| 详细说明 | 见下方「macOS 版」 | [`windows/README.md`](./windows/README.md) |

![桌屿管理窗口（macOS）：中号文件夹预览、尺寸和配色选项，以及应用排序列表](./管理界面.jpg)

![桌屿管理窗口（Windows）](./windows/docs/screenshots/manager.png)

## 平台对照

| 维度 | macOS 版 | Windows 版 |
| --- | --- | --- |
| 桌面组件窗口 | AppKit `NSPanel`（`.borderless` + `.nonactivatingPanel`，`desktopIconWindow` 层级） | WPF 无边框透明窗口 + 原生样式 `WS_EX_NOACTIVATE`、`WS_EX_TOOLWINDOW`，Z 序贴底（`HWND_BOTTOM`） |
| 桌面层行为 | 位于普通应用窗口下方，可在多个桌面空间显示（`canJoinAllSpaces`） | 位于普通窗口下方、桌面之上；不随 Windows 虚拟桌面固定显示（系统限制） |
| 应用发现 | 扫描 `/Applications`、`/System/Applications` 等目录下的 `.app` | 扫描开始菜单（公共 + 当前用户 `Programs`）下的 `.lnk`，并补充常见系统应用兜底 |
| 应用去重标识 | Bundle ID（缺失时用路径） | 快捷方式目标路径（解析失败时用 `.lnk` 路径）；同一程序只出现一次 |
| 添加应用 | 搜索多选 / 访达拖入 `.app` /「浏览…」 | 搜索多选 / 资源管理器拖入 `.lnk`、`.exe`、`.cmd`、`.bat`、`.url` /「浏览…」 |
| 启动应用 | `NSWorkspace.openApplication` | `Process.Start`（`UseShellExecute`） |
| 状态区入口 | 菜单栏 `NSStatusItem` | 系统托盘 `NotifyIcon`（双击打开管理；菜单含新建/锁定/退出） |
| 配置文件 | `~/Library/Application Support/DeskIsle/widgets.json` | `%APPDATA%\DeskIsle\widgets.json` |
| 位置记录 | 显示器编号 + 距工作区左上角的偏移（点） | 显示器设备名 + 距工作区左上角的偏移（96dpi 逻辑单位） |
| 多显示器 / DPI | 按 `NSScreen.visibleFrame` 定位，跟随系统缩放 | 按每台显示器工作区定位，按显示器 DPI 换算物理像素（PerMonitorV2） |
| 外观与尺寸 | 六套配色；184×184 / 384×184 / 384×384；每页 8 / 16 个 | 与 macOS 版完全一致（同一套渐变十六进制色、强调色、尺寸与容量） |
| 时钟 | 跟随 macOS 本地时间与时区 | 跟随 Windows 本地时间与时区 |
| 登录启动项 | 默认不自动添加，可在管理窗口或菜单栏手动开启 | 默认不自动添加，可在管理窗口或托盘菜单手动开启（`HKCU\...\Run`，带 `--login` 静默恢复） |
| 依赖与体积 | Swift Package Manager，无第三方依赖 | 无第三方依赖；发布为单个自包含 exe（约 69 MB） |
| 测试入口 | `swift test`；`zsh Scripts/test-ui.sh` | 116 条核心断言 + 145 条界面自检；`windows\scripts\test.ps1` |

两个平台共有的交互与设计：

- **桌面应用文件夹**：三档尺寸——小（3×3 图标预览，超过 9 个显示 `+N`）、中（4 列 × 2 行，每页 8 个）、大（4 列 × 4 行，每页 16 个）；中/大号单击图标直接启动，小号单击展开；超过一页时用右上角箭头翻页；单击文件夹标题弹出全部应用；标题可拖动组件。
- **整理与管理**：管理窗口实时预览、自定义组件图标（24 款内置图标 / Emoji / 本地图片）、六套配色（月白、石墨、晴空、薄荷、藤紫、蜜桃）、隐藏应用名称、应用网格拖动排序、移除快捷方式、重命名、删除确认、重置位置、显示/隐藏、锁定所有组件位置、添加应用选择器（搜索 + 多选 + 浏览）。
- **时钟与日期**：跟随本地时间与时区，可选显示秒数；小号数字时间 + 日期，中号增加模拟表盘，大号再显示当月月历并标记今天（周一开头）。
- **本地与隐私**：无需账号、不联网、不上传应用列表或布局；配置保存在本机 JSON，损坏时自动备份为 `.bak` 并回退默认。
- 菜单栏 / 系统托盘常驻，关闭管理窗口后组件继续运行；退出时保存布局；首次使用不会自动添加登录启动项。

## macOS 版

### 快速开始

如果已经有本机构建的 `桌屿.app`，双击即可运行。首次启动时，桌面左上角会出现一个中号的「常用应用」文件夹，里面有 Safari、邮件、日历等本机应用。

#### 从源码构建

需要 macOS 14 或更高版本，以及带 Swift 5.9 或更高版本工具链的 Xcode。项目使用 Swift Package Manager，无第三方依赖。已在 Apple 芯片 Mac、macOS 15.2 和 Xcode 16.3 上验证。

1. 克隆仓库，或通过 GitHub 的 **Code → Download ZIP** 下载并解压源码。
2. 在终端进入包含 `Package.swift` 的目录。如果桌屿正在运行，先从菜单栏选择「退出桌屿」。
3. 依次执行：

```sh
zsh ./构建.command
open ./桌屿.app
```

构建脚本会编译程序、打包 `Bundle/AppIcon.png` 图标并绘制预览背景，在项目根目录生成 `桌屿.app`。生成的应用采用本机临时签名（ad hoc），未经 Apple 公证。仓库只包含源码和项目资源，下载源码后需要在本机完成构建。

### 使用桌面文件夹

| 尺寸 | 桌面布局 | 如何打开应用 |
| --- | --- | --- |
| 小 | 紧凑的图标预览 | 单击文件夹展开，再选择应用 |
| 中 | 4 列 × 2 行，每页 8 个 | 直接单击应用图标 |
| 大 | 4 列 × 4 行，每页 16 个 | 直接单击应用图标 |

应用超过一页时，点击组件右上角的左右箭头翻页。也可以单击文件夹标题，一次查看全部应用。

#### 创建和整理

1. 在管理窗口点击「添加小组件」→「桌面文件夹」。点击标题旁的铅笔图标可以改名，点击标题左侧的图标按钮可以自定义组件图标（支持内置符号、Emoji 或本地图片）。
2. 点击「添加应用」搜索并多选，或直接从访达把 `.app` 拖到桌面文件夹上。列表里找不到的应用可通过「浏览…」手动选择。
3. 在「文件夹应用」列表里拖动图标调整顺序。点击 `×` 只会移除快捷方式，原应用仍保留在 Mac 上。
4. 选择尺寸和配色。每个组件都可以单独设置，提供月白、石墨、晴空、薄荷、藤紫和蜜桃六种配色。中号和大号文件夹还可以隐藏应用名称。

#### 移动和管理

- **调整位置**：按住桌面组件的标题拖动。布局确定后，打开管理窗口左下角的「锁定位置」，即可防止误拖所有组件。
- **临时隐藏**：关闭「显示在桌面」即可隐藏选中的组件，应用列表和外观设置都会保留。
- **重新打开管理窗口**：关闭窗口后，桌面组件会继续运行。点击菜单栏的四格图标 →「管理小组件…」，或再次双击 `桌屿.app`。
- **退出**：从菜单栏选择「退出桌屿」，所有组件会随程序关闭。下次启动时会恢复上次的布局。

#### 开机自启（登录时启动）

在管理窗口左下角打开 **「登录时启动」**，也可以点击菜单栏的四格图标 →「登录时启动」。首次使用时，桌屿不会自行注册登录项。建议先把 `桌屿.app` 放到准备长期使用的位置，再从那里打开并启用该选项。

- 下次登录当前 Mac 用户账户时，桌屿会恢复桌面组件和菜单栏图标，管理窗口保持关闭。手动打开桌屿仍会显示管理窗口。
- 如果 macOS 要求批准，点击「打开登录项设置」，在「系统设置」→「通用」→「登录项与扩展」（部分系统称「登录项」）中允许桌屿。回到桌屿后，开关会显示系统当前的状态。
- 关闭开关可取消后续的自动启动，当前组件会继续运行。只退出程序会保留登录项设置。

### 时钟与日期

点击「添加小组件」→「时钟与日期」。时钟跟随 Mac 的本地时间和时区，可选择是否显示秒数。小号显示数字时间和日期，中号增加模拟表盘，大号还会显示当月日历并标记今天。

### 常见问题

**为什么在 macOS 的「编辑小组件」图库里找不到桌屿？**

桌屿使用 AppKit 的 `NSPanel` 在桌面层显示组件，由自己的管理窗口负责添加和编辑。组件位于普通应用窗口下方，可在多个桌面空间中显示。使用期间需要保持桌屿运行。

**更换显示器后，怎样找回组件？**

在管理窗口左侧选中组件，点击右上角的 `…` →「重置桌面位置」。该操作也会重新显示已隐藏的组件。

**移动应用后，原来的快捷方式还能用吗？**

桌屿会先检查保存的路径。如果路径失效，会尝试通过应用的 Bundle ID 重新定位。仍然找不到时，请从文件夹中移除原快捷方式，再添加当前位置的应用。

### 本地数据与隐私

桌屿在本机读取应用列表和图标，通过 `NSWorkspace` 打开应用。无需注册账号，程序不会上传应用列表或布局。配置文件保存在：

```text
~/Library/Application Support/DeskIsle/widgets.json
```

配置包含组件位置、显示器信息、外观、应用名称、路径和排列顺序。备份或恢复布局前请先退出桌屿。提交问题时，请留意配置文件中的本机路径和应用名称，避免公开个人信息。

### 开发与测试

| 入口 | 职责 |
| --- | --- |
| [AppDelegate.swift](./Sources/DeskIsle/AppDelegate.swift) | 启动流程、菜单栏和管理窗口 |
| [LoginItem.swift](./Sources/DeskIsle/LoginItem.swift) | 通过 `SMAppService.mainApp` 管理登录项，区分登录启动和手动打开 |
| [Desktop.swift](./Sources/DeskIsle/Desktop.swift) | 桌面窗口、标题拖动、多显示器定位和文件夹弹出面板 |
| [WidgetViews.swift](./Sources/DeskIsle/WidgetViews.swift) · [ClockFace.swift](./Sources/DeskIsle/ClockFace.swift) | 文件夹网格、翻页、时钟和月历 |
| [ManagerView.swift](./Sources/DeskIsle/ManagerView.swift) · [AppPicker.swift](./Sources/DeskIsle/AppPicker.swift) | 组件编辑、实时预览和应用选择 |
| [Applications.swift](./Sources/DeskIsle/Applications.swift) | 本机应用发现、图标缓存、拖放和启动 |
| [Models.swift](./Sources/DeskIsle/Models.swift) · [WidgetStore.swift](./Sources/DeskIsle/WidgetStore.swift) | 组件模型、布局计算和配置读写 |

在项目根目录运行单元测试，检查登录项状态、启动事件、应用列表、分页、排序、桌面布局和配置读写：

```sh
swift test
```

界面测试需要登录 macOS 图形桌面。若下载的源码丢失了脚本执行权限，先执行 `chmod +x ./构建.command`。

```sh
zsh Scripts/test-ui.sh
```

界面测试使用独立配置和专用的 `LaunchProbe.app`，验证管理窗口关闭后中、大号文件夹的单击启动、翻页、小号展开和组件显示状态。登录启动事件和登录项服务由测试模拟，不会改动当前账户的登录项。测试只向桌屿自己的窗口发送事件，无需授予辅助功能或录屏权限。

## Windows 版

Windows 版位于 [`windows/`](./windows) 目录，使用 **C# + WPF + .NET 8** 原生重写，无第三方依赖。完整的功能说明、使用提示、差异与测试细节见 **[windows/README.md](./windows/README.md)**；自检渲染的界面截图在 [`windows/docs/screenshots/`](./windows/docs/screenshots)，最近一次界面自检报告在 [`windows/docs/selfcheck-report.txt`](./windows/docs/selfcheck-report.txt)。

### 快速开始（Windows）

- **直接运行**：从本仓库的 [Releases](../../releases) 下载 `DeskIsle.exe`（Release 标签 `windows-v1.0.0`，自包含单文件、约 69 MB），双击即可；不需要安装 .NET。首次启动会在桌面左上角生成中号「常用应用」文件夹并打开管理窗口；关闭管理窗口后组件继续运行，双击托盘图标可重新打开。
- **从源码构建**（需要 Windows 10/11 x64 与 .NET 8 SDK）：

```powershell
cd windows
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

构建产物为 `windows\dist\DeskIsle\DeskIsle.exe`（自包含单文件）。

- **配置文件**：`%APPDATA%\DeskIsle\widgets.json`。移动组件、修改配色/尺寸、添加应用或锁定位置后会自动保存；损坏的配置会备份为 `widgets.<guid>.bak` 并回退默认。
- **全部自动化验证**：`cd windows` 后运行 `powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1`（单元测试 116 条 + 界面自检 145 条；自检截图与报告写入 `windows\test-output\selfcheck`，最近一次结果也保存在 `windows/docs/`）。

### Windows 版与 macOS 版的不同（摘要）

- **应用来源**：Windows 版从开始菜单读取 `.lnk` 并解析目标用于去重；macOS 版扫描 `.app` 并用 Bundle ID 识别。开始菜单找不到的应用可在 Windows 版通过「浏览…」手动选择或直接拖入。
- **状态区入口**：macOS 菜单栏图标 → Windows 系统托盘图标（`NotifyIcon`）；托盘菜单提供「管理小组件…」「新建桌面文件夹」「新建时钟与日期」「锁定/解锁组件位置」「退出桌屿」，双击托盘图标打开管理窗口。
- **配置位置**：`%APPDATA%\DeskIsle\widgets.json`（macOS 版为 `~/Library/Application Support/DeskIsle/widgets.json`）。
- **桌面层级**：Windows 版通过原生 `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW` 样式把窗口贴在普通窗口下方，不抢焦点、不进任务栏和 Alt+Tab；Windows 虚拟桌面切换时不会固定显示，Windows「显示桌面」/独占全屏应用等系统行为也可能让组件暂时被遮挡。
- **可拖入的文件类型**：`.lnk` / `.exe` / `.cmd` / `.bat` / `.url`（macOS 版为 `.app`）。
- **窗口外观**：Windows 版管理窗口使用系统原生标题栏与边框；组件内部布局、配色数值、预览场景与 macOS 版一致（湖景背景图为重新绘制）。
- **多显示器**：Windows 版按每台显示器的工作区保存/恢复位置并换算 DPI；开发机为单显示器 2560×1440 @150%，多屏环境尚未实测。
- **自动化验证**：Windows 版界面自检使用 `RenderTargetBitmap` 输出截图，并通过 WPF 事件 / 命中测试驱动核心交互，不需要截屏或辅助功能权限；未模拟系统级 OLE 拖放与全局键鼠输入。

## 致谢

- 设计与交互源自本仓库的 macOS 版（SwiftUI + AppKit）；Windows 版是其功能移植与 Windows 适配，两版共享配色、尺寸、分页、日历布局与交互约定。
