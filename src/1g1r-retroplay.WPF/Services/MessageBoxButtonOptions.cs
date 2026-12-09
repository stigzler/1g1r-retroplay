using System.Windows;
using System.Windows.Input;

namespace _1g1r_retroplay.WPF.Services;
/// <summary>
/// Customizes a single button of a message box shown by the <see cref="IDialogService"/>.
/// Every property is optional; anything left null keeps the iNKORE default for that button.
/// </summary>
public sealed class MessageBoxButtonOptions
{
    /// <summary>
    /// Replaces the localized button text (for example "OK", "Yes" or "Cancel").
    /// </summary>
    public string? Text { get; set; }

    /// <summary>
    /// A command that is executed when the button is clicked, before the message box closes.
    /// </summary>
    public ICommand? Command { get; set; }

    /// <summary>
    /// The parameter that is passed to <see cref="Command"/>.
    /// </summary>
    public object? CommandParameter { get; set; }

    /// <summary>
    /// Replaces the style that is applied to the button.
    /// </summary>
    public Style? Style { get; set; }
}
