using System;

namespace Winfy.Tests
{
    /// <summary>Roda os testes e conta os resultados.</summary>
    static class CoreTests
    {
        static int ok,
            bad;

        static int Main(string[] args)
        {
            LayerTests.Run(Check, args[0]);
            ConsoleTests.Run(Check);
            ThemeTests.Run(Check);
            RequestTests.Run(Check);
            IslandTests.Run(Check);
            RestTests.Run(Check);
            FolderTests.Run(Check);
            Console.WriteLine(ok + " ok, " + bad + " falhas");
            return bad == 0 ? 0 : 1;
        }

        static void Check(string name, bool pass)
        {
            if (pass)
            {
                ok++;
                return;
            }
            bad++;
            Console.WriteLine("FALHOU " + name);
        }

        /// <summary>Verdadeiro se o trabalho falhar com este tipo de erro.</summary>
        public static bool Throws<T>(Action work)
            where T : Exception
        {
            try
            {
                work();
                return false;
            }
            catch (T)
            {
                return true;
            }
        }
    }
}
