using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FishUI;

public enum SteamShortcutResult
{
    Added,
    Updated,
    AlreadyAdded,
    SteamNotFound,
    Failed
}

public enum SteamShortcutState
{
    SteamNotFound,
    NotInLibrary,
    // A shortcut exists but points at an old executable path or carries the old name. Steam keys
    // artwork, Steam Input and play time on an id built from both, so it is rewritten.
    Outdated,
    Current
}

// Adds this app to Steam as a non-Steam game and starts it through Steam. Call Configure once at
// startup with the app's names. Without it the names come from the project's name setting.
//
// Steam reads shortcuts.vdf and localconfig.vdf when it starts and writes both back when it exits,
// so every write here happens with Steam closed. Artwork files are read when the library loads.
public static class SteamShortcuts
{
    // The name the shortcut carries in the Steam library.
    public static string ShortcutName { get; private set; } = ProjectSettings.GetSetting("application/config/name").AsString();

    // The executable's file name without its extension.
    public static string ExecutableBaseName { get; private set; } = ProjectSettings.GetSetting("application/config/name").AsString().ToLowerInvariant();

    // Names the app shipped under before a rename, or null. Shortcuts carrying them are rewritten.
    public static string LegacyShortcutName { get; private set; }
    public static string LegacyExecutableBaseName { get; private set; }

    private static string iconResourcePath = "res://icon.svg";
    private static string artworkFolder = "res://assets/steam/";

    // artworkFolder holds capsule.png, wide_capsule.png, hero.png and logo.png for the library entry.
    public static void Configure(string shortcutName, string executableBaseName, string iconResourcePath = "res://icon.svg",
        string artworkFolder = "res://assets/steam/", string legacyShortcutName = null, string legacyExecutableBaseName = null)
    {
        ShortcutName = shortcutName;
        ExecutableBaseName = executableBaseName;
        LegacyShortcutName = legacyShortcutName;
        LegacyExecutableBaseName = legacyExecutableBaseName;
        SteamShortcuts.iconResourcePath = iconResourcePath;
        SteamShortcuts.artworkFolder = artworkFolder.EndsWith("/") ? artworkFolder : artworkFolder + "/";
    }

    private const long SteamId64Base = 76561197960265728;
    private const int SteamExitTimeoutMilliseconds = 30000;
    private const int SteamExitPollMilliseconds = 500;
    private static string BackupSuffix => $".{ExecutableBaseName}-backup";

    // Steam's per-game Steam Input setting: 0 off, 1 follow the global setting, 2 on.
    private const string SteamInputForcedOn = "2";

    private static (string ResourcePath, string FileSuffix)[] Artwork => new[]
    {
        (artworkFolder + "capsule.png", "p.png"),
        (artworkFolder + "wide_capsule.png", ".png"),
        (artworkFolder + "hero.png", "_hero.png"),
        (artworkFolder + "logo.png", "_logo.png"),
        (iconResourcePath, "_icon.png"),
    };

    // The editor runs from Godot's executable, so it only takes part when pointed at a test Steam folder.
    public static bool IsSupportedPlatform =>
        (OperatingSystem.IsWindows() || OperatingSystem.IsLinux()) && !OS.HasFeature("android")
        && (!OS.HasFeature("editor") || !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(SteamRootOverrideVariable)));

    public static bool IsLaunchedThroughSteam =>
        !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SteamGameId"))
        || !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SteamAppId"));

    // Points every lookup at another Steam folder, for testing against a copy of userdata. The
    // variable is the executable name in capitals followed by _STEAM_ROOT, such as PADFIN_STEAM_ROOT.
    private static string SteamRootOverrideVariable => ExecutableBaseName.ToUpperInvariant().Replace('-', '_') + "_STEAM_ROOT";
    private const string AddToSteamArgument = "--add-to-steam";
    private const string FixSteamEntryArgument = "--fix-steam-entry";
    private const string SteamInputArgument = "--steam-input";
    private const int FixStartDelayMilliseconds = 2000;
    private const int HelperStartTimeoutMilliseconds = 5000;

    // What Steam sets for a game it starts. A Steam started from this app inherits the app's
    // variables, and SDL_GAMECONTROLLER_IGNORE_DEVICES then hides every controller from Steam.
    private static readonly string[] SteamLaunchVariablePrefixes = { "SDL_", "STEAM" };
    private static readonly string[] SteamLaunchVariables =
    {
        "LD_PRELOAD", "ENABLE_VK_LAYER_VALVE_steam_overlay_1", "EnableConfiguratorSupport", "ValvePlatformMutex"
    };

    // What a copy started outside this session needs to open steam:// links on Linux.
    private static readonly string[] DesktopSessionVariables =
    {
        "HOME", "PATH", "DISPLAY", "WAYLAND_DISPLAY", "XAUTHORITY", "XDG_RUNTIME_DIR", "XDG_CURRENT_DESKTOP", "XDG_DATA_DIRS", "DBUS_SESSION_BUS_ADDRESS"
    };

    private static bool UsesTestSteamRoot => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(SteamRootOverrideVariable));

    public static string FindSteamRoot()
    {
        string overrideRoot = System.Environment.GetEnvironmentVariable(SteamRootOverrideVariable);

        if (!string.IsNullOrEmpty(overrideRoot))
        {
            return Directory.Exists(Path.Combine(overrideRoot, "userdata")) ? overrideRoot : null;
        }

        foreach (string candidate in EnumerateSteamRootCandidates())
        {
            if (!string.IsNullOrEmpty(candidate) && Directory.Exists(Path.Combine(candidate, "userdata")))
            {
                return candidate;
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateSteamRootCandidates()
    {
        if (OperatingSystem.IsWindows())
        {
            string registryPath = null;

            try
            {
                using var steamKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                registryPath = steamKey?.GetValue("SteamPath") as string;
            }
            catch (Exception exception)
            {
                GD.PrintErr($"[Steam] could not read the Steam install path: {exception.Message}");
            }

            yield return registryPath?.Replace('/', '\\');
            yield return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFilesX86), "Steam");
            yield break;
        }

        string home = System.Environment.GetEnvironmentVariable("HOME") ?? "";
        yield return Path.Combine(home, ".steam", "steam");
        yield return Path.Combine(home, ".local", "share", "Steam");
        yield return Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam");
    }

    public static string FindAccountDirectory()
    {
        string steamRoot = FindSteamRoot();
        return steamRoot == null ? null : FindMostRecentAccountDirectory(steamRoot);
    }

    public static string FindShortcutsFile()
    {
        string accountDirectory = FindAccountDirectory();
        return accountDirectory == null ? null : Path.Combine(accountDirectory, "config", "shortcuts.vdf");
    }

    private static string FindMostRecentAccountDirectory(string steamRoot)
    {
        string userdataDirectory = Path.Combine(steamRoot, "userdata");
        string loginUsersPath = Path.Combine(steamRoot, "config", "loginusers.vdf");

        if (File.Exists(loginUsersPath))
        {
            foreach (Match user in Regex.Matches(File.ReadAllText(loginUsersPath), "\"(\\d{17})\"\\s*\\{([^}]*)\\}"))
            {
                if (Regex.IsMatch(user.Groups[2].Value, "\"MostRecent\"\\s*\"1\"") && long.TryParse(user.Groups[1].Value, out long steamId64))
                {
                    string accountDirectory = Path.Combine(userdataDirectory, (steamId64 - SteamId64Base).ToString());

                    if (Directory.Exists(accountDirectory))
                    {
                        return accountDirectory;
                    }
                }
            }
        }

        return Directory.EnumerateDirectories(userdataDirectory)
            .Where(directory => long.TryParse(Path.GetFileName(directory), out long accountId) && accountId > 0)
            .OrderByDescending(directory => Directory.GetLastWriteTimeUtc(Path.Combine(directory, "config")))
            .FirstOrDefault();
    }

    public static SteamShortcutState GetState()
    {
        if (!IsSupportedPlatform)
        {
            return SteamShortcutState.SteamNotFound;
        }

        string shortcutsPath = FindShortcutsFile();

        if (shortcutsPath == null)
        {
            return SteamShortcutState.SteamNotFound;
        }

        if (!File.Exists(shortcutsPath))
        {
            return SteamShortcutState.NotInLibrary;
        }

        try
        {
            List<BinaryVdfNode> root = ReadShortcuts(shortcutsPath);
            BinaryVdfNode current = FindCurrentEntry(root);

            if (current != null)
            {
                return IsUpToDate(current) ? SteamShortcutState.Current : SteamShortcutState.Outdated;
            }

            return FindOutdatedEntry(root) != null ? SteamShortcutState.Outdated : SteamShortcutState.NotInLibrary;
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not read {shortcutsPath}: {exception.Message}");
            return SteamShortcutState.NotInLibrary;
        }
    }

    // `<app> -- --add-to-steam` writes the shortcut, artwork and Steam Input setting, then quits.
    // Close Steam first, or it overwrites the files when it exits.
    public static bool RunCommandLineAddIfRequested()
    {
        if (!OS.GetCmdlineUserArgs().Contains(AddToSteamArgument))
        {
            return false;
        }

        if (!IsSupportedPlatform)
        {
            GD.PrintErr($"[Steam] {AddToSteamArgument} only works in a Windows or Linux build.");
            return true;
        }

        if (IsSteamRunning() && string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(SteamRootOverrideVariable)))
        {
            GD.PrintErr($"[Steam] close Steam before {AddToSteamArgument}; Steam rewrites its shortcuts when it exits.");
            return true;
        }

        SteamShortcutResult result = AddOrUpdateThisApp(true);
        GD.Print($"[Steam] {AddToSteamArgument}: {result}, appid {FindShortAppId()}.");
        return true;
    }

    // Starts a second, windowless copy of this app that closes Steam, writes this app's library
    // entry again and starts the entry through Steam. The caller quits once this returns true.
    // The work runs in another process because Steam closes or waits on the games it started.
    public static bool StartFixAndRestartSteam(bool enableSteamInput)
    {
        var arguments = new List<string>();

        if (OS.HasFeature("editor"))
        {
            arguments.Add("--path");
            arguments.Add(ProjectSettings.GlobalizePath("res://"));
        }

        arguments.Add("--headless");
        arguments.Add("--");
        arguments.Add(FixSteamEntryArgument);

        if (enableSteamInput)
        {
            arguments.Add(SteamInputArgument);
        }

        if (OperatingSystem.IsLinux() && StartHelperOutsideSteamsProcessTree(arguments))
        {
            return true;
        }

        try
        {
            var startInfo = new ProcessStartInfo(OS.GetExecutablePath()) { UseShellExecute = false, CreateNoWindow = true };

            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            foreach (string variable in startInfo.Environment.Keys.Where(IsSteamLaunchVariable).ToList())
            {
                startInfo.Environment.Remove(variable);
            }

            using Process helper = Process.Start(startInfo);
            GD.Print($"[Steam] started the copy that fixes the Steam entry, process {helper?.Id}.");
            return helper != null;
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not start the copy that fixes the Steam entry: {exception.Message}");
            return false;
        }
    }

    private static bool IsSteamLaunchVariable(string name)
    {
        return name != SteamRootOverrideVariable
            && (SteamLaunchVariablePrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                || SteamLaunchVariables.Contains(name, StringComparer.OrdinalIgnoreCase));
    }

    private static void ClearSteamLaunchVariables()
    {
        foreach (string variable in System.Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(IsSteamLaunchVariable).ToList())
        {
            OS.UnsetEnvironment(variable);
        }
    }

    // On Linux, Steam ends every process descended from a game when it closes. A transient user
    // service belongs to systemd, so it survives.
    private static bool StartHelperOutsideSteamsProcessTree(List<string> arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo("systemd-run") { UseShellExecute = false, CreateNoWindow = true };
            startInfo.ArgumentList.Add("--user");
            startInfo.ArgumentList.Add("--collect");
            startInfo.ArgumentList.Add("--quiet");

            foreach (string variable in DesktopSessionVariables)
            {
                string value = System.Environment.GetEnvironmentVariable(variable);

                if (!string.IsNullOrEmpty(value))
                {
                    startInfo.ArgumentList.Add($"--setenv={variable}={value}");
                }
            }

            startInfo.ArgumentList.Add(OS.GetExecutablePath());

            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using Process launcher = Process.Start(startInfo);

            if (launcher == null || !launcher.WaitForExit(HelperStartTimeoutMilliseconds) || launcher.ExitCode != 0)
            {
                GD.Print("[Steam] systemd-run did not start the copy that fixes the Steam entry; starting it directly.");
                return false;
            }

            GD.Print("[Steam] started the copy that fixes the Steam entry as a user service.");
            return true;
        }

        catch (Exception exception)
        {
            GD.Print($"[Steam] systemd-run is not available ({exception.Message}); starting the copy directly.");
            return false;
        }
    }

    // `<app> --headless -- --fix-steam-entry [--steam-input]` closes Steam, writes the shortcut,
    // artwork and Steam Input setting again, then starts the shortcut through Steam. The app's
    // settings start it through StartFixAndRestartSteam. Returns true when the caller should quit.
    public static bool RunCommandLineFixIfRequested()
    {
        string[] arguments = OS.GetCmdlineUserArgs();

        if (!arguments.Contains(FixSteamEntryArgument))
        {
            return false;
        }

        if (!IsSupportedPlatform)
        {
            GD.PrintErr($"[Steam] {FixSteamEntryArgument} only works in a Windows or Linux build.");
            return true;
        }

        bool enableSteamInput = arguments.Contains(SteamInputArgument);

        if (UsesTestSteamRoot)
        {
            SteamShortcutResult testResult = AddOrUpdateThisApp(enableSteamInput, true);
            GD.Print($"[Steam] {FixSteamEntryArgument} against a test Steam folder: {testResult}, appid {FindShortAppId()}.");
            return true;
        }

        // The copy that asked for this is still closing.
        System.Threading.Thread.Sleep(FixStartDelayMilliseconds);

        if (IsSteamRunning())
        {
            OS.ShellOpen("steam://exit");
            int elapsedMilliseconds = 0;

            while (IsSteamRunning() && elapsedMilliseconds < SteamExitTimeoutMilliseconds)
            {
                System.Threading.Thread.Sleep(SteamExitPollMilliseconds);
                elapsedMilliseconds += SteamExitPollMilliseconds;
            }
        }

        if (IsSteamRunning())
        {
            GD.PrintErr("[Steam] Steam did not close, so the entry was left as it is. Steam writes its own copy over any change when it exits.");
        }

        else
        {
            SteamShortcutResult result = AddOrUpdateThisApp(enableSteamInput, true);
            GD.Print($"[Steam] {FixSteamEntryArgument}: {result}, appid {FindShortAppId()}.");
        }

        LaunchThroughSteam();
        return true;
    }

    public static bool HasShortcutTo(string executablePath)
    {
        try
        {
            string shortcutsPath = IsSupportedPlatform ? FindShortcutsFile() : null;

            if (shortcutsPath == null || !File.Exists(shortcutsPath))
            {
                return false;
            }

            string normalisedPath = NormalisePath(executablePath);
            return EnumerateEntries(ReadShortcuts(shortcutsPath)).Any(shortcut => string.Equals(NormalisePath(shortcut.Child("Exe")?.StringValue), normalisedPath, PathComparison));
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not read Steam's shortcuts: {exception.Message}");
            return false;
        }
    }

    public static bool ContainsThisApp()
    {
        SteamShortcutState state = GetState();
        return state == SteamShortcutState.Current || state == SteamShortcutState.Outdated;
    }

    public static bool IsSteamRunning()
    {
        return Process.GetProcessesByName("steam").Length > 0;
    }

    public static async Task CloseSteam()
    {
        OS.ShellOpen("steam://exit");
        int elapsedMilliseconds = 0;

        while (IsSteamRunning() && elapsedMilliseconds < SteamExitTimeoutMilliseconds)
        {
            await Task.Delay(SteamExitPollMilliseconds);
            elapsedMilliseconds += SteamExitPollMilliseconds;
        }

        GD.Print($"[Steam] Steam {(IsSteamRunning() ? "is still running" : "closed")} after {elapsedMilliseconds} ms.");
    }

    public static void OpenSteamLibrary()
    {
        OS.ShellOpen("steam://open/games");
    }

    // Starts this app's shortcut through Steam, which starts Steam first when it is closed. The
    // caller quits afterwards, so this copy gives up the variables Steam started it with.
    public static void LaunchThroughSteam()
    {
        ulong gameId = ((ulong)FindShortAppId() << 32) | 0x02000000;
        GD.Print($"[Steam] starting steam://rungameid/{gameId}.");
        ClearSteamLaunchVariables();
        OS.ShellOpen($"steam://rungameid/{gameId}");
    }

    // Adds the shortcut, or rewrites an outdated one, then writes artwork and the Steam Input
    // setting. With rewriteExisting an up-to-date shortcut is written again too. Steam must be closed.
    public static SteamShortcutResult AddOrUpdateThisApp(bool enableSteamInput, bool rewriteExisting = false)
    {
        string accountDirectory = FindAccountDirectory();

        if (accountDirectory == null)
        {
            GD.Print("[Steam] no Steam install with a signed-in account was found.");
            return SteamShortcutResult.SteamNotFound;
        }

        string shortcutsPath = Path.Combine(accountDirectory, "config", "shortcuts.vdf");
        SteamShortcutResult result;
        string replacedName;

        try
        {
            result = WriteShortcut(shortcutsPath, rewriteExisting, out replacedName);
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not write a shortcut in {shortcutsPath}: {exception.Message}");
            return SteamShortcutResult.Failed;
        }

        if (!string.IsNullOrEmpty(replacedName))
        {
            SteamControllerLayouts.CopyToNewName(FindSteamRoot(), Path.GetFileName(accountDirectory), replacedName, ShortcutName, BackupSuffix);
        }

        uint shortAppId = FindShortAppId();
        WriteArtwork(accountDirectory, shortAppId);

        if (enableSteamInput)
        {
            EnableSteamInput(accountDirectory, shortAppId);
        }

        return result;
    }

    // replacedName is the name the shortcut carried before this call gave it ShortcutName, or null.
    private static SteamShortcutResult WriteShortcut(string shortcutsPath, bool rewriteExisting, out string replacedName)
    {
        replacedName = null;
        List<BinaryVdfNode> root = File.Exists(shortcutsPath) ? ReadShortcuts(shortcutsPath) : new List<BinaryVdfNode>();
        BinaryVdfNode shortcuts = root.FirstOrDefault(node => node.Type == BinaryVdfNode.MapType && string.Equals(node.Key, "shortcuts", StringComparison.OrdinalIgnoreCase));

        if (shortcuts == null)
        {
            shortcuts = BinaryVdfNode.Map("shortcuts");
            root.Add(shortcuts);
        }

        BinaryVdfNode existing = FindCurrentEntry(root) ?? FindOutdatedEntry(root) ?? (rewriteExisting ? FindSiblingEntry(root) : null);
        SteamShortcutResult result;

        if (existing != null && IsUpToDate(existing) && !rewriteExisting)
        {
            GD.Print($"[Steam] {shortcutsPath} already has an up-to-date shortcut to this app.");
            return SteamShortcutResult.AlreadyAdded;
        }

        if (existing != null)
        {
            GD.Print($"[Steam] updating the shortcut \"{existing.Child("AppName")?.StringValue}\" -> {existing.Child("Exe")?.StringValue} to this app.");
            string previousName = existing.Child("AppName")?.StringValue;
            ApplyIdentity(existing);
            replacedName = existing.Child("AppName")?.StringValue == previousName ? null : previousName;
            result = SteamShortcutResult.Updated;
        }

        else
        {
            int nextIndex = shortcuts.Children.Select(child => int.TryParse(child.Key, out int index) ? index + 1 : 0).DefaultIfEmpty(0).Max();
            shortcuts.Children.Add(BuildShortcut(nextIndex.ToString()));
            result = SteamShortcutResult.Added;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(shortcutsPath));

        if (File.Exists(shortcutsPath))
        {
            File.Copy(shortcutsPath, shortcutsPath + BackupSuffix, true);
        }

        File.WriteAllBytes(shortcutsPath, BinaryVdf.Write(root));
        GD.Print($"[Steam] {(result == SteamShortcutResult.Added ? "added" : "updated")} a shortcut to {OS.GetExecutablePath()} in {shortcutsPath}.");
        return result;
    }

    private static void WriteArtwork(string accountDirectory, uint shortAppId)
    {
        string gridDirectory = Path.Combine(accountDirectory, "config", "grid");

        try
        {
            Directory.CreateDirectory(gridDirectory);

            foreach ((string resourcePath, string fileSuffix) in Artwork)
            {
                Texture2D texture = ResourceLoader.Load<Texture2D>(resourcePath);
                Image image = texture?.GetImage();

                if (image == null)
                {
                    GD.PrintErr($"[Steam] {resourcePath} could not be loaded, so Steam gets no {fileSuffix} artwork.");
                    continue;
                }

                if (image.IsCompressed())
                {
                    image.Decompress();
                }

                image.SavePng(Path.Combine(gridDirectory, shortAppId + fileSuffix));
            }

            GD.Print($"[Steam] wrote artwork for {shortAppId} to {gridDirectory}.");
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not write artwork to {gridDirectory}: {exception.Message}");
        }
    }

    private static void EnableSteamInput(string accountDirectory, uint shortAppId)
    {
        string localConfigPath = Path.Combine(accountDirectory, "config", "localconfig.vdf");

        if (!File.Exists(localConfigPath))
        {
            GD.Print($"[Steam] {localConfigPath} does not exist yet, so Steam Input keeps Steam's default for this app.");
            return;
        }

        try
        {
            List<TextVdfNode> root = TextVdf.Parse(File.ReadAllText(localConfigPath));
            TextVdfNode store = root.FirstOrDefault(node => node.IsMap && string.Equals(node.Key, "UserLocalConfigStore", StringComparison.OrdinalIgnoreCase));

            if (store == null)
            {
                GD.PrintErr($"[Steam] {localConfigPath} has no UserLocalConfigStore block, so it was left alone.");
                return;
            }

            TextVdfNode appSettings = store.GetOrAddMap("apps").GetOrAddMap(shortAppId.ToString());

            if (appSettings.Child("UseSteamControllerConfig")?.Value == SteamInputForcedOn)
            {
                return;
            }

            appSettings.SetValue("UseSteamControllerConfig", SteamInputForcedOn);
            File.Copy(localConfigPath, localConfigPath + BackupSuffix, true);
            File.WriteAllText(localConfigPath, TextVdf.Write(root), new UTF8Encoding(false));
            GD.Print($"[Steam] turned Steam Input on for {shortAppId} in {localConfigPath}.");
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not turn Steam Input on in {localConfigPath}: {exception.Message}");
        }
    }

    private static List<BinaryVdfNode> ReadShortcuts(string shortcutsPath)
    {
        return BinaryVdf.Read(File.ReadAllBytes(shortcutsPath));
    }

    private static IEnumerable<BinaryVdfNode> EnumerateEntries(List<BinaryVdfNode> root)
    {
        BinaryVdfNode shortcuts = root.FirstOrDefault(node => string.Equals(node.Key, "shortcuts", StringComparison.OrdinalIgnoreCase));
        return shortcuts?.Children ?? Enumerable.Empty<BinaryVdfNode>();
    }

    private static StringComparison PathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static BinaryVdfNode FindCurrentEntry(List<BinaryVdfNode> root)
    {
        string executablePath = NormalisePath(OS.GetExecutablePath());
        return EnumerateEntries(root).FirstOrDefault(shortcut => string.Equals(NormalisePath(shortcut.Child("Exe")?.StringValue), executablePath, PathComparison));
    }

    // A shortcut this app made before it moved or was renamed: either the old executable name in
    // this folder, or an entry under this app's name whose executable no longer exists. A second
    // copy of the app that still exists elsewhere keeps its own shortcut.
    private static BinaryVdfNode FindOutdatedEntry(List<BinaryVdfNode> root)
    {
        string executablePath = NormalisePath(OS.GetExecutablePath());
        string legacyExecutablePath = LegacyExecutableBaseName == null
            ? null
            : Path.Combine(Path.GetDirectoryName(executablePath) ?? "", LegacyExecutableBaseName + Path.GetExtension(executablePath));

        return EnumerateEntries(root).FirstOrDefault(shortcut =>
        {
            string shortcutExecutable = NormalisePath(shortcut.Child("Exe")?.StringValue);
            string shortcutName = shortcut.Child("AppName")?.StringValue ?? "";

            if (legacyExecutablePath != null && string.Equals(shortcutExecutable, legacyExecutablePath, PathComparison))
            {
                return true;
            }

            bool carriesThisAppsName = string.Equals(shortcutName, ShortcutName, StringComparison.OrdinalIgnoreCase) || IsLegacyName(shortcutName);
            string executableName = Path.GetFileNameWithoutExtension(shortcutExecutable);
            bool isThisAppsExecutable = string.Equals(executableName, ExecutableBaseName, StringComparison.OrdinalIgnoreCase)
                || (LegacyExecutableBaseName != null && string.Equals(executableName, LegacyExecutableBaseName, StringComparison.OrdinalIgnoreCase));
            return carriesThisAppsName && isThisAppsExecutable && !File.Exists(shortcutExecutable);
        });
    }

    // An entry for another way of starting this copy of the app, such as its console executable or
    // its launcher script: a file in this folder whose name up to the first dot is this app's.
    private static BinaryVdfNode FindSiblingEntry(List<BinaryVdfNode> root)
    {
        string appDirectory = Path.GetDirectoryName(NormalisePath(OS.GetExecutablePath())) ?? "";

        return EnumerateEntries(root).FirstOrDefault(shortcut =>
        {
            string shortcutExecutable = NormalisePath(shortcut.Child("Exe")?.StringValue);

            if (!string.Equals(Path.GetDirectoryName(shortcutExecutable) ?? "", appDirectory, PathComparison))
            {
                return false;
            }

            string baseName = Path.GetFileName(shortcutExecutable).Split('.')[0];
            return string.Equals(baseName, ExecutableBaseName, StringComparison.OrdinalIgnoreCase)
                || (LegacyExecutableBaseName != null && string.Equals(baseName, LegacyExecutableBaseName, StringComparison.OrdinalIgnoreCase));
        });
    }

    // A name the user gave the shortcut is kept. The pre-rename name and the file name Steam fills
    // in for an entry added by hand are replaced.
    private static bool IsUpToDate(BinaryVdfNode shortcut)
    {
        string executablePath = NormalisePath(OS.GetExecutablePath());
        string shortcutName = shortcut.Child("AppName")?.StringValue;

        return string.Equals(NormalisePath(shortcut.Child("Exe")?.StringValue), executablePath, PathComparison)
            && !string.IsNullOrEmpty(shortcutName)
            && !IsLegacyName(shortcutName)
            && ReadInt32(shortcut.Child("appid")) != null
            && WasWrittenByThisApp(shortcut);
    }

    // Every entry this app writes points its icon at the app's own picture in Steam's grid folder.
    // An entry the user added in Steam has an empty icon or the executable's, and has no artwork
    // or Steam Input setting from this app yet.
    private static bool WasWrittenByThisApp(BinaryVdfNode shortcut)
    {
        int? storedAppId = ReadInt32(shortcut.Child("appid"));
        string icon = NormalisePath(shortcut.Child("icon")?.StringValue);

        return storedAppId != null
            && icon.Length > 0
            && string.Equals(icon, NormalisePath(IconPath(unchecked((uint)storedAppId.Value))), PathComparison);
    }

    private static string NameToKeep(BinaryVdfNode shortcut)
    {
        string shortcutName = shortcut.Child("AppName")?.StringValue;
        return string.IsNullOrEmpty(shortcutName) || IsLegacyName(shortcutName) || IsFileName(shortcut, shortcutName) ? ShortcutName : shortcutName;
    }

    // Steam names an entry added by hand after its file, such as "rombox" or "rombox.exe".
    private static bool IsFileName(BinaryVdfNode shortcut, string shortcutName)
    {
        string shortcutExecutable = NormalisePath(shortcut.Child("Exe")?.StringValue);

        return string.Equals(shortcutName, ExecutableBaseName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(shortcutName, Path.GetFileName(shortcutExecutable), StringComparison.OrdinalIgnoreCase)
            || string.Equals(shortcutName, Path.GetFileNameWithoutExtension(shortcutExecutable), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLegacyName(string shortcutName)
    {
        return LegacyShortcutName != null && string.Equals(shortcutName, LegacyShortcutName, StringComparison.OrdinalIgnoreCase);
    }

    // Steam keys artwork, localconfig.vdf and rungameid on the appid stored in the shortcut. Shortcuts
    // this app writes store the computed id. Steam gives shortcuts added by hand an id of its own
    // (checked against three on a Windows client: none matched the CRC).
    public static uint FindShortAppId()
    {
        try
        {
            string shortcutsPath = FindShortcutsFile();

            if (shortcutsPath != null && File.Exists(shortcutsPath))
            {
                BinaryVdfNode current = FindCurrentEntry(ReadShortcuts(shortcutsPath));
                int? storedAppId = ReadInt32(current?.Child("appid"));

                if (storedAppId != null)
                {
                    return unchecked((uint)storedAppId.Value);
                }

                if (current != null)
                {
                    return ComputeShortAppId(QuotedExecutablePath, NameToKeep(current));
                }
            }
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not read the shortcut's appid: {exception.Message}");
        }

        return CurrentShortAppId();
    }

    private static int? ReadInt32(BinaryVdfNode node)
    {
        return node?.RawValue != null && node.RawValue.Length == 4 ? BitConverter.ToInt32(node.RawValue, 0) : null;
    }

    private static string NormalisePath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return "";
        }

        string unquoted = path.Trim().Trim('"');
        return OperatingSystem.IsWindows() ? unquoted.Replace('/', '\\') : unquoted;
    }

    private static string QuotedExecutablePath => $"\"{NormalisePath(OS.GetExecutablePath())}\"";

    private static string IconPath(uint shortAppId)
    {
        string accountDirectory = FindAccountDirectory();
        return accountDirectory == null ? "" : Path.Combine(accountDirectory, "config", "grid", shortAppId + "_icon.png");
    }

    // Points an existing entry at this executable, keeping its appid (and with it Steam's play time,
    // artwork and Steam Input setting), tags, launch options and any name the user chose.
    private static void ApplyIdentity(BinaryVdfNode shortcut)
    {
        string executablePath = NormalisePath(OS.GetExecutablePath());
        string name = NameToKeep(shortcut);
        int? storedAppId = ReadInt32(shortcut.Child("appid"));
        uint shortAppId = storedAppId != null ? unchecked((uint)storedAppId.Value) : ComputeShortAppId(QuotedExecutablePath, name);

        SetOrAdd(shortcut, BinaryVdfNode.Int32("appid", unchecked((int)shortAppId)));
        SetOrAdd(shortcut, BinaryVdfNode.String("AppName", name));
        SetOrAdd(shortcut, BinaryVdfNode.String("Exe", QuotedExecutablePath));
        SetOrAdd(shortcut, BinaryVdfNode.String("StartDir", Path.GetDirectoryName(executablePath) + Path.DirectorySeparatorChar));
        SetOrAdd(shortcut, BinaryVdfNode.String("icon", IconPath(shortAppId)));
    }

    private static void SetOrAdd(BinaryVdfNode parent, BinaryVdfNode replacement)
    {
        int index = parent.Children.FindIndex(child => string.Equals(child.Key, replacement.Key, StringComparison.OrdinalIgnoreCase));

        if (index >= 0)
        {
            parent.Children[index] = replacement;
        }

        else
        {
            parent.Children.Add(replacement);
        }
    }

    private static BinaryVdfNode BuildShortcut(string index)
    {
        string executablePath = NormalisePath(OS.GetExecutablePath());
        string startDirectory = Path.GetDirectoryName(executablePath) + Path.DirectorySeparatorChar;
        uint shortAppId = CurrentShortAppId();

        return BinaryVdfNode.Map(index, new[]
        {
            BinaryVdfNode.Int32("appid", unchecked((int)shortAppId)),
            BinaryVdfNode.String("AppName", ShortcutName),
            BinaryVdfNode.String("Exe", QuotedExecutablePath),
            BinaryVdfNode.String("StartDir", startDirectory),
            BinaryVdfNode.String("icon", IconPath(shortAppId)),
            BinaryVdfNode.String("ShortcutPath", ""),
            BinaryVdfNode.String("LaunchOptions", ""),
            BinaryVdfNode.Int32("IsHidden", 0),
            BinaryVdfNode.Int32("AllowDesktopConfig", 1),
            BinaryVdfNode.Int32("AllowOverlay", 1),
            BinaryVdfNode.Int32("OpenVR", 0),
            BinaryVdfNode.Int32("Devkit", 0),
            BinaryVdfNode.String("DevkitGameID", ""),
            BinaryVdfNode.Int32("DevkitOverrideAppID", 0),
            BinaryVdfNode.Int32("LastPlayTime", 0),
            BinaryVdfNode.String("FlatpakAppID", ""),
            BinaryVdfNode.String("sortas", ""),
            BinaryVdfNode.Map("tags")
        });
    }

    // The 32-bit id Steam gives a non-Steam game: CRC32 of the quoted executable path followed by
    // the name, with the top bit set. Artwork, localconfig.vdf and rungameid all use it.
    public static uint CurrentShortAppId()
    {
        return ComputeShortAppId(QuotedExecutablePath, ShortcutName);
    }

    private static uint ComputeShortAppId(string quotedExecutable, string appName)
    {
        return Crc32(Encoding.UTF8.GetBytes(quotedExecutable + appName)) | 0x80000000;
    }

    private static uint Crc32(byte[] data)
    {
        uint checksum = 0xFFFFFFFF;

        foreach (byte value in data)
        {
            checksum ^= value;

            for (int bit = 0; bit < 8; bit++)
            {
                checksum = (checksum & 1) != 0 ? (checksum >> 1) ^ 0xEDB88320 : checksum >> 1;
            }
        }

        return ~checksum;
    }
}
