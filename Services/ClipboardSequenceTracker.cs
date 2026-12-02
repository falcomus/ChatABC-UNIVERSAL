namespace ChatABC.Services;

public sealed class ClipboardSequenceTracker
{
    private uint _lastSequenceNumber;

    public bool IsNew(uint sequenceNumber)
    {
        if (sequenceNumber == 0 || sequenceNumber == _lastSequenceNumber)
        {
            return false;
        }

        return true;
    }

    public void MarkProcessed(uint sequenceNumber)
    {
        _lastSequenceNumber = sequenceNumber;
    }
}
