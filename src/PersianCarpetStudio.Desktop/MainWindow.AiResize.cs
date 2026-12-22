using Microsoft.Win32;
using PersianCarpetStudio.Application;
using System.IO;
using System.Windows;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow
{
    private void SelectAiModelManifest_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select the ONNX model manifest",
            Filter = "ONNX model manifest (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == true)
        {
            AiModelManifestPathBox.Text = dialog.FileName;
            StatusText.Text = "ONNX model manifest selected. Package validation will run before inference.";
        }
    }

    private async void AiResize_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before running AI Resize.";
            return;
        }

        var manifestPath = AiModelManifestPathBox.Text;
        if (string.IsNullOrWhiteSpace(manifestPath) ||
            manifestPath == "No ONNX model selected")
        {
            StatusText.Text = "Select a trained ONNX model manifest first.";
            return;
        }

        if (!int.TryParse(ResizeWidthBox.Text, out var targetWidth) || targetWidth <= 0 ||
            !int.TryParse(ResizeHeightBox.Text, out var targetHeight) || targetHeight <= 0)
        {
            MessageBox.Show(this, "Enter positive integer target width and height in knots.",
                "Invalid AI Resize dimensions", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            StatusText.Text = "Validating ONNX model package and preparing AI Resize...";
            var service = new OnnxCarpetReconstructionService();
            var result = await service.ReconstructAsync(
                _currentDocument, manifestPath, targetWidth, targetHeight);

            SetDocument(result.Document);
            _currentProjectPath = null;
            StatusText.Text =
                $"AI Resize completed: {result.Report.OutputWidth:N0} × {result.Report.OutputHeight:N0} knots; " +
                $"{result.Report.UsedPaletteColorCount}/{result.Report.PaletteSize} palette colors used. " +
                "Save as a new project to preserve the original map.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                           ArgumentException or InvalidDataException or InvalidOperationException)
        {
            StatusText.Text = "AI Resize failed. The original map remains unchanged.";
            MessageBox.Show(this, exception.Message, "AI Resize failed",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
