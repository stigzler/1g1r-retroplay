namespace _1g1r_retroplay.WPF.ViewModels;

public partial class HelpViewModel : ViewModelBase
{
    public HelpViewModel()
    {
        Title = "Help";
    }

    public string DatPackUrl => "https://ftp.grandis.nu/turran/FTP/Retroplay%20WHDLoad%20Packs/";

    public string DownloadToolUrl => "https://github.com/MrV2K/WHDLoad-Download-Tool";

    public string GamebaseCpcUrl => "https://www.cpc-power.com/gamebasecpc/index.php?page=full";
}
