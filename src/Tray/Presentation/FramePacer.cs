using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Winfy.Tray.Presentation
{
    /// <summary>
    /// Avisa quando a tela está pronta para o próximo quadro. Quem espera são outras linhas de execução: a das janelas
    /// fica livre para receber cliques. Pedidos repetidos antes do quadro contam como um só.
    /// </summary>
    sealed class FramePacer : NativeWindow, IDisposable
    {
        const int Message = 0x8000 + 79,
            Limit = 34; // com o monitor em descanso o Windows pode não entregar quadros: a animação segue mesmo assim
        readonly AutoResetEvent wake = new AutoResetEvent(false),
            flush = new AutoResetEvent(false),
            ready = new AutoResetEvent(false);
        readonly Action frame;
        readonly IntPtr window;
        int asked;
        volatile bool closed,
            waiting;

        public FramePacer(Action frame)
        {
            this.frame = frame;
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
            window = Handle;
            Start(Loop, "quadros");
            Start(Screen, "tela");
        }

        static void Start(ThreadStart work, string name)
        {
            new Thread(work, 256 * 1024)
            {
                IsBackground = true,
                Name = name,
                Priority = ThreadPriority.AboveNormal,
            }.Start();
        }

        public void Ask()
        {
            if (!closed && Interlocked.Exchange(ref asked, 1) == 0)
                wake.Set();
        }

        void Loop()
        {
            while (true)
            {
                wake.WaitOne();
                if (closed)
                    return;
                if (!waiting)
                {
                    ready.Reset();
                    waiting = true;
                    flush.Set();
                }
                ready.WaitOne(Limit);
                while (!closed && !PostMessage(window, Message, IntPtr.Zero, IntPtr.Zero))
                    Thread.Sleep(Limit); // um aviso perdido pararia todos os quadros seguintes
            }
        }

        void Screen()
        {
            while (true)
            {
                flush.WaitOne();
                if (closed)
                    return;
                if (DwmFlush() != 0)
                    Thread.Sleep(15); // sem composição, por exemplo com a tela bloqueada
                waiting = false;
                ready.Set();
            }
        }

        protected override void WndProc(ref System.Windows.Forms.Message m)
        {
            if (m.Msg != Message)
            {
                base.WndProc(ref m);
                return;
            }
            asked = 0; // antes de desenhar: o próprio quadro pode pedir o seguinte
            if (!closed)
                frame();
        }

        public void Dispose()
        {
            if (closed)
                return;
            closed = true;
            wake.Set();
            flush.Set();
            DestroyHandle();
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmFlush();

        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr window, int message, IntPtr a, IntPtr b);
    }
}
