using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace MacroscopLauncher;

internal static class ClientLauncher
{
    public static bool IsFlatpak(string clientPath) =>
    !OperatingSystem.IsWindows() &&
    clientPath.TrimStart().StartsWith("flatpak", StringComparison.OrdinalIgnoreCase);

    public static bool IsPathValid(string clientPath) =>
        File.Exists(clientPath) ||
        IsFlatpak(clientPath.Trim());

    public static string? DetectClientPath()
    {
        if (OperatingSystem.IsWindows())
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var candidates = new[]
            {
                Path.Combine(local, "Programs", "Macroscop Client", "MacroscopClient.exe"),
                Path.Combine(pf, "Macroscop Client", "MacroscopClient.exe"),
                Path.Combine(pf86, "Macroscop Client", "MacroscopClient.exe"),
                Path.Combine(pf, "Macroscop", "Client", "MacroscopClient.exe")
            };
            return candidates.FirstOrDefault(File.Exists);
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        // flatpak: нативная установка — предпочтительный вариант
        var flatpakWrappers = new[]
        {
            "/var/lib/flatpak/exports/bin/com.macroscop.client",
            Path.Combine(home, ".local", "share", "flatpak", "exports", "bin", "com.macroscop.client")
        };
        if (flatpakWrappers.Any(File.Exists))
            return "flatpak run com.macroscop.client";

        // wine: Windows-версия клиента под Wine
        var wineCandidates = new[]
        {
            Path.Combine(home, ".wine", "drive_c", "users", Environment.UserName,
                "AppData", "Local", "Programs", "Macroscop Client", "MacroscopClient.exe"),
            Path.Combine(home, "Macroscop Client", "MacroscopClient.exe")
        };
        return wineCandidates.FirstOrDefault(File.Exists);
    }

    public static Process[] FindRunning(string clientPath)
    {
        var result = new List<Process>();

        if (OperatingSystem.IsWindows())
        {
            var name = Path.GetFileNameWithoutExtension(clientPath);
            if (string.IsNullOrWhiteSpace(name)) return result.ToArray();

            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id != Environment.ProcessId &&
                        p.ProcessName.Contains(name, StringComparison.OrdinalIgnoreCase))
                        result.Add(p);
                    else p.Dispose();
                }
                catch { p.Dispose(); }
            }
            return result.ToArray();
        }

        // Linux: имя процесса у flatpak-обёртки не совпадает с путём,
        // поэтому ищем токен в /proc/<pid>/cmdline
        var token = IsFlatpak(clientPath)
            ? clientPath.Split(' ', StringSplitOptions.RemoveEmptyEntries).Last()
            : Path.GetFileNameWithoutExtension(clientPath);
        if (string.IsNullOrWhiteSpace(token)) return result.ToArray();

        foreach (var dir in Directory.GetDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(dir), out var pid) || pid == Environment.ProcessId)
                continue;
            try
            {
                var cmd = File.ReadAllText(Path.Combine(dir, "cmdline")).Replace('\0', ' ');
                if (cmd.Contains(token, StringComparison.OrdinalIgnoreCase))
                    result.Add(Process.GetProcessById(pid));
            }
            catch { }
        }
        return result.ToArray();
    }

    public static async Task KillAsync(AppConfig cfg, Process[] processes)
    {
        foreach (var p in processes)
        {
            try { if (!p.HasExited) p.Kill(entireProcessTree: true); }
            catch (Exception ex) { ErrorLog.Write($"Не удалось закрыть PID {p.Id}", ex); }
        }


        // у flatpak-версии основной процесс живёт в песочнице отдельно от обёртки
        if (IsFlatpak(cfg.ClientPath))
        {
            try
            {
                var psi = new ProcessStartInfo("flatpak") { UseShellExecute = false };
                psi.ArgumentList.Add("kill");
                psi.ArgumentList.Add(cfg.ClientPath.Split(' ', StringSplitOptions.RemoveEmptyEntries).Last());
                Process.Start(psi)?.WaitForExit(2000);
            }
            catch (Exception ex) { ErrorLog.Write("flatpak kill", ex); }
        }

        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 3000 && processes.Any(IsAlive))
            await Task.Delay(100);

        foreach (var p in processes) p.Dispose();
    }

    private static bool IsAlive(Process p)
    {
        try { return !p.HasExited; }
        catch { return false; }
    }
    public static void Start(AppConfig cfg, ServerEntry server)
    {
        var psi = new ProcessStartInfo { UseShellExecute = false };

        if (IsFlatpak(cfg.ClientPath))
        {
            // flatpak: аргументы читаются из client-flags.conf (см. доки Macroscop),
            // в командную строку их передавать не нужно
            WriteClientFlags(cfg, server);
            foreach (var part in cfg.ClientPath.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                psi.ArgumentList.Add(part);
            psi.FileName = psi.ArgumentList[0];   // "flatpak"
            psi.ArgumentList.RemoveAt(0);
        }
        else
        {
            var fullPath = Path.GetFullPath(cfg.ClientPath);
            psi.WorkingDirectory = Path.GetDirectoryName(fullPath) ?? "";

            bool needWine = !OperatingSystem.IsWindows() &&
                            fullPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);

            if (needWine)
            {
                psi.FileName = string.IsNullOrWhiteSpace(cfg.WineBinary) ? "wine" : cfg.WineBinary;
                psi.ArgumentList.Add(fullPath);
                if (!string.IsNullOrWhiteSpace(cfg.WinePrefix))
                    psi.Environment["WINEPREFIX"] = cfg.WinePrefix;
            }
            else psi.FileName = fullPath;

            AddClientArgs(psi, cfg, server);
        }

        _ = Process.Start(psi) ?? throw new InvalidOperationException("Не удалось запустить процесс клиента");
    }

    private static void AddClientArgs(ProcessStartInfo psi, AppConfig cfg, ServerEntry server)
    {
        psi.ArgumentList.Add("-server"); psi.ArgumentList.Add(server.Host);
        psi.ArgumentList.Add("-port"); psi.ArgumentList.Add(server.Port.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add("-user"); psi.ArgumentList.Add(cfg.User);

        // пустой пароль не передаём: "-password" без значения клиент не понимает
        if (!string.IsNullOrEmpty(cfg.Password))
        {
            psi.ArgumentList.Add("-password");
            psi.ArgumentList.Add(cfg.Password);
        }
    }

    private static void WriteClientFlags(AppConfig cfg, ServerEntry server)
    {
        var appId = cfg.ClientPath.Split(' ', StringSplitOptions.RemoveEmptyEntries).Last();
        var file = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".var", "app", appId, "data", "client-flags.conf");

        var sb = new StringBuilder();
        sb.Append($"-server {server.Host} -port {server.Port} -user {cfg.User}");
        if (!string.IsNullOrEmpty(cfg.Password)) sb.Append($" -password {cfg.Password}");

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, sb.ToString());
    }

    
}