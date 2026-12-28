using System.Collections.Generic;

namespace Winfy.Tray.Domain
{
    /// <summary>O que mudou entre duas leituras e merece uma animação.</summary>
    static class TrayNews
    {
        /// <returns>Ícone e se ele ligou.</returns>
        public static IEnumerable<KeyValuePair<string, bool>> Between(TrayState old, TrayState now)
        {
            if (now.WifiOn != old.WifiOn || now.Connected != old.Connected || now.Link != old.Link)
                yield return Of(NetLinks.Icon(now.Link), now.Connected);
            if (old.Volume >= 0 && now.Silent != old.Silent)
                yield return Of("sound", !now.Silent);
            if (now.Charging != old.Charging)
                yield return Of("battery", true);
            if (old.Layout != "" && (now.Language != old.Language || now.Layout != old.Layout))
                yield return Of("language", true);
            if (now.Title != old.Title)
                yield return Of("music", true);
            if (old.EnergySaver.HasValue && now.EnergySaver != old.EnergySaver)
                yield return Of("leaf", now.EnergySaver == true);
            if (old.NightLight.HasValue && now.NightLight != old.NightLight)
                yield return Of("night", now.NightLight == true);
        }

        static KeyValuePair<string, bool> Of(string icon, bool on)
        {
            return new KeyValuePair<string, bool>(icon, on);
        }
    }
}
