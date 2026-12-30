namespace BibliothequeITBS.Views;

/// <summary>Boîte de message aux couleurs de l'application (information, avertissement, confirmation).</summary>
internal sealed class MessageView : Form
{
    private MessageView(string text, string title, Icon24 icon, Color color, bool question)
    {
        Text = title;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;

        const int width = 460, textWidth = 340;
        var size = TextRenderer.MeasureText(text, Font, new Size(textWidth, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        int body = Math.Max(48, size.Height + 4);
        ClientSize = new Size(width, 32 + 28 + body + 24 + 40 + 22);

        var heading = new Label { Text = title, Bounds = new Rectangle(92, 24, textWidth, 28), Font = new Font("Segoe UI", 12.5f, FontStyle.Bold), ForeColor = Theme.Navy };
        var message = new Label { Text = text, UseMnemonic = false, Bounds = new Rectangle(93, 56, textWidth + 6, body), ForeColor = Theme.Ink };
        Controls.AddRange(new Control[] { heading, message });
        Paint += (_, e) => Theme.IconTile(e.Graphics, new RectangleF(26, 26, 50, 50), icon, color);

        int y = ClientSize.Height - 62;
        var ok = Choice(question ? "Oui" : "OK", width - 26 - 120, y, DialogResult.Yes, true);
        AcceptButton = ok; CancelButton = ok;
        if (question) CancelButton = Choice("Non", width - 26 - 120 - 130, y, DialogResult.No, false);
        Shown += (_, _) => ok.Focus();
    }

    private ModernButton Choice(string text, int x, int y, DialogResult result, bool primary)
    {
        var b = new ModernButton
        {
            Text = text, Bounds = new Rectangle(x, y, 120, 40), DialogResult = result,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            BackColor = primary ? Theme.Primary : Color.White, ForeColor = primary ? Color.White : Theme.Blue.Text
        };
        Controls.Add(b);
        return b;
    }

    public static void Info(string text, string title) => Open(text, title, Icon24.Check, Theme.Accents[1], false);

    public static void Warn(string text, string title) => Open(text, title, Icon24.Alert, Theme.Accents[2], false);

    public static bool Ask(string text, string title = "Confirmation") => Open(text, title, Icon24.Question, Theme.Primary, true);

    private static bool Open(string text, string title, Icon24 icon, Color color, bool question)
    {
        using var f = new MessageView(text, title, icon, color, question);
        if (ActiveForm is null) f.StartPosition = FormStartPosition.CenterScreen;
        return f.ShowDialog(ActiveForm) == DialogResult.Yes;
    }
}
