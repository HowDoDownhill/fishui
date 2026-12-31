using System;
using System.Collections.Generic;
using Godot;

namespace FishUI;

/// <summary>
/// The boxes that restyle themselves when the appearance changes. Apps reach it through Ui.LiveBox and
/// Ui.Follow. It keeps no box alive: a box is dropped from the list once nothing on screen uses it.
/// </summary>
internal static class LiveBoxes
{
    private const int FirstPrune = 256;

    private static readonly List<(ulong Id, Action<StyleBoxFlat> Restyle)> Boxes = new();
    private static int _pruneAt = FirstPrune;

    public static void Add(StyleBoxFlat box, Action<StyleBoxFlat> restyle)
    {
        if (Boxes.Count >= _pruneAt)
        {
            Prune();
            _pruneAt = Math.Max(FirstPrune, Boxes.Count * 2);
        }
        Boxes.Add((box.GetInstanceId(), restyle));
    }

    public static void Refresh()
    {
        Prune();
        // A restyle may add boxes of its own, and those are up to date already.
        var count = Boxes.Count;
        for (var i = 0; i < count; i++)
        {
            if (GodotObject.InstanceFromId(Boxes[i].Id) is StyleBoxFlat box) { Boxes[i].Restyle(box); }
        }
    }

    private static void Prune() => Boxes.RemoveAll(entry => !GodotObject.IsInstanceIdValid(entry.Id));

    /// <summary>
    /// Makes one box look like another. A box announces every value set on it, and its panel then redraws
    /// and lays itself out again, so values that stay the same are left alone.
    /// </summary>
    public static void Copy(StyleBoxFlat from, StyleBoxFlat to)
    {
        if (to.BgColor != from.BgColor) { to.BgColor = from.BgColor; }
        if (to.DrawCenter != from.DrawCenter) { to.DrawCenter = from.DrawCenter; }
        if (to.BorderColor != from.BorderColor) { to.BorderColor = from.BorderColor; }
        if (to.BorderBlend != from.BorderBlend) { to.BorderBlend = from.BorderBlend; }
        if (to.ShadowColor != from.ShadowColor) { to.ShadowColor = from.ShadowColor; }
        if (to.ShadowSize != from.ShadowSize) { to.ShadowSize = from.ShadowSize; }
        if (to.ShadowOffset != from.ShadowOffset) { to.ShadowOffset = from.ShadowOffset; }
        if (to.AntiAliasing != from.AntiAliasing) { to.AntiAliasing = from.AntiAliasing; }
        if (to.Skew != from.Skew) { to.Skew = from.Skew; }
        for (var i = 0; i < 4; i++)
        {
            var side = (Side)i;
            var corner = (Corner)i;
            if (to.GetBorderWidth(side) != from.GetBorderWidth(side)) { to.SetBorderWidth(side, from.GetBorderWidth(side)); }
            if (to.GetExpandMargin(side) != from.GetExpandMargin(side)) { to.SetExpandMargin(side, from.GetExpandMargin(side)); }
            if (to.GetContentMargin(side) != from.GetContentMargin(side)) { to.SetContentMargin(side, from.GetContentMargin(side)); }
            if (to.GetCornerRadius(corner) != from.GetCornerRadius(corner)) { to.SetCornerRadius(corner, from.GetCornerRadius(corner)); }
        }
    }
}
