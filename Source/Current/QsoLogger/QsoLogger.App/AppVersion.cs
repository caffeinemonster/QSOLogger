namespace QsoLogger.App;

/// <summary>The version from the project file, shown on every window to help with bug reports.</summary>
internal static class AppVersion
{
    public static readonly string Number = typeof(AppVersion).Assembly.GetName().Version!.ToString(3);
    public static readonly string Short = "v" + Number;

    /// <summary>Adds the version to a window's title, once.</summary>
    public static void Stamp(Form form)
    {
        if (!form.Text.Contains(Short)) form.Text = form.Text == "" ? $"QSOLogger {Short}" : $"{form.Text}  ·  {Short}";
    }
}
