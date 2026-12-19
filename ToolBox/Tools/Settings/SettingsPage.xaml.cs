using System.Windows;
using ToolBox.Shared;
using CheckBox = System.Windows.Controls.CheckBox;
using Grid = System.Windows.Controls.Grid;
using MessageBox = System.Windows.MessageBox;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = System.Windows.Controls.TextBox;
using UserControl = System.Windows.Controls.UserControl;

namespace ToolBox.Tools.Settings;

/// <summary>
/// 系统设置页：按 HotkeyDefinitions 动态生成各功能的全局快捷键编辑行（划词翻译/调整窗口大小/窗口置顶等）。
/// 编辑结果通过外壳 IShellHost.ApplyFunctionHotkey 即时注册并持久化到
/// %LocalAppData%\ToolBox\settings.json。
/// </summary>
public partial class SettingsPage : UserControl, IToolPage
{
    private readonly List<HotkeyRow> _rows = new();

    internal IShellHost? Host { get; set; }

    public SettingsPage()
    {
        InitializeComponent();
        BuildHotkeyRows();
        // Host 在构造后由外壳注入，切换到本页时再回填编辑器
        Loaded += (_, _) => PopulateEditors();
    }

    public void OnHostClosing()
    {
    }

    private void BuildHotkeyRows()
    {
        foreach (var definition in HotkeyDefinitions.All)
        {
            var row = new HotkeyRow(definition, CreateRowElement(definition, out var applyButton));
            applyButton.Click += (_, _) => ApplyRow(row);
            HotkeyRowsPanel.Children.Add(row.Element);
            _rows.Add(row);
        }
    }

    private static Grid CreateRowElement(HotkeyDefinition definition, out System.Windows.Controls.Button applyButton)
    {
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        var widths = new[] { 110d, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 140d, double.NaN };
        foreach (var width in widths)
        {
            grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition
            {
                Width = double.IsNaN(width)
                    ? System.Windows.GridLength.Auto
                    : new System.Windows.GridLength(width)
            });
        }

        var nameText = new TextBlock { Text = definition.Name, VerticalAlignment = VerticalAlignment.Center };
        grid.Children.Add(nameText);

        var ctrl = CreateModifierCheckBox("Ctrl");
        grid.Children.Add(ctrl);
        SetColumn(ctrl, 1);

        var shift = CreateModifierCheckBox("Shift");
        grid.Children.Add(shift);
        SetColumn(shift, 2);

        var alt = CreateModifierCheckBox("Alt");
        grid.Children.Add(alt);
        SetColumn(alt, 3);

        var win = CreateModifierCheckBox("Win");
        grid.Children.Add(win);
        SetColumn(win, 4);

        var keyLabel = new TextBlock
        {
            Text = "按键",
            Margin = new Thickness(20, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(keyLabel);
        SetColumn(keyLabel, 5);

        var keyBox = new TextBox { VerticalContentAlignment = VerticalAlignment.Center };
        grid.Children.Add(keyBox);
        SetColumn(keyBox, 6);

        applyButton = new System.Windows.Controls.Button
        {
            Content = "应用快捷键",
            Margin = new Thickness(12, 0, 0, 0),
            Padding = new Thickness(16, 4, 16, 4)
        };
        grid.Children.Add(applyButton);
        SetColumn(applyButton, 7);

        // 通过 Tag 把控件带回，避免重复查找可视树
        grid.Tag = new HotkeyRowControls(ctrl, shift, alt, win, keyBox);
        return grid;
    }

    private static CheckBox CreateModifierCheckBox(string content)
    {
        return new CheckBox
        {
            Content = content,
            Margin = new Thickness(12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static void SetColumn(System.Windows.FrameworkElement element, int column)
    {
        Grid.SetColumn(element, column);
    }

    private void PopulateEditors()
    {
        foreach (var row in _rows)
        {
            var config = ShellSettingsStore.Current.ForId(row.Definition.Id) ?? row.Definition.CreateDefault();
            row.Controls.Ctrl.IsChecked = config.Ctrl;
            row.Controls.Shift.IsChecked = config.Shift;
            row.Controls.Alt.IsChecked = config.Alt;
            row.Controls.Win.IsChecked = config.Win;
            row.Controls.Key.Text = config.Key;
        }
    }

    private void ApplyRow(HotkeyRow row)
    {
        if (Host is null)
        {
            return;
        }

        var controls = row.Controls;
        var config = new HotkeyConfig
        {
            Ctrl = controls.Ctrl.IsChecked == true,
            Shift = controls.Shift.IsChecked == true,
            Alt = controls.Alt.IsChecked == true,
            Win = controls.Win.IsChecked == true,
            Key = controls.Key.Text.Trim()
        };

        if (!config.TryResolve(out _, out _, out var display))
        {
            SetStatus($"{row.Definition.Name}：快捷键无效，请至少选择一个修饰键，按键支持字母/数字/F1-F24。");
            return;
        }

        if (ConflictsWithOther(row.Definition.Id, config, out var conflictName))
        {
            SetStatus($"{row.Definition.Name}：快捷键 {display} 与“{conflictName}”重复，请更换。");
            return;
        }

        if (Host.ApplyFunctionHotkey(row.Definition.Id, config))
        {
            SetStatus($"{row.Definition.Name} 快捷键已注册：{display}");
        }
        else
        {
            SetStatus($"{row.Definition.Name} 快捷键注册失败：{display} 可能已被其他程序占用。");
            MessageBox.Show(Window.GetWindow(this), $"{row.Definition.Name} 快捷键注册失败：{display} 可能已被其他程序占用。", "提示");
        }
    }

    private static bool ConflictsWithOther(int hotkeyId, HotkeyConfig config, out string conflictName)
    {
        foreach (var other in HotkeyDefinitions.All)
        {
            if (other.Id == hotkeyId)
            {
                continue;
            }

            // 与其他功能“已生效”的快捷键比较，避免同一组合重复注册
            var otherConfig = ShellSettingsStore.Current.ForId(other.Id);
            if (otherConfig is not null
                && otherConfig.TryResolve(out var otherModifiers, out var otherVirtualKey, out _)
                && config.TryResolve(out var modifiers, out var virtualKey, out _)
                && otherModifiers == modifiers
                && otherVirtualKey == virtualKey)
            {
                conflictName = other.Name;
                return true;
            }
        }

        conflictName = string.Empty;
        return false;
    }

    private void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (Host is null)
        {
            return;
        }

        var allOk = Host.ResetFunctionHotkeys();
        PopulateEditors();
        SetStatus(allOk
            ? "已恢复默认快捷键。"
            : "已恢复默认快捷键，但部分组合注册失败，可能已被其他程序占用。");
    }

    private void SetStatus(string message)
    {
        StatusTextBlock.Text = message;
    }

    private sealed class HotkeyRowControls
    {
        public HotkeyRowControls(CheckBox ctrl, CheckBox shift, CheckBox alt, CheckBox win, TextBox key)
        {
            Ctrl = ctrl;
            Shift = shift;
            Alt = alt;
            Win = win;
            Key = key;
        }

        public CheckBox Ctrl { get; }

        public CheckBox Shift { get; }

        public CheckBox Alt { get; }

        public CheckBox Win { get; }

        public TextBox Key { get; }
    }

    private sealed class HotkeyRow
    {
        public HotkeyRow(HotkeyDefinition definition, Grid element)
        {
            Definition = definition;
            Element = element;
            Controls = (HotkeyRowControls)element.Tag;
        }

        public HotkeyDefinition Definition { get; }

        public Grid Element { get; }

        public HotkeyRowControls Controls { get; }
    }
}
