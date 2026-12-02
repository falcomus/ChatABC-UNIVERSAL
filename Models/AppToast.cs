namespace ChatABC.Models;

public sealed class AppToast : EventArgs
{
    public AppToast(string title, string message, int timeoutMilliseconds)
    {
        Title = title;
        Message = message;
        TimeoutMilliseconds = timeoutMilliseconds;
    }

    public string Title { get; }

    public string Message { get; }

    public int TimeoutMilliseconds { get; }

    internal Action? ClickAction { get; set; }
}
