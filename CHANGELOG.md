# 桌屿 · 更新日志

## v1.1.0 · 2026-12-30

**新增「登录时启动」、自定义组件图标与「世界计划 · 25时」风格应用图标**。开启自启后，下次登录当前 Mac 账户时，桌屿会自动恢复桌面组件和菜单栏图标，管理窗口保持关闭。需要调整组件时，双击 `桌屿.app` 或从菜单栏选择「管理小组件…」。

### 新版应用图标与自定义组件图标

- **应用图标**：升级为「25时、在Nightcord。」（Nightcord at 25:00）风格——深夜紫蓝空之世界背景、飘浮三角晶光、磨砂薰衣草玻璃文件夹、音频波形 / `25:00` 时钟 / 星芒小组件卡片与四格紫晶徽标，并同步更新 macOS 与 Windows 双端图标资源（`Bundle/AppIcon.png`、`windows/DeskIsleWin/Assets/app.ico`、`app.png`）。
- **自定义组件图标（macOS & Windows）**：在管理窗口点击标题左侧的图标按钮（或 `…` →「自定义图标…」），可为每个桌面文件夹或时钟组件选择 24 款内置图标、输入任意 Emoji / 字符，或选择本地图片（macOS 保存至 `~/Library/Application Support/DeskIsle/icons/`，Windows 保存至 `%APPDATA%\DeskIsle\icons\`），并同步显示在桌面组件标题栏、展开弹窗与管理侧边栏。
- **Windows 登录时启动**：在管理窗口左下角或系统托盘菜单勾选「登录时启动」，通过 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 附带 `--login` 参数静默恢复桌面组件，默认关闭不自动注册。

### 在哪里开启「登录时启动」

| 入口 | 操作路径 |
| --- | --- |
| 管理窗口 | 桌屿 → 左下角「锁定位置」下方 → 打开「登录时启动」 |
| 菜单栏 | 四格图标 →「登录时启动」 |
| macOS 系统设置 |  →「系统设置」→「通用」→「登录项与扩展」→「登录时打开」；部分系统版本的页面名为「登录项」 |

升级不会自动添加登录项。如果显示「待允许」，点击「打开登录项设置」，在系统设置中允许桌屿。回到桌屿后，开关会同步系统状态。关闭开关会取消下次自动启动，当前桌面组件仍可使用。

[查看开关位置截图](./管理界面.jpg) · [查看完整使用说明](./README.md)

### 从 v1.0.0 升级

1. 点击菜单栏的四格图标 →「退出桌屿」。
2. 获取新版源码，在终端进入含 `Package.swift` 的项目根目录，执行以下命令：

   ```sh
   zsh ./构建.command
   open ./桌屿.app
   ```

3. 确认原有组件已恢复，再按需开启「登录时启动」。如果打算把应用移到「应用程序」文件夹，请先退出桌屿、移动应用，再从新位置打开并启用登录项。

本次升级沿用原有的组件、配色、应用排序和桌面位置，无需迁移配置。登录项由 macOS 管理，单独复制 `widgets.json` 不会同步自启设置。

### 应用和配置路径

`~` 表示当前用户的个人文件夹。可以在访达按 `⇧⌘G`，粘贴目录路径后按回车。下表以项目保存在 `~/Documents/学习资料/opencode/DeskIsle/` 为例；如果源码放在其他位置，请替换项目根目录。

| 内容 | 路径 |
| --- | --- |
| 本地构建的应用 | `~/Documents/学习资料/opencode/DeskIsle/桌屿.app` |
| 移至「应用程序」后的应用 | `/Applications/桌屿.app`（仅手动移动后适用） |
| 组件配置 | `~/Library/Application Support/DeskIsle/widgets.json` |
| 构建脚本 | [构建.command](./构建.command) |
| 本更新日志 | `~/Documents/学习资料/opencode/DeskIsle/CHANGELOG.md` |

### 本次更新涉及的文件

以下路径相对于项目根目录，点击可查看对应文件。

| 路径 | 变化 |
| --- | --- |
| [Bundle/AppIcon.png](./Bundle/AppIcon.png) | 新增 1024×1024「25时、在Nightcord。」风格应用图标源文件 |
| [Scripts/DrawAssets.swift](./Scripts/DrawAssets.swift) | 构建时优先从 `Bundle/AppIcon.png` 生成全尺寸 `AppIcon.iconset` |
| [windows/DeskIsleWin/Assets/app.ico](./windows/DeskIsleWin/Assets/app.ico) · [app.png](./windows/DeskIsleWin/Assets/app.png) | 同步更新 Windows 版多分辨率应用图标与工具脚本 |
| [windows/DeskIsleWin/LoginItem.cs](./windows/DeskIsleWin/LoginItem.cs) · [Program.cs](./windows/DeskIsleWin/Program.cs) · [TrayService.cs](./windows/DeskIsleWin/TrayService.cs) | 新增 Windows 版登录时启动（`HKCU\...\Run` + `--login`）与模拟测试存储 |
| [windows/DeskIsleWin/Models.cs](./windows/DeskIsleWin/Models.cs) · [WidgetStore.cs](./windows/DeskIsleWin/WidgetStore.cs) · [Icons.cs](./windows/DeskIsleWin/Icons.cs) · [Dialogs.cs](./windows/DeskIsleWin/Dialogs.cs) · [ManagerWindow.cs](./windows/DeskIsleWin/ManagerWindow.cs) | 新增 Windows 版自定义组件图标（24 款矢量符号 / Emoji / 本地图片）、图标选择器与单元测试 |
| [Sources/DeskIsle/LoginItem.swift](./Sources/DeskIsle/LoginItem.swift) | 新增登录项注册、取消、状态检查和系统授权提示 |
| [Sources/DeskIsle/AppDelegate.swift](./Sources/DeskIsle/AppDelegate.swift) | 区分登录启动和手动打开，新增菜单栏开关 |
| [Sources/DeskIsle/Models.swift](./Sources/DeskIsle/Models.swift) · [WidgetStore.swift](./Sources/DeskIsle/WidgetStore.swift) · [WidgetViews.swift](./Sources/DeskIsle/WidgetViews.swift) | 新增 `WidgetIcon`（内置符号 / Emoji / 本地图片）持久化、缓存清理与组件渲染 |
| [Sources/DeskIsle/ManagerView.swift](./Sources/DeskIsle/ManagerView.swift) | 在管理窗口顶部新增自定义图标选择器，在左下角增加自启开关和授权入口 |
| [Bundle/Info.plist](./Bundle/Info.plist) | 版本更新为 `1.1.0`，构建号为 `2` |
| [Tests/DeskIsleTests/LoginItemTests.swift](./Tests/DeskIsleTests/LoginItemTests.swift) | 新增登录项状态、授权、失败处理和启动事件测试 |
| [Sources/DeskIsle/InterfaceCheck.swift](./Sources/DeskIsle/InterfaceCheck.swift) | 模拟登录启动，验证组件恢复、手动打开和开关操作 |

**验证范围**：9 项单元测试和 20 项界面测试通过。登录事件与登录项服务使用模拟测试，尚未通过实际注销或重启验证自启流程。

## v1.0.0 · 2026-12-29

- 首次提供桌面文件夹。中号每页 8 个应用，大号每页 16 个，均可单击图标直接启动应用；小号点击展开。
- 支持从访达拖入应用、调整顺序、翻页、切换配色、移动组件和锁定位置。
- 提供时钟与日期组件，大号包含月历。组件布局和应用列表自动保存在本机。
