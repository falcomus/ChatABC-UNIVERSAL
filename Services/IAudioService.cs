namespace ChatABC.Services;

public interface IAudioService : IDisposable
{
    bool IsBackgroundAudioMuted { get; }
    bool HasBackgroundAudio { get; }
    bool HasClickAudio { get; }
    IReadOnlyList<string> AvailableAudioFiles { get; }
    IReadOnlyList<string> GetDiagnostics();
    void StartBackgroundAudio();
    void StopBackgroundAudio();
    void ToggleBackgroundAudio();
    void PlayMonkeyClick();
}
