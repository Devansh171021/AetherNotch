using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AetherNotch.App.Plugins;

public record RegistryPluginEntry(string Id, string Name, string Author, string Version, string Category, List<string> Permissions, string Repo, string Subpath);

/// <summary>
/// Process-isolated newline-delimited JSON-over-stdio plugin host.
/// Supports plugin.toml parsing, live/poll modes, explicit permission enforcement,
/// Fenn env-var compatibility, and 1-click GitHub Registry installation.
/// </summary>
public sealed class PluginHost : IDisposable
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

    public static string PluginsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AetherNotch", "plugins");

    private readonly Dictionary<string, Process> _processes = new();
    private readonly Dictionary<string, JsonElement> _latestTiles = new();
    private readonly object _lock = new();

    public List<PluginManifest> LoadedPlugins { get; } = new();
    public event Action<string, JsonElement>? PluginTileUpdated;

    public IReadOnlyDictionary<string, JsonElement> GetTilesSnapshot()
    {
        lock (_lock) return new Dictionary<string, JsonElement>(_latestTiles);
    }

    public void LoadAllFromDefaultDirectory()
    {
        Directory.CreateDirectory(PluginsDir);
        foreach (string dir in Directory.GetDirectories(PluginsDir))
        {
            string tomlPath = Path.Combine(dir, "plugin.toml");
            if (!File.Exists(tomlPath)) continue;
            var manifest = ParseTomlManifest(tomlPath, dir);
            if (manifest != null && !LoadedPlugins.Any(p => p.Id == manifest.Id))
            {
                LoadedPlugins.Add(manifest);
                if (manifest.Mode == "live") StartLivePlugin(manifest);
            }
        }
    }

    public static PluginManifest? ParseTomlManifest(string tomlPath, string pluginDir)
    {
        try
        {
            var m = new PluginManifest { PluginDir = pluginDir };
            foreach (string rawLine in File.ReadAllLines(tomlPath))
            {
                string line = rawLine.Split('#')[0].Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line[..eq].Trim();
                string val = line[(eq + 1)..].Trim();

                string Unquote(string s) => s.Trim().Trim('"');
                List<string> ParseArr(string s) =>
                    Regex.Matches(s, "\"([^\"]*)\"").Select(x => x.Groups[1].Value).ToList();

                switch (key)
                {
                    case "id": m.Id = Unquote(val); break;
                    case "name": m.Name = Unquote(val); break;
                    case "version": m.Version = Unquote(val); break;
                    case "author": m.Author = Unquote(val); break;
                    case "size": m.Size = Unquote(val); break;
                    case "mode": m.Mode = Unquote(val); break;
                    case "interval": if (int.TryParse(val, out int iv)) m.Interval = iv; break;
                    case "run": m.Run = ParseArr(val); break;
                    case "placements": m.Placements = ParseArr(val); break;
                    case "permissions": m.Permissions = new HashSet<string>(ParseArr(val), StringComparer.OrdinalIgnoreCase); break;
                }
            }
            return string.IsNullOrWhiteSpace(m.Id) ? null : m;
        }
        catch { return null; }
    }

    public void StartLivePlugin(PluginManifest manifest)
    {
        if (manifest.Run.Count == 0 || _processes.ContainsKey(manifest.Id)) return;
        try
        {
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

            // Set both AETHER_* and FENN_* env vars for drop-in ecosystem compatibility
            psi.Environment["AETHER_PLUGIN_ID"] = manifest.Id;
            psi.Environment["AETHER_PLUGIN_DIR"] = manifest.PluginDir;
            psi.Environment["FENN_PLUGIN_ID"] = manifest.Id;
            psi.Environment["FENN_PLUGIN_DIR"] = manifest.PluginDir;
            psi.Environment["PYTHONUNBUFFERED"] = "1";
            psi.Environment["PYTHONIOENCODING"] = "utf-8";

            var proc = Process.Start(psi);
            if (proc == null) return;
            _processes[manifest.Id] = proc;

            // Send initial hello handshake
            SendMessage(manifest.Id, new { type = "hello", protocol = 1, plugin_id = manifest.Id });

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
                        if (!ValidatePermissions(manifest, root)) continue;

                        if (root.TryGetProperty("type", out var t) && t.GetString() == "tile" && root.TryGetProperty("view", out var view))
                        {
                            lock (_lock) _latestTiles[manifest.Id] = view.Clone();
                            PluginTileUpdated?.Invoke(manifest.Id, view.Clone());
                        }
                    }
                    catch { }
                }
            });
        }
        catch { }
    }

    public void SendMessage(string pluginId, object payload)
    {
        try
        {
            if (_processes.TryGetValue(pluginId, out var proc) && !proc.HasExited)
            {
                proc.StandardInput.WriteLine(JsonSerializer.Serialize(payload));
                proc.StandardInput.Flush();
            }
        }
        catch { }
    }

    public async Task<List<RegistryPluginEntry>> FetchGitHubRegistryAsync()
    {
        var fallback = new List<RegistryPluginEntry>
        {
            new("hello-system", "Hello System", "Devansh", "1.0.0", "System", new() { "system" },
                "https://github.com/Devansh171021/AetherNotch", "examples/plugins/hello-system")
        };
        try
        {
            string url = "https://raw.githubusercontent.com/Devansh171021/AetherNotch/main/registry/registry.json";
            string json = await Http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("plugins", out var arr)) return fallback;

            var list = new List<RegistryPluginEntry>();
            foreach (var p in arr.EnumerateArray())
            {
                var perms = p.TryGetProperty("permissions", out var pm)
                    ? pm.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                    : new List<string>();
                list.Add(new RegistryPluginEntry(
                    p.GetProperty("id").GetString() ?? "",
                    p.GetProperty("name").GetString() ?? "",
                    p.GetProperty("author").GetString() ?? "",
                    p.GetProperty("version").GetString() ?? "1.0.0",
                    p.GetProperty("category").GetString() ?? "Other",
                    perms,
                    p.GetProperty("repo").GetString() ?? "",
                    p.TryGetProperty("subpath", out var sp) ? (sp.GetString() ?? "") : ""));
            }
            return list.Count > 0 ? list : fallback;
        }
        catch { return fallback; }
    }

    public async Task<bool> InstallFromRegistryAsync(RegistryPluginEntry entry)
    {
        try
        {
            string targetDir = Path.Combine(PluginsDir, entry.Id);
            Directory.CreateDirectory(targetDir);

            // Convert github.com/owner/repo to raw.githubusercontent.com/owner/repo/main/<subpath>
            string rawBase = entry.Repo.Replace("https://github.com/", "https://raw.githubusercontent.com/").TrimEnd('/') + "/main";
            if (!string.IsNullOrWhiteSpace(entry.Subpath)) rawBase += "/" + entry.Subpath.Trim('/');

            string toml = await Http.GetStringAsync($"{rawBase}/plugin.toml");
            await File.WriteAllTextAsync(Path.Combine(targetDir, "plugin.toml"), toml);

            try
            {
                string py = await Http.GetStringAsync($"{rawBase}/main.py");
                await File.WriteAllTextAsync(Path.Combine(targetDir, "main.py"), py);
            }
            catch { }

            var manifest = ParseTomlManifest(Path.Combine(targetDir, "plugin.toml"), targetDir);
            if (manifest != null)
            {
                LoadedPlugins.RemoveAll(p => p.Id == manifest.Id);
                LoadedPlugins.Add(manifest);
                if (manifest.Mode == "live") StartLivePlugin(manifest);
                return true;
            }
        }
        catch { }
        return false;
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
        foreach (var p in _processes.Values)
        {
            try { if (!p.HasExited) p.Kill(true); p.Dispose(); } catch { }
        }
        _processes.Clear();
    }
}
