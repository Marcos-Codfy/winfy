using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Winfy.Wheel.Infrastructure
{
    [ComImport, Guid("00000122-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileTarget
    {
        [PreserveSig]
        int DragEnter([MarshalAs(UnmanagedType.IUnknown)] object data, int keys, Point at, ref int effect);

        [PreserveSig]
        int DragOver(int keys, Point at, ref int effect);

        [PreserveSig]
        int DragLeave();

        [PreserveSig]
        int Drop([MarshalAs(UnmanagedType.IUnknown)] object data, int keys, Point at, ref int effect);
    }

    /// <summary>Recebe arquivos arrastados sobre uma janela. Nunca aceita "mover": quem solta continua com o arquivo no lugar.
    /// A miniatura do Explorer some sobre a janela de propósito: ela cobriria o texto da roleta.</summary>
    sealed class FileDrop : IFileTarget, IDisposable
    {
        readonly IntPtr window;

        /// <summary>Arquivos que entraram na janela.</summary>
        public Action<string[]> Entered = delegate { };

        /// <summary>Ponteiro na tela. Verdadeiro se soltar ali faz algo.</summary>
        public Func<Point, bool> Over = p => false;
        public Action<Point> Dropped = delegate { };
        public Action Left = delegate { };

        public FileDrop(IntPtr window)
        {
            this.window = window;
            System.Windows.Forms.Application.OleRequired();
            int code = RegisterDragDrop(window, this);
            if (code != 0)
                Marshal.ThrowExceptionForHR(code);
        }

        int IFileTarget.DragEnter(object data, int keys, Point at, ref int effect)
        {
            var files = new DataObject(data).GetData(DataFormats.FileDrop) as string[] ?? new string[0];
            Entered(files);
            effect = Effect(at, effect);
            return 0;
        }

        int IFileTarget.DragOver(int keys, Point at, ref int effect)
        {
            effect = Effect(at, effect);
            return 0;
        }

        int IFileTarget.DragLeave()
        {
            Left();
            return 0;
        }

        int IFileTarget.Drop(object data, int keys, Point at, ref int effect)
        {
            effect = Effect(at, effect);
            Dropped(at);
            return 0;
        }

        int Effect(Point at, int allowed)
        {
            return !Over(at) ? 0
                : (allowed & 1) != 0 ? 1
                : allowed & 4;
        } // copiar ou criar atalho; nunca mover

        public void Dispose()
        {
            RevokeDragDrop(window);
        }

        [DllImport("ole32.dll")]
        static extern int RegisterDragDrop(IntPtr window, IFileTarget target);

        [DllImport("ole32.dll")]
        static extern int RevokeDragDrop(IntPtr window);
    }
}
