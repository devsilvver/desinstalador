using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DesinstaladorCompleto
{
    internal enum ButtonKind { Primary, Danger, Secondary, Ghost, Outline, Warning, OnAccent, Segment }

    /// <summary>Botão moderno desenhado à mão: cantos arredondados, ícone + texto, estados de foco/hover/pressionado.</summary>
    internal class ModernButton : Button
    {
        private bool hover, pressed, isChecked;
        private ButtonKind kind = ButtonKind.Secondary;
        private string glyph, shortText;
        private bool compact;
        private int preferredHeight = Theme.S(36);

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
                        UseVisualStyleBackColor = false;
            Font = Theme.BodyBold;
            Cursor = Cursors.Hand;
            Height = preferredHeight;
            Margin = new Padding(0, 0, Theme.S(8), 0);
        }

        [DefaultValue(ButtonKind.Secondary)]
        public ButtonKind Kind { get { return kind; } set { kind = value; Invalidate(); } }

        public string Glyph { get { return glyph; } set { glyph = value; Invalidate(); } }

        public bool Checked { get { return isChecked; } set { isChecked = value; Invalidate(); } }

        public float GlyphSize = 11f;

        /// <summary>Texto usado quando falta espaço (ver Compact).</summary>
        public string ShortText { get { return shortText; } set { shortText = value; Invalidate(); } }

        public bool Compact { get { return compact; } set { if (compact != value) { compact = value; Invalidate(); } } }

        private string Caption { get { return compact && shortText != null ? shortText : Text; } }

        public int PreferredHeight { get { return preferredHeight; } set { preferredHeight = value; Height = value; } }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); if (AutoSize) { Size = GetPreferredSize(Size.Empty); } Invalidate(); }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size t = TextRenderer.MeasureText(Caption ?? "", Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            bool hasText = !string.IsNullOrEmpty(Caption);
            bool hasGlyph = !string.IsNullOrEmpty(glyph);
            int w = (hasText ? t.Width : 0) + (hasGlyph ? Theme.S(16) : 0) + (hasText && hasGlyph ? Theme.S(8) : 0);
            w += hasText ? Theme.S(32) : Theme.S(20);
            return new Size(w, preferredHeight);
        }

        private void GetColors(out Color bg, out Color fg, out Color border, out Color glyphColor)
        {
            border = Color.Empty;
            if (!Enabled)
            {
                bg = kind == ButtonKind.Ghost ? Color.Transparent : kind == ButtonKind.OnAccent ? Color.FromArgb(20, 255, 255, 255) : Theme.Neutral;
                fg = kind == ButtonKind.OnAccent ? Color.FromArgb(150, 255, 255, 255) : Theme.TextSubtle;
                glyphColor = fg;
                if (kind != ButtonKind.Ghost) border = kind == ButtonKind.OnAccent ? Color.FromArgb(50, 255, 255, 255) : Theme.Border;
                return;
            }
            switch (kind)
            {
                case ButtonKind.Primary:
                    bg = pressed ? Theme.AccentPressed : hover ? Theme.AccentHover : Theme.Accent;
                    fg = Color.White;
                    break;
                case ButtonKind.Danger:
                    bg = pressed ? Theme.DangerPressed : hover ? Theme.DangerHover : Theme.Danger;
                    fg = Color.White;
                    break;
                case ButtonKind.Ghost:
                    bg = pressed ? Theme.Border : hover ? Theme.NeutralHover : Color.Transparent;
                    fg = Theme.Text;
                    break;
                case ButtonKind.Outline:
                    bg = pressed ? Theme.AccentLight : hover ? Theme.AccentSoft : Theme.Surface;
                    fg = Theme.AccentText;
                    border = Theme.Accent;
                    break;
                case ButtonKind.Warning:
                    bg = pressed ? Theme.WarningPressed : hover ? Theme.WarningLight : Theme.Surface;
                    fg = Theme.WarningDark;
                    border = Theme.Warning;
                    break;
                case ButtonKind.OnAccent:
                    bg = Color.FromArgb(pressed ? 90 : hover ? 65 : 38, 255, 255, 255);
                    fg = Color.White;
                    border = Color.FromArgb(90, 255, 255, 255);
                    break;
                case ButtonKind.Segment:
                    if (isChecked)
                    {
                        bg = Theme.AccentLight;
                        fg = Theme.AccentText;
                        border = Theme.Accent;
                    }
                    else
                    {
                        bg = pressed ? Theme.Border : hover ? Theme.SurfaceAlt : Theme.Surface;
                        fg = Theme.TextMuted;
                        border = Theme.BorderStrong;
                    }
                    break;
                default:
                    bg = pressed ? Theme.Border : hover ? Theme.SurfaceAlt : Theme.Surface;
                    fg = Theme.Text;
                    border = hover ? Theme.TextSubtle : Theme.BorderStrong;
                    break;
            }
            glyphColor = fg;
            if (kind == ButtonKind.Ghost || kind == ButtonKind.Secondary) glyphColor = Theme.Accent;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PaintParentBackground(this, g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg, fg, border, glyphColor;
            GetColors(out bg, out fg, out border, out glyphColor);
            int radius = Theme.S(7);
            var box = new Rectangle(0, 0, Width, Height);
            if (!border.IsEmpty) Theme.RoundBox(g, box, radius, bg, border);
            else if (bg.A > 0) Theme.FillRound(g, box, radius, bg);

            bool hasText = !string.IsNullOrEmpty(Caption);
            bool hasGlyph = !string.IsNullOrEmpty(glyph);
            Size t = hasText ? TextRenderer.MeasureText(g, Caption, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine) : Size.Empty;
            int gw = hasGlyph ? Theme.S(hasText ? 16 : 24) : 0;
            int gap = hasText && hasGlyph ? Theme.S(8) : 0;
            int total = gw + gap + t.Width;
            int x = Math.Max(hasText ? Theme.S(8) : 0, (Width - total) / 2);
            if (hasGlyph)
                Theme.DrawGlyph(g, glyph, GlyphSize, glyphColor, new Rectangle(x, 0, gw, Height));
            if (hasText)
            {
                var tr = new Rectangle(x + gw + gap, 0, Width - (x + gw + gap) - Theme.S(6), Height);
                TextRenderer.DrawText(g, Caption, Font, tr, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            if (Focused && ShowFocusCues)
            {
                var fr = new Rectangle(Theme.S(2), Theme.S(2), Width - Theme.S(4), Height - Theme.S(4));
                Theme.DrawRound(g, fr, radius - 1, kind == ButtonKind.Primary || kind == ButtonKind.Danger ? Color.FromArgb(200, 255, 255, 255) : Theme.Accent, 1.5f);
            }
        }
    }

    /// <summary>Chave liga/desliga (substitui a caixa de seleção).</summary>
    internal class ToggleSwitch : CheckBox
    {
        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
                        Font = Theme.Body;
            Cursor = Cursors.Hand;
            AutoSize = true;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size t = TextRenderer.MeasureText(Text ?? "", Font, Size.Empty, TextFormatFlags.NoPadding);
            return new Size(Theme.S(40) + Theme.S(10) + t.Width + Theme.S(4), Math.Max(Theme.S(26), t.Height + Theme.S(4)));
        }

        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PaintParentBackground(this, g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int tw = Theme.S(40), th = Theme.S(22);
            var track = new Rectangle(1, (Height - th) / 2, tw, th);
            Color trackColor = !Enabled ? Theme.Border : Checked ? Theme.Accent : Theme.BorderStrong;
            Theme.FillRound(g, track, th / 2, trackColor);
            int k = th - Theme.S(6);
            int kx = Checked ? track.Right - k - Theme.S(3) : track.Left + Theme.S(3);
            Theme.FillCircle(g, new RectangleF(kx, track.Top + Theme.S(3), k, k), Color.White);
            var tr = new Rectangle(track.Right + Theme.S(10), 0, Width - track.Right - Theme.S(10), Height);
            TextRenderer.DrawText(g, Text, Font, tr, Enabled ? Theme.Text : Theme.TextSubtle,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            if (Focused && ShowFocusCues) Theme.DrawRound(g, new Rectangle(track.X - 1, track.Y - 1, track.Width + 2, track.Height + 2), th / 2 + 1, Theme.AccentHover, 1.5f);
        }
    }

    /// <summary>Caixa de texto com texto de exemplo na cor do tema (a cor do texto de exemplo do Windows não pode ser mudada).</summary>
    internal class HintTextBox : TextBox
    {
        private string hint = "";

        public string Hint { get { return hint; } set { hint = value; AccessibleName = value; Invalidate(); } }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x000F || TextLength > 0) return;   // WM_PAINT
            using (Graphics g = Graphics.FromHwnd(Handle))
                TextRenderer.DrawText(g, hint, Font, ClientRectangle, Theme.TextMuted, BackColor, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Caixa de pesquisa arredondada com ícone de lupa, texto de exemplo e botão de limpar.</summary>
    internal class SearchBox : Panel
    {
        private readonly TextBox input;
        private readonly ModernButton clear;

        public event EventHandler QueryChanged;

        public SearchBox(string placeholder)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Height = Theme.S(38);
            Cursor = Cursors.IBeam;
            input = new HintTextBox { Hint = placeholder, BorderStyle = BorderStyle.None, Font = Theme.Body, BackColor = Theme.Surface, ForeColor = Theme.Text };
            clear = new ModernButton { Kind = ButtonKind.Ghost, Glyph = Glyphs.Cancel, Text = "", PreferredHeight = Theme.S(28), Width = Theme.S(28), Visible = false, TabStop = false };
            clear.Click += (s, e) => { input.Clear(); input.Focus(); };
            input.TextChanged += (s, e) =>
            {
                clear.Visible = input.Text.Length > 0;
                PerformLayout();
                if (QueryChanged != null) QueryChanged(this, EventArgs.Empty);
            };
            input.GotFocus += (s, e) => Invalidate();
            input.LostFocus += (s, e) => Invalidate();
            input.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { input.Clear(); e.SuppressKeyPress = true; } };
            Controls.Add(input);
            Controls.Add(clear);
            Click += (s, e) => input.Focus();
        }

        public string Query { get { return input.Text; } }

        public TextBox Input { get { return input; } }

        public void FocusSearch()
        {
            input.Focus();
            input.SelectAll();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (input == null || clear == null) return;   // ainda no construtor
            int left = Theme.S(38);
            clear.Location = new Point(Width - clear.Width - Theme.S(5), (Height - clear.Height) / 2);
            input.Location = new Point(left, (Height - input.Height) / 2);
            bool hasText = input.Text.Length > 0;
            input.Width = Math.Max(10, Width - left - (hasText ? clear.Width : 0) - Theme.S(10));
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PaintParentBackground(this, g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.Background;
            g.Clear(parentBg);
            var r = new Rectangle(0, 0, Width, Height);
            bool focused = input.Focused;
            Theme.RoundBox(g, r, Theme.S(8), Theme.Surface, focused ? Theme.Accent : Theme.BorderStrong, focused ? 2f : 1f);
            Theme.DrawGlyph(g, Glyphs.Search, 11f, focused ? Theme.Accent : Theme.TextMuted, new Rectangle(Theme.S(10), 0, Theme.S(20), Height));
        }
    }

    /// <summary>Painel branco com cantos arredondados e borda sutil.</summary>
    internal class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Padding = new Padding(Theme.S(6));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width, Height);
            Theme.RoundBox(g, r, Theme.S(10), Theme.Surface, Theme.Border);
        }
    }

    /// <summary>Faixa superior em degradê azul.</summary>
    internal class GradientHeader : Panel
    {
        public GradientHeader()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Accent;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Width <= 0 || Height <= 0) return;
            using (var b = new LinearGradientBrush(ClientRectangle, Theme.HeaderStart, Theme.HeaderEnd, LinearGradientMode.Horizontal))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }
    }

    /// <summary>Indicador de etapas: ① Desinstalar → ② Procurar resquícios → ③ Revisar e excluir.</summary>
    internal class Stepper : Control
    {
        private string[] steps = new string[0];
        private int current;
        private bool failed;

        public Stepper()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
                        Font = Theme.SmallBold;
            Height = Theme.S(32);
        }

        public string[] Steps { get { return steps; } set { steps = value ?? new string[0]; Width = GetPreferredSize(Size.Empty).Width; Invalidate(); } }

        /// <summary>Índice da etapa atual; igual a Steps.Length quando tudo terminou.</summary>
        public int Current { get { return current; } set { current = value; failed = false; Invalidate(); } }

        public void MarkFailed() { failed = true; Invalidate(); }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int w = 0;
            for (int i = 0; i < steps.Length; i++)
            {
                w += Theme.S(26) + Theme.S(8) + TextRenderer.MeasureText(steps[i], Font).Width;
                if (i < steps.Length - 1) w += Theme.S(36);
            }
            return new Size(w + Theme.S(4), Theme.S(32));
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PaintParentBackground(this, g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int x = 0, d = Theme.S(26), cy = Height / 2;
            for (int i = 0; i < steps.Length; i++)
            {
                bool done = i < current;
                bool active = i == current;
                Color fill = done ? Theme.Success : active ? (failed ? Theme.Danger : Theme.Accent) : Theme.Surface;
                var circle = new Rectangle(x, cy - d / 2, d, d);
                if (!done && !active) Theme.RoundBox(g, circle, d / 2, fill, Theme.BorderStrong, 1.5f);
                else Theme.FillCircle(g, circle, fill);
                if (done) Theme.DrawGlyph(g, Glyphs.Check, 9f, Color.White, circle);
                else if (active && failed) Theme.DrawGlyph(g, Glyphs.Cancel, 8f, Color.White, circle);
                else TextRenderer.DrawText(g, (i + 1).ToString(), Font, circle, active ? Color.White : Theme.TextMuted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                x += d + Theme.S(8);
                Size ts = TextRenderer.MeasureText(steps[i], Font);
                TextRenderer.DrawText(g, steps[i], Font, new Rectangle(x, 0, ts.Width, Height), active || done ? Theme.Text : Theme.TextMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                x += ts.Width;
                if (i < steps.Length - 1)
                {
                    using (var p = new Pen(done ? Theme.Success : Theme.BorderStrong, 2f))
                        g.DrawLine(p, x + Theme.S(8), cy, x + Theme.S(28), cy);
                    x += Theme.S(36);
                }
            }
        }
    }

    /// <summary>Barra de progresso fina e animada (indeterminada).</summary>
    internal class ThinProgress : Control
    {
        private readonly Timer timer = new Timer { Interval = 16 };
        private float pos;
        private bool running;

        public ThinProgress()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = Theme.S(3);
            BackColor = Theme.Surface;
            timer.Tick += (s, e) => { pos += 0.012f; if (pos > 1.4f) pos = -0.4f; Invalidate(); };
        }

        public bool Running
        {
            get { return running; }
            set { running = value; timer.Enabled = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(running ? Theme.AccentLight : BackColor);
            if (!running) return;
            int w = Width / 3;
            int x = (int)(pos * Width) - w / 2;
            using (var b = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(b, x, 0, w, Height);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Ícone dentro de um círculo colorido.</summary>
    internal class GlyphBadge : Control, IThemeRetint
    {
        protected override void OnPaintBackground(PaintEventArgs e) { }

        public void Retint(Palette from, Palette to)
        {
            circle = from.Translate(circle, to, false);
            glyphColor = from.Translate(glyphColor, to, true);
        }

        private string glyph = Glyphs.Info;
        private Color circle = Theme.AccentLight, glyphColor = Theme.Accent;

        public GlyphBadge()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
                        Size = new Size(Theme.S(48), Theme.S(48));
        }

        public void Set(string g, Color circleColor, Color fg)
        {
            glyph = g;
            circle = circleColor;
            glyphColor = fg;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.PaintParentBackground(this, e.Graphics);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.FillCircle(e.Graphics, new RectangleF(0, 0, Width, Height), circle);
            Theme.DrawGlyph(e.Graphics, glyph, Width / (Theme.Scale * 3.2f), glyphColor, new Rectangle(0, 0, Width, Height));
        }
    }

    /// <summary>ListView com linhas desenhadas à mão (altura maior, destaque ao passar o mouse, cabeçalho plano).</summary>
    internal class ModernListView : ListView, IScrollTarget
    {
        private int hotIndex = -1;
        private int[] baseWidths;
        private readonly WheelCounter wheel = new WheelCounter();
        private ScrollState lastScroll;

        /// <summary>Largura mínima da primeira coluna; para respeitá-la, as colunas de HideOrder somem nessa ordem.</summary>
        public int MinFirstColumn = Theme.S(200);
        public int[] HideOrder = new int[0];

        public event EventHandler ScrollChanged;

        public int SortColumn = -1;
        public bool SortAscending = true;

        public ModernListView()
        {
            OwnerDraw = true;
            View = View.Details;
            FullRowSelect = true;
            HideSelection = false;
            BorderStyle = BorderStyle.None;
            Font = Theme.Body;
            BackColor = Theme.Surface;
            DoubleBuffered = true;
        }

        public int HotIndex { get { return hotIndex; } }

        /// <summary>Define a altura das linhas (o ListView usa a altura da lista de imagens).</summary>
        public void SetRowHeight(int height)
        {
            var il = new ImageList { ImageSize = new Size(1, height) };
            SmallImageList = il;
        }

        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var b = new SolidBrush(Theme.Surface)) g.FillRectangle(b, e.Bounds);
            using (var p = new Pen(Theme.Border)) g.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            if (e.Bounds.Width <= 0) return;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            flags |= e.Header.TextAlign == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left;
            var r = new Rectangle(e.Bounds.X + Theme.S(12), e.Bounds.Y, e.Bounds.Width - Theme.S(24), e.Bounds.Height);
            bool sorted = e.ColumnIndex == SortColumn;
            TextRenderer.DrawText(g, e.Header.Text.ToUpperInvariant(), Theme.SmallBold, r, sorted ? Theme.Accent : Theme.TextMuted, flags);
            if (sorted)
            {
                Size ts = TextRenderer.MeasureText(e.Header.Text.ToUpperInvariant(), Theme.SmallBold);
                int gx = e.Header.TextAlign == HorizontalAlignment.Right ? r.Right - ts.Width - Theme.S(16) : r.Left + ts.Width + Theme.S(2);
                Theme.DrawGlyph(g, SortAscending ? Glyphs.ChevronUp : Glyphs.ChevronDown, 7f, Theme.Accent, new Rectangle(gx, e.Bounds.Y, Theme.S(14), e.Bounds.Height));
            }
        }

        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            // Cada célula pinta o próprio fundo. Pintar a linha inteira aqui apagaria as colunas que o Windows não for redesenhar
            int right = 0;
            foreach (ColumnHeader h in Columns) right += h.Width;
            if (right < ClientSize.Width) using (var b = new SolidBrush(Theme.Surface)) e.Graphics.FillRectangle(b, right, e.Bounds.Top, ClientSize.Width - right, e.Bounds.Height);
        }

        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            Rectangle cell = CellBounds(e);
            if (cell.Width <= 0) return;
            PaintCell(e.Graphics, cell, e.Item.Selected, e.ItemIndex == hotIndex);
            base.OnDrawSubItem(e);
        }

        /// <summary>Fundo de uma célula: o pedaço que cabe a ela do destaque arredondado da linha, e a divisória.</summary>
        private void PaintCell(Graphics g, Rectangle cell, bool selected, bool hot)
        {
            using (var b = new SolidBrush(Theme.Surface)) g.FillRectangle(b, cell);
            using (var b = new SolidBrush(Theme.RowDivider)) g.FillRectangle(b, cell.Left, cell.Bottom - 1, cell.Width, 1);
            if (!selected && !hot) return;
            GraphicsState state = g.Save();
            g.SetClip(cell, CombineMode.Intersect);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.FillRound(g, new Rectangle(0, cell.Top + 1, ClientSize.Width, cell.Height - 3), Theme.S(6), selected ? Theme.AccentLight : Theme.RowHover);
            if (selected) Theme.FillRound(g, new Rectangle(Theme.S(4), cell.Top + cell.Height / 2 - Theme.S(10), Theme.S(3), Theme.S(19)), Theme.S(2), Theme.Accent);
            g.Restore(state);
        }

        /// <summary>Limites reais de uma célula (no ListView, a coluna 0 recebe a linha inteira).</summary>
        public Rectangle CellBounds(DrawListViewSubItemEventArgs e)
        {
            Rectangle b = e.Bounds;
            if (e.ColumnIndex == 0) b.Width = Columns[0].Width;
            return b;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            UpdateHot(e.Location);
        }

        /// <summary>Recalcula a linha sob o mouse (também depois de rolar ou de trocar os itens, quando o mouse não se mexe).</summary>
        public void RefreshHot()
        {
            if (!IsHandleCreated) return;
            Point p = PointToClient(MousePosition);
            UpdateHot(ClientRectangle.Contains(p) ? p : new Point(-1, -1));
        }

        private void UpdateHot(Point p)
        {
            ListViewItem it = p.X < 0 ? null : GetItemAt(p.X, p.Y);
            int idx = it != null ? it.Index : -1;
            if (idx != hotIndex)
            {
                InvalidateRow(hotIndex);
                hotIndex = idx;
                InvalidateRow(hotIndex);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            InvalidateRow(hotIndex);
            hotIndex = -1;
        }

        public void InvalidateRow(int index)
        {
            if (index < 0 || index >= Items.Count) return;
            Rectangle r = Items[index].Bounds;
            r.Width = ClientSize.Width;
            Invalidate(r);
        }

        /// <summary>Faz a primeira coluna ocupar o espaço livre; se faltar espaço, esconde as colunas menos importantes.</summary>
        public void FillFirstColumn()
        {
            if (Columns.Count == 0 || ClientSize.Width <= 0) return;
            if (baseWidths == null || baseWidths.Length != Columns.Count)
            {
                baseWidths = new int[Columns.Count];
                for (int i = 0; i < Columns.Count; i++) baseWidths[i] = Columns[i].Width;
            }
            var widths = (int[])baseWidths.Clone();
            int others = 0;
            for (int i = 1; i < widths.Length; i++) others += widths[i];
            foreach (int col in HideOrder)
            {
                if (ClientSize.Width - others >= MinFirstColumn) break;
                others -= widths[col];
                widths[col] = 0;
            }
            widths[0] = Math.Max(Theme.S(80), ClientSize.Width - others);
            for (int i = widths.Length - 1; i >= 0; i--)
                if (Columns[i].Width != widths[i]) Columns[i].Width = widths[i];
        }

        /// <summary>Espaço que sobraria embaixo, menor que uma linha, se a lista tivesse a altura dada.</summary>
        public int LeftoverHeight(int height)
        {
            if (!IsHandleCreated || Items.Count == 0) return 0;
            NativeMethods.RECT h;
            IntPtr header = NativeMethods.SendMessage(Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
            if (header == IntPtr.Zero || !NativeMethods.GetWindowRect(header, out h)) return 0;
            int rows = height - (h.Bottom - h.Top), row = Items[0].Bounds.Height;
            return row > 0 && rows > row ? rows % row : 0;
        }

        // ---- rolagem (a barra do Windows fica escondida; quem aparece é a SlimScrollBar)

        private const int SB_VERT = 1, LVM_SCROLL = 0x1014, LVM_GETHEADER = 0x101F, GWL_STYLE = -16;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // As larguras são calculadas: arrastar as divisórias só desmontaria a tabela
            IntPtr header = NativeMethods.SendMessage(Handle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
            if (header != IntPtr.Zero) NativeMethods.SetWindowLong(header, GWL_STYLE, NativeMethods.GetWindowLong(header, GWL_STYLE) | 0x0800 /* HDS_NOSIZING */);
        }

        public ScrollState GetScroll()
        {
            var si = new NativeMethods.SCROLLINFO { fMask = 0x17 };
            si.cbSize = Marshal.SizeOf(typeof(NativeMethods.SCROLLINFO));
            if (!IsHandleCreated || Items.Count == 0 || !NativeMethods.GetScrollInfo(Handle, SB_VERT, ref si)) return new ScrollState();
            return new ScrollState { Total = si.nMax - si.nMin + 1, Page = si.nPage, Pos = si.nPos - si.nMin };
        }

        public void ScrollTo(int pos)
        {
            int delta = pos - GetScroll().Pos;
            if (delta == 0 || Items.Count == 0) return;
            // Com grupos a posição é em pixels; sem grupos, em linhas
            int row = Items[0].Bounds.Height;
            if (!(ShowGroups && Groups.Count > 0)) delta *= row;
            else if (delta > 0 && pos >= GetScroll().Total - GetScroll().Page) delta += row;   // o Windows arredonda: garante chegar ao fim
            NativeMethods.SendMessage(Handle, LVM_SCROLL, IntPtr.Zero, new IntPtr(delta));
            CheckScroll();
        }

        /// <summary>Avisa a barra de rolagem se a posição ou o tamanho da lista mudou.</summary>
        public void CheckScroll()
        {
            ScrollState s = GetScroll();
            if (s.Total == lastScroll.Total && s.Page == lastScroll.Page && s.Pos == lastScroll.Pos) return;
            bool moved = s.Pos != lastScroll.Pos;
            lastScroll = s;
            if (moved) RefreshHot();
            if (ScrollChanged != null) ScrollChanged(this, EventArgs.Empty);
        }

        // ---- cabeçalhos de grupo desenhados com as cores do tema (o Windows usaria azul-escuro, ilegível no tema escuro)

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct NMLVCUSTOMDRAW
        {
            public NMHDR hdr;
            public int dwDrawStage;
            public IntPtr hdc;
            public RECT rc;
            public IntPtr dwItemSpec;
            public int uItemState;
            public IntPtr lItemlParam;
            public int clrText, clrTextBk, iSubItem, dwItemType, clrFace, iIconEffect, iIconPhase, iPartId, iStateId;
            public RECT rcText;
            public int uAlign;
        }

        private static readonly PropertyInfo groupIdProp = typeof(ListViewGroup).GetProperty("ID", BindingFlags.NonPublic | BindingFlags.Instance);

        protected override void WndProc(ref Message m)
        {
            const int WM_PAINT = 0x000F, WM_NCCALCSIZE = 0x0083, WS_SCROLLS = 0x00300000;
            if (m.Msg == WM_NCCALCSIZE)
            {
                int style = NativeMethods.GetWindowLong(Handle, GWL_STYLE);
                if ((style & WS_SCROLLS) != 0) NativeMethods.SetWindowLong(Handle, GWL_STYLE, style & ~WS_SCROLLS);
            }
            if (m.Msg == 0x020A)   // WM_MOUSEWHEEL: sem a barra do Windows a lista ignora a roda do mouse
            {
                ScrollState s = GetScroll();
                int lines = wheel.Lines((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
                if (s.Needed && lines != 0)
                {
                    int step = ShowGroups && Groups.Count > 0 ? Items[0].Bounds.Height : 1;
                    ScrollTo(Math.Max(0, Math.Min(s.Total - s.Page, s.Pos + lines * step)));
                }
                m.Result = IntPtr.Zero;
                return;
            }
            const int OCM_NOTIFY = 0x204E, NM_CUSTOMDRAW = -12, CDDS_PREPAINT = 1, LVCDI_GROUP = 1, CDRF_SKIPDEFAULT = 4;
            if (m.Msg == OCM_NOTIFY && groupIdProp != null)
            {
                var hdr = (NMHDR)Marshal.PtrToStructure(m.LParam, typeof(NMHDR));
                if (hdr.code == NM_CUSTOMDRAW)
                {
                    var cd = (NMLVCUSTOMDRAW)Marshal.PtrToStructure(m.LParam, typeof(NMLVCUSTOMDRAW));
                    if (cd.dwItemType == LVCDI_GROUP && cd.dwDrawStage == CDDS_PREPAINT)
                    {
                        DrawGroupHeader(cd);
                        m.Result = new IntPtr(CDRF_SKIPDEFAULT);
                        return;
                    }
                }
            }
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT)
            {
                if (Theme.IsDark) CoverEmptyArea();
                CheckScroll();
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, ref RECT lParam);

        /// <summary>
        /// Pinta com a cor de fundo tudo o que não é item nem cabeçalho de grupo
        /// (o tema escuro do Windows desenha ali linhas verticais entre as colunas).
        /// </summary>
        private void CoverEmptyArea()
        {
            const int LVM_GETGROUPRECT = 0x1000 + 98, LVGGR_HEADER = 1;
            using (var region = new Region(ClientRectangle))
            {
                foreach (ListViewItem it in Items)
                {
                    Rectangle b = it.Bounds;
                    if (b.Bottom < 0 || b.Top > ClientSize.Height) continue;
                    region.Exclude(new Rectangle(0, b.Top, ClientSize.Width, b.Height));
                }
                if (ShowGroups && groupIdProp != null)
                    foreach (ListViewGroup grp in Groups)
                    {
                        var r = new RECT { Top = LVGGR_HEADER };
                        if (SendMessage(Handle, LVM_GETGROUPRECT, new IntPtr((int)groupIdProp.GetValue(grp, null)), ref r) != IntPtr.Zero)
                            region.Exclude(new Rectangle(0, r.Top, ClientSize.Width, r.Bottom - r.Top));
                    }
                using (Graphics g = Graphics.FromHwnd(Handle))
                using (var b = new SolidBrush(BackColor))
                    g.FillRegion(b, region);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NMHDR
        {
            public IntPtr hwndFrom;
            public IntPtr idFrom;
            public int code;
        }

        private void DrawGroupHeader(NMLVCUSTOMDRAW cd)
        {
            string text = "";
            int id = cd.dwItemSpec.ToInt32();
            foreach (ListViewGroup grp in Groups)
                if ((int)groupIdProp.GetValue(grp, null) == id) { text = grp.Header; break; }
            var r = Rectangle.FromLTRB(cd.rcText.Left, cd.rcText.Top, cd.rcText.Right, cd.rcText.Bottom);
            if (r.Width <= 0 || r.Height <= 0) r = Rectangle.FromLTRB(cd.rc.Left, cd.rc.Top, cd.rc.Right, cd.rc.Bottom);
            r.X = 0;
            r.Width = Math.Max(r.Width, ClientSize.Width);
            using (Graphics g = Graphics.FromHdc(cd.hdc))
            {
                using (var b = new SolidBrush(Theme.Surface)) g.FillRectangle(b, r);
                var tr = new Rectangle(r.X + Theme.S(12), r.Y, r.Width - Theme.S(24), r.Height);
                Size ts = TextRenderer.MeasureText(g, text, Theme.BodyBold, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, text, Theme.BodyBold, tr, Theme.AccentText,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                int lx = tr.X + ts.Width + Theme.S(10);
                if (lx < r.Right - Theme.S(12))
                    using (var p = new Pen(Theme.Border)) g.DrawLine(p, lx, r.Y + r.Height / 2, r.Right - Theme.S(12), r.Y + r.Height / 2);
            }
        }
    }

    /// <summary>Texto de uma linha só, centralizado na altura e cortado com reticências (no meio, se for um caminho).</summary>
    internal class LineLabel : Control
    {
        private bool pathEllipsis;

        public LineLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        public bool PathEllipsis { get { return pathEllipsis; } set { pathEllipsis = value; Invalidate(); } }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            string text = pathEllipsis ? Theme.MiddleEllipsis(e.Graphics, Text, Font, Width) : Text;
            TextRenderer.DrawText(e.Graphics, text, Font, ClientRectangle, ForeColor, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }
}
