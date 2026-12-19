using System.IO;
using System.Text.Json;
using System.Windows.Input;
using Serilog;

namespace ToolBox.Shared;

/// <summary>全局热键的功能标识（同时作为 RegisterHotKey 的 id）。</summary>
internal static class HotkeyIds
{
    public const int Translator = 9001;
    public const int Resize = 9002;
    public const int TopMost = 9000;
}

/// <summary>一个可配置的全局热键：功能名 + 默认组合。新增热键只需在此登记。</summary>
internal sealed class HotkeyDefinition
{
    private readonly Func<HotkeyConfig> _defaultFactory;

    public HotkeyDefinition(int id, string name, Func<HotkeyConfig> defaultFactory)
    {
        Id = id;
        Name = name;
        _defaultFactory = defaultFactory;
    }

    public int Id { get; }

    public string Name { get; }

    public HotkeyConfig CreateDefault() => _defaultFactory();
}

/// <summary>全局热键登记表：注册、分发、设置页与冲突检测统一从这里读取。</summary>
internal static class HotkeyDefinitions
{
    public static readonly IReadOnlyList<HotkeyDefinition> All = new[]
    {
        new HotkeyDefinition(HotkeyIds.Translator, "划词翻译", () => new HotkeyConfig { Ctrl = true, Shift = true, Key = "1" }),
        new HotkeyDefinition(HotkeyIds.Resize, "调整窗口大小", () => new HotkeyConfig { Ctrl = true, Shift = true, Key = "2" }),
        new HotkeyDefinition(HotkeyIds.TopMost, "窗口置顶", () => new HotkeyConfig { Ctrl = true, Shift = true, Key = "3" })
    };

    /// <summary>按功能 id 创建默认热键配置；未登记时返回空配置。</summary>
    public static HotkeyConfig CreateDefault(int hotkeyId)
    {
        foreach (var definition in All)
        {
            if (definition.Id == hotkeyId)
            {
                return definition.CreateDefault();
            }
        }

        return new HotkeyConfig();
    }
}

/// <summary>单个全局热键配置：修饰键组合 + 主键文本（如 "1"、"F2"、"A"）。</summary>
internal sealed class HotkeyConfig
{
    public bool Ctrl { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }
    public bool Win { get; set; }
    public string Key { get; set; } = string.Empty;

    public uint ToModifiers()
    {
        uint modifiers = 0;
        if (Ctrl) modifiers |= WindowServices.MOD_CONTROL;
        if (Shift) modifiers |= WindowServices.MOD_SHIFT;
        if (Alt) modifiers |= WindowServices.MOD_ALT;
        if (Win) modifiers |= WindowServices.MOD_WIN;
        return modifiers;
    }

    /// <summary>解析为可注册的热键；修饰键至少一个且主键合法才算有效。</summary>
    public bool TryResolve(out uint modifiers, out uint virtualKey, out string displayText)
    {
        modifiers = ToModifiers();
        virtualKey = 0;
        displayText = string.Empty;

        if (modifiers == 0)
        {
            return false;
        }

        var keyText = (Key ?? string.Empty).Trim().ToUpperInvariant();
        if (!TryParseVirtualKey(keyText, out virtualKey))
        {
            return false;
        }

        displayText = BuildDisplayText(modifiers, keyText);
        return true;
    }

    public string BuildDisplayText()
    {
        return TryResolve(out _, out _, out var display) ? display : "无效配置";
    }

    internal static string BuildDisplayText(uint modifiers, string keyText)
    {
        var parts = new List<string>();
        if ((modifiers & WindowServices.MOD_CONTROL) != 0)
        {
            parts.Add("Ctrl");
        }
        if ((modifiers & WindowServices.MOD_SHIFT) != 0)
        {
            parts.Add("Shift");
        }
        if ((modifiers & WindowServices.MOD_ALT) != 0)
        {
            parts.Add("Alt");
        }
        if ((modifiers & WindowServices.MOD_WIN) != 0)
        {
            parts.Add("Win");
        }

        parts.Add(keyText);
        return string.Join("+", parts);
    }

    // 移植自 MyTranslator：支持单个字母数字、F1-F24 以及 WPF Key 枚举名
    internal static bool TryParseVirtualKey(string keyText, out uint virtualKey)
    {
        virtualKey = 0;
        if (string.IsNullOrWhiteSpace(keyText))
        {
            return false;
        }

        if (keyText.Length == 1)
        {
            var c = keyText[0];
            if (char.IsLetterOrDigit(c))
            {
                virtualKey = c;
                return true;
            }
        }

        if (keyText.StartsWith("F", StringComparison.OrdinalIgnoreCase)
            && Enum.TryParse<System.Windows.Input.Key>(keyText, true, out var functionKey)
            && functionKey >= System.Windows.Input.Key.F1
            && functionKey <= System.Windows.Input.Key.F24)
        {
            virtualKey = (uint)KeyInterop.VirtualKeyFromKey(functionKey);
            return true;
        }

        if (Enum.TryParse<System.Windows.Input.Key>(keyText, true, out var key))
        {
            virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
            return virtualKey != 0;
        }

        return false;
    }
}

/// <summary>外壳持久化设置：各功能的全局热键与导航顺序。</summary>
internal sealed class ShellSettings
{
    public HotkeyConfig Translator { get; set; } = HotkeyDefinitions.CreateDefault(HotkeyIds.Translator);
    public HotkeyConfig Resize { get; set; } = HotkeyDefinitions.CreateDefault(HotkeyIds.Resize);
    public HotkeyConfig TopMost { get; set; } = HotkeyDefinitions.CreateDefault(HotkeyIds.TopMost);

    /// <summary>划词翻译是否使用本地离线模型（HyMT2Sharp 混元翻译），否则走腾讯云在线 API。</summary>
    public bool TranslatorUseOffline { get; set; }

    /// <summary>离线翻译推理引擎：cpu（默认，兼容性最好）/ auto（自动选 GPU，失败回退 CPU）/ vulkan。</summary>
    public string TranslatorOfflineBackend { get; set; } = "cpu";

    /// <summary>左侧导航选项卡的显示顺序（按稳定页面 ID；兼容旧版按标题保存的顺序）。</summary>
    public List<string> PageOrder { get; set; } = new();

    public HotkeyConfig? ForId(int hotkeyId) => hotkeyId switch
    {
        HotkeyIds.Translator => Translator,
        HotkeyIds.Resize => Resize,
        HotkeyIds.TopMost => TopMost,
        _ => null
    };

    public void SetForId(int hotkeyId, HotkeyConfig config)
    {
        switch (hotkeyId)
        {
            case HotkeyIds.Translator:
                Translator = config;
                break;
            case HotkeyIds.Resize:
                Resize = config;
                break;
            case HotkeyIds.TopMost:
                TopMost = config;
                break;
        }
    }
}

/// <summary>
/// 设置持久化：%LocalAppData%\ToolBox\settings.json。
/// 进程内只保留一份共享实例，所有修改经 <see cref="Update"/> 原子完成并写盘，
/// 避免各页面与外壳各自持有快照、后保存者覆盖先保存者。
/// </summary>
internal static class ShellSettingsStore
{
    private static readonly object Sync = new();

    private static readonly string SettingsFilePath = AppPaths.SettingsFile;

    private static ShellSettings? _current;

    /// <summary>共享设置实例（首次访问时从磁盘加载）。</summary>
    public static ShellSettings Current
    {
        get
        {
            lock (Sync)
            {
                return _current ??= ReadFromDisk();
            }
        }
    }

    /// <summary>在共享实例上修改并立即写盘。</summary>
    public static void Update(Action<ShellSettings> mutate)
    {
        lock (Sync)
        {
            var settings = _current ??= ReadFromDisk();
            mutate(settings);
            WriteToDisk(settings);
        }
    }

    private static ShellSettings ReadFromDisk()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                return new ShellSettings();
            }

            return JsonSerializer.Deserialize<ShellSettings>(File.ReadAllText(SettingsFilePath)) ?? new ShellSettings();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "读取设置失败，使用默认设置：{SettingsFile}", SettingsFilePath);
            return new ShellSettings();
        }
    }

    private static void WriteToDisk(ShellSettings settings)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataRoot);
            File.WriteAllText(
                SettingsFilePath,
                JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            // 设置保存失败不影响主流程，但记录日志便于排查
            Log.Warning(ex, "保存设置失败：{SettingsFile}", SettingsFilePath);
        }
    }
}
