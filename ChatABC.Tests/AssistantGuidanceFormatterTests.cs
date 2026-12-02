using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class AssistantGuidanceFormatterTests
{
    private static readonly AssistantGuidance Guidance = new(
        "general-development-quality",
        "v1",
        new string('a', 64),
        "# Built-in",
        "# Projektregeln",
        "# Built-in\n\n# Projektregeln",
        @"C:\Workspace\.chatabc\assistant-rules.md");

    [TestMethod]
    public void FormatCompact_ContainsIdentityHashProjectStatusAndCoreRules()
    {
        var markdown = AssistantGuidanceFormatter.FormatCompact(Guidance);

        StringAssert.Contains(markdown, "general-development-quality/v1");
        StringAssert.Contains(markdown, Guidance.ProfileHash);
        StringAssert.Contains(markdown, "Projektregeln: vorhanden");
        StringAssert.Contains(markdown, "aktuellen vollständigen Dateien");
        StringAssert.Contains(markdown, "frischen passenden Git-Ausgabe");
        StringAssert.Contains(markdown, "letzten bekannten Stand");
        StringAssert.Contains(markdown, "Encoding, BOM und Zeilenenden");
        StringAssert.Contains(markdown, "Backup und Rollback");
        StringAssert.Contains(markdown, "git diff --check");
        StringAssert.Contains(markdown, "Chat-ABC-Arbeitsantworten standardmäßig knapp");
        StringAssert.Contains(markdown, "bekannte Regeln nicht vollständig wiederholen");
        StringAssert.Contains(markdown, "ausdrücklich gewünschte Erklärung mehr Tiefe");
        Assert.IsFalse(markdown.Contains(Guidance.CombinedMarkdown, StringComparison.Ordinal));
    }

    [TestMethod]
    public void FormatFull_ContainsSameIdentityHashAndCompleteMarkdown()
    {
        var markdown = AssistantGuidanceFormatter.FormatFull(Guidance);

        StringAssert.Contains(markdown, "general-development-quality/v1");
        StringAssert.Contains(markdown, Guidance.ProfileHash);
        StringAssert.Contains(markdown, Guidance.CombinedMarkdown);
    }
}
