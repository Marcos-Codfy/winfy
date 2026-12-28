namespace Winfy.App.Application
{
    /// <summary>Partes do Winfy que guardam uma combinação.</summary>
    static class ConfigName
    {
        public const string Pointer = "ponteiro",
            Windows = "windows";
    }

    /// <summary>Combinação escolhida em cada parte do Winfy, no formato da própria página.</summary>
    interface IConfigStore
    {
        /// <returns>Nulo se nada foi salvo ainda.</returns>
        string Read(string name);
        void Write(string name, string config);
    }
}
