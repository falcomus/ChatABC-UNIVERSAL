namespace ChatABC.Services;

public interface IAppDialogService
{
    void ShowAbout();

    void ShowError(string title, string message);

    void ShowInfo(string title, string message);

    bool ConfirmApply(string title, string message);

    bool ConfirmChangePackage(string title, string message) => ConfirmApply(title, message);
}
