using Microsoft.Win32;
using System.IO;
using System.Windows;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow : Window
{
    private CarpetDocument? _currentDocument;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void OpenImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open a carpet map image",
            Filter = "Carpet map images (*.bmp;*.png)|*.bmp;*.png|Bitmap images (*.bmp)|*.bmp|PNG images (*.png)|*.png",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            var imported = CarpetImageImporter.Load(dialog.FileName);
            _currentDocument = imported.Document;
            CarpetPreview.Source = imported.Preview;
            CarpetPreview.Visibility = Visibility.Visible;
            EmptyState.Visibility = Visibility.Collapsed;

            WidthValue.Text = _currentDocument.Grid.Width.ToString("N0");
            HeightValue.Text = _currentDocument.Grid.Height.ToString("N0");
            PaletteValue.Text = _currentDocument.Palette.Count.ToString("N0");
            ProjectStatus.Text = _currentDocument.Name;
            StatusText.Text =
                $"Imported {dialog.SafeFileName} • {_currentDocument.Grid.Width:N0} × {_currentDocument.Grid.Height:N0} • {_currentDocument.Palette.Count:N0} exact RGBA colors";
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
            ArgumentException or NotSupportedException or InvalidOperationException)
        {
            MessageBox.Show(this, $"The image could not be imported.\n\n{exception.Message}",
                "Import failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}