using System.IO;
using System.Windows;
using FreeHeicViewer.Helpers;

namespace FreeHeicViewer;

/// <summary>
/// Free HEIC Viewer – Application entry point.
/// Handles command-line file activation (double-click) and drag-drop startup.
/// </summary>
public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        // Register file associations when running unpackaged (not from Store)
        FileAssociationHelper.EnsureFileAssociations();

        var mainWindow = new MainWindow();
        mainWindow.Show();

        // If launched via double-click / "Open with", the file path is arg[0]
        if (e.Args.Length > 0 && File.Exists(e.Args[0]))
        {
            mainWindow.OpenFile(e.Args[0]);
        }
    }
}

