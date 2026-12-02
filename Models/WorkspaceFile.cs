namespace ChatABC.Models;

public sealed record WorkspaceFile(
    string AbsolutePath,
    string RelativePath,
    string FileName,
    long Length);
