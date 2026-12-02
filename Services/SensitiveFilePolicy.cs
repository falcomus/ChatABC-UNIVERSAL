namespace ChatABC.Services;

public static class SensitiveFilePolicy
{
    private static readonly HashSet<string> BlockedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pfx", ".p12", ".snk", ".pem", ".key"
    };

    private static readonly HashSet<string> PrivateKeyFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "id_rsa", "id_dsa", "id_ecdsa", "id_ed25519"
    };

    public static bool IsBlocked(string path)
    {
        var fileName = Path.GetFileName(path);
        return fileName.Equals(".env", StringComparison.OrdinalIgnoreCase) ||
               fileName.StartsWith(".env.", StringComparison.OrdinalIgnoreCase) ||
               PrivateKeyFileNames.Contains(fileName) ||
               BlockedExtensions.Contains(Path.GetExtension(fileName));
    }
}
