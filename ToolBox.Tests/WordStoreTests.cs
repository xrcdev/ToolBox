using System.IO;
using System.Text;
using ToolBox.Tools.WordMemo;
using Xunit;

namespace ToolBox.Tests;

public class WordStoreTests
{
    [Fact]
    public void ExportAndImportCsv_RoundTripsAndDeduplicates()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ToolBoxTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var csvPath = Path.Combine(directory, "words.csv");
            var words = new List<WordEntry>
            {
                new()
                {
                    Word = "hello",
                    Phonetics = "/həˈləʊ/",
                    Meaning = "你好",
                    Example = "a \"quote\"",
                    Category = "基础",
                    Proficiency = 3,
                    AddedDate = new DateTime(2026, 1, 2, 3, 4, 5)
                }
            };

            WordStore.ExportCsv(csvPath, words);

            var lines = File.ReadAllLines(csvPath, Encoding.UTF8);
            Assert.Equal("单词,音标,释义,例句,分类,备注,熟练度,添加时间", lines[0]);
            Assert.Contains("\"a \"\"quote\"\"\"", lines[1]);

            var imported = new List<WordEntry>();
            var first = WordStore.ImportCsv(csvPath, imported);

            Assert.Equal(1, first.Item1);
            Assert.Equal(0, first.Item2);
            var entry = Assert.Single(imported);
            Assert.Equal("hello", entry.Word);
            Assert.Equal("你好", entry.Meaning);
            Assert.Equal("a \"quote\"", entry.Example);
            Assert.Equal(3, entry.Proficiency);

            var second = WordStore.ImportCsv(csvPath, imported);

            Assert.Equal(0, second.Item1);
            Assert.Equal(1, second.Item2);
            Assert.Single(imported);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
