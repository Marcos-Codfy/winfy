using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Winfy.Tray.Presentation
{
    /// <summary>Janela com transparência por ponto. Desenha direto numa imagem só, reaproveitada a cada quadro.</summary>
    abstract class LayeredWindow : NativeWindow, IDisposable
    {
        readonly bool takesFocus;
        IntPtr memory,
            bitmap,
            before;
        bool tracking;
        int wheel;
        protected IntPtr Bits { get; private set; }
        protected Bitmap Surface { get; private set; }
        public Rectangle Bounds { get; private set; }
        public bool Visible { get; private set; }

        /// <param name="through">Só desenho: os cliques passam para o que está embaixo.</param>
        /// <param name="owner">Fica sempre logo acima desta janela.</param>
        protected LayeredWindow(string title, bool takesFocus, bool through = false, IntPtr owner = default(IntPtr))
        {
            this.takesFocus = takesFocus;
            CreateHandle(
                new CreateParams
                {
                    Caption = title,
                    Style = unchecked((int)0x80000000),
                    ExStyle = 0x80000 | 0x80 | 0x8 | (takesFocus ? 0 : 0x8000000) | (through ? 0x20 : 0),
                    Parent = owner,
                }
            );
        }

        protected virtual void OnMove(Point at) { }

        protected virtual void OnLeave() { }

        protected virtual void OnDown(Point at) { }

        protected virtual void OnUp(Point at) { }

        protected virtual void OnMenu(Point at) { } // botão direito

        protected virtual void OnWheel(Point at, int steps) { }

        protected virtual void OnChar(char c) { }

        protected virtual bool OnKey(Keys key, bool shift)
        {
            return false;
        }

        protected virtual void OnDeactivate() { }

        protected virtual bool Hot
        {
            get { return false; }
        } // há algo clicável sob o ponteiro

        protected void SetBounds(Rectangle bounds)
        {
            if (bounds.Size != Bounds.Size || Surface == null)
            {
                Release();
                var info = new BitmapInfo
                {
                    Size = 40,
                    Width = bounds.Width,
                    Height = -bounds.Height,
                    Planes = 1,
                    Bits = 32,
                };
                IntPtr screen = GetDC(IntPtr.Zero),
                    bits;
                memory = CreateCompatibleDC(screen);
                bitmap = CreateDIBSection(screen, ref info, 0, out bits, IntPtr.Zero, 0);
                ReleaseDC(IntPtr.Zero, screen);
                if (bitmap == IntPtr.Zero)
                    throw new OutOfMemoryException("Sem memória para a imagem da bandeja.");
                before = SelectObject(memory, bitmap);
                Bits = bits;
                Surface = new Bitmap(bounds.Width, bounds.Height, bounds.Width * 4, PixelFormat.Format32bppPArgb, bits);
            }
            Bounds = bounds;
        }

        /// <summary>Mostra na tela o que foi desenhado.</summary>
        protected void Push(byte alpha)
        {
            GdiFlush();
            Point at = Bounds.Location,
                from = Point.Empty;
            Size size = Bounds.Size;
            var blend = new Blend { Alpha = alpha, Format = 1 };
            UpdateLayeredWindow(Handle, IntPtr.Zero, ref at, ref size, memory, ref from, 0, ref blend, 2);
        }

        public void Show()
        {
            if (Visible)
                return;
            Visible = true;
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040);
            if (takesFocus)
                SetForegroundWindow(Handle);
        }

        protected bool InFront
        {
            get { return GetForegroundWindow() == Handle; }
        }

        protected void Focus()
        {
            SetForegroundWindow(Handle);
        }

        public void Hide()
        {
            if (!Visible)
                return;
            Visible = false;
            ShowWindow(Handle, 0);
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x20:
                    SetCursor(LoadCursor(IntPtr.Zero, Hot ? 32649 : 32512));
                    m.Result = new IntPtr(1);
                    return;
                case 0x21:
                    m.Result = new IntPtr(takesFocus ? 1 : 3);
                    return; // a ilha não tira o foco de quem está digitando
                case 0x200:
                    if (!tracking)
                    {
                        var t = new Track
                        {
                            Size = 24,
                            Flags = 2,
                            Window = Handle,
                        };
                        tracking = TrackMouseEvent(ref t);
                    }
                    OnMove(At(m.LParam));
                    return;
                case 0x2A3:
                    tracking = false;
                    OnLeave();
                    return;
                case 0x201:
                case 0x203:
                    SetCapture(Handle);
                    OnDown(At(m.LParam));
                    return;
                case 0x202:
                    ReleaseCapture();
                    OnUp(At(m.LParam));
                    return;
                case 0x204:
                    return;
                case 0x205:
                    OnMenu(At(m.LParam));
                    return;
                case 0x20A:
                {
                    var p = At(m.LParam);
                    wheel += (short)(m.WParam.ToInt64() >> 16);
                    int steps = wheel / 120;
                    wheel -= steps * 120;
                    if (steps != 0)
                        OnWheel(new Point(p.X - Bounds.X, p.Y - Bounds.Y), steps);
                    return;
                } // o touchpad manda pedaços de passo
                case 0x87:
                    m.Result = new IntPtr(4);
                    return; // Esc, Tab e setas chegam aqui em vez de serem tratados como os de uma caixa de diálogo
                case 0x111:
                    if (((int)m.WParam.ToInt64() & 0xFFFF) == 2 && OnKey(Keys.Escape, false))
                        return;
                    break;
                case 0x100:
                    if (OnKey((Keys)m.WParam.ToInt32(), Control.ModifierKeys == Keys.Shift))
                        return;
                    break;
                case 0x102:
                    OnChar((char)m.WParam.ToInt32());
                    return;
                case 0x6:
                    if ((m.WParam.ToInt64() & 0xFFFF) == 0)
                        OnDeactivate();
                    break;
            }
            base.WndProc(ref m);
        }

        static Point At(IntPtr packed)
        {
            long v = packed.ToInt64();
            return new Point((short)v, (short)(v >> 16));
        }

        void Release()
        {
            if (Surface != null)
                Surface.Dispose();
            Surface = null;
            if (memory == IntPtr.Zero)
                return;
            SelectObject(memory, before);
            DeleteObject(bitmap);
            DeleteDC(memory);
            memory = IntPtr.Zero;
        }

        public virtual void Dispose()
        {
            Release();
            DestroyHandle();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo
        {
            public int Size,
                Width,
                Height;
            public short Planes,
                Bits;
            public int Compression,
                ImageSize,
                X,
                Y,
                Used,
                Important,
                Color;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Blend
        {
            public byte Op,
                Flags,
                Alpha,
                Format;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Track
        {
            public int Size,
                Flags;
            public IntPtr Window;
            public int Time;
        }

        [DllImport("user32.dll")]
        static extern bool TrackMouseEvent(ref Track track);

        [DllImport("user32.dll")]
        static extern IntPtr SetCapture(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        static extern IntPtr LoadCursor(IntPtr module, int id);

        [DllImport("user32.dll")]
        static extern IntPtr SetCursor(IntPtr cursor);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);

        [DllImport("user32.dll")]
        static extern bool UpdateLayeredWindow(
            IntPtr window,
            IntPtr screen,
            ref Point at,
            ref Size size,
            IntPtr source,
            ref Point from,
            uint key,
            ref Blend blend,
            uint flags
        );

        [DllImport("user32.dll")]
        static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        static extern int ReleaseDC(IntPtr window, IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr dc, IntPtr item);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr item);

        [DllImport("gdi32.dll")]
        static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern bool GdiFlush();
    }
}
