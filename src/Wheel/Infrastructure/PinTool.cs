using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Mantém a janela em uso na frente das outras. Ao desligar as roletas, todas são soltas.</summary>
    sealed class PinTool : Tool
    {
        IntPtr front;
        readonly System.Collections.Generic.List<IntPtr> pinned = new System.Collections.Generic.List<IntPtr>();

        public PinTool()
            : base("pin", "Fixar janela") { }

        public override string Note
        {
            get { return "Fica na frente das outras"; }
        }
        public override bool On
        {
            get
            {
                pinned.RemoveAll(w => !IsWindow(w));
                return pinned.Contains(GetForegroundWindow()) || pinned.Contains(front);
            }
        }

        public override void Opening(IntPtr window)
        {
            front = window;
        }

        public override void Use(IntPtr window, ISay say)
        {
            var type = new StringBuilder(64);
            GetClassName(window, type, 64);
            string name = Title(window);
            if (
                window == IntPtr.Zero
                || new[] { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" }.Contains(type.ToString())
            )
            {
                say.Say("Nenhuma janela em uso", "Clique na janela e tente de novo");
                return;
            }
            bool off = pinned.Remove(window);
            if (!SetWindowPos(window, new IntPtr(off ? -2 : -1), 0, 0, 0, 0, 0x13))
            {
                say.Say("Esta janela não pode ser fixada", "Ela roda como administrador");
                return;
            }
            if (!off)
                pinned.Add(window);
            say.Say(off ? "Janela solta" : "Janela fixada na frente", name);
        }

        static string Title(IntPtr w)
        {
            var b = new StringBuilder(200);
            GetWindowText(w, b, 200);
            return b.ToString();
        }

        public override void Dispose()
        {
            foreach (var w in pinned)
                if (IsWindow(w))
                    SetWindowPos(w, new IntPtr(-2), 0, 0, 0, 0, 0x13);
            pinned.Clear();
        }

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr w);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr w, StringBuilder text, int max);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr w, StringBuilder text, int max);
    }
}
