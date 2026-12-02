using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class SolutionOverviewFormatterTests
{
    [TestMethod]
    public async Task DetectsIndependentDependenciesAndMultiplePackagesAlongsideDotNet()
    {
        using var fixture = new Fixture();
        fixture.Write("App.csproj", "<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include='A' /><ProjectReference Include='B' /></ItemGroup></Project>");
        fixture.Write("web/package.json", """{"dependencies":{"react":"^19"},"devDependencies":{"typescript":"~5","vite":"^6"}}""");
        fixture.Write("other/package.json", """{"devDependencies":{"react":"*"}}""");
        fixture.Write("tools/package.json", """{"dependencies":{"typescript":"5","vite":"6"}}""");
        fixture.Write("node_modules/ignored/package.json", """{"dependencies":{"react":"1"}}""");
        var text = await fixture.Overview();
        StringAssert.Contains(text, "`App.csproj` — net10.0, 1 Paketverweis(e), 1 Projektverweis(e)");
        StringAssert.Contains(text, "`web/package.json` — React, TypeScript, Vite");
        StringAssert.Contains(text, "`other/package.json` — React");
        StringAssert.Contains(text, "`tools/package.json` — TypeScript, Vite");
        Assert.IsFalse(text.Contains("node_modules/ignored/package.json", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task IgnoresInvalidValuesOtherSectionsAndSourceFileNames()
    {
        using var fixture = new Fixture();
        fixture.Write("package.json", """{"dependencies":{"react":"  ","typescript":true,"vite":null},"devDependencies":{"react":{},"typescript":[],"vite":1},"peerDependencies":{"react":"1"}}""");
        fixture.Write("src/App.tsx", "export default function App() {} ");
        fixture.Write("vite.config.ts", "export default {};");
        var text = await fixture.Overview();
        Assert.IsFalse(text.Contains("`package.json` —", StringComparison.Ordinal));
        StringAssert.Contains(text, "Keine .csproj-Datei");
    }

    [TestMethod]
    public async Task InvalidAndDeletedPackagesAreReportedWithoutAborting()
    {
        using var fixture = new Fixture();
        fixture.Write("bad/package.json", "{broken");
        fixture.Write("deleted/package.json", "{}");
        fixture.Write("good/package.json", """{"dependencies":{"react":"1"}}""");
        var index = await new FileIndexService().BuildAsync(fixture.Root);
        File.Delete(Path.Combine(fixture.Root, "deleted", "package.json"));
        var text = fixture.Format(index);
        StringAssert.Contains(text, "`bad/package.json` — package.json konnte nicht ausgewertet werden");
        StringAssert.Contains(text, "`deleted/package.json` — package.json konnte nicht ausgewertet werden");
        StringAssert.Contains(text, "`good/package.json` — React");
    }

    private sealed class Fixture : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "ChatABC-overview-" + Guid.NewGuid().ToString("N"));
        public void Write(string path, string content)
        {
            var full = Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content);
        }
        public async Task<string> Overview() => Format(await new FileIndexService().BuildAsync(Root));
        public string Format(WorkspaceIndex index) => SolutionOverviewFormatter.Format(new WorkspaceProfile("ABC-TEST", "Test", Root, null, null, DateTimeOffset.UnixEpoch), index, null);
        public void Dispose() => Directory.Delete(Root, true);
    }
}
