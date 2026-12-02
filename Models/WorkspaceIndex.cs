namespace ChatABC.Models;

public sealed class WorkspaceIndex
{
    public WorkspaceIndex(
        string rootPath,
        IReadOnlyList<WorkspaceFile> files,
        IReadOnlyDictionary<string, WorkspaceFile> filesByRelativePath,
        IReadOnlyDictionary<string, IReadOnlyList<WorkspaceFile>> filesByName)
    {
        RootPath = rootPath;
        Files = files;
        FilesByRelativePath = filesByRelativePath;
        FilesByName = filesByName;
    }

    public string RootPath { get; }

    public IReadOnlyList<WorkspaceFile> Files { get; }

    public IReadOnlyDictionary<string, WorkspaceFile> FilesByRelativePath { get; }

    public IReadOnlyDictionary<string, IReadOnlyList<WorkspaceFile>> FilesByName { get; }
}
