using System.Text;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class AssistantGuidanceServiceTests
{
    [TestMethod]
    public async Task LoadAsync_CombinesBuiltInAndProjectRules_WithDeterministicNormalizedHash()
    {
        var rootLf = CreateWorkspace();
        var rootCrlf = CreateWorkspace();

        try
        {
            await WriteProjectRulesAsync(rootLf, "# Projekt\n\n- Regel A\n- Regel B\n", new UTF8Encoding(false));
            await WriteProjectRulesAsync(rootCrlf, "# Projekt\r\n\r\n- Regel A\r\n- Regel B\r\n", new UTF8Encoding(false));

            var service = new AssistantGuidanceService();
            var guidanceLf = await service.LoadAsync(rootLf);
            var guidanceCrlf = await service.LoadAsync(rootCrlf);

            Assert.AreEqual(AssistantGuidanceService.ProfileId, guidanceLf.ProfileId);
            Assert.AreEqual(AssistantGuidanceService.ProfileVersion, guidanceLf.ProfileVersion);
            Assert.IsTrue(guidanceLf.HasProjectRules);
            Assert.AreEqual(guidanceLf.ProfileHash, guidanceCrlf.ProfileHash);
            Assert.IsTrue(guidanceLf.CombinedMarkdown.Contains("Kleinste vollständige Lösung", StringComparison.Ordinal));
            Assert.IsTrue(guidanceLf.CombinedMarkdown.Contains("Regel A", StringComparison.Ordinal));
            Assert.IsFalse(guidanceLf.CombinedMarkdown.Contains("sandbox:/mnt/data/", StringComparison.Ordinal));
            Assert.IsFalse(guidanceLf.CombinedMarkdown.Contains('\r'));
        }
        finally
        {
            Directory.Delete(rootLf, recursive: true);
            Directory.Delete(rootCrlf, recursive: true);
        }
    }

    [TestMethod]
    public async Task LoadAsync_RejectsInvalidUtf8AndOversizedProjectRules()
    {
        var root = CreateWorkspace();

        try
        {
            var rulesPath = GetRulesPath(root);
            Directory.CreateDirectory(Path.GetDirectoryName(rulesPath)!);
            await File.WriteAllBytesAsync(rulesPath, new byte[] { 0xC3, 0x28 });

            var service = new AssistantGuidanceService();

            try
            {
                await service.LoadAsync(root);
                Assert.Fail("Ungültiges UTF-8 hätte abgewiesen werden müssen.");
            }
            catch (DecoderFallbackException)
            {
            }

            await File.WriteAllBytesAsync(
                rulesPath,
                new byte[AssistantGuidanceService.MaximumProjectRulesBytes + 1]);

            try
            {
                await service.LoadAsync(root);
                Assert.Fail("Zu große Projektregeln hätten abgewiesen werden müssen.");
            }
            catch (InvalidDataException)
            {
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateWorkspace()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-GuidanceTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static async Task WriteProjectRulesAsync(string root, string content, Encoding encoding)
    {
        var rulesPath = GetRulesPath(root);
        Directory.CreateDirectory(Path.GetDirectoryName(rulesPath)!);
        await File.WriteAllTextAsync(rulesPath, content, encoding);
    }

    private static string GetRulesPath(string root) =>
        Path.Combine(root, ".chatabc", "assistant-rules.md");
}