using System.Runtime.InteropServices;
using Winfy.Desktop.Application;

namespace Winfy.Desktop.Infrastructure
{
    sealed class WindowsMotion : IMotion
    {
        const int ClientAreaAnimation = 0x1042;

        public bool On
        {
            get
            {
                bool on = true;
                SystemParametersInfo(ClientAreaAnimation, 0, ref on, 0);
                return on;
            }
        }

        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(int action, int value, [MarshalAs(UnmanagedType.Bool)] ref bool result, int flags);
    }
}
