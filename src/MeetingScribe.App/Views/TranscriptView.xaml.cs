using System.Collections.Specialized;
using System.Windows.Controls;

namespace MeetingScribe.App.Views;

public partial class TranscriptView : UserControl
{
    public TranscriptView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            // Auto-scroll to bottom when new segments arrive
            if (TranscriptList.ItemsSource is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged += (_, _) =>
                {
                    if (TranscriptList.Items.Count > 0)
                    {
                        TranscriptList.ScrollIntoView(
                            TranscriptList.Items[^1]);
                    }
                };
            }
        };
    }
}
