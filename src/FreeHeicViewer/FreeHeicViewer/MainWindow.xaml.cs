using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using FreeHeicViewer.Helpers;
using FreeHeicViewer.Resources;
using FreeHeicViewer.Services;
using Microsoft.Win32;

namespace FreeHeicViewer;

/// <summary>
/// Free HEIC Viewer – Main window with image display, zoom, pan, and folder navigation.
/// </summary>
public partial class MainWindow : Window
{
    // ── State ──────────────────────────────────────────────────────────
    private string? _currentFilePath;
    private List<string> _folderImages = new();
    private int _currentIndex = -1;
    private double _zoomLevel = 1.0;
    private double _rotationAngle;
    private Point _panOrigin;
    private Point _scrollOrigin;
    private bool _isPanning;

    private static readonly string _filter =
        "HEIC/HEIF Images|*.heic;*.heif;*.heics;*.heifs;*.hif;*.avif" +
        "|All Images|*.heic;*.heif;*.heics;*.heifs;*.hif;*.avif;*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tiff;*.webp" +
        "|All Files|*.*";

    internal static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".heic", ".heif", ".heics", ".heifs", ".hif", ".avif"
        };

    // ── Constructor ────────────────────────────────────────────────────
    public MainWindow()
    {
        InitializeComponent();
    }

    // ══════════════════════════════════════════════════════════════════
    //  PUBLIC: called from App.xaml.cs on file-activation
    // ══════════════════════════════════════════════════════════════════
    public async void OpenFile(string filePath)
    {
        if (!File.Exists(filePath)) return;

        _currentFilePath = filePath;
        BuildFolderList(filePath);
        await LoadImageAsync(filePath);
    }

    // ══════════════════════════════════════════════════════════════════
    //  IMAGE LOADING
    // ══════════════════════════════════════════════════════════════════
    private async Task LoadImageAsync(string filePath)
    {
        ShowPanel(Panel.Loading);

        try
        {
            var bitmap = await Task.Run(() => ImageService.LoadImage(filePath));

            ImageDisplay.Source = bitmap;
            _rotationAngle = 0;
            ImageRotation.Angle = 0;
            _zoomLevel = 1.0;

            // Small delay to let layout measure
            await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
            FitToWindow();

            // Update UI
            _currentFilePath = filePath;
            Title = $"Free HEIC Viewer – {Path.GetFileName(filePath)}";
            FileNameText.Text = Path.GetFileName(filePath);
            DimensionsText.Text = $"{bitmap.PixelWidth} × {bitmap.PixelHeight}";
            FileSizeText.Text = FormatFileSize(new FileInfo(filePath).Length);
            ImageIndexText.Text = _folderImages.Count > 1
                ? $"{_currentIndex + 1} / {_folderImages.Count}"
                : "";
            UpdateZoomText();

            ShowPanel(Panel.Image);
        }
        catch (Exception ex)
        {
            ErrorText.Text = $"{Strings.Error_CannotOpen}\n{ex.Message}";
            ShowPanel(Panel.Error);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  FOLDER NAVIGATION
    // ══════════════════════════════════════════════════════════════════
    private void BuildFolderList(string filePath)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (dir == null) return;

        _folderImages = Directory.GetFiles(dir)
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f)))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _currentIndex = _folderImages.FindIndex(
            f => string.Equals(f, filePath, StringComparison.OrdinalIgnoreCase));
    }

    private async void NavigateTo(int delta)
    {
        if (_folderImages.Count == 0) return;

        _currentIndex = (_currentIndex + delta + _folderImages.Count) % _folderImages.Count;
        await LoadImageAsync(_folderImages[_currentIndex]);
    }

    // ══════════════════════════════════════════════════════════════════
    //  ZOOM & PAN
    // ══════════════════════════════════════════════════════════════════
    private void FitToWindow()
    {
        if (ImageDisplay.Source is not BitmapSource bmp) return;

        var w = ImageScrollViewer.ActualWidth > 0 ? ImageScrollViewer.ActualWidth : ActualWidth - 40;
        var h = ImageScrollViewer.ActualHeight > 0 ? ImageScrollViewer.ActualHeight : ActualHeight - 100;

        var scaleX = w / bmp.PixelWidth;
        var scaleY = h / bmp.PixelHeight;
        _zoomLevel = Math.Min(scaleX, scaleY);
        _zoomLevel = Math.Min(_zoomLevel, 1.0); // never upscale past 100 %

        ApplyZoom();
    }

    private void SetZoom(double level)
    {
        _zoomLevel = Math.Clamp(level, 0.05, 20.0);
        ApplyZoom();
    }

    private void ApplyZoom()
    {
        ImageScale.ScaleX = _zoomLevel;
        ImageScale.ScaleY = _zoomLevel;
        UpdateZoomText();
    }

    private void UpdateZoomText()
    {
        ZoomText.Text = $"{_zoomLevel * 100:F0} %";
    }

    // ══════════════════════════════════════════════════════════════════
    //  SAVE-AS (convert to PNG / JPEG)
    // ══════════════════════════════════════════════════════════════════
    private void SaveAs()
    {
        if (_currentFilePath == null) return;

        var dlg = new SaveFileDialog
        {
            Title = Strings.Dialog_SaveTitle,
            FileName = Path.GetFileNameWithoutExtension(_currentFilePath),
            Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp",
            FilterIndex = 1
        };

        if (dlg.ShowDialog() != true) return;

        try
        {
            ImageService.ConvertAndSave(_currentFilePath, dlg.FileName);
            MessageBox.Show($"{Strings.Dialog_Saved}\n{dlg.FileName}", "Free HEIC Viewer",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"{Strings.Dialog_SaveError}\n{ex.Message}",
                Strings.Dialog_Error, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  PANEL MANAGEMENT
    // ══════════════════════════════════════════════════════════════════
    private enum Panel { Welcome, Image, Loading, Error }

    private void ShowPanel(Panel p)
    {
        WelcomePanel.Visibility     = p == Panel.Welcome ? Visibility.Visible : Visibility.Collapsed;
        ImageScrollViewer.Visibility = p == Panel.Image   ? Visibility.Visible : Visibility.Collapsed;
        LoadingPanel.Visibility     = p == Panel.Loading ? Visibility.Visible : Visibility.Collapsed;
        ErrorPanel.Visibility       = p == Panel.Error   ? Visibility.Visible : Visibility.Collapsed;
    }

    // ══════════════════════════════════════════════════════════════════
    //  EVENT HANDLERS – Toolbar
    // ══════════════════════════════════════════════════════════════════
    private void OpenButton_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = Strings.Dialog_OpenTitle, Filter = _filter };
        if (dlg.ShowDialog() == true)
            OpenFile(dlg.FileName);
    }

    private void SaveAsButton_Click(object sender, RoutedEventArgs e) => SaveAs();
    private void ZoomIn_Click(object sender, RoutedEventArgs e)       => SetZoom(_zoomLevel * 1.25);
    private void ZoomOut_Click(object sender, RoutedEventArgs e)      => SetZoom(_zoomLevel / 1.25);
    private void FitToWindow_Click(object sender, RoutedEventArgs e)  => FitToWindow();
    private void ActualSize_Click(object sender, RoutedEventArgs e)   => SetZoom(1.0);
    private void PrevImage_Click(object sender, RoutedEventArgs e)    => NavigateTo(-1);
    private void NextImage_Click(object sender, RoutedEventArgs e)    => NavigateTo(+1);

    private void Rotate_Click(object sender, RoutedEventArgs e)
    {
        _rotationAngle = (_rotationAngle + 90) % 360;
        ImageRotation.Angle = _rotationAngle;
    }

    private void SetDefaultApp_Click(object sender, RoutedEventArgs e)
    {
        FileAssociationHelper.OpenDefaultAppsSettings();
    }

    // ══════════════════════════════════════════════════════════════════
    //  EVENT HANDLERS – Keyboard
    // ══════════════════════════════════════════════════════════════════
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Left:  NavigateTo(-1);       break;
            case Key.Right: NavigateTo(+1);       break;
            case Key.OemPlus or Key.Add:   SetZoom(_zoomLevel * 1.25); break;
            case Key.OemMinus or Key.Subtract: SetZoom(_zoomLevel / 1.25); break;
            case Key.D1:    SetZoom(1.0);         break;
            case Key.F:     FitToWindow();        break;
            case Key.R:     Rotate_Click(sender, e); break;
            case Key.Escape: Close();             break;
            case Key.O when Keyboard.Modifiers == ModifierKeys.Control:
                OpenButton_Click(sender, e); break;
            case Key.S when Keyboard.Modifiers == ModifierKeys.Control:
                SaveAs(); break;
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  EVENT HANDLERS – Mouse (zoom & pan)
    // ══════════════════════════════════════════════════════════════════
    private void ImageScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (ImageDisplay.Source == null) return;

        double factor = e.Delta > 0 ? 1.15 : 1.0 / 1.15;
        SetZoom(_zoomLevel * factor);
        e.Handled = true;
    }

    private void ImageScrollViewer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ImageDisplay.Source == null) return;

        _isPanning = true;
        _panOrigin = e.GetPosition(ImageScrollViewer);
        _scrollOrigin = new Point(ImageScrollViewer.HorizontalOffset,
                                   ImageScrollViewer.VerticalOffset);
        ImageScrollViewer.CaptureMouse();
        Cursor = Cursors.Hand;
    }

    private void ImageScrollViewer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isPanning = false;
        ImageScrollViewer.ReleaseMouseCapture();
        Cursor = Cursors.Arrow;
    }

    private void ImageScrollViewer_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_isPanning) return;

        var pos = e.GetPosition(ImageScrollViewer);
        var dx = pos.X - _panOrigin.X;
        var dy = pos.Y - _panOrigin.Y;

        ImageScrollViewer.ScrollToHorizontalOffset(_scrollOrigin.X - dx);
        ImageScrollViewer.ScrollToVerticalOffset(_scrollOrigin.Y - dy);
    }

    // ══════════════════════════════════════════════════════════════════
    //  EVENT HANDLERS – Drag & Drop
    // ══════════════════════════════════════════════════════════════════
    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;

        var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
        if (files.Length > 0)
            OpenFile(files[0]);
    }

    // ══════════════════════════════════════════════════════════════════
    //  EVENT HANDLERS – Window resize (re-fit)
    // ══════════════════════════════════════════════════════════════════
    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Only re-fit if currently smaller than actual size
        if (ImageDisplay.Source is BitmapSource bmp)
        {
            var maxFit = Math.Min(
                (ImageScrollViewer.ActualWidth > 0 ? ImageScrollViewer.ActualWidth : ActualWidth) / bmp.PixelWidth,
                (ImageScrollViewer.ActualHeight > 0 ? ImageScrollViewer.ActualHeight : ActualHeight) / bmp.PixelHeight);
            if (_zoomLevel <= maxFit)
                FitToWindow();
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  HELPERS
    // ══════════════════════════════════════════════════════════════════
    private static string FormatFileSize(long bytes) => bytes switch
    {
        < 1024        => $"{bytes} B",
        < 1048576     => $"{bytes / 1024.0:F1} KB",
        < 1073741824  => $"{bytes / 1048576.0:F1} MB",
        _             => $"{bytes / 1073741824.0:F2} GB"
    };
}