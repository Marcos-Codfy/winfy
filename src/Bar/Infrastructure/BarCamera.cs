using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using Winfy.Bar.Application;
using Winfy.Desktop.Application;

namespace Winfy.Bar.Infrastructure
{
    /// <summary>
    /// Copia o desenho da barra de tarefas com as cores cheias, mesmo quando ela está transparente ou coberta. Trabalha em
    /// outra linha de execução: se o Explorer demorar, a tela não espera. Parada, olha uma vez por segundo; com o ponteiro por perto,
    /// confere aos poucos; só acelera quando algo na barra muda de fato.
    /// </summary>
    sealed class BarCamera : IBarCamera
    {
        const int Idle = 1000,
            Watch = 80,
            Live = 33;
        readonly IntPtr bar;
        readonly BarShot shot;
        readonly IScreenReader reader;
        readonly Action ready;
        readonly Action<Exception> failed;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly object gate = new object();
        int[] icons,
            behind;
        Rectangle[] want = new Rectangle[0];
        Rectangle behindArea,
            sample;
        Size size;
        IntPtr owner;
        int liveUntil,
            watchUntil;
        bool fresh,
            freshBehind;
        volatile bool closed;

        /// <param name="ready">Chamado fora da tela quando há imagem nova.</param>
        public BarCamera(IntPtr bar, IScreenReader reader, Action ready, Action<Exception> failed)
        {
            this.bar = bar;
            shot = new BarShot(bar);
            this.reader = reader;
            this.ready = ready;
            this.failed = failed;
            liveUntil = Environment.TickCount;
            var t = new Thread(Loop) { IsBackground = true, Name = "barra" };
            t.Start();
        }

        public void Aim(Rectangle[] areas, int liveFor)
        {
            bool hurry = false;
            lock (gate)
            {
                if (!areas.SequenceEqual(want))
                {
                    want = areas;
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

        public void Expect(int watchFor, bool now)
        {
            lock (gate)
                watchUntil = Environment.TickCount + watchFor;
            if (now)
                wake.Set();
        }

        public void Sample(Rectangle screenArea, IntPtr own)
        {
            lock (gate)
            {
                sample = screenArea;
                owner = own;
            }
            wake.Set();
        }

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
                shot.Dispose();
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
                pixels = reader.Read(area, own);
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
            Rectangle[] areas;
            lock (gate)
                areas = want;
            Size now;
            var work = shot.Take(areas, out now);
            if (work == null)
                return;
            lock (gate)
            {
                if (icons == null || icons.Length != work.Length)
                    icons = new int[work.Length];
                Buffer.BlockCopy(work, 0, icons, 0, work.Length * 4);
                size = now;
                fresh = true;
                int until = Environment.TickCount + 400;
                if (until - liveUntil > 0)
                    liveUntil = until; // algo se mexe na barra: acompanha
            }
            ready();
        }

        public void Dispose()
        {
            closed = true;
            wake.Set();
        }
    }
}
