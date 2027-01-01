namespace Winfy.Taskbar.Domain
{
    /// <summary>
    /// Diz quando a barra está em repouso. O laço roda muitas vezes por segundo para responder rápido; em repouso, cada volta
    /// só confere se algo mudou e não refaz nada.
    /// </summary>
    sealed class BarRest
    {
        public const int Tail = 1500; // depois da última mudança, ainda há fundo para ler e recorte para conferir
        int busyUntil;
        bool started;

        /// <summary>Algo mudou, ou pode ter mudado.</summary>
        public void Stir(int now)
        {
            started = true;
            busyUntil = now + Tail;
        }

        public bool Resting(int now)
        {
            return started && now - busyUntil >= 0;
        }
    }
}
