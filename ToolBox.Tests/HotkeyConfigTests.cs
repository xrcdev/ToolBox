using ToolBox.Shared;
using Xunit;

namespace ToolBox.Tests;

public class HotkeyConfigTests
{
    [Fact]
    public void TryResolve_WithModifierAndDigit_ReturnsDisplayAndVirtualKey()
    {
        var config = new HotkeyConfig { Ctrl = true, Shift = true, Key = "1" };

        var ok = config.TryResolve(out var modifiers, out var virtualKey, out var display);

        Assert.True(ok);
        Assert.Equal(WindowServices.MOD_CONTROL | WindowServices.MOD_SHIFT, modifiers);
        Assert.Equal((uint)'1', virtualKey);
        Assert.Equal("Ctrl+Shift+1", display);
    }

    [Fact]
    public void TryResolve_WithoutModifier_IsInvalid()
    {
        var config = new HotkeyConfig { Key = "1" };

        Assert.False(config.TryResolve(out _, out _, out _));
        Assert.Equal("无效配置", config.BuildDisplayText());
    }

    [Theory]
    [InlineData("A", true)]
    [InlineData("9", true)]
    [InlineData("F2", true)]
    [InlineData("f24", true)]
    [InlineData("", false)]
    [InlineData("NotAKey", false)]
    public void TryParseVirtualKey_ValidatesKeyText(string keyText, bool expected)
    {
        var ok = HotkeyConfig.TryParseVirtualKey(keyText, out var virtualKey);

        Assert.Equal(expected, ok);
        if (expected)
        {
            Assert.NotEqual(0u, virtualKey);
        }
    }

    [Fact]
    public void CreateDefault_ReturnsIndependentInstances()
    {
        var first = HotkeyDefinitions.CreateDefault(HotkeyIds.Translator);
        var second = HotkeyDefinitions.CreateDefault(HotkeyIds.Translator);

        first.Key = "9";

        Assert.NotSame(first, second);
        Assert.Equal("1", second.Key);
    }

    [Fact]
    public void ShellSettings_DefaultsMatchDefinitions()
    {
        var settings = new ShellSettings();

        foreach (var definition in HotkeyDefinitions.All)
        {
            var config = settings.ForId(definition.Id);
            Assert.NotNull(config);
            Assert.Equal(definition.CreateDefault().BuildDisplayText(), config!.BuildDisplayText());
        }
    }
}
