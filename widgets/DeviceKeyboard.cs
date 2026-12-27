using System;
using Godot;

namespace FishUI;

/// <summary>
/// The on-screen keyboard that belongs to the device. Steam draws it on a Steam Deck and in
/// Big Picture on other PCs, and its keys arrive as ordinary key events.
/// </summary>
public static class DeviceKeyboard
{
    /// <summary>Set by the app from its settings. Text prompts use the device's keyboard when true and one is available.</summary>
    public static bool Preferred { get; set; }

    /// <summary>True when Steam can show its keyboard over this app.</summary>
    public static bool Available =>
        SteamShortcuts.IsLaunchedThroughSteam
        || System.Environment.GetEnvironmentVariable("SteamDeck") == "1"
        || !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("GAMESCOPE_WAYLAND_DISPLAY"));

    public static bool InUse => Preferred && Available;

    /// <summary>Asks Steam to show its keyboard. False when the request could not be sent.</summary>
    public static bool Show()
    {
        const string address = "steam://open/keyboard";
        try
        {
            if (OperatingSystem.IsLinux() && OS.CreateProcess("steam", new[] { "-ifrunning", address }) > 0) { return true; }
            return OS.ShellOpen(address) == Error.Ok;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
