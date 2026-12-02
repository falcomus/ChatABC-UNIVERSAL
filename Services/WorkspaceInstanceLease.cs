using System.Security.Cryptography;
using System.Text;

namespace ChatABC.Services;

// The named kernel object exists for exactly as long as its owner's handle.
// No thread-affine ownership is held across await; process exit also closes it.
internal sealed class WorkspaceInstanceLease : IDisposable
{
    private readonly List<Mutex> _handles = new();
    internal string WorkspaceId { get; }
    internal string RootPath { get; }
    internal bool IsHeld => _handles.Count == 2;

    private WorkspaceInstanceLease(string workspaceId, string rootPath)
    {
        WorkspaceId = workspaceId.Trim();
        RootPath = Path.GetFullPath(rootPath).TrimEnd('\\', '/');
    }

    internal static string GetName(string prefix, string identity) =>
        @"Local\ChatABC." + prefix + "." +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity.ToUpperInvariant())));

    internal static WorkspaceInstanceLease? TryAcquire(string workspaceId, string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        var lease = new WorkspaceInstanceLease(workspaceId, rootPath);
        try
        {
            foreach (var name in new[]
            {
                GetName("Workspace", lease.WorkspaceId),
                GetName("WorkspaceRoot", lease.RootPath)
            })
            {
                var mutex = new Mutex(false, name, out var createdNew);
                lease._handles.Add(mutex);
                if (!createdNew)
                {
                    lease.Dispose();
                    return null;
                }
            }
            return lease;
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        foreach (var handle in _handles) handle.Dispose();
        _handles.Clear();
    }
}
