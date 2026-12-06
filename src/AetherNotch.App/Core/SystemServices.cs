using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace AetherNotch.App.Core;

public sealed class SystemServices
{
    private const uint ES_CONTINUOUS = 0x80000000;
    private const uint ES_SYSTEM_REQUIRED = 0x00000001;
    private const uint ES_DISPLAY_REQUIRED = 0x00000002;

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);

    public bool CoffeeEnabled { get; private set; }
    public List<string> ClipboardHistory { get; } = new();

    public void SetCoffeeMode(bool enable)
    {
        CoffeeEnabled = enable;
        SetThreadExecutionState(enable ? (ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED) : ES_CONTINUOUS);
    }

    public void RecordClipboardText(string text)
    {
        string trimmed = text.Trim();
        if (string.IsNullOrEmpty(trimmed)) return;
        ClipboardHistory.Remove(trimmed);
        ClipboardHistory.Insert(0, trimmed);
        if (ClipboardHistory.Count > 12) ClipboardHistory.RemoveAt(ClipboardHistory.Count - 1);
    }

    public static bool IsPrivacyDeviceInUse(string capability)
    {
        string path = $@"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\{capability}";
        using var root = Registry.CurrentUser.OpenSubKey(path);
        return root != null && CheckSubkeys(root);
    }

    private static bool CheckSubkeys(RegistryKey key)
    {
        foreach (string name in key.GetSubKeyNames())
        {
            using var sub = key.OpenSubKey(name);
            if (sub == null) continue;
            if (name == "NonPackaged" && CheckSubkeys(sub)) return true;
            if (sub.GetValue("LastUsedTimeStart") is long start && start > 0 &&
                sub.GetValue("LastUsedTimeStop") is long stop && stop == 0)
                return true;
        }
        return false;
    }
}
