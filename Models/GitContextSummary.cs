namespace ChatABC.Models;

public sealed record GitContextSummary(
    string Branch,
    string Commit,
    bool IsWorkingTreeClean,
    string ShortStatus);
