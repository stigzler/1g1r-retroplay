using _1g1r_retroplay.WPF.ViewModels;

namespace _1g1r_retroplay.WPF.Services;

public interface INavigationService
{
    ViewModelBase? Current { get; }

    event EventHandler<ViewModelBase?>? CurrentChanged;

    void NavigateTo(Type viewModelType);

    void NavigateTo<TViewModel>() where TViewModel : ViewModelBase;
}
