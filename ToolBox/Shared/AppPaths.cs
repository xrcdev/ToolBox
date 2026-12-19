using System;
using System.IO;
using Serilog;

namespace ToolBox.Shared;

/// <summary>
/// 应用数据目录约定：所有可写数据统一放在 %LocalAppData%\ToolBox 下，各工具使用独立子目录；
/// 首次访问时由调用方通过 <see cref="TryMigrateFile"/> 从旧版本路径迁移数据。
/// </summary>
internal static class AppPaths
{
    public static string DataRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ToolBox");

    public static string SettingsFile => Path.Combine(DataRoot, "settings.json");

    public static string LogDirectory => Path.Combine(DataRoot, "logs");

    public static string GetToolDirectory(string toolName) => Path.Combine(DataRoot, toolName);

    public static string GetToolFile(string toolName, string fileName) =>
        Path.Combine(GetToolDirectory(toolName), fileName);

    /// <summary>
    /// 新路径不存在而旧路径存在时，把旧文件复制到新路径（保留旧文件，便于回退）。
    /// 返回是否发生了迁移。
    /// </summary>
    public static bool TryMigrateFile(string legacyPath, string newPath)
    {
        try
        {
            if (File.Exists(newPath) || !File.Exists(legacyPath))
            {
                return false;
            }

            var directory = Path.GetDirectoryName(newPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.Copy(legacyPath, newPath, overwrite: false);
            Log.Information("已迁移旧数据：{LegacyPath} -> {NewPath}", legacyPath, newPath);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "迁移旧数据失败：{LegacyPath} -> {NewPath}", legacyPath, newPath);
            return false;
        }
    }
}
