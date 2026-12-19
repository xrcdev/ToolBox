using ToolBox.Shared;

namespace ToolBox;

/// <summary>工具页面在外壳中的公共契约。</summary>
internal interface IToolPage
{
    /// <summary>宿主窗口关闭前调用：保存设置、取消后台任务。</summary>
    void OnHostClosing();
}

/// <summary>工具页面访问外壳宿主（主窗口）的能力。</summary>
internal interface IShellHost
{
    /// <summary>显示并前置外壳窗口（从托盘恢复或热键触发时）。</summary>
    void ActivateShell();

    /// <summary>切换到指定页面。</summary>
    void SelectPage(IToolPage page);

    /// <summary>通过外壳托盘图标弹出气泡通知。</summary>
    void ShowTrayBalloon(string title, string message, bool warning);

    /// <summary>获取指定功能当前生效的快捷键显示文本（如 "Ctrl+Shift+3"），供页面提示动态刷新。</summary>
    string GetHotkeyDisplayText(int hotkeyId);

    /// <summary>
    /// 应用功能热键配置：注销旧键、注册新键；成功后写入外壳设置并持久化、刷新底部热键提示。
    /// 注册失败（如被其他程序占用）返回 false，外壳设置不变。
    /// </summary>
    bool ApplyFunctionHotkey(int hotkeyId, HotkeyConfig config);

    /// <summary>
    /// 把所有全局热键恢复为默认组合：先统一注销旧键再注册，避免两个功能默认键互换时互相占用。
    /// 返回是否全部注册成功。
    /// </summary>
    bool ResetFunctionHotkeys();
}

/// <summary>实现此接口的页面可接收全局热键触发。</summary>
internal interface IGlobalHotkeyPage
{
    void HandleGlobalHotkey();
}
