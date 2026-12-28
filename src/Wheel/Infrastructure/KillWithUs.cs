using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Se o Winfy for encerrado no meio, o Windows encerra junto os programas que ele abriu para converter.</summary>
    static class KillWithUs
    {
        static readonly IntPtr job = Make();

        static IntPtr Make()
        {
            IntPtr j = CreateJobObject(IntPtr.Zero, null);
            var info = new Limits { Flags = 0x2000 };
            SetInformationJobObject(j, 9, ref info, Marshal.SizeOf(typeof(Limits)));
            return j;
        }

        public static void Add(Process p)
        {
            try
            {
                AssignProcessToJobObject(job, p.Handle);
            }
            catch (InvalidOperationException) { }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Limits
        {
            public long A,
                B;
            public int Flags;
            public UIntPtr C,
                D;
            public int E;
            public UIntPtr F;
            public int G,
                H;
            public ulong I,
                J,
                K,
                L,
                M,
                N;
            public UIntPtr O,
                P,
                Q,
                R;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateJobObject(IntPtr security, string name);

        [DllImport("kernel32.dll")]
        static extern bool SetInformationJobObject(IntPtr job, int kind, ref Limits info, int size);

        [DllImport("kernel32.dll")]
        static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    }
}
