using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace AetherNotch.App.Plugins;

/// <summary>
/// Process-isolated newline-delimited JSON-over-stdio plugin host.
/// Enforces explicit permissions declared in plugin.toml.
/// </summary>
public sealed class PluginHost : IDisposable
{
    private readonly List<Process> _processes = new();
    public List<PluginManifest> LoadedPlugins { get; } = new();
    public event Action<string, JsonElement>? PluginMessageReceived;

    public void LoadAllFromDefaultDirectory()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AetherNotch", "plugins");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
    }

    public void StartLivePlugin(PluginManifest manifest)
    {
        if (manifest.Run.Count == 0) return;

        var psi = new ProcessStartInfo
        {
            FileName = manifest.Run[0],
            WorkingDirectory = manifest.PluginDir,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        for (int i = 1; i < manifest.Run.Count; i++) psi.ArgumentList.Add(manifest.Run[i]);

        psi.Environment["AETHER_PLUGIN_ID"] = manifest.Id;
        psi.Environment["AETHER_PLUGIN_DIR"] = manifest.PluginDir;
        psi.Environment["PYTHONUNBUFFERED"] = "1";
        psi.Environment["PYTHONIOENCODING"] = "utf-8";

        var proc = Process.Start(psi);
        if (proc == null) return;
        _processes.Add(proc);

        _ = Task.Run(async () =>
        {
            while (!proc.StandardOutput.EndOfStream)
            {
                string? line = await proc.StandardOutput.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var root = doc.RootElement.Clone();
                    if (ValidatePermissions(manifest, root))
                        PluginMessageReceived?.Invoke(manifest.Id, root);
                }
                catch { /* ignore malformed plugin line */ }
            }
        });
    }

    private static bool ValidatePermissions(PluginManifest manifest, JsonElement msg)
    {
        if (!msg.TryGetProperty("type", out var t)) return false;
        string kind = t.GetString() ?? "";
        if (kind == "copy" && !manifest.HasPermission("clipboard")) return false;
        if (kind == "open" && !manifest.HasPermission("files") && !manifest.HasPermission("network")) return false;
        return true;
    }

    public void Dispose()
    {
        foreach (var p in _processes)
        {
            try { if (!p.HasExited) p.Kill(true); p.Dispose(); } catch { }
        }
        _processes.Clear();
    }
}
