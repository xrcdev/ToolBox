# ToolBox

Windows 桌面工具箱，基于 WPF（.NET 10）的单进程外壳应用，把多个常用小工具整合在一个窗口内。

## 功能

| 工具 | 说明 |
|---|---|
| 划词翻译 | 全局热键取词翻译，支持腾讯云在线接口与内置 Hy-MT2 离线模型（GPU 失败自动回退 CPU） |
| 窗口置顶 | 全局热键切换当前活动窗口置顶状态，也可在列表中勾选 |
| 调整窗口大小 | 维护窗口尺寸预设并一键应用到前台窗口 |
| 文件复制 | 按文件名/通配符批量复制文件，支持子目录与历史记录 |
| 文件分割合并 | 大文件分割与合并 |
| PDF 拆分合并 | PDF 按页拆分与多文件合并 |
| 背单词 | 单词本管理、复习、CSV 导入导出 |
| 目录大小统计 | 按目录层级统计文件数量与占用空间 |
| 批量重命名 | 按规则批量重命名文件 |
| 二维码生成 | 文本生成二维码并保存为 PNG |
| 移除只读属性 | 批量移除文件/文件夹只读属性，支持忽略规则 |
| 网络诊断 | Ping、路由追踪、DNS 查询、端口测试、本机网络、HTTP 调试 |
| 系统设置 | 配置各功能的全局快捷键 |

## 环境与构建

- Windows 10/11
- .NET 10 SDK

```powershell
dotnet build ToolBox.slnx
dotnet test ToolBox.slnx
dotnet run --project ToolBox
```

构建完成后，可执行产物会额外复制到 `D:\MyApp\<项目名>\`（可通过 `Directory.Build.props` 中的 `AppOutputRoot` 覆盖）。

## 项目结构

```
ToolBox/
├── App.xaml(.cs)            应用入口：单实例互斥、全局日志
├── MainWindow.xaml(.cs)     外壳：导航、托盘、全局热键、窗口置前
├── IToolPage.cs             页面契约：IToolPage / IShellHost / IGlobalHotkeyPage
├── ToolPageRegistry.cs      工具页注册表（元数据 + 惰性工厂）
├── Theme.xaml               统一主题与控件样式
├── Shared/                  共享服务：AppPaths、WindowServices、FolderPicker、HotkeyConfig
└── Tools/                   各工具页实现（每页一个目录）
ToolBox.Tests/               纯逻辑单元测试（xUnit）
```

## 新增工具页

1. 在 `ToolBox/Tools/<名称>/` 下实现 `UserControl` 并实现 `IToolPage`（需要宿主能力时通过 `IShellHost Host` 注入；需要响应全局热键时实现 `IGlobalHotkeyPage`）。
2. 在 `ToolPageRegistry.CreateDescriptors()` 中登记一行：稳定 `id`、图标、标题和页面工厂；如需全局热键，在 `HotkeyDefinitions` 中登记并在描述里指定 `hotkeyId`。
3. 页面在首次选中或热键触发时才创建，无需修改 `MainWindow` 或设置页 XAML。

## 数据与日志

所有可写数据统一存放在 `%LocalAppData%\ToolBox\` 下：

| 路径 | 内容 |
|---|---|
| `settings.json` | 外壳设置（热键、导航顺序、离线翻译选项） |
| `logs\app-*.log` | 全局运行日志（按天滚动，保留 14 天） |
| `WordMemo\words.xml` | 单词本数据 |
| `AdjustUISize\presets.json` | 窗口尺寸预设 |
| `CopyFiles\history.json` | 文件复制历史 |
| `RemoveReadonly\settings.json` | 移除只读属性设置 |

首次访问时会自动从旧版本路径（如 `%LocalAppData%\WordMemo\`、程序目录下的 `history.json` 等）复制迁移，旧文件保留以便回退。

## 默认快捷键

| 功能 | 默认组合 |
|---|---|
| 划词翻译 | `Ctrl+Shift+1` |
| 调整窗口大小 | `Ctrl+Shift+2` |
| 窗口置顶 | `Ctrl+Shift+3` |

可在“系统设置”页修改，修改后即时注册并持久化；若被其他程序占用会给出提示。
