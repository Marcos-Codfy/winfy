using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>
    /// Os ícones só existem enquanto a lista do Windows está aberta. Ela é aberta transparente, lida
    /// e se fecha sozinha quando o painel do Winfy recebe o foco de volta.
    /// </summary>
    sealed class WindowsHiddenIcons : IHiddenIcons, IDisposable
    {
        const string Id = "NotifyItemIcon",
            ArrowClass = "SystemTray.NormalButton";
        readonly OverflowWindow list = new OverflowWindow();
        bool warm;
        int menuSince,
            closing;

        public HiddenIcon[] Read()
        {
            if (!Open())
                return null;
            try
            {
                var items = Items();
                var seen = new Dictionary<string, int>();
                var icons = new List<HiddenIcon>();
                if (items.Count == 0)
                    return icons.ToArray();
                Rectangle area;
                var shot = list.Picture(out area);
                if (shot == null)
                    return null;
                for (int i = 0; i < items.Count; i++)
                {
                    var box = Picture(items[i]);
                    string name = (items[i].Current.Name ?? "").Trim();
                    int twin;
                    seen.TryGetValue(name, out twin);
                    seen[name] = twin + 1;
                    int side = Math.Max(box.Width, box.Height);
                    var one = new int[side * side];
                    for (int y = 0; y < side; y++)
                    for (int x = 0; x < side; x++)
                    {
                        int px = box.X - area.X + x,
                            py = box.Y - area.Y + y;
                        if (px >= 0 && py >= 0 && px < area.Width && py < area.Height)
                            one[y * side + x] = shot[py * area.Width + px];
                    }
                    var icon = IconCutout.From(name, twin, side, one);
                    icon.Order = i;
                    icon.Among = items.Count;
                    icons.Add(icon);
                }
                return icons.ToArray();
            }
            catch (ElementNotAvailableException)
            {
                return null;
            } // a pessoa clicou em outro lugar e a lista fechou no meio
            finally
            {
                closing = Environment.TickCount;
            }
        }

        public void Press(HiddenIcon icon, bool menu)
        {
            if (!Open())
                return;
            var items = Items();
            int twin = 0,
                index = -1;
            for (int i = 0; i < items.Count && index < 0; i++)
                if ((items[i].Current.Name ?? "").Trim() == icon.Name && twin++ == icon.Twin)
                    index = i;
            // O texto muda com o estado do programa ("Conectado"): se não há outro candidato, vale a posição.
            if (index < 0 && items.Count == icon.Among && icon.Order < items.Count)
                index = icon.Order;
            if (index < 0)
            {
                Leave();
                return;
            } // o programa fechou nesse meio-tempo
            if (menu)
            {
                ShellElement.OpenMenu(OverflowWindow.Handle, Id, index);
                menuSince = Environment.TickCount;
                return;
            } // fechar agora fecharia também o menu
            ((InvokePattern)items[index].GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            for (int i = 0; i < 30 && OverflowWindow.HasFocus(); i++)
                Thread.Sleep(16); // o programa costuma pegar o foco ao abrir
            Leave();
        }

        /// <summary>Devolve a lista do Windows ao normal quando ela já não está em uso.</summary>
        public void Tidy()
        {
            if (!warm)
            {
                warm = true;
                list.Adopt();
            }
            if (!list.Veiled || Environment.TickCount - menuSince < 1500 || Environment.TickCount - closing < 1500)
                return;
            if (OverflowWindow.Visible)
            {
                if (!MenuOpen())
                    Close();
            }
            else
                list.Uncover();
        }

        public void Mark()
        {
            list.Mark();
        }

        public bool HasFocus
        {
            get { return OverflowWindow.HasFocus(); }
        }

        public void Dispose()
        {
            list.Uncover();
        }

        static AutomationElementCollection Items()
        {
            return AutomationElement
                .FromHandle(OverflowWindow.Handle)
                .FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, Id));
        }

        static Rectangle Picture(AutomationElement button)
        {
            var image = button.FindFirst(
                TreeScope.Children,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Image)
            );
            var r = (image ?? button).Current.BoundingRectangle;
            return new Rectangle((int)Math.Round(r.X), (int)Math.Round(r.Y), (int)Math.Round(r.Width), (int)Math.Round(r.Height));
        }

        bool Open()
        {
            if (OverflowWindow.Visible && Environment.TickCount - closing < 900)
                Gone(450); // ainda saindo da última vez
            list.Cover();
            if (OverflowWindow.Visible)
                return true;
            if (!Arrow())
            {
                list.Uncover();
                return false;
            }
            int count = 0,
                began = Environment.TickCount;
            while (Environment.TickCount - began < 2500) // a lista monta os ícones aos poucos: espera a conta parar de mudar
            {
                list.Cover(); // na primeira abertura desde que o Explorer iniciou, a janela nasce aqui
                Thread.Sleep(OverflowWindow.Handle == IntPtr.Zero ? 1 : 8);
                if (!OverflowWindow.Visible)
                    continue;
                int n = Items().Count;
                if (n > 0 && n == count)
                    return true;
                count = n;
            }
            if (OverflowWindow.Visible)
                return true;
            closing = Environment.TickCount; // se ela ainda abrir atrasada, Tidy fecha
            return false;
        }

        /// <summary>Sai de cena sem tirar o foco do programa que acabou de abrir: sem o foco, a lista se fecha sozinha.</summary>
        void Leave()
        {
            list.GiveBack();
            closing = Environment.TickCount;
        }

        void Close()
        {
            // Com o foco em outro programa, acionar a seta o traria para a barra. A lista é invisível e não atrapalha: espera.
            if (!OverflowWindow.HasFocus())
                return;
            list.GiveBack();
            Gone(400);
            if (OverflowWindow.Visible && OverflowWindow.HasFocus())
            {
                Arrow();
                Gone(1000);
            }
            if (!OverflowWindow.Visible)
                list.Uncover();
        }

        static void Gone(int wait)
        {
            for (int began = Environment.TickCount; OverflowWindow.Visible && Environment.TickCount - began < wait; )
                Thread.Sleep(8);
        }

        static bool Arrow()
        {
            // Só na parte do Windows: a busca na barra inteira para na janela do próprio Winfy, que fica dentro dela.
            IntPtr bar = FindWindow("Shell_TrayWnd", null),
                inner = FindWindowEx(bar, IntPtr.Zero, "Windows.UI.Composition.DesktopWindowContentBridge", null);
            return ShellElement.Press(inner == IntPtr.Zero ? bar : inner, ArrowClass, 60);
        }

        static bool MenuOpen()
        {
            var info = new Gui { Size = Marshal.SizeOf(typeof(Gui)) };
            return GetGUIThreadInfo(0, ref info) && (info.Flags & 0x14) != 0 || FindWindow("#32768", null) != IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Gui
        {
            public int Size,
                Flags;
            public IntPtr Active,
                Focus,
                Capture,
                MenuOwner,
                MoveSize,
                Caret;
            public int L,
                T,
                R,
                B;
        }

        [DllImport("user32.dll")]
        static extern bool GetGUIThreadInfo(uint thread, ref Gui info);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string type, string title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string type, string title);
    }
}
