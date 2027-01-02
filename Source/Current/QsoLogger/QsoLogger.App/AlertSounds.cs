using System.Media;

namespace QsoLogger.App;

/// <summary>
/// The alert tones: quiet, short WAV files generated on first run into Documents\QsoLogger\Sounds.
/// Any other .wav placed there appears in Settings too.
/// </summary>
internal static class AlertSounds
{
    public const string Default = "Sonar ping";
    private const int Rate = 22050;

    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "QsoLogger", "Sounds");

    public static void EnsureFiles()
    {
        Directory.CreateDirectory(Folder);
        // A decaying 1.2 kHz tone with a faint echo.
        Make(Default, 1.6, t => Ping(t) + 0.3 * Ping(t - 0.55));
        // Two soft beeps.
        Make("Radar blip", 0.5, t => Beep(t, 0, 0.09, 880) + Beep(t, 0.2, 0.09, 880));
        // A two-note chime, high then low, like a station announcement.
        Make("Transit chime", 1.5, t => Chime(t, 659.25) + Chime(t - 0.45, 523.25));
        // "SAT" in Morse (... .- -) at about 18 words per minute.
        const double unit = 0.066;
        (int Start, int Length)[] keys = { (0, 1), (2, 1), (4, 1), (8, 1), (10, 3), (16, 3) };
        Make("CW SAT", 20 * unit, t => keys.Sum(k => Beep(t, k.Start * unit, k.Length * unit, 700)));

        static double Ping(double t) => t < 0 ? 0 : Math.Sin(2 * Math.PI * 1200 * t) * Math.Exp(-5 * t) * Math.Min(1, t / 0.005);
        static double Chime(double t, double hz) => t < 0 ? 0 :
            (Math.Sin(2 * Math.PI * hz * t) + 0.25 * Math.Sin(4 * Math.PI * hz * t)) * Math.Exp(-3.5 * t) * Math.Min(1, t / 0.01);
        // Ramped edges avoid key clicks.
        static double Beep(double t, double start, double length, double hz) => t < start || t > start + length ? 0 :
            Math.Sin(2 * Math.PI * hz * t) * Math.Min(1, Math.Min(t - start, start + length - t) / 0.006);
    }

    // Writes a mono 16-bit PCM WAV at a gentle level.
    private static void Make(string name, double seconds, Func<double, double> wave)
    {
        var path = Path.Combine(Folder, name + ".wav");
        if (File.Exists(path)) return;
        var samples = (int)(seconds * Rate);
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8.ToArray()); w.Write(36 + samples * 2); w.Write("WAVEfmt "u8.ToArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(samples * 2);
        for (var i = 0; i < samples; i++)
            w.Write((short)(Math.Clamp(wave((double)i / Rate), -1, 1) * 9000));
    }

    public static string[] Names() =>
        Directory.GetFiles(Folder, "*.wav").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(n => n).ToArray();

    /// <summary>Plays without blocking. A missing or unreadable file is silently skipped.</summary>
    public static void Play(string name)
    {
        try
        {
            var player = new SoundPlayer(Path.Combine(Folder, name + ".wav"));
            player.Load();
            player.Play();
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or UnauthorizedAccessException or TimeoutException) { }
    }
}
