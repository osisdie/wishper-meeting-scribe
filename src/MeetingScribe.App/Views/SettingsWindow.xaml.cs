using System.Windows;
using MeetingScribe.App.ViewModels;

namespace MeetingScribe.App.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
