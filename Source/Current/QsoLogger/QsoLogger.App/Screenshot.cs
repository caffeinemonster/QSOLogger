using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace QsoLogger.App;

/// <summary>Where screenshots go, as chosen in Settings.</summary>
internal static class Screenshots
{
    public const string ToFolder = "Save to QsoLogger folder", AskWhere = "Ask where to save", ToClipboard = "Copy to clipboard";
    public static readonly string[] Choices = { ToFolder, AskWhere, ToClipboard };

    public static string Folder => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "QsoLogger", "Screenshots");
}

public sealed partial class GlobeForm
{
    private bool _capturing;   // adds the version number to the picture

    private void TakeScreenshot(Control canvas)
    {
        try
        {
            // Leave pop-up messages out of the picture.
            (_hintUntil, _barTip) = (0, "");
            CloseCard();
            using var picture = new Bitmap(canvas.Width, canvas.Height);
            _capturing = true;
            var floating = _floatingAdd.Visible;
            _floatingAdd.Visible = false;   // keep buttons out of the picture
            try { canvas.DrawToBitmap(picture, new Rectangle(Point.Empty, canvas.Size)); }
            finally { (_capturing, _floatingAdd.Visible) = (false, floating); }

            var choice = _store.Settings().GetValueOrDefault("ScreenshotTo", Screenshots.ToFolder);
            var name = $"world-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";
            if (choice == Screenshots.ToClipboard)
            {
                Clipboard.SetImage(picture);
                ShowHint("Screenshot copied to the clipboard");
            }
            else if (choice == Screenshots.AskWhere)
            {
                Directory.CreateDirectory(Screenshots.Folder);
                using var dialog = new SaveFileDialog
                {
                    Title = "Save screenshot", FileName = name, InitialDirectory = Screenshots.Folder,
                    Filter = "PNG image|*.png|JPEG image|*.jpg|Bitmap|*.bmp"
                };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var extension = System.IO.Path.GetExtension(dialog.FileName).ToLowerInvariant();
                picture.Save(dialog.FileName, extension switch
                {
                    ".jpg" or ".jpeg" => ImageFormat.Jpeg,
                    ".bmp" => ImageFormat.Bmp,
                    _ => ImageFormat.Png
                });
                ShowHint("Screenshot saved: " + System.IO.Path.GetFileName(dialog.FileName));
            }
            else
            {
                Directory.CreateDirectory(Screenshots.Folder);
                picture.Save(System.IO.Path.Combine(Screenshots.Folder, name), ImageFormat.Png);
                ShowHint("Screenshot saved: " + name);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ExternalException)
        {
            Dialog.Show(this, "The screenshot could not be saved or copied: " + e.Message);
        }
        canvas.Invalidate();
    }
}
