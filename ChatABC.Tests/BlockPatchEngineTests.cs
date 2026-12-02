using System.IO;
using System.Security.Cryptography;
using System.Text;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class BlockPatchEngineTests
{
    [TestMethod]
    public void ReplaceSingleLine_InLargeFile_PreservesAllOtherBytes()
    {
        var before = string.Concat(Enumerable.Range(0, 1000).Select(i => $"// before {i}\r\n"));
        var after = string.Concat(Enumerable.Range(0, 1000).Select(i => $"// after {i}\r\n"));
        var original = Utf8(before + "return false;\r\n" + after);
        var target = Utf8(before + "return true;\r\n" + after);
        var result = Apply(original, target, new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "return false;", "return true;"));
        var range = result.Ranges.Single();
        Assert.AreEqual(Utf8(before).Length, range.OriginalByteOffset);
        Assert.AreEqual(Utf8("return false;").Length, range.OriginalByteLength);
        Assert.IsTrue(original.AsSpan(0, range.OriginalByteOffset).SequenceEqual(result.TargetBytes.AsSpan(0, range.OriginalByteOffset)));
        Assert.IsTrue(original.AsSpan(range.OriginalByteOffset + range.OriginalByteLength).SequenceEqual(result.TargetBytes.AsSpan(range.OriginalByteOffset + range.ReplacementByteLength)));
    }

    [TestMethod]
    public void ReplaceCompleteMethod_WithMixedLineEndings()
    {
        const string oldMethod = "bool Test()\r\n{\n    return false;\r\n}";
        const string newMethod = "bool Test()\r\n{\n    return true;\r\n}";
        Apply(Utf8("// head\n" + oldMethod + "\r\n// tail"), Utf8("// head\n" + newMethod + "\r\n// tail"),
            new BlockPatchOperation(BlockPatchKind.ReplaceBlock, oldMethod, newMethod));
    }

    [TestMethod]
    public void MultipleOperations_UseOriginalOffsets_RegardlessOfOrder()
    {
        var original = Utf8("😀\r\nstart\nremove\r\nkeep\nanchor\nlast");
        var target = Utf8("😀\r\nBEGIN-long\nkeep\n<anchor>\nlast!");
        var result = Apply(original, target,
            new BlockPatchOperation(BlockPatchKind.InsertAfter, "last", "!"),
            new BlockPatchOperation(BlockPatchKind.InsertAfter, "anchor", ">"),
            new BlockPatchOperation(BlockPatchKind.DeleteBlock, "remove\r\n"),
            new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "start", "BEGIN-long"),
            new BlockPatchOperation(BlockPatchKind.InsertBefore, "anchor", "<"));
        CollectionAssert.AreEqual(new[] { 3, 2, 4, 1, 0 }, result.Ranges.Select(range => range.OperationIndex).ToArray());
    }

    [TestMethod]
    public void InsertionBeforeAndAfter_SameAnchor()
    {
        Apply(Utf8("anchor"), Utf8("[anchor]"),
            new BlockPatchOperation(BlockPatchKind.InsertBefore, "anchor", "["),
            new BlockPatchOperation(BlockPatchKind.InsertAfter, "anchor", "]"));
    }

    [TestMethod]
    public void AdjacentReplacements_AreUnambiguous()
    {
        Apply(Utf8("abcd"), Utf8("XY"),
            new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "ab", "X"),
            new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "cd", "Y"));
    }

    [TestMethod]
    public void DeleteEntireText_PreservesBom()
    {
        var encoding = new UTF8Encoding(true, true);
        Apply(Encode(encoding, "delete me"), encoding.GetPreamble(), new BlockPatchOperation(BlockPatchKind.DeleteBlock, "delete me"));
    }

    [TestMethod]
    public void SupportedEncodings_PreserveBomUnicodeAndExactLineEndings()
    {
        Encoding[] encodings = [new UTF8Encoding(false, true), new UTF8Encoding(true, true),
            new UnicodeEncoding(false, true, true), new UnicodeEncoding(true, true, true),
            new UTF32Encoding(false, true, true), new UTF32Encoding(true, true, true)];
        foreach (var encoding in encodings)
        {
            var original = Encode(encoding, "Grüße 😀\r\nα\n漢字\r\nend");
            var target = Encode(encoding, "Grüße 😀\r\nβ😀\n漢字\r\nend");
            Apply(original, target, new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "α", "β😀"));
        }
    }

    [TestMethod]
    public void MissingAmbiguousAndOverlappingOccurrences_AreRejected()
    {
        Reject("abc", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "missing", "x"));
        Reject("abc abc", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "abc", "x"));
        Reject("aaa", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "aa", "x"));
        Reject("ABC", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "abc", "x"));
        Reject("a\r\nb", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "a\nb", "x"));
    }

    [TestMethod]
    public void OverlappingMutationRangesAndInsertionConflicts_AreRejected()
    {
        Reject("abcdef", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "abc", "x"), new BlockPatchOperation(BlockPatchKind.DeleteBlock, "cde"));
        Reject("abcdef", new BlockPatchOperation(BlockPatchKind.DeleteBlock, "abc"), new BlockPatchOperation(BlockPatchKind.InsertAfter, "a", "x"));
        Reject("abcdef", new BlockPatchOperation(BlockPatchKind.InsertBefore, "abc", "x"), new BlockPatchOperation(BlockPatchKind.InsertBefore, "ab", "y"));
        Reject("abcdef", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "abc", "x"), new BlockPatchOperation(BlockPatchKind.InsertBefore, "def", "y"));
    }

    [TestMethod]
    public void InvalidOperationsAndEncoding_AreRejected()
    {
        Reject("abc", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "", "x"));
        Reject("abc", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "abc", "abc"));
        Reject("abc", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "abc", ""));
        Reject("abc", new BlockPatchOperation(BlockPatchKind.DeleteBlock, "abc", "x"));
        Reject("abc", new BlockPatchOperation(BlockPatchKind.InsertAfter, "abc", ""));
        Reject("abc", new BlockPatchOperation((BlockPatchKind)99, "abc", "x"));
        Reject("abc", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "abc", "\ud800"));
        Reject("abc", new BlockPatchOperation(BlockPatchKind.InsertBefore, "abc", "\ufeff"));
        Reject("a\r\nb", new BlockPatchOperation(BlockPatchKind.InsertAfter, "\r", "x"));
        Reject("a\0b", new BlockPatchOperation(BlockPatchKind.ReplaceBlock, "a", "x"));
        var malformed = new byte[] { 0xff, 0x61 };
        Assert.ThrowsExactly<InvalidDataException>(() => BlockPatchEngine.Apply(malformed, Hash(malformed), Hash(Utf8("x")), [new(BlockPatchKind.ReplaceBlock, "a", "x")]));
    }

    [TestMethod]
    public void OriginalAndTargetHashesAreMandatory_AndInputNeverMutates()
    {
        var original = Utf8("old");
        var unchanged = original.ToArray();
        var target = Utf8("new");
        BlockPatchOperation[] operations = [new(BlockPatchKind.ReplaceBlock, "old", "new")];
        Assert.ThrowsExactly<InvalidDataException>(() => BlockPatchEngine.Apply(original, Hash(target), Hash(target), operations));
        Assert.ThrowsExactly<InvalidDataException>(() => BlockPatchEngine.Apply(original, Hash(original), Hash(original), operations));
        Assert.ThrowsExactly<InvalidDataException>(() => BlockPatchEngine.Apply(original, "", Hash(target), operations));
        Assert.ThrowsExactly<InvalidDataException>(() => BlockPatchEngine.Apply(original, Hash(original), "", operations));
        Assert.ThrowsExactly<InvalidDataException>(() => BlockPatchEngine.Apply(original, Hash(original), Hash(target), []));
        CollectionAssert.AreEqual(unchanged, original);
        Apply(original, target, operations);
        CollectionAssert.AreEqual(unchanged, original);
    }

    private static BlockPatchResult Apply(byte[] original, byte[] target, params BlockPatchOperation[] operations)
    {
        var result = BlockPatchEngine.Apply(original, Hash(original).ToLowerInvariant(), Hash(target).ToLowerInvariant(), operations);
        CollectionAssert.AreEqual(target, result.TargetBytes);
        return result;
    }

    private static void Reject(string originalText, params BlockPatchOperation[] operations)
    {
        var original = Utf8(originalText);
        // A syntactically valid but unrelated target hash; check errors are raised
        // before target verification so a hash mismatch cannot mask an invalid edit.
        var exception = Assert.ThrowsExactly<InvalidDataException>(() => BlockPatchEngine.Apply(original, Hash(original), Hash(Utf8("unrelated")), operations));
        Assert.IsFalse(exception.Message.StartsWith("Target SHA-256", StringComparison.Ordinal));
    }

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);
    private static byte[] Encode(Encoding encoding, string text) => encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
}
