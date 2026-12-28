using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Winfy.Taskbar.Presentation
{
    /// <summary>
    /// As duas janelas de acabamento de uma barra: a de dentro, presa a ela, desenha o ícone do Iniciar; a de fora, solta
    /// logo atrás, desenha a borda suave e a sombra em volta das ilhas. As duas deixam os cliques passarem.
    /// </summary>
    sealed class BarTrim : IDisposable
    {
        const int Through = 0x20 | 0x80000 | 0x8000000, // cliques passam, com transparência, sem foco
            Child = 0x40000000,
            Shown = 0x10000000,
            Popup = unchecked((int)0x80000000),
            ToolWindow = 0x80,
            TopMost = 0x8;
        const uint KeepSize = 0x0001,
            KeepPlace = 0x0002,
            NoActivate = 0x0010,
            ShowIt = 0x0040,
            FirstChild = 5;

        readonly IntPtr bar;
        readonly NativeWindow inner = new NativeWindow(),
            outer = new NativeWindow();
        public readonly LayerCanvas Canvas = new LayerCanvas();

        public BarTrim(IntPtr bar)
        {
            this.bar = bar;
            outer.CreateHandle(
                new CreateParams
                {
                    Style = Popup,
                    ExStyle = Through | ToolWindow | TopMost,
                    Caption = "Winfy Borda",
                }
            );
        }

        /// <summary>Janela de dentro, ou zero enquanto o Windows não aceita criá-la.</summary>
        public IntPtr Inside
        {
            get { return inner.Handle; }
        }

        public void SendAround(Point origin)
        {
            Canvas.SendAround(outer.Handle, origin);
        }

        public void SendInside(Bitmap art, Rectangle icon)
        {
            if (inner.Handle != IntPtr.Zero)
                Canvas.SendInside(inner.Handle, art, icon);
        }

        /// <summary>Mantém a janela de dentro na frente do desenho da barra.</summary>
        public void KeepInFront()
        {
            if (inner.Handle != IntPtr.Zero && GetWindow(bar, FirstChild) != inner.Handle)
                SetWindowPos(inner.Handle, IntPtr.Zero, 0, 0, 0, 0, KeepSize | KeepPlace | NoActivate | ShowIt);
        }

        public void ShowRim(bool on)
        {
            ShowWindow(outer.Handle, on ? 8 : 0);
            if (on)
                KeepBehind();
        }

        /// <summary>Mantém a borda logo atrás da barra.</summary>
        public void KeepBehind()
        {
            SetWindowPos(outer.Handle, bar, 0, 0, 0, 0, KeepSize | KeepPlace | NoActivate);
        }

        /// <summary>Recria a janela de dentro se o Explorer a levou junto.</summary>
        public void Check()
        {
            if (inner.Handle != IntPtr.Zero && !IsWindow(inner.Handle))
                inner.ReleaseHandle();
            if (inner.Handle != IntPtr.Zero)
                return;
            try
            {
                inner.CreateHandle(
                    new CreateParams
                    {
                        Style = Child | Shown,
                        ExStyle = Through,
                        Parent = bar,
                        Caption = "Winfy Iniciar",
                    }
                );
            }
            catch (System.ComponentModel.Win32Exception) { } // com o menu Iniciar aberto o Windows recusa: tenta na próxima vez. As ilhas não dependem disto.
        }

        public void Dispose()
        {
            inner.DestroyHandle();
            outer.DestroyHandle();
        }

        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr window, uint command);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
    }
}
