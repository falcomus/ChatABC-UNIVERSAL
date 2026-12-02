using ChatABC.Models;

namespace ChatABC.Services;

public interface IFileRequestResolver
{
    FileMatchResult Resolve(string requestedPath, WorkspaceIndex index);
}
