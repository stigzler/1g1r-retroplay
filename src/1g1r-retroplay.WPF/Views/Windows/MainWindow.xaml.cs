using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;

using _1g1r_retroplay.WPF.ViewModels;

using iNKORE.UI.WPF.Modern.Controls;

namespace _1g1r_retroplay.WPF.Views.Windows;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        // The view model already navigated to its start page, so sync the pane once up front.
        SelectNavigationItem(_viewModel.CurrentPage);
    }

    /// <summary>
    /// Forwards the navigation selection to the view model. Each item carries the view model type it opens
    /// in its Tag, so adding a page only needs a new item (see README).
    /// </summary>
    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is not Type viewModelType)
        {
            return;
        }

        // A busy page refuses the navigation, so put the highlight back where it was rather than leaving
        // the pane pointing at a page that never opened.
        if (!_viewModel.IsNavigationEnabled)
        {
            SelectNavigationItem(_viewModel.CurrentPage);
            return;
        }

        _viewModel.NavigateCommand.Execute(viewModelType);
    }

    /// <summary>
    /// Keeps the pane in sync when a page is opened from code with <c>INavigationService.NavigateTo</c>
    /// instead of from the navigation pane.
    /// </summary>
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentPage))
        {
            SelectNavigationItem(_viewModel.CurrentPage);
        }
    }

    private void SelectNavigationItem(ViewModelBase? page)
    {
        if (page is null)
        {
            return;
        }

        var item = FindItem(Navigation.MenuItems, page.GetType()) ?? FindItem(Navigation.FooterMenuItems, page.GetType());

        if (item is not null && !ReferenceEquals(Navigation.SelectedItem, item))
        {
            Navigation.SelectedItem = item;
        }
    }

    /// <summary>
    /// Resizes the window from the grip in the status bar. Only the normal state can be resized, and the
    /// window is never allowed below its minimum size.
    /// </summary>
    private void OnResizeGripDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (WindowState != WindowState.Normal)
        {
            return;
        }

        Width = Math.Max(MinWidth, ActualWidth + e.HorizontalChange);
        Height = Math.Max(MinHeight, ActualHeight + e.VerticalChange);
    }

    private static NavigationViewItem? FindItem(IEnumerable? items, Type viewModelType)
    {
        return items?.OfType<NavigationViewItem>().FirstOrDefault(item => Equals(item.Tag, viewModelType));
    }
}
