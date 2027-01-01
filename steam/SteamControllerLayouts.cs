using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FishUI;

// Steam files a non-Steam game's controller layouts under the shortcut's name in lower case, so a
// renamed shortcut starts without them. This copies them to the new name and keeps the old ones.
//
// In steamapps/common/Steam Controller Configs/<account>/config:
//   <name>/<controller>.vdf     the layouts themselves
//   configset_<controller>.vdf  which layout each game uses, one block per name
internal static class SteamControllerLayouts
{
    // Layouts already filed under the new name are kept. Steam must be closed. Problems are logged
    // and never thrown, so a failure here leaves the shortcut as written.
    public static void CopyToNewName(string steamRoot, string accountId, string oldShortcutName, string newShortcutName, string backupSuffix)
    {
        string oldName = oldShortcutName.ToLowerInvariant();
        string newName = newShortcutName.ToLowerInvariant();
        string configDirectory = Path.Combine(steamRoot, "steamapps", "common", "Steam Controller Configs", accountId, "config");

        if (oldName == newName || !IsFolderName(oldName) || !IsFolderName(newName) || !Directory.Exists(configDirectory))
        {
            return;
        }

        int layouts = CopyLayoutFiles(configDirectory, oldName, newName);
        int choices = CopyLayoutChoices(configDirectory, oldName, newName, backupSuffix);
        GD.Print($"[Steam] copied {layouts} controller layouts and {choices} layout choices from \"{oldName}\" to \"{newName}\".");
    }

    private static bool IsFolderName(string name)
    {
        return !string.IsNullOrWhiteSpace(name) && name.Trim('.', ' ') == name && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }

    private static int CopyLayoutFiles(string configDirectory, string oldName, string newName)
    {
        string oldDirectory = Path.Combine(configDirectory, oldName);
        string newDirectory = Path.Combine(configDirectory, newName);
        int copied = 0;

        foreach (string layoutPath in ListFiles(oldDirectory, "*.vdf"))
        {
            string newPath = Path.Combine(newDirectory, Path.GetFileName(layoutPath));

            try
            {
                if (File.Exists(newPath))
                {
                    continue;
                }

                Directory.CreateDirectory(newDirectory);
                File.WriteAllText(newPath, PointAtNewName(File.ReadAllText(layoutPath), oldName, newName), new UTF8Encoding(false));
                copied++;
            }

            catch (Exception exception)
            {
                GD.PrintErr($"[Steam] could not copy the controller layout {layoutPath}: {exception.Message}");
            }
        }

        return copied;
    }

    // A layout holds its own path in "url", and "default://<name>" in "progenitor" when it started
    // from the game's default layout.
    private static string PointAtNewName(string layout, string oldName, string newName)
    {
        string name = Regex.Escape(oldName);
        string replacement = newName.Replace("$", "$$");
        layout = Regex.Replace(layout, $@"(?<=""url""\s+""autosave://[^""\r\n]*[\\/]config[\\/]+){name}(?=[\\/]+[^\\/""\r\n]+"")", replacement, RegexOptions.IgnoreCase);
        return Regex.Replace(layout, $@"(?<=""progenitor""\s+""default://){name}(?="")", replacement, RegexOptions.IgnoreCase);
    }

    private static int CopyLayoutChoices(string configDirectory, string oldName, string newName, string backupSuffix)
    {
        int copied = 0;

        foreach (string choicesPath in ListFiles(configDirectory, "configset_*.vdf"))
        {
            try
            {
                List<TextVdfNode> root = TextVdf.Parse(File.ReadAllText(choicesPath));
                TextVdfNode games = root.FirstOrDefault(node => node.IsMap && string.Equals(node.Key, "controller_config", StringComparison.OrdinalIgnoreCase));
                TextVdfNode oldChoice = games?.Child(oldName);

                if (oldChoice == null || !oldChoice.IsMap || games.Child(newName) != null)
                {
                    continue;
                }

                // Both blocks hold the same values, so they can share the nodes until they are written.
                games.Children.Add(new TextVdfNode { Key = newName, Children = oldChoice.Children });
                File.Copy(choicesPath, choicesPath + backupSuffix, true);
                File.WriteAllText(choicesPath, TextVdf.Write(root), new UTF8Encoding(false));
                copied++;
            }

            catch (Exception exception)
            {
                GD.PrintErr($"[Steam] could not copy the layout choice in {choicesPath}: {exception.Message}");
            }
        }

        return copied;
    }

    private static string[] ListFiles(string directory, string pattern)
    {
        try
        {
            return Directory.Exists(directory) ? Directory.GetFiles(directory, pattern) : Array.Empty<string>();
        }

        catch (Exception exception)
        {
            GD.PrintErr($"[Steam] could not list {directory}: {exception.Message}");
            return Array.Empty<string>();
        }
    }
}
