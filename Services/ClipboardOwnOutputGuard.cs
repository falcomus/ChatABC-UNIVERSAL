using System.Security.Cryptography;
using System.Text;

namespace ChatABC.Services;

public sealed class ClipboardOwnOutputGuard
{
    private readonly object _sync = new();
    private readonly Func<DateTimeOffset> _clock;
    private string? _fingerprint;
    private DateTimeOffset _expiresAt;
    private long _registration;

    public ClipboardOwnOutputGuard(Func<DateTimeOffset>? clock = null) =>
        _clock = clock ?? (() => DateTimeOffset.UtcNow);

    public long Register(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        lock (_sync)
        {
            _registration++;
            _fingerprint = Fingerprint(text);
            _expiresAt = _clock().AddSeconds(10);
            return _registration;
        }
    }

    public void Cancel(long registration)
    {
        lock (_sync)
        {
            if (_registration == registration) _fingerprint = null;
        }
    }

    public bool ShouldSuppress(string text)
    {
        lock (_sync)
        {
            if (_fingerprint is null) return false;
            if (_clock() > _expiresAt)
            {
                _fingerprint = null;
                return false;
            }

            if (!string.Equals(_fingerprint, Fingerprint(text), StringComparison.Ordinal)) return false;
            _fingerprint = null;
            return true;
        }
    }

    private static string Fingerprint(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
