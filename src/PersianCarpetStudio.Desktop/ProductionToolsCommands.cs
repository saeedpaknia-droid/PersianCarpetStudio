using System.Windows;
using System.IO;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow
{
    private void ProductionTools_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet project before using the production tools.";
            return;
        }

        try
        {
            var window = new CarpetProductionToolsWindow(_currentDocument) { Owner = this };
            if (window.ShowDialog() == true && window.UpdatedDocument is { } updated)
            {
                SetDocument(updated);
                StatusText.Text = "Production tools changes were applied. Save the project to keep them.";
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or
                                           IOException or UnauthorizedAccessException)
        {
            ShowError("Production tools failed", exception);
        }
    }
}
