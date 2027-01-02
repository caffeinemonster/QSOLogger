namespace QsoLogger.App;

/// <summary>
/// Completes a drop-down as you type. Replaces the Windows autocomplete, which throws
/// ArgumentException when a combo box is restyled and its window is rebuilt.
/// </summary>
internal static class TypeAhead
{
    public static ComboBox WithTypeAhead(this ComboBox box)
    {
        var deleting = false;
        box.KeyDown += (_, e) => deleting = e.KeyCode is Keys.Back or Keys.Delete;
        // TextUpdate fires only for typing, never when code sets the text.
        box.TextUpdate += (_, _) =>
        {
            var typed = box.Text;
            if (deleting || typed.Length == 0 || box.SelectionStart != typed.Length) return;
            foreach (var item in box.Items)
                if (item?.ToString() is { } name && name.StartsWith(typed, StringComparison.CurrentCultureIgnoreCase))
                {
                    box.Text = name;
                    box.Select(typed.Length, name.Length - typed.Length);
                    return;
                }
        };
        return box;
    }
}
