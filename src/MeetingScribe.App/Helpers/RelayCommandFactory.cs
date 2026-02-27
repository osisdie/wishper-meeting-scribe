namespace MeetingScribe.App.Helpers;

/// <summary>
/// Helpers for dispatching to the WPF UI thread from background threads.
/// </summary>
public static class DispatcherHelper
{
    public static void RunOnUI(Action action)
    {
        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher)
        {
            if (dispatcher.CheckAccess())
                action();
            else
                dispatcher.Invoke(action);
        }
    }

    public static async Task RunOnUIAsync(Action action)
    {
        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher)
        {
            if (dispatcher.CheckAccess())
                action();
            else
                await dispatcher.InvokeAsync(action);
        }
    }
}
