using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MacroscopLauncher;

public enum ProbeState { Unknown, Checking, Ok, Fail }

public partial class ServerEntry : ObservableObject
{
    [ObservableProperty] private string _host = "";
    [ObservableProperty] private int _port = 8080;
    [ObservableProperty] private bool _enabled = true;

    [ObservableProperty]
    [property: JsonIgnore]
    private ProbeState _state = ProbeState.Unknown;
}

public sealed class AppConfig
{
    public string ClientPath { get; set; } = "";
    public string User { get; set; } = "root";
    public string Password { get; set; } = "";
    public int TimeoutMs { get; set; } = 1500;
    public bool AskCloseRunningClient { get; set; } = true;
    public bool HideToTrayAfterConnect { get; set; } = true;
    public string WineBinary { get; set; } = "wine";
    public string WinePrefix { get; set; } = "";
    public List<ServerEntry> Servers { get; set; } = new();

    public static AppConfig CreateDefault() => new()
    {
        Servers =
        {
            new ServerEntry { Host = "192.168.200.145", Port = 8080 },
            new ServerEntry { Host = "192.168.200.174", Port = 8080 },
            new ServerEntry { Host = "192.168.200.189", Port = 8080 },
        }
    };
}