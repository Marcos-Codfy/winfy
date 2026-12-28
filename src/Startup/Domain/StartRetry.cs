namespace Winfy.Startup.Domain
{
    /// <summary>
    /// Logo que o computador liga, som, rede e música podem ainda não estar prontos. Nesse começo, uma parte que falhou
    /// é montada de novo de tempos em tempos; depois dele, só quando a aparência for aplicada outra vez.
    /// </summary>
    sealed class StartRetry
    {
        const int Every = 2000,
            Until = 90000;
        readonly int born;
        int failed;
        bool waiting;

        public StartRetry(int now)
        {
            born = now;
        }

        public void Failed(int now)
        {
            waiting = now - born < Until;
            failed = now;
        }

        /// <summary>Verdadeiro uma vez, quando chega a hora de tentar de novo.</summary>
        public bool Due(int now)
        {
            if (!waiting || now - failed < Every)
                return false;
            waiting = false;
            return true;
        }
    }
}
