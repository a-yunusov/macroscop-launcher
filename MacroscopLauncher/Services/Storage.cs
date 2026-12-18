using System.Text.Encodings.Web;
using System.Text.Json;

namespace MacroscopLauncher;

internal static class AppPaths
{
    public static readonly string BaseDir = Ensure(BuildBase());
    public static string ConfigFile => Path.Combine(BaseDir, "config.json");
    public static string LogDir => Ensure(Path.Combine(BaseDir, "logs"));

    private static string BuildBase()
    {
        if (OperatingSystem.IsWindows())
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "MacroscopLauncher");

        var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (string.IsNullOrWhiteSpace(xdg))
            xdg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        return Path.Combine(xdg, "MacroscopLauncher");
    }

    private static string Ensure(string dir) { Directory.CreateDirectory(dir); return dir; }
}

internal static class ErrorLog
{
    private static readonly object Gate = new();

    public static void Write(string context, Exception? ex = null) =>
        Write(ex is null ? context : $"{context} | {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                var file = Path.Combine(AppPaths.LogDir, "errors.log");
                if (File.Exists(file) && new FileInfo(file).Length > 1_000_000)
                    File.Move(file, Path.Combine(AppPaths.LogDir, "errors.prev.log"), true);
                File.AppendAllText(file, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
            }
        }
        catch { /* лог не должен ронять приложение */ }
    }
}

internal static class ConfigStore
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static bool IsFirstRun { get; private set; }

    public static AppConfig Load()
    {
        try
        {
            IsFirstRun = !File.Exists(AppPaths.ConfigFile);
            if (IsFirstRun)
            {
                var def = AppConfig.CreateDefault();
                def.ClientPath = ClientLauncher.DetectClientPath() ?? "";
                Save(def);
                return def;
            }

            var json = File.ReadAllText(AppPaths.ConfigFile);
            var cfg = JsonSerializer.Deserialize<AppConfig>(json, Opts);
            if (cfg is null) throw new InvalidDataException("config.json пуст или повреждён");
            cfg.Servers ??= new List<ServerEntry>();
            if (cfg.TimeoutMs is < 200 or > 15000) cfg.TimeoutMs = 1500;
            return cfg;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Чтение config.json", ex);
            IsFirstRun = true;
            return AppConfig.CreateDefault();
        }
    }

    public static void Save(AppConfig cfg)
    {
        var tmp = AppPaths.ConfigFile + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(cfg, Opts));
        File.Move(tmp, AppPaths.ConfigFile, true);
    }

    public static AppConfig Clone(AppConfig cfg) =>
        JsonSerializer.Deserialize<AppConfig>(JsonSerializer.Serialize(cfg, Opts), Opts)!;
}