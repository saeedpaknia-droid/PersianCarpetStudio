using Microsoft.Win32;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using System.Windows;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow
{
    private bool _aiReconstructionInProgress;

    private async void ReconstructWithAiModel_Click(object sender, RoutedEventArgs e)
    {
        if (_aiReconstructionInProgress)
            return;

        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before running experimental AI resize.";
            return;
        }

        if (!int.TryParse(ResizeWidthBox.Text, out var targetWidth) ||
            !int.TryParse(ResizeHeightBox.Text, out var targetHeight) ||
            targetWidth <= 0 || targetHeight <= 0)
        {
            MessageBox.Show(this, "Enter positive integer target width and height in knots.",
                "Invalid AI resize dimensions", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        OpenFileDialog dialog = new()
        {
            Title = "Select the checksum-verified ONNX model manifest",
            Filter = "ONNX model manifest (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true)
            return;

        var preservePhysicalSize = PreservePhysicalSizeCheckBox.IsChecked == true;
        var source = new CarpetDocument(
            _currentDocument.Name,
            _currentDocument.Grid,
            _currentDocument.Palette,
            _currentDocument.Density,
            _regions,
            _yarnProfiles,
            _currentDocument.YarnStockMovements);

        using var cancellation = new CancellationTokenSource();
        var progress = new AiReconstructionProgressWindow(cancellation) { Owner = this };
        _aiReconstructionInProgress = true;

        try
        {
            StatusText.Text = "Validating the model package and running experimental CPU reconstruction...";
            progress.Show();

            var service = new OnnxCarpetReconstructionService();
            var result = await service.ReconstructAsync(
                source,
                dialog.FileName,
                targetWidth,
                targetHeight,
                cancellation.Token,
                preservePhysicalSize);

            cancellation.Token.ThrowIfCancellationRequested();
            progress.Complete();

            var baseline = CarpetResizer.ResizeNearestNeighbor(
                source, targetWidth, targetHeight, preservePhysicalSize);
            var preview = new AiReconstructionPreviewWindow(
                source, baseline, result.Document, result.Report) { Owner = this };

            if (preview.ShowDialog() != true || !preview.ApplyChanges)
            {
                StatusText.Text = "AI resize cancelled; the original carpet map was not changed.";
                return;
            }

            SetDocument(result.Document);
            _currentProjectPath = null;
            StatusText.Text =
                $"Experimental AI resize applied: {result.Report.OutputWidth:N0} × {result.Report.OutputHeight:N0} knots; " +
                $"{result.Report.UsedPaletteColorCount}/{result.Report.PaletteSize} palette colors used. " +
                $"Model SHA-256: {result.Report.ModelSha256}. Save as a new project to preserve the original.";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "AI reconstruction cancelled; the original carpet map was not changed.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                           ArgumentException or InvalidOperationException or
                                           OutOfMemoryException or OverflowException)
        {
            StatusText.Text = "AI reconstruction failed; the original carpet map remains unchanged.";
            MessageBox.Show(this, exception.Message, "Experimental AI resize failed",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            progress.Complete();
            _aiReconstructionInProgress = false;
        }
    }
}
