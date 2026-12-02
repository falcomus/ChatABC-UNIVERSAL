using DrawingSystemIcons = System.Drawing.SystemIcons;
using FormsMouseEventArgs = System.Windows.Forms.MouseEventArgs;
using FormsMouseButtons = System.Windows.Forms.MouseButtons;
using FormsNotifyIcon = System.Windows.Forms.NotifyIcon;
using FormsToolStripMenuItem = System.Windows.Forms.ToolStripMenuItem;
using FormsContextMenuStrip = System.Windows.Forms.ContextMenuStrip;
using ChatABC.Models;

namespace ChatABC.Services;

internal sealed class TrayIconService : IDisposable
{
    private static int _activeInstanceCount;
    private readonly Action _openApplication;
    private readonly Action? _chooseWorkspace;
    private readonly Action<WorkspaceProfile>? _activateWorkspace;
    private readonly Action? _openWorkspaceFolder;
    private readonly Action? _copyTraining;
    private readonly FormsNotifyIcon _notifyIcon;
    private readonly System.Drawing.Icon _normalIcon;
    private readonly FormsToolStripMenuItem _openItem;
    private string _workspaceTooltip = "Chat ABC";
    private readonly FormsContextMenuStrip _contextMenu;
    private readonly FormsToolStripMenuItem _workspaceStatusItem;
    private readonly FormsToolStripMenuItem _workspaceMenuItem;
    private readonly FormsToolStripMenuItem _openWorkspaceFolderItem;
    private readonly FormsToolStripMenuItem _clipboardBongoItem;
    private readonly System.Windows.Forms.MouseEventHandler _mouseClickHandler;
    private readonly EventHandler _balloonTipClickedHandler;
    private Action? _toastClickAction;
    private bool _disposed;

    public TrayIconService(
        bool isClipboardBongoEnabled,
        Action openApplication,
        Action toggleClipboardBongo,
        Action exitApplication)
        : this(
            isClipboardBongoEnabled,
            openApplication,
            toggleClipboardBongo,
            exitApplication,
            chooseWorkspace: null,
            activateWorkspace: null,
            openWorkspaceFolder: null,
            openDownloadsFolder: null,
            copyTraining: null)
    {
    }

    public TrayIconService(
        bool isClipboardBongoEnabled,
        Action openApplication,
        Action toggleClipboardBongo,
        Action exitApplication,
        Action? chooseWorkspace,
        Action<WorkspaceProfile>? activateWorkspace,
        Action? openWorkspaceFolder,
        Action? openDownloadsFolder,
        Action? copyTraining = null)
    {
        ArgumentNullException.ThrowIfNull(openApplication);
        ArgumentNullException.ThrowIfNull(toggleClipboardBongo);
        ArgumentNullException.ThrowIfNull(exitApplication);
        _openApplication = openApplication;
        _chooseWorkspace = chooseWorkspace;
        _activateWorkspace = activateWorkspace;
        _openWorkspaceFolder = openWorkspaceFolder;
        _copyTraining = copyTraining;

        _workspaceStatusItem = new FormsToolStripMenuItem("Workspace: keiner")
        {
            Enabled = false
        };

        _workspaceMenuItem = new FormsToolStripMenuItem("Workspace wechseln");
        if (_chooseWorkspace is not null)
        {
            _workspaceMenuItem.DropDownItems.Add(new FormsToolStripMenuItem(
                "Workspace auswählen...",
                null,
                (_, _) => _chooseWorkspace()));
        }

        _openWorkspaceFolderItem = new FormsToolStripMenuItem("Workspace-Ordner öffnen")
        {
            Enabled = false
        };
        if (_openWorkspaceFolder is not null)
        {
            _openWorkspaceFolderItem.Click += (_, _) => _openWorkspaceFolder();
        }

        var openDownloadsFolderItem = new FormsToolStripMenuItem("Downloads-Ordner öffnen")
        {
            Enabled = openDownloadsFolder is not null
        };
        if (openDownloadsFolder is not null)
        {
            openDownloadsFolderItem.Click += (_, _) => openDownloadsFolder();
        }

        var copyTrainingItem = new FormsToolStripMenuItem("Training kopieren")
        {
            Enabled = _copyTraining is not null
        };
        copyTrainingItem.Click += (_, _) => CopyTrainingFromMenu();

        _openItem = new FormsToolStripMenuItem("Chat ABC öffnen");
        _openItem.Click += (_, _) =>
        {
            if (!DialogOwnerPolicy.TryActivatePendingConfirmation()) openApplication();
        };

        _clipboardBongoItem = new FormsToolStripMenuItem(isClipboardBongoEnabled
            ? "Clipboard Bongo ausschalten"
            : "Clipboard Bongo einschalten");
        _clipboardBongoItem.Click += (_, _) => toggleClipboardBongo();

        var exitItem = new FormsToolStripMenuItem("Beenden");
        exitItem.Click += (_, _) => exitApplication();

        _contextMenu = new FormsContextMenuStrip();
        _contextMenu.Items.Add(_workspaceStatusItem);
        _contextMenu.Items.Add(_workspaceMenuItem);
        _contextMenu.Items.Add(_openWorkspaceFolderItem);
        _contextMenu.Items.Add(openDownloadsFolderItem);
        _contextMenu.Items.Add(copyTrainingItem);
        _contextMenu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        _contextMenu.Items.Add(_openItem);
        _contextMenu.Items.Add(_clipboardBongoItem);
        _contextMenu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        _contextMenu.Items.Add(exitItem);

        _normalIcon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? DrawingSystemIcons.Application;
        _notifyIcon = new FormsNotifyIcon
        {
            Icon = _normalIcon,
            Text = "Chat ABC",
            ContextMenuStrip = _contextMenu,
            Visible = false
        };
        _notifyIcon.MouseClick += OnMouseClick;
        _balloonTipClickedHandler = (_, _) => OpenApplicationFromToast();
        _notifyIcon.BalloonTipClicked += _balloonTipClickedHandler;

        void OnMouseClick(object? sender, FormsMouseEventArgs e)
        {
            HandleMouseClick(e.Button, e.Clicks);
        }

        _mouseClickHandler = OnMouseClick;
        if (Interlocked.CompareExchange(ref _activeInstanceCount, 1, 0) != 0)
        {
            _notifyIcon.MouseClick -= _mouseClickHandler;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
            throw new InvalidOperationException("Es ist bereits ein Chat-ABC-Tray-Icon aktiv.");
        }

        try
        {
            _notifyIcon.Visible = true;
            UpdateConfirmationState();
            DialogOwnerPolicy.ConfirmationChanged += OnConfirmationChanged;
        }
        catch
        {
            Interlocked.Exchange(ref _activeInstanceCount, 0);
            _notifyIcon.MouseClick -= _mouseClickHandler;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
            throw;
        }
    }

    internal static bool HasActiveIcon => Volatile.Read(ref _activeInstanceCount) == 1;

    internal bool IsVisible => !_disposed && _notifyIcon.Visible;

    internal string TooltipText => _notifyIcon.Text ?? string.Empty;

    internal string ClipboardBongoMenuText => _clipboardBongoItem.Text ?? string.Empty;

    internal int WorkspaceMenuEntryCount =>
        _workspaceMenuItem.DropDownItems
            .OfType<FormsToolStripMenuItem>()
            .Count(item => item.Tag is WorkspaceProfile);

    internal AppToast? LastToast { get; private set; }

    internal void HandleMouseClick(FormsMouseButtons button, int clicks)
    {
        if (_disposed || button != FormsMouseButtons.Left)
        {
            return;
        }

        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;
        _contextMenu.Show(System.Windows.Forms.Cursor.Position);
    }

    public void UpdateWorkspaces(
        IEnumerable<WorkspaceProfile> workspaces,
        WorkspaceProfile? activeWorkspace)
    {
        if (_disposed)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(workspaces);

        _workspaceStatusItem.Text = activeWorkspace is null
            ? "Workspace: keiner"
            : $"Workspace: {activeWorkspace.DisplayName}";
        _workspaceStatusItem.ToolTipText = activeWorkspace?.RootPath ?? string.Empty;
        _openWorkspaceFolderItem.Enabled =
            _openWorkspaceFolder is not null &&
            activeWorkspace?.IsAvailable == true;

        var fixedItemCount = _chooseWorkspace is null ? 0 : 1;
        while (_workspaceMenuItem.DropDownItems.Count > fixedItemCount)
        {
            _workspaceMenuItem.DropDownItems.RemoveAt(_workspaceMenuItem.DropDownItems.Count - 1);
        }

        var workspaceList = workspaces
            .OrderByDescending(workspace => workspace.LastUsedAt)
            .Aggregate(
                new List<WorkspaceProfile>(),
                (unique, workspace) =>
                {
                    if (!unique.Any(existing =>
                            string.Equals(
                                existing.WorkspaceId,
                                workspace.WorkspaceId,
                                StringComparison.OrdinalIgnoreCase) ||
                            (!string.IsNullOrWhiteSpace(existing.WorkspaceKey) &&
                             !string.IsNullOrWhiteSpace(workspace.WorkspaceKey) &&
                             string.Equals(
                                 existing.WorkspaceKey,
                                 workspace.WorkspaceKey,
                                 StringComparison.OrdinalIgnoreCase)) ||
                            WorkspaceGuard.PathsEqual(existing.RootPath, workspace.RootPath)))
                    {
                        unique.Add(workspace);
                    }

                    return unique;
                })
            .OrderBy(workspace => workspace.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        if (_chooseWorkspace is not null && workspaceList.Length > 0)
        {
            _workspaceMenuItem.DropDownItems.Add(new System.Windows.Forms.ToolStripSeparator());
        }

        foreach (var workspace in workspaceList)
        {
            var capturedWorkspace = workspace;
            var isActive = string.Equals(
                workspace.WorkspaceId,
                activeWorkspace?.WorkspaceId,
                StringComparison.OrdinalIgnoreCase);

            var item = new FormsToolStripMenuItem(workspace.DisplayName)
            {
                Checked = isActive,
                Enabled = workspace.IsAvailable && !isActive,
                ToolTipText = workspace.RootPath,
                Tag = workspace
            };

            if (_activateWorkspace is not null)
            {
                item.Click += (_, _) => _activateWorkspace(capturedWorkspace);
            }
            else
            {
                item.Enabled = false;
            }

            _workspaceMenuItem.DropDownItems.Add(item);
        }

        _workspaceMenuItem.Enabled =
            _chooseWorkspace is not null ||
            (_activateWorkspace is not null && workspaceList.Length > 0);

        _workspaceTooltip = activeWorkspace is null
            ? "Chat ABC"
            : $"Chat ABC · {activeWorkspace.DisplayName}";
        UpdateConfirmationState();
    }

    private void OnConfirmationChanged(object? sender, EventArgs e) => UpdateConfirmationState();

    private void UpdateConfirmationState()
    {
        if (_disposed) return;
        var waiting = DialogOwnerPolicy.HasPendingConfirmation;
        var tooltip = waiting ? $"Bestätigung wartet · {_workspaceTooltip}" : _workspaceTooltip;
        _notifyIcon.Text = tooltip.Length <= 63 ? tooltip : tooltip[..63];
        _notifyIcon.Icon = waiting ? DrawingSystemIcons.Warning : _normalIcon;
        _openItem.Text = waiting ? "Wartende Bestätigung anzeigen" : "Chat ABC öffnen";
    }

    internal void CopyTrainingFromMenu()
    {
        if (!_disposed)
        {
            _copyTraining?.Invoke();
        }
    }

    public void SetClipboardBongoEnabled(bool isEnabled)
    {
        if (!_disposed)
        {
            _clipboardBongoItem.Text = isEnabled
                ? "Clipboard Bongo ausschalten"
                : "Clipboard Bongo einschalten";
        }
    }

    public void ShowToast(AppToast toast)
    {
        ArgumentNullException.ThrowIfNull(toast);
        if (_disposed)
        {
            return;
        }

        LastToast = toast;
        _toastClickAction = toast.ClickAction;
        _notifyIcon.BalloonTipTitle = toast.Title;
        _notifyIcon.BalloonTipText = toast.Message;
        _notifyIcon.ShowBalloonTip(toast.TimeoutMilliseconds);
    }

    internal void OpenApplicationFromToast()
    {
        if (_disposed)
        {
            return;
        }

        var clickAction = _toastClickAction;
        _toastClickAction = null;
        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;

        if (clickAction is not null)
        {
            clickAction();
            return;
        }

        _openApplication();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DialogOwnerPolicy.ConfirmationChanged -= OnConfirmationChanged;
        _toastClickAction = null;
        try
        {
            _notifyIcon.Visible = false;
            _notifyIcon.MouseClick -= _mouseClickHandler;
            _notifyIcon.BalloonTipClicked -= _balloonTipClickedHandler;
            _notifyIcon.ContextMenuStrip = null;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
        }
        finally
        {
            Interlocked.Exchange(ref _activeInstanceCount, 0);
        }
    }
}
