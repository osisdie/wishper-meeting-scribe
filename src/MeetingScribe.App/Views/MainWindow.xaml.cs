using System.ComponentModel;
using System.Windows;
using MeetingScribe.App.Helpers;
using MeetingScribe.App.ViewModels;

namespace MeetingScribe.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly GlobalHotkeyManager _hotkeyManager;
    private readonly SettingsViewModel _settingsViewModel;
    private H.NotifyIcon.TaskbarIcon? _trayIcon;

    public MainWindow(
        MainViewModel viewModel,
        AiPanelViewModel aiPanelViewModel,
        SettingsViewModel settingsViewModel,
        GlobalHotkeyManager hotkeyManager)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _settingsViewModel = settingsViewModel;
        _hotkeyManager = hotkeyManager;

        DataContext = _viewModel;

        Loaded += OnLoaded;
        Closing += OnClosing;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Register global hotkey
        if (_hotkeyManager.Register(this))
        {
            _hotkeyManager.HotkeyPressed += (_, _) =>
            {
                if (_viewModel.ToggleRecordingCommand.CanExecute(null))
                    _viewModel.ToggleRecordingCommand.Execute(null);
            };
        }

        // Setup system tray
        SetupTrayIcon();

        // Initialize Whisper (downloads model if needed)
        await _viewModel.InitializeAsync();
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new H.NotifyIcon.TaskbarIcon
        {
            ToolTipText = "MeetingScribe",
            Visibility = Visibility.Visible
        };

        var menu = new System.Windows.Controls.ContextMenu();

        var showItem = new System.Windows.Controls.MenuItem { Header = "Show" };
        showItem.Click += (_, _) => { Show(); WindowState = WindowState.Normal; Activate(); };
        menu.Items.Add(showItem);

        var toggleItem = new System.Windows.Controls.MenuItem { Header = "Toggle Recording" };
        toggleItem.Click += (_, _) =>
        {
            if (_viewModel.ToggleRecordingCommand.CanExecute(null))
                _viewModel.ToggleRecordingCommand.Execute(null);
        };
        menu.Items.Add(toggleItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var exitItem = new System.Windows.Controls.MenuItem { Header = "Exit" };
        exitItem.Click += (_, _) =>
        {
            _trayIcon?.Dispose();
            Application.Current.Shutdown();
        };
        menu.Items.Add(exitItem);

        _trayIcon.ContextMenu = menu;
        _trayIcon.TrayLeftMouseDown += (_, _) =>
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        };
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        // Minimize to tray instead of closing
        e.Cancel = true;
        Hide();
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(_settingsViewModel)
        {
            Owner = this
        };
        settingsWindow.ShowDialog();
    }
}
