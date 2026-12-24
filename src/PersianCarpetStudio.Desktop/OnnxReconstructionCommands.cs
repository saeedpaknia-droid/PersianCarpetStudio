using Microsoft.Win32;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using System.Globalization;
using System.Windows;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow
{
    private void ReconstructWithAiModel_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before running AI reconstruction.";
            return;
        }

        if (!int.TryParse(ResizeWidthBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var width) ||
            !int.TryParse(ResizeHeightBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var height) ||
            width <= 0 || height <= 0)
        {
            MessageBox.Show(this, "Enter positive integer target dimensions.",
                "Invalid target dimensions", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            OnnxCarpetReconstructionEngine.ValidateOutputSize(
                width, height, _currentDocument.Palette.Count);
        }
        catch (InvalidOperationException exception)
        {
            MessageBox.Show(this, exception.Message,
                "AI output too large", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Installed packages include a checksum-bound ONNX model under Models/.
        // Development builds without a bundled model retain the manual manifest picker.
        var bundledManifest = OnnxModelPackageLocator.FindBundledManifest();
        string manifestPath;
        if (bundledManifest is not null)
        {
            manifestPath = bundledManifest;
        }
        else
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select the checksum-verified ONNX model manifest",
                Filter = "ONNX model manifest (*.manifest.json;*.json)|*.manifest.json;*.json",
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog(this) != true)
                return;
            manifestPath = dialog.FileName;
        }

        // Snapshot the live editor state, including region and yarn-profile edits that may not
        // yet have been serialized back into the current document instance.
        var source = new CarpetDocument(
            _currentDocument.Name,
            _currentDocument.Grid,
            _currentDocument.Palette,
            _currentDocument.Density,
            _regions,
            _yarnProfiles,
            _currentDocument.YarnStockMovements);
        var preservePhysicalSize = PreservePhysicalSizeCheckBox.IsChecked == true;
        try
        {
            StatusText.Text = bundledManifest is null
                ? "Validating selected ONNX model and reconstructing the carpet on CPU…"
                : "Validating bundled ONNX model and reconstructing the carpet on CPU…";
            using var cancellation = new CancellationTokenSource();
            var service = new OnnxCarpetReconstructionService();
            var progress = new AiReconstructionProgressWindow(cancellation) { Owner = this };
            OnnxCarpetReconstructionResult? result = null;
            Exception? reconstructionError = null;

            // Start the CPU inference only after the modal progress window is visible.
            // Its Cancel button signals the same token used by ONNX Runtime RunOptions.
            progress.Loaded += async (_, _) =>
            {
                try
                {
                    result = await Task.Run(
                        () => service.ReconstructAsync(
                            source, manifestPath, width, height,
                            cancellation.Token, preservePhysicalSize));
                }
                catch (Exception exception)
                {
                    reconstructionError = exception;
                }
                finally
                {
                    progress.Complete();
                }
            };
            progress.ShowDialog();

            if (reconstructionError is OperationCanceledException && cancellation.IsCancellationRequested)
            {
                StatusText.Text = "AI reconstruction cancelled; the active carpet map was not changed.";
                return;
            }

            if (reconstructionError is not null)
                throw reconstructionError;
            if (result is null)
                throw new InvalidOperationException("AI reconstruction ended without a result.");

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
            _currentProjectPath = null;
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
