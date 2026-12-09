using System.Media;
using System.Windows;

using iNKORE.UI.WPF.Modern.Common;
using iNKORE.UI.WPF.Modern.Helpers.Styles;

namespace _1g1r_retroplay.WPF.Services;
/// <summary>
/// Describes a message box shown by the <see cref="IDialogService"/>.
/// Every property maps to a setting of the iNKORE message box; anything left unset keeps the library default.
/// </summary>
public sealed class MessageBoxRequest
{
    public MessageBoxRequest(string message)
    {
        Message = message;
    }

    /// <summary>
    /// The text displayed in the body of the message box.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// The text displayed in the title bar. An empty title collapses the header.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Which buttons are displayed. Defaults to a single OK button.
    /// </summary>
    public MessageBoxButton Buttons { get; init; } = MessageBoxButton.OK;

    /// <summary>
    /// One of the stock icons. <see cref="MessageBoxImage.None"/> hides the icon.
    /// Ignored when <see cref="Icon"/> is set.
    /// </summary>
    public MessageBoxImage Image { get; init; } = MessageBoxImage.None;

    /// <summary>
    /// A custom icon that replaces <see cref="Image"/>, for example a
    /// <see cref="FontIconSource"/> built from a <c>SegoeFluentIcons</c> glyph.
    /// </summary>
    public IconSource? Icon { get; init; }

    /// <summary>
    /// The result used when the box is dismissed without clicking a button,
    /// for example with the title bar close button. <see cref="MessageBoxResult.None"/> when not set.
    /// </summary>
    public MessageBoxResult? DefaultResult { get; init; }

    /// <summary>
    /// Customization of the OK button. Only visible when <see cref="Buttons"/> includes it.
    /// </summary>
    public MessageBoxButtonOptions OK { get; init; } = new();

    /// <summary>
    /// Customization of the Yes button. Only visible when <see cref="Buttons"/> includes it.
    /// </summary>
    public MessageBoxButtonOptions Yes { get; init; } = new();

    /// <summary>
    /// Customization of the No button. Only visible when <see cref="Buttons"/> includes it.
    /// </summary>
    public MessageBoxButtonOptions No { get; init; } = new();

    /// <summary>
    /// Customization of the Cancel button. Only visible when <see cref="Buttons"/> includes it.
    /// </summary>
    public MessageBoxButtonOptions Cancel { get; init; } = new();

    /// <summary>
    /// The corner radius of the window. Defaults to the value from the message box theme.
    /// </summary>
    public CornerRadius? CornerRadius { get; init; }

    /// <summary>
    /// The system backdrop of the window. Defaults to <c>MessageBox.DefaultBackdropType</c> (Mica).
    /// </summary>
    public BackdropType? BackdropType { get; init; }

    /// <summary>
    /// Whether a system sound is played when the box opens. Defaults to true.
    /// </summary>
    public bool PlaySound { get; init; } = true;

    /// <summary>
    /// Overrides the sound that is played on open. When null the sound matching <see cref="Image"/> is used.
    /// </summary>
    public SystemSound? Sound { get; init; }

    /// <summary>
    /// The window that owns the box. Defaults to the application's main window.
    /// </summary>
    public Window? Owner { get; init; }
}
