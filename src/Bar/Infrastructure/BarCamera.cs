using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using Winfy.Bar.Domain;
using Winfy.Tray.Infrastructure;

namespace Winfy.Bar.Infrastructure
{
    /// <summary>
    /// Copia o desenho da barra de tarefas com as cores cheias, mesmo quando ela está transparente ou coberta. Trabalha em
    /// outra linha de execução: se o Explorer demorar, a tela não espera. Parada, olha uma vez por segundo; com o ponteiro por perto,
    /// confere aos poucos; só acelera quando algo na barra muda de fato.
    /// </summary>
    sealed class BarCamera : IDisposable
    {
        const int Idle = 1000,
            Watch = 80,
            Live = 33;
        readonly IntPtr bar;
        readonly Action ready;
        readonly Action<Exception> failed;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly object gate = new object();
        int[] shot,
            work,
            icons;
        int[] behind;
        Rectangle behindArea,
            want,
            sample;
        Size size;
        IntPtr owner;
        int liveUntil,
            watchUntil;
        bool fresh,
            freshBehind;
        volatile bool closed;
        IntPtr memory,
            bitmap,
            before,
            bits;

        /// <param name="ready">Chamado fora da tela quando há imagem nova.</param>
        public BarCamera(IntPtr bar, Action ready, Action<Exception> failed)
        {
            this.bar = bar;
            this.ready = ready;
            this.failed = failed;
            liveUntil = Environment.TickCount;
            var t = new Thread(Loop) { IsBackground = true, Name = "barra" };
            t.Start();
        }

        /// <summary>Área com ícones, em coordenadas da barra, e por quanto tempo olhar em ritmo rápido.</summary>
        public void Aim(Rectangle area, int liveFor)
        {
            bool hurry = false;
            lock (gate)
            {
                if (area != want)
                {
                    want = area;
                    hurry = true;
                }
                int until = Environment.TickCount + liveFor;
                if (liveFor > 0 && until - liveUntil > 0)
                {
                    hurry |= liveUntil - Environment.TickCount <= 0;
                    liveUntil = until;
                }
            }
            if (hurry)
                wake.Set();
        }

        /// <summary>Algo pode mudar em breve. "now" pede um olhar imediato, como ao passar para outro botão.</summary>
        public void Expect(int watchFor, bool now)
        {
            lock (gate)
                watchUntil = Environment.TickCount + watchFor;
            if (now)
                wake.Set();
        }

        /// <summary>Pede a leitura do fundo atrás da barra, sem ela e sem a janela "own".</summary>
        public void Sample(Rectangle screenArea, IntPtr own)
        {
            lock (gate)
            {
                sample = screenArea;
                owner = own;
            }
            wake.Set();
        }

        /// <summary>Ícones recortados, do tamanho da barra. Falso se não há novidade.</summary>
        public bool Take(ref int[] into, out Size barSize)
        {
            lock (gate)
            {
                barSize = size;
                if (!fresh || icons == null)
                    return false;
                if (into == null || into.Length != icons.Length)
                    into = new int[icons.Length];
                Buffer.BlockCopy(icons, 0, into, 0, icons.Length * 4);
                fresh = false;
                return true;
            }
        }

        public int[] TakeBehind(out Rectangle area)
        {
            lock (gate)
            {
                area = behindArea;
                if (!freshBehind)
                    return null;
                freshBehind = false;
                return behind;
            }
        }

        void Loop()
        {
            int errors = 0;
            try
            {
                while (!closed)
                {
                    int wait;
                    lock (gate)
                    {
                        int now = Environment.TickCount;
                        wait =
                            liveUntil - now > 0 ? Live
                            : watchUntil - now > 0 ? Watch
                            : Idle;
                    }
                    wake.WaitOne(wait);
                    if (closed)
                        break;
                    try
                    {
                        Read();
                        Shoot();
                        errors = 0;
                    }
                    catch (Exception ex)
                    {
                        if (++errors == 1)
                            failed(ex);
                        if (errors > 20)
                            return;
                        Thread.Sleep(500);
                    }
                }
            }
            finally
            {
                Release();
            }
        }

        void Read()
        {
            Rectangle area;
            IntPtr own;
            lock (gate)
            {
                area = sample;
                own = owner;
                sample = Rectangle.Empty;
            }
            if (area.IsEmpty)
                return;
            int[] pixels;
            using (new BarVeil(bar))
                pixels = ScreenSampler.Read(area, own);
            if (pixels == null)
                return;
            lock (gate)
            {
                behind = pixels;
                behindArea = area;
                freshBehind = true;
            }
            ready();
        }

        void Shoot()
        {
            Rectangle area;
            lock (gate)
                area = want;
            Rect r;
            if (area.IsEmpty || !GetWindowRect(bar, out r))
                return;
            var now = new Size(r.Right - r.Left, r.Bottom - r.Top);
            if (now.Width <= 0 || now.Height <= 0)
                return;
            if (now != size || shot == null)
            {
                Release();
                Prepare(now);
            }
            area.Intersect(new Rectangle(Point.Empty, now));
            if (area.IsEmpty || !PrintWindow(bar, memory, 2))
                return;
            GdiFlush();
            Marshal.Copy(bits, shot, 0, shot.Length);
            if (Blank(area) || !IconMatte.Cut(shot, now.Width, area, work))
                return;
            lock (gate)
            {
                Buffer.BlockCopy(work, 0, icons, 0, work.Length * 4);
                fresh = true;
                int until = Environment.TickCount + 400;
                if (until - liveUntil > 0)
                    liveUntil = until; // algo se mexe na barra: acompanha
            }
            ready();
        }

        // Com a tela bloqueada o Windows devolve a imagem toda preta: vale a anterior.
        bool Blank(Rectangle a)
        {
            int y = a.Top + a.Height / 2;
            for (int x = a.Left; x < a.Right; x += 3)
                if ((shot[y * size.Width + x] & 0xFFFFFF) != 0)
                    return false;
            return true;
        }

        void Prepare(Size now)
        {
            var info = new BitmapInfo
            {
                Size = 40,
                Width = now.Width,
                Height = -now.Height,
                Planes = 1,
                Bits = 32,
            };
            IntPtr screen = GetDC(IntPtr.Zero);
            memory = CreateCompatibleDC(screen);
            bitmap = CreateDIBSection(screen, ref info, 0, out bits, IntPtr.Zero, 0);
            ReleaseDC(IntPtr.Zero, screen);
            if (bitmap == IntPtr.Zero)
                throw new OutOfMemoryException("Sem memória para a imagem da barra.");
            before = SelectObject(memory, bitmap);
            shot = new int[now.Width * now.Height];
            work = new int[shot.Length];
            lock (gate)
            {
                icons = new int[shot.Length];
                size = now;
            }
        }

        void Release()
        {
            if (memory == IntPtr.Zero)
                return;
            SelectObject(memory, before);
            DeleteObject(bitmap);
            DeleteDC(memory);
            memory = IntPtr.Zero;
        }

        public void Dispose()
        {
            closed = true;
            wake.Set();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Rect
        {
            public int Left,
                Top,
                Right,
                Bottom;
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

        [DllImport("user32.dll")]
        static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Rect rect);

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
