using System;
using System.Globalization;
using System.IO;
using System.Threading;
using Newtonsoft.Json;
using YALCY.Diagnostics;

namespace YALCY.Integrations.Hue;

/// <summary>
/// User-configurable colours for the Stage Kit blue/red/green/yellow LEDs on Hue lamps.
/// Stored in its own file (HueColors.json) so Settings.json stays untouched.
/// </summary>
public static class HueColorSettings
{
    public const string DefaultBlue = "0000FF";
    public const string DefaultRed = "FF0000";
    public const string DefaultGreen = "00FF00";
    public const string DefaultYellow = "FFFF00";

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YALCY", "Settings", "HueColors.json");

    private static readonly object Gate = new();
    private static Timer? _saveTimer;
    private static volatile Palette _palette = LoadFromDisk();

    public static string BlueHex => _palette.BlueHex;
    public static string RedHex => _palette.RedHex;
    public static string GreenHex => _palette.GreenHex;
    public static string YellowHex => _palette.YellowHex;

    public static void Apply(string blueHex, string redHex, string greenHex, string yellowHex)
    {
        _palette = new Palette(blueHex, redHex, greenHex, yellowHex);
        ScheduleSave();
    }

    public static void Reset() => Apply(DefaultBlue, DefaultRed, DefaultGreen, DefaultYellow);

    /// <summary>
    /// Drop-in replacement for LightingColorBlender.BlendPod using the configured colours.
    /// With the default colours the result is identical to the original.
    /// </summary>
    public static (byte R, byte G, byte B, bool IsActive) BlendPod(bool isB, bool isR, bool isG, bool isY)
    {
        if (!isB && !isR && !isG && !isY)
        {
            return (0, 0, 0, false);
        }

        var p = _palette;
        int r = 0, g = 0, b = 0;
        if (isB) { r += p.Blue.R; g += p.Blue.G; b += p.Blue.B; }
        if (isR) { r += p.Red.R; g += p.Red.G; b += p.Red.B; }
        if (isG) { r += p.Green.R; g += p.Green.G; b += p.Green.B; }
        if (isY) { r += p.Yellow.R; g += p.Yellow.G; b += p.Yellow.B; }

        var max = Math.Max(r, Math.Max(g, b));
        var scale = max > 255 ? 255.0 / max : 1.0;

        return (
            (byte)Math.Clamp(r * scale, 0, 255),
            (byte)Math.Clamp(g * scale, 0, 255),
            (byte)Math.Clamp(b * scale, 0, 255),
            true);
    }

    private static void ScheduleSave()
    {
        // Debounce: the colour picker fires many changes while dragging.
        lock (Gate)
        {
            _saveTimer?.Dispose();
            _saveTimer = new Timer(_ => Save(), null, 500, Timeout.Infinite);
        }
    }

    private static void Save()
    {
        try
        {
            var p = _palette;
            var json = JsonConvert.SerializeObject(new ColorData
            {
                Blue = p.BlueHex,
                Red = p.RedHex,
                Green = p.GreenHex,
                Yellow = p.YellowHex
            }, Formatting.Indented);

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var tempPath = FilePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, FilePath, true);
        }
        catch (Exception ex)
        {
            AppLog.Write(LogLevel.Warning, "Hue", $"Could not save Hue colours: {ex.Message}");
        }
    }

    private static Palette LoadFromDisk()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var data = JsonConvert.DeserializeObject<ColorData>(File.ReadAllText(FilePath));
                if (data != null)
                {
                    return new Palette(data.Blue, data.Red, data.Green, data.Yellow);
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Write(LogLevel.Warning, "Hue", $"Could not load Hue colours, using defaults: {ex.Message}");
        }

        return new Palette(DefaultBlue, DefaultRed, DefaultGreen, DefaultYellow);
    }

    private static string NormalizeHex(string? hex, string fallback)
    {
        var text = (hex ?? string.Empty).Trim().TrimStart('#');
        if (text.Length == 6 && int.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _))
        {
            return text.ToUpperInvariant();
        }

        return fallback;
    }

    private static (int R, int G, int B) ToRgb(string hex)
    {
        var value = int.Parse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        return ((value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF);
    }

    private sealed class ColorData
    {
        public string? Blue { get; set; }
        public string? Red { get; set; }
        public string? Green { get; set; }
        public string? Yellow { get; set; }
    }

    private sealed class Palette
    {
        public Palette(string? blue, string? red, string? green, string? yellow)
        {
            BlueHex = NormalizeHex(blue, DefaultBlue);
            RedHex = NormalizeHex(red, DefaultRed);
            GreenHex = NormalizeHex(green, DefaultGreen);
            YellowHex = NormalizeHex(yellow, DefaultYellow);
            Blue = ToRgb(BlueHex);
            Red = ToRgb(RedHex);
            Green = ToRgb(GreenHex);
            Yellow = ToRgb(YellowHex);
        }

        public string BlueHex { get; }
        public string RedHex { get; }
        public string GreenHex { get; }
        public string YellowHex { get; }
        public (int R, int G, int B) Blue { get; }
        public (int R, int G, int B) Red { get; }
        public (int R, int G, int B) Green { get; }
        public (int R, int G, int B) Yellow { get; }
    }
}
