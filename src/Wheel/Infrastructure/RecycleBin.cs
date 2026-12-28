using System;
using System.Runtime.InteropServices;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    sealed class RecycleBin : IBin
    {
        public void Throw(string path)
        {
            var op = new Operation
            {
                Func = 3,
                From = path + "\0\0",
                Flags = 0x40 | 0x10 | 0x4 | 0x400,
            }; // Lixeira, sem perguntas nem janelas
            int code = SHFileOperation(ref op);
            if (code != 0)
                throw new InvalidOperationException("Não deu para mandar para a Lixeira: " + code);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Operation
        {
            public IntPtr Window;
            public uint Func;
            public string From,
                To;
            public ushort Flags;
            public bool Aborted;
            public IntPtr Names;
            public string Title;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHFileOperation(ref Operation op);
    }
}
