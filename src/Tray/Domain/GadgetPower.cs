using System.Collections.Generic;
using System.Linq;

namespace Winfy.Tray.Domain
{
    /// <summary>Carga de um aparelho Bluetooth.</summary>
    sealed class GadgetPower
    {
        public string Container = "",
            Name = "";
        public int Battery = -1; // -1: o aparelho não informa
        public bool Connected,
            Sound;

        /// <summary>O que aparece no botão do painel: o fone vem antes do mouse e, entre iguais, o que está com menos carga.</summary>
        public static GadgetPower Main(IEnumerable<GadgetPower> all)
        {
            return all.Where(g => g.Connected && g.Battery >= 0).OrderByDescending(g => g.Sound).ThenBy(g => g.Battery).FirstOrDefault();
        }
    }
}
