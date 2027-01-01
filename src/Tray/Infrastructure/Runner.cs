using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Uma linha de execução para os aparelhos e uma janela invisível que devolve o resultado à tela.</summary>
    sealed class Runner : NativeWindow, IRunner, IDisposable
    {
        const int Message = 0x8000 + 77;
        readonly List<KeyValuePair<string, Action>> waiting = new List<KeyValuePair<string, Action>>();
        readonly Queue<Action> done = new Queue<Action>();
        readonly Action<Exception> failed;
        readonly IntPtr window;
        volatile bool closed;

        /// <param name="name">Nome da linha de execução, para achá-la em uma medição.</param>
        public Runner(Action<Exception> onError, string name)
        {
            failed = onError;
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
            window = Handle;
            var t = new Thread(Loop) { IsBackground = true, Name = name };
            t.SetApartmentState(ApartmentState.MTA);
            t.Priority = ThreadPriority.AboveNormal; // passa quase todo o tempo parada; com o computador cheio, o clique não pode esperar
            t.Start();
        }

        public int Now
        {
            get { return Environment.TickCount; }
        }

        public void Work(string key, Action work)
        {
            lock (waiting)
            {
                waiting.RemoveAll(w => w.Key == key); // o novo vai para o fim: a ordem dos pedidos importa
                waiting.Add(new KeyValuePair<string, Action>(key, work));
                Monitor.Pulse(waiting);
            }
        }

        public void Screen(Action work)
        {
            lock (done)
                done.Enqueue(work);
            PostMessage(window, Message, IntPtr.Zero, IntPtr.Zero);
        }

        void Loop()
        {
            while (true)
            {
                Action work;
                lock (waiting)
                {
                    while (waiting.Count == 0 && !closed)
                        Monitor.Wait(waiting);
                    if (closed)
                        return;
                    work = waiting[0].Value;
                    waiting.RemoveAt(0);
                }
                try
                {
                    work();
                }
                catch (Exception ex)
                {
                    failed(ex);
                } // um aparelho com problema não derruba a barra
            }
        }

        protected override void WndProc(ref System.Windows.Forms.Message m)
        {
            if (m.Msg != Message)
            {
                base.WndProc(ref m);
                return;
            }
            Action work = null;
            lock (done)
                if (done.Count > 0)
                    work = done.Dequeue();
            if (work != null && !closed)
                work();
        }

        public void Dispose()
        {
            closed = true;
            lock (waiting)
                Monitor.PulseAll(waiting);
            DestroyHandle();
        }

        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr window, int message, IntPtr a, IntPtr b);
    }
}
