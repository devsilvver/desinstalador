using System;
using System.Collections.Generic;
using System.Drawing;
using System.Media;
using System.Windows.Forms;

namespace DesinstaladorCompleto
{
    /// <summary>Janela de aviso com as cores do tema (a do Windows é sempre clara). Usa os mesmos parâmetros da MessageBox.</summary>
    internal class MessageDialog : Form
    {
        private static int S(int px) { return Theme.S(px); }

        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1)
        {
            using (var f = new MessageDialog(text, caption, buttons, icon, defaultButton)) return f.ShowDialog(owner);
        }

        private MessageDialog(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton)
        {
            text = text.TrimEnd();
            Text = caption;
            AutoScaleMode = AutoScaleMode.None;
            Font = Theme.Body;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            if (Program.AppIcon != null) Icon = Program.AppIcon;

            int pad = S(24);
            var badge = new GlyphBadge { Size = new Size(S(44), S(44)), Location = new Point(pad, pad) };
            if (icon == MessageBoxIcon.Warning) badge.Set(Glyphs.Warning, Theme.WarningLight, Theme.Warning);
            else if (icon == MessageBoxIcon.Error) badge.Set(Glyphs.Cancel, Theme.DangerLight, Theme.Danger);
            else badge.Set(icon == MessageBoxIcon.Question ? Glyphs.Question : Glyphs.Info, Theme.AccentLight, Theme.Accent);

            var body = new TextBlock { Text = text, ForeColor = Theme.Text, BackColor = Theme.Surface, Location = new Point(badge.Right + S(18), pad) };
            body.Size = body.Fit(S(450), Screen.PrimaryScreen.WorkingArea.Height - S(220));
            // Texto de uma linha fica centralizado com o ícone
            if (body.Height < badge.Height) body.Top = pad + (badge.Height - body.Height) / 2;

            var footer = new Panel { Dock = DockStyle.Bottom, Height = S(70), BackColor = Theme.SurfaceAlt };
            footer.Paint += (s, e) => { using (var pen = new Pen(Theme.Border)) e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };
            var list = new List<ModernButton>();
            if (buttons == MessageBoxButtons.YesNo || buttons == MessageBoxButtons.YesNoCancel)
            {
                list.Add(Button("Sim", DialogResult.Yes));
                list.Add(Button("Não", DialogResult.No));
                if (buttons == MessageBoxButtons.YesNoCancel) list.Add(Button("Cancelar", DialogResult.Cancel));
            }
            else list.Add(Button("OK", DialogResult.OK));
            int def = defaultButton == MessageBoxDefaultButton.Button2 ? 1 : defaultButton == MessageBoxDefaultButton.Button3 ? 2 : 0;
            ModernButton main = list[Math.Min(def, list.Count - 1)];
            main.Kind = ButtonKind.Primary;

            int total = -S(10);
            foreach (ModernButton b in list) total += b.Width + S(10);
            ClientSize = new Size(Math.Max(body.Right + pad, total + pad * 2), Math.Max(badge.Bottom, body.Bottom) + pad + footer.Height);
            int x = ClientSize.Width - pad - total;
            foreach (ModernButton b in list)
            {
                b.Location = new Point(x, (footer.Height - b.Height) / 2);
                x = b.Right + S(10);
                footer.Controls.Add(b);
            }
            Controls.AddRange(new Control[] { badge, body, footer });
            CancelButton = list[list.Count - 1];   // Esc: o último botão é sempre o que não faz nada (OK, Não ou Cancelar)

            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.C) { try { Clipboard.SetText(text); } catch { } e.Handled = true; }
            };
            Shown += (s, e) =>
            {
                main.Focus();
                if (icon == MessageBoxIcon.Warning) SystemSounds.Exclamation.Play();
                else if (icon == MessageBoxIcon.Error) SystemSounds.Hand.Play();
                else if (icon == MessageBoxIcon.Information) SystemSounds.Asterisk.Play();
            };
            Theme.Attach(this);
        }

        private static ModernButton Button(string text, DialogResult result)
        {
            var b = new ModernButton { Kind = ButtonKind.Secondary, Text = text, DialogResult = result, PreferredHeight = S(38) };
            b.Width = Math.Max(S(96), b.GetPreferredSize(Size.Empty).Width);
            return b;
        }

        /// <summary>Texto de várias linhas que também quebra caminhos compridos, sem espaços.</summary>
        private class TextBlock : Control
        {
            private const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

            public TextBlock()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
                Font = Theme.Body;
            }

            public Size Fit(int width, int maxHeight)
            {
                Size s = TextRenderer.MeasureText(Text, Font, new Size(width, 100000), Flags);
                return new Size(Math.Min(width, s.Width + S(2)), Math.Min(maxHeight, s.Height + S(2)));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, Flags);
            }
        }
    }
}
