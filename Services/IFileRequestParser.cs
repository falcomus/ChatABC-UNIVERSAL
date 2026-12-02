namespace ChatABC.Services;

public interface IFileRequestParser
{
    IReadOnlyList<string> Parse(string text);
}
