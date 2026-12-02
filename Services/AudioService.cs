namespace ChatABC.Services;

public sealed class AudioService : IAudioService
{
    public bool IsBackgroundAudioMuted => true;

    public bool HasBackgroundAudio => false;

    public bool HasClickAudio => false;

    public IReadOnlyList<string> AvailableAudioFiles => Array.Empty<string>();

    public IReadOnlyList<string> GetDiagnostics() => Array.Empty<string>();

    public void StartBackgroundAudio()
    {
    }

    public void StopBackgroundAudio()
    {
    }

    public void ToggleBackgroundAudio()
    {
    }

    public void PlayMonkeyClick()
    {
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
