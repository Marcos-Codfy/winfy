using System;
using Winfy.Taskbar.Domain;

namespace Winfy.Tests
{
    /// <summary>Repouso da barra: economiza sem deixar de responder.</summary>
    static class RestTests
    {
        public static void Run(Action<string, bool> check)
        {
            var rest = new BarRest();
            check("barra recém-achada não descansa", !rest.Resting(0) && !rest.Resting(999999));
            rest.Stir(1000);
            check("logo depois de uma mudança, acompanha", !rest.Resting(1000) && !rest.Resting(1000 + BarRest.Tail - 1));
            check("sem mudança, descansa", rest.Resting(1000 + BarRest.Tail));
            rest.Stir(5000);
            check("outra mudança acorda na hora", !rest.Resting(5000));
            check("espera mais que o assentamento das ilhas", BarRest.Tail > IslandPlan.Settled + 600);
            rest.Stir(int.MaxValue - 100); // o contador do Windows volta a negativo depois de 24 dias ligado
            int after = unchecked(int.MaxValue - 100 + BarRest.Tail);
            check("o contador do Windows dá a volta sem travar", !rest.Resting(unchecked(after - 1)) && rest.Resting(after));
        }
    }
}
