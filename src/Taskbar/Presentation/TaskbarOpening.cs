using System;
using System.Runtime.InteropServices;
using Winfy.Startup.Infrastructure;

namespace Winfy.Taskbar.Presentation
{
    /// <summary>
    /// Acompanha a montagem da barra ao ligar o computador: segura a barra original invisível até as ilhas ficarem prontas,
    /// com prazo máximo, e anota quanto cada parte demorou.
    /// </summary>
    sealed class TaskbarOpening : IDisposable
    {
        const int Limit = 10000;
        readonly Curtain curtain;
        readonly StartClock clock;
        int seenAt;

        /// <summary>A barra ainda está sendo montada.</summary>
        public bool Building { get; private set; }
        public bool Hidden
        {
            get { return curtain.Down; }
        }

        public TaskbarOpening(string dataDir, Func<byte> normalAlpha)
        {
            Building = true;
            clock = new StartClock(dataDir);
            curtain = new Curtain(normalAlpha);
        }

        /// <summary>Falso enquanto o Windows ainda não abriu a barra: nada para montar.</summary>
        public bool Arrived(int now)
        {
            if (seenAt == 0)
            {
                var bar = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
                if (bar == IntPtr.Zero || !IsWindowVisible(bar))
                    return false;
                seenAt = now == 0 ? 1 : now;
                clock.Mark("barra do Windows na tela");
                if (Curtain.IsNew(bar))
                {
                    curtain.Hold();
                    clock.Mark("cortina fechada");
                }
            }
            else if (curtain.Down)
                curtain.Hold();
            return true;
        }

        /// <summary>Confere o que já está na tela. Com tudo pronto, ou no fim do prazo, a barra do Windows pode aparecer por baixo.</summary>
        public void Check(bool islands, bool apps, bool tray, int now)
        {
            if (islands)
                clock.Mark("ilhas no lugar");
            if (islands && apps)
                clock.Mark("vidro dos aplicativos pronto");
            if (islands && tray)
                clock.Mark("bandeja pronta");
            bool done = islands && apps && tray;
            if (done && curtain.Down)
            {
                curtain.Lift();
                clock.Mark("cortina aberta");
            }
            if (!done && now - seenAt <= Limit)
                return;
            Building = false;
            curtain.Lift();
            clock.Mark(done ? "tudo pronto" : "prazo esgotado");
            clock.Save();
        }

        /// <summary>Uma vez por segundo: garante que a barra não ficou invisível.</summary>
        public void Second()
        {
            curtain.Check();
        }

        public void Dispose()
        {
            curtain.Dispose();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);
    }
}
