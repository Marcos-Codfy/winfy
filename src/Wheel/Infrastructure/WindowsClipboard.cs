using System.Windows.Forms;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    sealed class WindowsClipboard : IClipboard
    {
        public void Put(string text)
        {
            Clipboard.SetDataObject(text, true, 8, 60);
        } // outro programa pode estar usando: tenta de novo
    }
}
