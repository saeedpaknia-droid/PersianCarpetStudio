using Microsoft.Win32;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using System.Globalization;
using System.Windows;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow
{
    private async void ReconstructWithAiModel_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before running AI reconstruction.";
            return;
        }

        if (!int.TryParse(ResizeWidthBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var width) ||
            !int.TryParse(ResizeHeightBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var height) ||
            width <= 0 || height <= 0 ||
            (long)width * height > 40_000_000)
        {
            MessageBox.Show(this, "Enter positive dimensions. The current safety limit is 40 million knots.",
                "Invalid target dimensions", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var logitCount = (long)width * height * _currentDocument.Palette.Count;
        if (logitCount > 40_000_000)
        {
            MessageBox.Show(this,
                "The requested output is too large for safe CPU inference. Reduce the target dimensions or palette size.",
                "AI output too large", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Select the checksum-verified ONNX model manifest",
            Filter = "ONNX model manifest (*.manifest.json;*.json)|*.manifest.json;*.json",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true)
            return;

        var source = _currentDocument;
        var preservePhysicalSize = PreservePhysicalSizeCheckBox.IsChecked == true;
        try
        {
            StatusText.Text = "Validating model package and reconstructing the carpet on CPU…";
            IsEnabled = false;
            var service = new OnnxCarpetReconstructionService();
            var result = await Task.Run(
                async () => await service.ReconstructAsync(
                    source, dialog.FileName, width, height,
                    preservePhysicalSize: preservePhysicalSize).ConfigureAwait(false));

            // Re-enable the owner before opening the modal preview. ShowDialog will
            // manage the owner's disabled state for the lifetime of the child window.
            IsEnabled = true;

            // Keep the ordinary categorical resize beside the AI candidate for visual comparison.
            // Neither candidate is committed until the user explicitly applies the preview.
            var nearestNeighborBaseline = CarpetResizer.ResizeNearestNeighbor(
                source, width, height, preservePhysicalSize);
            var preview = new AiReconstructionPreviewWindow(
                source, nearestNeighborBaseline, result.Document, result.Report)
            {
                Owner = this
            };
            if (preview.ShowDialog() != true || !preview.ApplyChanges)
            {
                StatusText.Text = "AI reconstruction cancelled; the active carpet map was not changed.";
                return;
            }

            SetDocument(result.Document);
            var changedVsBaseline = CountGridDifferences(
                result.Document.Grid, nearestNeighborBaseline.Grid);
            StatusText.Text =
                $"Experimental AI reconstruction applied: {width:N0} × {height:N0} knots; " +
                $"{changedVsBaseline:N0} knots differ from nearest-neighbor. Save as a new project.";
        }
        catch (Exception ex)
        {
            ShowError("AI reconstruction failed", ex);
            StatusText.Text = "AI reconstruction failed; the source carpet map was not changed.";
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private static long CountGridDifferences(KnotGrid first, KnotGrid second)
    {
        if (first.Width != second.Width || first.Height != second.Height)
            throw new ArgumentException("Comparison grids must have identical dimensions.");
        long changed = 0;
        for (var y = 0; y < first.Height; y++)
        for (var x = 0; x < first.Width; x++)
            if (first.GetColorIndex(x, y) != second.GetColorIndex(x, y))
                changed++;
        return changed;
    }
}
