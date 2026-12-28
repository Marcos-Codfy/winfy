using System.Runtime.InteropServices;
using Winfy.Notice.Application;

namespace Winfy.Notice.Infrastructure
{
    /// <summary>Teclas de volume do teclado.</summary>
    sealed class VolumeKeys : IVolumeKeys
    {
        // O bit alto diz que está apertada; o baixo, que foi apertada desde a última pergunta.
        public bool Pressed
        {
            get { return Hit(0xAD) | Hit(0xAE) | Hit(0xAF); }
        }

        static bool Hit(int key)
        {
            return GetAsyncKeyState(key) != 0;
        } // as três são sempre lidas: cada leitura limpa o aviso

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);
    }
}
