using System;
using System.IO;
using System.Threading;
using Winfy.Common;

namespace Winfy.Tests
{
    /// <summary>O processo da barra percebe um tema aplicado sem reler o disco a cada segundo.</summary>
    static class FolderTests
    {
        public static void Run(Action<string, bool> check)
        {
            string dir = Path.Combine(Path.GetTempPath(), "winfy-pasta-" + Guid.NewGuid().ToString("N")),
                file = Path.Combine(dir, "vidro.txt");
            try
            {
                using (var folder = new WatchedFolder(dir, 600000)) // só os avisos: a conferência de garantia fica fora
                {
                    check("arquivo que não existe", !folder.Has(file));
                    SharedFile.Put(file, "um");
                    check("arquivo criado é notado", Soon(() => folder.Has(file)));
                    var first = folder.Written(file);
                    Thread.Sleep(30);
                    SharedFile.Put(file, "dois"); // troca por outro arquivo, como o Winfy faz
                    check("arquivo trocado é notado", Soon(() => folder.Written(file) > first));
                    var second = folder.Written(file);
                    SharedFile.Put(file, "dois");
                    Thread.Sleep(80);
                    check("gravar o mesmo conteúdo não conta como mudança", folder.Written(file) == second);
                    SharedFile.Put(file, (string)null);
                    check("arquivo apagado é notado", Soon(() => !folder.Has(file)));
                }
                using (var folder = new WatchedFolder(dir, 0))
                {
                    folder.Has(file);
                    SharedFile.Put(file, "três");
                    check("sem aviso nenhum, a conferência de garantia acha", folder.Has(file));
                }
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        static bool Soon(Func<bool> done)
        {
            for (int i = 0; i < 100; i++)
            {
                if (done())
                    return true;
                Thread.Sleep(10);
            }
            return false;
        }
    }
}
