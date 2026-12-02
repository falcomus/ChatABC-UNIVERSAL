namespace ChatABC.Models;

public sealed record GitChangeContextResult(
    bool IsRepository,
    bool IsSafe,
    string Markdown,
    string Message);
