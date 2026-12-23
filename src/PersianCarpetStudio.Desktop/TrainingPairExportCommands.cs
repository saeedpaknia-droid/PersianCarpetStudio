using Microsoft.Win32;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using System.IO;
using System.Windows;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow
{
    /// <summary>
    /// Exports the currently open map as the source and a separately selected map as
    /// the target of a lossless supervised training pair.
    /// </summary>
    private async void ExportTrainingPair_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a source carpet map before exporting a training pair.";
            return;
        }

        var targetDialog = new OpenFileDialog
        {
            Title = "Choose the target carpet map for this training pair",
            Filter = "Carpet projects and maps (*.pcstudio;*.json;*.bmp;*.png)|*.pcstudio;*.json;*.bmp;*.png",
            CheckFileExists = true
        };
        if (targetDialog.ShowDialog(this) != true) return;

        try
        {
            var extension = Path.GetExtension(targetDialog.FileName);
            CarpetDocument target = extension.Equals(".pcstudio", StringComparison.OrdinalIgnoreCase) ||
                                    extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
                ? await CarpetProjectFile.LoadAsync(targetDialog.FileName)
                : CarpetImageImporter.Load(targetDialog.FileName).Document;

            var saveDialog = new SaveFileDialog
            {
                Title = "Save lossless AI training pair",
                Filter = "Training pair JSON (*.training.json)|*.training.json|JSON files (*.json)|*.json",
                DefaultExt = ".training.json",
                AddExtension = true,
                FileName = Path.GetFileNameWithoutExtension(_currentDocument.Name) + ".training.json"
            };
            if (saveDialog.ShowDialog(this) != true) return;

            await CarpetTrainingPairExporter.ExportAsync(_currentDocument, target, saveDialog.FileName);
            StatusText.Text = $"Exported lossless training pair: {_currentDocument.Grid.Width}×{_currentDocument.Grid.Height} source, {target.Grid.Width}×{target.Grid.Height} target.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or System.Text.Json.JsonException or NotSupportedException)
        {
            MessageBox.Show(this, ex.Message, "Training pair export failed", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Training pair export failed; the open carpet map was not changed.";
        }
    }
}
