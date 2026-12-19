using System.Globalization;
using ToolBox.Tools.DirSizeStat;
using Xunit;

namespace ToolBox.Tests;

public class DirSizeFormatTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1024, "1.0 KB")]
    [InlineData(1048576, "1.00 MB")]
    [InlineData(1073741824, "1.00 GB")]
    public void FormatSize_FormatsBytes(long bytes, string expected)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            Assert.Equal(expected, DirStatRow.FormatSize(bytes));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
