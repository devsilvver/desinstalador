using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DesinstaladorCompleto
{
    /// <summary>Posição de rolagem de um controle, na unidade que ele usar (linhas ou pixels).</summary>
    internal struct ScrollState
    {
        public int Total, Page, Pos;
        public bool Needed { get { return Page > 0 && Total > Page; } }
    }

    /// <summary>Converte o giro da roda do mouse (ou os passos miúdos de um touchpad) em linhas.</summary>
    internal class WheelCounter
    {
        private int rest;

        public int Lines(int delta)
        {
            rest += delta * Math.Max(1, SystemInformation.MouseWheelScrollLines);
            int lines = rest / 120;
            rest -= lines * 120;
            return -lines;
        }
    }

    /// <summary>Controle que esconde a barra de rolagem do Windows e é rolado por uma <see cref="SlimScrollBar"/>.</summary>
    internal interface IScrollTarget
    {
        ScrollState GetScroll();
        void ScrollTo(int pos);
        event EventHandler ScrollChanged;
    }

    /// <summary>
    /// Barra de rolagem fina desenhada com as cores do tema. A nativa não serve: com programas que deixam as janelas
    /// translúcidas (ex.: Windhawk), o fundo dela aparece como uma faixa preta.
    /// </summary>
    internal class SlimScrollBar : Control
    {
        private readonly IScrollTarget target;
        private ScrollState state;
        private bool hover, dragging;
        private int dragOffset;

        public SlimScrollBar(IScrollTarget target)
        {
            this.target = target;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Width = Theme.S(12);
            Dock = DockStyle.Right;
            TabStop = false;
            Visible = false;
            BackColor = Theme.Surface;
            target.ScrollChanged += (s, e) => Sync();
        }

        private void Sync()
        {
            ScrollState n = target.GetScroll();
            bool changed = n.Total != state.Total || n.Page != state.Page || n.Pos != state.Pos;
            state = n;
            if (Visible != n.Needed) Visible = n.Needed;
            if (changed) Invalidate();
        }

        private Rectangle Thumb()
        {
            int pad = Theme.S(3), track = Height - pad * 2;
            int h = Math.Min(track, Math.Max(Theme.S(32), (int)((long)track * state.Page / Math.Max(1, state.Total))));
            int max = Math.Max(1, state.Total - state.Page);
            int y = pad + (int)((long)(track - h) * Math.Min(state.Pos, max) / max);
            int w = hover || dragging ? Theme.S(8) : Theme.S(6);
            return new Rectangle((Width - w) / 2, y, w, h);
        }

        private void MoveThumb(int top)
        {
            int pad = Theme.S(3), free = Height - pad * 2 - Thumb().Height;
            if (free <= 0) return;
            int max = state.Total - state.Page;
            target.ScrollTo(Math.Max(0, Math.Min(max, (int)Math.Round((top - pad) * (double)max / free))));
            Sync();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !state.Needed) return;
            Rectangle t = Thumb();
            if (e.Y >= t.Top && e.Y < t.Bottom)
            {
                dragging = true;
                dragOffset = e.Y - t.Top;
                Invalidate();
            }
            else
            {
                int page = Math.Max(1, state.Page - 1);
                target.ScrollTo(Math.Max(0, Math.Min(state.Total - state.Page, state.Pos + (e.Y < t.Top ? -page : page))));
                Sync();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) MoveThumb(e.Y - dragOffset); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            if (!state.Needed) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle t = Thumb();
            Theme.FillRound(e.Graphics, t, t.Width / 2, hover || dragging ? Theme.TextSubtle : Theme.BorderStrong);
        }
    }

    /// <summary>Caixa de texto de várias linhas, somente leitura, sem a barra de rolagem do Windows.</summary>
    internal class LogBox : TextBox, IScrollTarget
    {
        private const int EM_LINESCROLL = 0xB6, EM_GETLINECOUNT = 0xBA, EM_GETFIRSTVISIBLELINE = 0xCE;
        private readonly WheelCounter wheel = new WheelCounter();
        private ScrollState last;

        public event EventHandler ScrollChanged;

        public LogBox()
        {
            Multiline = true;
            ReadOnly = true;
            WordWrap = false;
            BorderStyle = BorderStyle.None;
            ScrollBars = ScrollBars.None;
        }

        private int LineHeight { get { return Math.Max(1, TextRenderer.MeasureText("Ág", Font).Height); } }

        private int Send(int msg, int w, int l) { return NativeMethods.SendMessage(Handle, msg, new IntPtr(w), new IntPtr(l)).ToInt32(); }

        public ScrollState GetScroll()
        {
            if (!IsHandleCreated) return new ScrollState();
            return new ScrollState { Total = Send(EM_GETLINECOUNT, 0, 0), Page = Math.Max(1, ClientSize.Height / LineHeight), Pos = Send(EM_GETFIRSTVISIBLELINE, 0, 0) };
        }

        public void ScrollTo(int pos) { Send(EM_LINESCROLL, 0, pos - Send(EM_GETFIRSTVISIBLELINE, 0, 0)); Check(); }

        public void ScrollToEnd()
        {
            SelectionStart = TextLength;
            SelectionLength = 0;
            ScrollToCaret();
            Check();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            // Sem WS_VSCROLL o Windows ignora a roda do mouse
            ScrollState s = GetScroll();
            ScrollTo(Math.Max(0, Math.Min(Math.Max(0, s.Total - s.Page), s.Pos + wheel.Lines(e.Delta))));
            var h = e as HandledMouseEventArgs;
            if (h != null) h.Handled = true;
        }

        private void Check()
        {
            ScrollState s = GetScroll();
            if (s.Total == last.Total && s.Page == last.Page && s.Pos == last.Pos) return;
            last = s;
            if (ScrollChanged != null) ScrollChanged(this, EventArgs.Empty);
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Check(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Check(); }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x000F) Check();   // WM_PAINT: toda rolagem termina aqui
        }
    }
}
