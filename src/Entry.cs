using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DistantWorlds.Types;
using DistantWorlds.UI;
using HarmonyLib;
using Stride.Core.Mathematics;
using Stride.Graphics;

namespace SolidEventPopups;

/// <summary>Called once by the DW2 Mod Launcher, before the game's interface exists.</summary>
public static class Entry
{
    private static bool _started;

    public static void InitWithOptions(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            if (doc.RootElement.TryGetProperty("OpacityPercent", out var o) && o.TryGetDouble(out var percent))
                Backing.SetOpacity(percent);
            if (doc.RootElement.TryGetProperty("TintPercent", out var t) && t.TryGetDouble(out var tint))
                Tint.SetStrength(tint);
        }
        catch (Exception e)
        {
            Log.Write("Settings could not be read, using defaults: " + e.Message);
        }
        Init();
    }

    public static void Init()
    {
        if (_started) return;
        _started = true;
        Log.Write($"Solid Event Popups {typeof(Entry).Assembly.GetName().Version}: background {Backing.Describe()}, tint {Tint.Normal:0.##} (hovered {Tint.Hovered:0.##})");

        var harmony = new Harmony("nanno.solideventpopups");
        Install(harmony, typeof(EmpireMessage), "RenderListSummary", typeof(Backing), nameof(Backing.Draw)); // a popup at rest
        Install(harmony, typeof(EmpireMessage), "RenderListHover", typeof(Backing), nameof(Backing.Draw));   // the popup under the mouse
        Install(harmony, typeof(MessageListView), "Render", typeof(Tint), nameof(Tint.Apply));
    }

    // If a game update renames a method, that part is skipped and logged.
    private static void Install(Harmony harmony, Type type, string method, Type patchType, string patch)
    {
        try
        {
            var targets = AccessTools.GetDeclaredMethods(type).Where(m => m.Name == method).ToList();
            if (targets.Count == 0) throw new MissingMethodException(type.FullName, method);
            foreach (var target in targets)
                harmony.Patch(target, prefix: new HarmonyMethod(patchType, patch));
            Log.Write($"OK hooked {type.Name}.{method}");
        }
        catch (Exception e)
        {
            Log.Write($"FAILED {type.Name}.{method}: {e.GetType().Name}: {e.Message}");
        }
    }
}

/// <summary>Makes the game's own colour tint a little stronger. Never weaker than the game's.</summary>
public static class Tint
{
    private const float GameNormal = 0.1f, GameHovered = 0.3f;

    public static float Normal { get; private set; } = 0.13f;

    // The same step up as Normal, so the popup under the mouse still stands out.
    public static float Hovered => Math.Min(1f, GameHovered + Normal - GameNormal);

    /// <summary>The strength the list is really drawn with; the game's own until Apply has run.</summary>
    public static float InUse { get; private set; } = GameNormal;

    public static void SetStrength(double percent) => Normal = (float)Math.Clamp(percent / 100.0, GameNormal, 1.0);

    public static void Apply(MessageListView __instance)
    {
        if (__instance.DefaultMessageAlpha < Normal) __instance.DefaultMessageAlpha = Normal;
        if (__instance.HoveredMessageAlpha < Hovered) __instance.HoveredMessageAlpha = Hovered;
        InUse = __instance.DefaultMessageAlpha;
    }
}

/// <summary>
/// The game tints a popup with its colour at 10% opacity (30% under the mouse) and draws nothing
/// behind it. This draws a dark panel first, then lets the game draw the popup over it.
/// </summary>
public static class Backing
{
    // The game's own colour for the event detail window.
    private static Color _color = new Color((byte)12, (byte)19, (byte)22, (byte)230);
    private static bool _failed;
    private static readonly HashSet<string> Seen = new();

    public static void SetOpacity(double percent) =>
        _color.A = (byte)Math.Round(Math.Clamp(percent, 0, 100) * 2.55);

    public static string Describe() => $"R{_color.R} G{_color.G} B{_color.B} A{_color.A}";

    // Changes no argument and never skips the game's method. Runs late, so __runOriginal already says whether
    // Settings Keeper left this popup out for lack of room; then there is nothing to put a panel behind.
    [HarmonyPriority(Priority.Low)]
    public static void Draw(SpriteBatch spriteBatch, RectangleF rectangle, Color backColor, bool __runOriginal)
    {
        if (_failed || !__runOriginal || _color.A == 0) return;
        try
        {
            // The game fades a popup out by lowering its tint; the panel fades along with it.
            var fullTint = Math.Max(1, (int)(Tint.InUse * 255));
            var panel = _color;
            panel.A = (byte)(_color.A * Math.Min(1f, backColor.A / (float)fullTint));
            DrawingHelper.FillRectangle(spriteBatch, in rectangle, panel);
            if (Seen.Count < 10 && Seen.Add($"{backColor.R},{backColor.G},{backColor.B}"))
                Log.Write($"panel drawn {rectangle.Width:0}x{rectangle.Height:0}, game's tint R{backColor.R} G{backColor.G} B{backColor.B} A{backColor.A}");
        }
        catch (Exception e)
        {
            _failed = true;
            Log.Write($"FAILED drawing, switched off: {e.GetType().Name}: {e.Message}");
        }
    }
}

internal static class Log
{
    private static readonly object Gate = new();
    private static string _path;

    public static void Write(string line)
    {
        lock (Gate)
        {
            try
            {
                if (_path == null)
                {
                    var folder = Path.Combine(AppContext.BaseDirectory, "data", "Logs");
                    Directory.CreateDirectory(folder);
                    _path = Path.Combine(folder, "SolidEventPopups.log");
                    File.WriteAllText(_path, "");
                }
                File.AppendAllText(_path, $"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}");
            }
            catch { /* logging must never disturb the game */ }
        }
    }
}
