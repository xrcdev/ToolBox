using System.IO;
using ToolBox.Shared;
using Xunit;

namespace ToolBox.Tests;

public class AppPathsTests
{
    [Fact]
    public void TryMigrateFile_CopiesLegacyFileWhenNewMissing()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ToolBoxTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var legacy = Path.Combine(directory, "old", "data.txt");
            var target = Path.Combine(directory, "new", "data.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
            File.WriteAllText(legacy, "legacy-content");

            var migrated = AppPaths.TryMigrateFile(legacy, target);

            Assert.True(migrated);
            Assert.Equal("legacy-content", File.ReadAllText(target));
            Assert.True(File.Exists(legacy));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void TryMigrateFile_DoesNotOverwriteExistingNewFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ToolBoxTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var legacy = Path.Combine(directory, "old.txt");
            var target = Path.Combine(directory, "new.txt");
            File.WriteAllText(legacy, "legacy");
            File.WriteAllText(target, "current");

            var migrated = AppPaths.TryMigrateFile(legacy, target);

            Assert.False(migrated);
            Assert.Equal("current", File.ReadAllText(target));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
