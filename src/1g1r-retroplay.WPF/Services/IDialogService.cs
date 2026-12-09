using System.Windows;

namespace _1g1r_retroplay.WPF.Services;
/// <summary>
/// Shows dialogs to the user. View models depend on this abstraction instead of creating windows themselves.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Shows the message box described by <paramref name="request"/> and blocks until it is closed.
    /// </summary>
    /// <returns>The button that was clicked, or <see cref="MessageBoxRequest.DefaultResult"/> when the box was dismissed.</returns>
    MessageBoxResult ShowMessage(MessageBoxRequest request);

    /// <summary>
    /// Shows a message box with a single OK button and an information icon.
    /// </summary>
    void ShowInformation(string title, string message);

    /// <summary>
    /// Asks the user a yes/no question.
    /// </summary>
    /// <returns><see langword="true"/> when the user answered yes.</returns>
    bool AskForConfirmation(string title, string message);

    /// <summary>
    /// Resolves <typeparamref name="TWindow"/> from the service provider and shows it modally.
    /// </summary>
    /// <returns>The value returned by the window's <c>ShowDialog</c> call.</returns>
    bool? ShowDialog<TWindow>(object? dataContext = null) where TWindow : Window;
}
