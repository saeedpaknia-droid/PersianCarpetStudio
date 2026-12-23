using Microsoft.Win32;
using PersianCarpetStudio.Application;
using System.Globalization;
using System.IO;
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
            width <= 0 || height <= 0)
        {
            MessageBox.Show(this, "Enter positive integer target dimensions in the New width and New height fields.",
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
        try
        {
            StatusText.Text = "Validating model package and reconstructing the carpet on CPU…";
            IsEnabled = false;
            var service = new OnnxCarpetReconstructionService();
            var result = await Task.Run(
                async () => await service.ReconstructAsync(source, dialog.FileName, width, height)
                    .ConfigureAwait(false));
            SetDocument(result.Document);
            StatusText.Text =
                $"Experimental AI reconstruction complete: {width:N0} × {height:N0} knots; " +
                $"{result.Report.UsedPaletteColorCount} palette colors used; " +
                $"model SHA-256 {result.Report.ModelSha256[..12]}… Save the result as a new project.";
            MessageBox.Show(this,
                $"Experimental AI reconstruction completed.\n\n" +
                $"Output: {result.Report.OutputWidth:N0} × {result.Report.OutputHeight:N0} knots\n" +
                $"Palette colors used: {result.Report.UsedPaletteColorCount} / {result.Report.PaletteSize}\n" +
                $"Semantic regions preserved: {result.Report.PreservedRegionCount}\n" +
                $"Yarn profiles preserved: {result.Report.PreservedYarnProfileCount}\n" +
                $"Stock movements preserved: {result.Report.PreservedStockMovementCount}\n" +
                $"{string.Join(Environment.NewLine, result.Report.PreservationNotes)}\n\n" +
                $"Model SHA-256: {result.Report.ModelSha256}\n\n" +
                "The source project file was not overwritten. Save this result as a new project.",
                "Experimental AI reconstruction complete", MessageBoxButton.OK, MessageBoxImage.Information);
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
}
