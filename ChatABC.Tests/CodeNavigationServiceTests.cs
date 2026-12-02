using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class CodeNavigationServiceTests
{
    [TestMethod]
    public async Task TypeScriptDeclarationsAndReferences_RespectIndexAndStrings()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-CodeNavigationTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "src"));
        Directory.CreateDirectory(Path.Combine(root, "node_modules"));
        Directory.CreateDirectory(Path.Combine(root, "dist"));
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "src", "App.tsx"), """
                // export function Fake() {}
                /*
                export interface Hidden {}
                */
                const message = `
                export function FakeTemplate() {}
                `;
                export interface Props { value: string }
                export type Identifier = string;
                export class Widget {}
                export enum State { Ready }
                export const Label = 'hi';
                export function App() { return <div />; }
                export const Card = () => <div />;
                export const useTopic = () => null;
                function helper() {}
                const text = "export function FakeString() {}";
                """);
            await File.WriteAllTextAsync(Path.Combine(root, "src", "Other.ts"), "export function helper() {}\nconst usage = helper();\n");
            await File.WriteAllTextAsync(Path.Combine(root, "node_modules", "excluded.ts"), "export function Excluded() {}\n");
            await File.WriteAllTextAsync(Path.Combine(root, "dist", "excluded.ts"), "export function ExcludedDist() {}\n");
            var index = await new FileIndexService().BuildAsync(root);
            var symbols = CodeNavigationService.BuildSymbolIndex(index);
            foreach (var expected in new[] { ("Props", "interface", 8), ("Identifier", "type", 9), ("Widget", "class", 10), ("State", "enum", 11), ("Label", "constant", 12), ("App", "component", 13), ("Card", "component", 14), ("useTopic", "hook", 15), ("helper", "function", 16) })
                Assert.IsTrue(symbols.Any(s => s.Name == expected.Item1 && s.Kind == expected.Item2 && s.Line == expected.Item3 && s.RelativePath == "src/App.tsx"), expected.ToString());
            Assert.AreEqual(2, CodeNavigationService.FindSymbols(index, "helper").Count);
            Assert.IsFalse(symbols.Any(s => s.Name.StartsWith("Fake", StringComparison.Ordinal) || s.Name.StartsWith("Excluded", StringComparison.Ordinal) || s.Name == "Hidden"));
            Assert.IsTrue(CodeNavigationService.FindReferences(index, "helper").Any(r => r.RelativePath == "src/Other.ts" && r.Line == 2));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task SymbolIndex_FindsTypesMethodsAndTextualReferences()
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            "ChatABC-CodeNavigationTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Services"));
        Directory.CreateDirectory(Path.Combine(root, "Views"));

        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(root, "Services", "DemoService.cs"),
                """
                namespace Demo;

                public sealed class DemoService
                {
                    private readonly DateTimeOffset _createdAt = new DateTimeOffset(2026, 8, 12, 15, 0, 0, TimeSpan.Zero);

                    public DemoService()
                    {
                        var other = new DemoService();
                    }

                    public void ExecuteDemo()
                    {
                    }
                }
                """);
            await File.WriteAllTextAsync(
                Path.Combine(root, "Views", "DemoView.xaml"),
                """<TextBlock Text="ExecuteDemo" />""");

            var index = await new FileIndexService().BuildAsync(root);
            var symbols = CodeNavigationService.BuildSymbolIndex(index);
            var references = CodeNavigationService.FindReferences(index, "ExecuteDemo");

            Assert.IsTrue(symbols.Any(symbol =>
                symbol.Name == "DemoService" &&
                symbol.Kind == "class" &&
                symbol.RelativePath == "Services/DemoService.cs"));
            Assert.IsTrue(symbols.Any(symbol =>
                symbol.Name == "DemoService" &&
                symbol.Kind == "constructor" &&
                symbol.RelativePath == "Services/DemoService.cs"));
            Assert.IsTrue(symbols.Any(symbol =>
                symbol.Name == "ExecuteDemo" &&
                symbol.Kind == "method" &&
                symbol.RelativePath == "Services/DemoService.cs"));
            Assert.IsFalse(symbols.Any(symbol =>
                symbol.Name == "DateTimeOffset"));
            Assert.AreEqual(2, symbols.Count(symbol => symbol.Name == "DemoService"));
            Assert.IsTrue(references.Any(reference =>
                reference.RelativePath == "Services/DemoService.cs"));
            Assert.IsTrue(references.Any(reference =>
                reference.RelativePath == "Views/DemoView.xaml"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void ProtocolParser_RecognizesCodeNavigationRequests()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: FIND-SYMBOL\nQUERY: ExecuteDemo",
            out var symbolRequest));
        Assert.AreEqual(ChatProtocolRequestKind.FindSymbol, symbolRequest?.Kind);
        Assert.AreEqual("ExecuteDemo", symbolRequest?.Query);

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: FIND-REFERENCES\nQUERY: ExecuteDemo",
            out var referencesRequest));
        Assert.AreEqual(ChatProtocolRequestKind.FindReferences, referencesRequest?.Kind);

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: SYMBOL-INDEX\nQUERY: Demo",
            out var indexRequest));
        Assert.AreEqual(ChatProtocolRequestKind.SymbolIndex, indexRequest?.Kind);
    }
}
