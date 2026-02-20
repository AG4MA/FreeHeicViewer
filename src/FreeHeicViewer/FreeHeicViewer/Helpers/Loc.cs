using System.ComponentModel;
using System.Globalization;
using FreeHeicViewer.Resources;

namespace FreeHeicViewer.Helpers;

/// <summary>
/// Bridges .resx resources to WPF data-binding.
/// Usage in XAML:  {Binding Source={x:Static helpers:Loc.S}, Path=Toolbar_Open}
/// The app automatically picks the language matching the OS culture (IT, EN, ES, FR, DE, PT, JA, ZH, KO).
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    // Singleton
    public static Loc S { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets a localized string by resource key name.
    /// </summary>
    public string? this[string key] => Strings.ResourceManager.GetString(key, Strings.Culture);

    // ── Typed accessors (used from code-behind and XAML) ──

    public string Toolbar_Open      => Strings.Toolbar_Open;
    public string Toolbar_SaveAs    => Strings.Toolbar_SaveAs;
    public string Toolbar_ZoomIn    => Strings.Toolbar_ZoomIn;
    public string Toolbar_ZoomOut   => Strings.Toolbar_ZoomOut;
    public string Toolbar_Fit       => Strings.Toolbar_Fit;
    public string Toolbar_ActualSize => Strings.Toolbar_ActualSize;
    public string Toolbar_Prev      => Strings.Toolbar_Prev;
    public string Toolbar_Next      => Strings.Toolbar_Next;
    public string Toolbar_Rotate    => Strings.Toolbar_Rotate;
    public string Toolbar_DefaultApp => Strings.Toolbar_DefaultApp;

    public string Tip_Open          => Strings.Tip_Open;
    public string Tip_SaveAs        => Strings.Tip_SaveAs;
    public string Tip_ZoomIn        => Strings.Tip_ZoomIn;
    public string Tip_ZoomOut       => Strings.Tip_ZoomOut;
    public string Tip_Fit           => Strings.Tip_Fit;
    public string Tip_ActualSize    => Strings.Tip_ActualSize;
    public string Tip_Prev          => Strings.Tip_Prev;
    public string Tip_Next          => Strings.Tip_Next;
    public string Tip_Rotate        => Strings.Tip_Rotate;
    public string Tip_DefaultApp    => Strings.Tip_DefaultApp;

    public string Welcome_Title     => Strings.Welcome_Title;
    public string Welcome_Subtitle  => Strings.Welcome_Subtitle;
    public string Welcome_DragHint  => Strings.Welcome_DragHint;
    public string Welcome_OpenBtn   => Strings.Welcome_OpenBtn;
    public string Welcome_DefaultBtn => Strings.Welcome_DefaultBtn;

    public string Loading           => Strings.Loading;
    public string Error_CannotOpen  => Strings.Error_CannotOpen;

    public string Dialog_OpenTitle  => Strings.Dialog_OpenTitle;
    public string Dialog_SaveTitle  => Strings.Dialog_SaveTitle;
    public string Dialog_Saved      => Strings.Dialog_Saved;
    public string Dialog_SaveError  => Strings.Dialog_SaveError;
    public string Dialog_Error      => Strings.Dialog_Error;

    /// <summary>
    /// Change language at runtime (optional).
    /// </summary>
    public void SetCulture(CultureInfo culture)
    {
        Strings.Culture = culture;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // refresh all
    }
}
