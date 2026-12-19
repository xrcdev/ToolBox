using System.IO;
using System.Threading;
using System.Windows;
using Serilog;
using ToolBox.Shared;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace ToolBox;

public partial class App : Application
{
    private Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        ConfigureLogging();
        DispatcherUnhandledException += (_, args) => Log.Error(args.Exception, "未处理的界面异常");

        // 合并后的工具箱是唯一进程，多开会导致全局热键重复注册，禁止多实例。
        _singleInstanceMutex = new Mutex(true, @"Local\ToolBox.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show("ToolBox 已在运行中。", "ToolBox", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        Log.Information("ToolBox 启动");
        base.OnStartup(e);
    }

    private static void ConfigureLogging()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.LogDirectory);
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.File(
                    Path.Combine(AppPaths.LogDirectory, "app-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14)
                .CreateLogger();
        }
        catch
        {
            // 日志初始化失败不影响启动
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_singleInstanceMutex != null)
        {
            try
            {
                _singleInstanceMutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }
            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
        }

        Log.Information("ToolBox 退出");
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
