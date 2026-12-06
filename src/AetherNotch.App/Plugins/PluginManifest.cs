namespace AetherNotch.App.Plugins;

public sealed class PluginManifest
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Version { get; set; } = "0.1.0";
    public string Author { get; set; } = "";
    public string Size { get; set; } = "small";      // small | wide | large
    public string Mode { get; set; } = "live";       // live | poll
    public int Interval { get; set; } = 60;
    public List<string> Run { get; set; } = new();
    public List<string> Placements { get; set; } = new() { "notch" };
    public HashSet<string> Permissions { get; set; } = new();
    public string PluginDir { get; set; } = "";

    public bool HasPermission(string perm) => Permissions.Contains(perm);
}
