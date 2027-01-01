using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Automation;

namespace Winfy.Taskbar.Infrastructure
{
    /// <summary>
    /// Mede onde estão os botões e a bandeja em cada barra de tarefas, pela interface de acessibilidade do Windows.
    /// Roda em outra linha de execução: se o Explorer demorar a responder, o desenho não espera.
    /// </summary>
    sealed class TaskbarParts
    {
        readonly Dictionary<IntPtr, Rectangle[]> found = new Dictionary<IntPtr, Rectangle[]>();
        readonly Dictionary<IntPtr, int> times = new Dictionary<IntPtr, int>();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        volatile bool on;
        readonly int born = Environment.TickCount;
        int closeUntil;

        // Medir custa caro ao Explorer. Ao abrir, mede sem descanso até achar os botões; depois de uma mudança, acompanha de
        // perto por alguns segundos; no resto do tempo só confere de vez em quando, porque o Windows avisa quando algo muda.
        int Pause
        {
            get
            {
                int age = Environment.TickCount - born;
                bool none;
                lock (found)
                    none = found.Count == 0;
                return none && age < 60000 ? 60
                    : age < 6000 ? 400
                    : Volatile.Read(ref closeUntil) - Environment.TickCount > 0 ? 900
                    : 6000;
            }
        }

        public TaskbarParts()
        {
            var t = new Thread(Loop) { IsBackground = true };
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }

        public bool On
        {
            get { return on; }
            set
            {
                if (on == value)
                    return;
                on = value;
                wake.Set();
            }
        }

        /// <summary>Mede agora, sem esperar o próximo ciclo.</summary>
        public void Hurry()
        {
            Volatile.Write(ref closeUntil, Environment.TickCount + 2500);
            wake.Set();
        }

        /// <summary>Partes em coordenadas da tela, ou nulo se ainda não foram medidas.</summary>
        public Rectangle[] Of(IntPtr bar, out int time)
        {
            Rectangle[] r;
            lock (found)
            {
                times.TryGetValue(bar, out time);
                return found.TryGetValue(bar, out r) ? r : null;
            }
        }

        void Loop()
        {
            var cache = new CacheRequest { TreeScope = TreeScope.Element, AutomationElementMode = AutomationElementMode.None };
            cache.Add(AutomationElement.BoundingRectangleProperty);
            cache.Add(AutomationElement.ClassNameProperty);
            cache.Add(AutomationElement.AutomationIdProperty);
            while (true)
            {
                wake.WaitOne(on ? Pause : Timeout.Infinite);
                if (!on)
                {
                    lock (found)
                        found.Clear();
                    continue;
                }
                foreach (IntPtr bar in TaskbarGlass.Bars().ToArray())
                    try
                    {
                        int time = Environment.TickCount;
                        var parts = Measure(bar, cache);
                        if (parts != null)
                            lock (found)
                            {
                                found[bar] = parts;
                                times[bar] = time;
                            }
                    }
                    catch (ElementNotAvailableException) { } // a barra mudou no meio da leitura: vale a medida anterior
                    catch (System.Runtime.InteropServices.COMException) { }
                    catch (TimeoutException) { }
                    catch (InvalidOperationException) { }
            }
        }

        static Rectangle[] Measure(IntPtr bar, CacheRequest cache)
        {
            var root = AutomationElement.FromHandle(bar);
            var full = root.Current.BoundingRectangle;
            var buttons = new List<Rectangle>();
            Rectangle tray = Rectangle.Empty;
            AutomationElementCollection all;
            using (cache.Activate())
                all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
            bool inside = false;
            foreach (AutomationElement e in all)
            {
                if (e.Cached.AutomationId == "TaskbarFrame")
                {
                    inside = true;
                    continue;
                } // antes dele só há janelas de apoio
                var b = e.Cached.BoundingRectangle;
                if (!inside || b.IsEmpty || b.Width < 4 || b.Height < 4 || b.Width > full.Width / 2 || !b.IntersectsWith(full))
                    continue;
                var r = Rectangle.FromLTRB((int)b.Left, (int)b.Top, (int)b.Right, (int)b.Bottom);
                string cls = e.Cached.ClassName;
                if (cls.StartsWith("SystemTray."))
                    tray = tray.IsEmpty ? r : Rectangle.Union(tray, r);
                else if (cls == "ToggleButton" || cls.StartsWith("Taskbar."))
                    buttons.Add(r);
            }
            if (buttons.Count == 0)
                return null; // com o menu Iniciar ou outro painel aberto o Windows não informa os botões
            return Group(buttons, tray, (int)(full.Height / 2)).ToArray();
        }

        /// <summary>Junta os botões vizinhos em um bloco. A bandeja é sempre um bloco separado.</summary>
        static IEnumerable<Rectangle> Group(List<Rectangle> buttons, Rectangle tray, int gap)
        {
            Rectangle now = Rectangle.Empty;
            foreach (var b in buttons.OrderBy(b => b.Left))
            {
                if (now.IsEmpty)
                    now = b;
                else if (b.Left - now.Right <= gap)
                    now = Rectangle.Union(now, b);
                else
                {
                    yield return now;
                    now = b;
                }
            }
            yield return now;
            if (!tray.IsEmpty)
                yield return tray;
        }
    }
}
