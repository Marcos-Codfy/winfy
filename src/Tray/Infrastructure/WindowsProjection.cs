using System;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Os quatro modos do Windows + P.</summary>
    sealed class WindowsProjection : IProjection
    {
        static readonly ProjectMode[] Modes = { ProjectMode.Internal, ProjectMode.Clone, ProjectMode.Extend, ProjectMode.External }; // 1, 2, 4 e 8 no Windows
        public ProjectMode Mode
        {
            get
            {
                int paths,
                    modes,
                    topology;
                if (GetDisplayConfigBufferSizes(4, out paths, out modes) != 0)
                    return ProjectMode.Unknown;
                var a = new byte[paths * 72];
                var b = new byte[modes * 64];
                if (QueryDisplayConfig(4, ref paths, a, ref modes, b, out topology) != 0)
                    return ProjectMode.Unknown;
                for (int i = 0; i < 4; i++)
                    if (topology == 1 << i)
                        return Modes[i];
                return ProjectMode.Unknown;
            }
            set
            {
                int i = Array.IndexOf(Modes, value);
                if (i < 0)
                    return;
                int code = SetDisplayConfig(0, IntPtr.Zero, 0, IntPtr.Zero, 0x80 | 1 << i);
                if (code != 0)
                    throw new System.ComponentModel.Win32Exception(code);
            }
        }

        [DllImport("user32.dll")]
        static extern int GetDisplayConfigBufferSizes(int flags, out int paths, out int modes);

        [DllImport("user32.dll")]
        static extern int QueryDisplayConfig(
            int flags,
            ref int paths,
            [Out] byte[] pathList,
            ref int modes,
            [Out] byte[] modeList,
            out int topology
        );

        [DllImport("user32.dll")]
        static extern int SetDisplayConfig(int paths, IntPtr pathList, int modes, IntPtr modeList, int flags);
    }
}
