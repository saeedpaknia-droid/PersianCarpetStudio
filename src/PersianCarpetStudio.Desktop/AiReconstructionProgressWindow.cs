using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PersianCarpetStudio.Desktop;

/// <summary>Modal progress surface that can cancel an active ONNX reconstruction.</summary>
public sealed class AiReconstructionProgressWindow : Window
{
    private readonly CancellationTokenSource _cancellation;
    private readonly TextBlock _status;
    private readonly Button _cancelButton;
    private bool _operationCompleted;

    public AiReconstructionProgressWindow(CancellationTokenSource cancellation)
    {
        ArgumentNullException.ThrowIfNull(cancellation);
        _cancellation = cancellation;

        Title = "AI reconstruction";
        Width = 430;
        SizeToContent = System.Windows.SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        _status = new TextBlock
        {
            Text = "Validating the ONNX model and reconstructing the carpet on CPU…",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16),
            Foreground = Brushes.White
        };
        _cancelButton = new Button
        {
            Content = "Cancel reconstruction",
            Padding = new Thickness(16, 8, 16, 8),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        _cancelButton.Click += (_, _) => RequestCancellation();

        var content = new StackPanel { Margin = new Thickness(22) };
        content.Children.Add(new TextBlock
        {
            Text = "AI RECONSTRUCTION IN PROGRESS",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)),
            Margin = new Thickness(0, 0, 0, 10)
        });
        content.Children.Add(_status);
        content.Children.Add(_cancelButton);
        Content = content;
    }

    /// <summary>Allows the owner to close the progress window after the operation has ended.</summary>
    public void Complete()
    {
        _operationCompleted = true;
        Close();
    }

    private void RequestCancellation()
    {
        if (_cancellation.IsCancellationRequested)
            return;

        _cancelButton.IsEnabled = false;
        _status.Text = "Cancellation requested. Waiting for ONNX Runtime to stop the active inference…";
        _cancellation.Cancel();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_operationCompleted)
        {
            e.Cancel = true;
            RequestCancellation();
            return;
        }

        base.OnClosing(e);
    }
}
