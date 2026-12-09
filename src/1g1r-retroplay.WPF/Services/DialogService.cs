using System.Media;
using System.Windows;

using iNKORE.UI.WPF.Modern.Common;
using iNKORE.UI.WPF.Modern.Common.IconKeys;
using iNKORE.UI.WPF.Modern.Controls.Helpers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using MessageBox = iNKORE.UI.WPF.Modern.Controls.MessageBox;

namespace _1g1r_retroplay.WPF.Services;

public sealed class DialogService : IDialogService
{
    // The glyph size the iNKORE message box uses for its icon.
    private const double IconFontSize = 30;

    private readonly IServiceProvider _services;
    private readonly ILogger<DialogService> _logger;

    public DialogService(IServiceProvider services, ILogger<DialogService> logger)
    {
        _services = services;
        _logger = logger;
    }

    public MessageBoxResult ShowMessage(MessageBoxRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var owner = request.Owner ?? Application.Current?.MainWindow;
        var messageBox = CreateMessageBox(request, owner);

        _logger.LogInformation("Showing message box \"{Caption}\" with {Buttons}", request.Title, request.Buttons);

        var result = messageBox.ShowDialog();

        // iNKORE reports None when the box is dismissed without clicking a button (title bar close).
        return result == MessageBoxResult.None && request.DefaultResult is { } defaultResult
            ? defaultResult
            : result;
    }

    public void ShowInformation(string title, string message) =>
        ShowMessage(new MessageBoxRequest(message)
        {
            Title = title,
            Buttons = MessageBoxButton.OK,
            Image = MessageBoxImage.Information,
        });

    public bool AskForConfirmation(string title, string message) =>
        ShowMessage(new MessageBoxRequest(message)
        {
            Title = title,
            Buttons = MessageBoxButton.YesNo,
            Image = MessageBoxImage.Question,
            DefaultResult = MessageBoxResult.No,
        }) == MessageBoxResult.Yes;

    public bool? ShowDialog<TWindow>(object? dataContext = null) where TWindow : Window
    {
        var window = _services.GetRequiredService<TWindow>();
        window.Owner ??= Application.Current?.MainWindow;

        if (dataContext is not null)
        {
            window.DataContext = dataContext;
        }

        _logger.LogInformation("Showing dialog {Window}", typeof(TWindow).Name);
        return window.ShowDialog();
    }

    private static MessageBox CreateMessageBox(MessageBoxRequest request, Window? owner)
    {
        var messageBox = new MessageBox
        {
            Owner = owner,
            Caption = request.Title ?? string.Empty,
            Content = request.Message,
            MessageBoxButtons = request.Buttons,
            IconSource = request.Icon ?? CreateIcon(request.Image),
            DefaultResult = request.DefaultResult,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
        };

        if (request.CornerRadius is { } cornerRadius)
        {
            messageBox.CornerRadius = cornerRadius;
        }

        if (request.BackdropType is { } backdropType)
        {
            // The message box re-applies the static default when it loads, so set it again afterwards.
            WindowHelper.SetSystemBackdropType(messageBox, backdropType);
            messageBox.Loaded += (_, _) => WindowHelper.SetSystemBackdropType(messageBox, backdropType);
        }

        if (request.PlaySound && MessageBox.MakeSound)
        {
            messageBox.SystemSoundOnLoaded = request.Sound ?? GetAlertSound(request.Image);
        }

        if (request.OK.Text is { } okText)
        {
            messageBox.OKButtonText = okText;
        }

        if (request.OK.Command is { } okCommand)
        {
            messageBox.OKButtonCommand = okCommand;
        }

        if (request.OK.CommandParameter is { } okCommandParameter)
        {
            messageBox.OKButtonCommandParameter = okCommandParameter;
        }

        if (request.OK.Style is { } okStyle)
        {
            messageBox.OKButtonStyle = okStyle;
        }

        if (request.Yes.Text is { } yesText)
        {
            messageBox.YesButtonText = yesText;
        }

        if (request.Yes.Command is { } yesCommand)
        {
            messageBox.YesButtonCommand = yesCommand;
        }

        if (request.Yes.CommandParameter is { } yesCommandParameter)
        {
            messageBox.YesButtonCommandParameter = yesCommandParameter;
        }

        if (request.Yes.Style is { } yesStyle)
        {
            messageBox.YesButtonStyle = yesStyle;
        }

        if (request.No.Text is { } noText)
        {
            messageBox.NoButtonText = noText;
        }

        if (request.No.Command is { } noCommand)
        {
            messageBox.NoButtonCommand = noCommand;
        }

        if (request.No.CommandParameter is { } noCommandParameter)
        {
            messageBox.NoButtonCommandParameter = noCommandParameter;
        }

        if (request.No.Style is { } noStyle)
        {
            messageBox.NoButtonStyle = noStyle;
        }

        if (request.Cancel.Text is { } cancelText)
        {
            messageBox.CancelButtonText = cancelText;
        }

        if (request.Cancel.Command is { } cancelCommand)
        {
            messageBox.CancelButtonCommand = cancelCommand;
        }

        if (request.Cancel.CommandParameter is { } cancelCommandParameter)
        {
            messageBox.CancelButtonCommandParameter = cancelCommandParameter;
        }

        if (request.Cancel.Style is { } cancelStyle)
        {
            messageBox.CancelButtonStyle = cancelStyle;
        }

        return messageBox;
    }

    private static IconSource? CreateIcon(MessageBoxImage image) =>
        image switch
        {
            MessageBoxImage.Error => CreateIcon(SegoeFluentIcons.ErrorBadge),
            MessageBoxImage.Information => CreateIcon(SegoeFluentIcons.Info),
            MessageBoxImage.Warning => CreateIcon(SegoeFluentIcons.Warning),
            MessageBoxImage.Question => CreateIcon(SegoeFluentIcons.Unknown),
            _ => null,
        };

    private static FontIconSource CreateIcon(FontIconData glyph) =>
        new()
        {
            Icon = glyph,
            FontSize = IconFontSize,
        };

    private static SystemSound? GetAlertSound(MessageBoxImage image) =>
        image switch
        {
            MessageBoxImage.Error => SystemSounds.Hand,
            MessageBoxImage.Information => SystemSounds.Asterisk,
            MessageBoxImage.Warning => SystemSounds.Exclamation,
            MessageBoxImage.Question => SystemSounds.Question,
            _ => null,
        };
}
