using CommunityToolkit.Mvvm.ComponentModel;

namespace _1g1r_retroplay.WPF.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    private string _title = string.Empty;

    public string Title
    {
        get => _title;
        protected set => SetProperty(ref _title, value);
    }
}
