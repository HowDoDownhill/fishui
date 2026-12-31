using Godot;

namespace FishUI;

/// <summary>The controls marked with Ui.KeepColors. Version goes up when one is marked or enters the tree.</summary>
internal static class KeptColors
{
    private static readonly StringName Group = "fishui_keep_colors";

    public static int Version { get; private set; }

    public static bool Has(Node node) => node.IsInGroup(Group);

    public static void Mark(Control control)
    {
        if (Has(control)) { return; }
        control.AddToGroup(Group);
        control.TreeEntered += Count;
        Count();
    }

    private static void Count() => Version++;
}
