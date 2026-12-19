using System;
using System.Collections.Generic;
using ToolBox.Shared;
using ToolBox.Tools.AdjustUISize;
using ToolBox.Tools.AlwaysOnTop;
using ToolBox.Tools.BatchRename;
using ToolBox.Tools.CopyFiles;
using ToolBox.Tools.DirSizeStat;
using ToolBox.Tools.FileSplitterAndMerge;
using ToolBox.Tools.MyTranslator;
using ToolBox.Tools.NetDiagnostics;
using ToolBox.Tools.PdfSplitter;
using ToolBox.Tools.QrCode;
using ToolBox.Tools.RemoveReadonly;
using ToolBox.Tools.Settings;
using ToolBox.Tools.WordMemo;

namespace ToolBox;

/// <summary>
/// 工具页描述：导航元数据（稳定 ID、图标、标题）+ 页面工厂。
/// 页面在首次选中或触发其全局热键时才创建，避免启动即实例化全部工具。
/// </summary>
internal sealed class ToolPageDescriptor
{
    public ToolPageDescriptor(
        string id,
        string icon,
        string title,
        Func<IShellHost, IToolPage> factory,
        int? hotkeyId = null)
    {
        Id = id;
        Icon = icon;
        Title = title;
        Factory = factory;
        HotkeyId = hotkeyId;
    }

    /// <summary>稳定标识：用于导航排序持久化，不随显示标题变化。</summary>
    public string Id { get; }

    public string Icon { get; }

    public string Title { get; }

    public Func<IShellHost, IToolPage> Factory { get; }

    /// <summary>该页面响应的全局热键 id；无热键为 null。</summary>
    public int? HotkeyId { get; }
}

/// <summary>工具页注册表：新增工具只需在此登记一行。</summary>
internal static class ToolPageRegistry
{
    public static IReadOnlyList<ToolPageDescriptor> CreateDescriptors() => new[]
    {
        new ToolPageDescriptor("translator", "🌐", "划词翻译",
            host => new MyTranslatorPage { Host = host }, HotkeyIds.Translator),
        new ToolPageDescriptor("always-on-top", "📌", "窗口置顶",
            host => new AlwaysOnTopPage { Host = host }, HotkeyIds.TopMost),
        new ToolPageDescriptor("adjust-ui-size", "📐", "调整窗口大小",
            host => new AdjustUISizePage { Host = host }, HotkeyIds.Resize),
        new ToolPageDescriptor("copy-files", "📄", "文件复制", _ => new CopyFilesPage()),
        new ToolPageDescriptor("file-splitter", "✂", "文件分割合并", _ => new FileSplitterPage()),
        new ToolPageDescriptor("pdf-splitter", "📑", "PDF 拆分合并", _ => new PdfSplitterPage()),
        new ToolPageDescriptor("word-memo", "📖", "背单词", _ => new WordMemoPage()),
        new ToolPageDescriptor("dir-size-stat", "📊", "目录大小统计", _ => new DirSizeStatPage()),
        new ToolPageDescriptor("batch-rename", "✏️", "批量重命名", _ => new BatchRenamePage()),
        new ToolPageDescriptor("qrcode", "🔳", "二维码生成", _ => new QrCodePage()),
        new ToolPageDescriptor("remove-readonly", "🔓", "移除只读属性", _ => new RemoveReadonlyPage()),
        new ToolPageDescriptor("net-diagnostics", "📡", "网络诊断", _ => new NetDiagnosticsPage()),
        new ToolPageDescriptor("settings", "⚙", "系统设置", host => new SettingsPage { Host = host })
    };
}

/// <summary>导航条目：持有描述信息，页面实例按需惰性创建。</summary>
internal sealed class ToolNavEntry
{
    private IToolPage? _page;

    public ToolNavEntry(ToolPageDescriptor descriptor)
    {
        Descriptor = descriptor;
    }

    public ToolPageDescriptor Descriptor { get; }

    public string Id => Descriptor.Id;

    public string Icon => Descriptor.Icon;

    public string Title => Descriptor.Title;

    /// <summary>已创建的页面实例；尚未访问过为 null。</summary>
    public IToolPage? CreatedPage => _page;

    public IToolPage GetOrCreatePage(IShellHost host)
    {
        return _page ??= Descriptor.Factory(host);
    }

    /// <summary>供 UI 自动化/无障碍读取条目名称。</summary>
    public override string ToString() => Title;
}
