namespace ChatABC.Services;

public sealed class ClipboardTextChangedEventArgs : EventArgs
{
    public ClipboardTextChangedEventArgs(uint sequenceNumber, string text)
    {
        SequenceNumber = sequenceNumber;
        Text = text;
    }

    public uint SequenceNumber { get; }

    public string Text { get; }
}
