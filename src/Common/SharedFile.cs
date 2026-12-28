using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Winfy.Common
{
    /// <summary>
    /// Arquivos que o processo da barra acompanha. Conteúdo igual não é regravado, para a barra não refazer o vidro à toa,
    /// e a troca é de uma vez: quem lê nunca encontra o arquivo pela metade.
    /// </summary>
    static class SharedFile
    {
        public static void Put(string file, string text)
        {
            if (text == null)
                File.Delete(file);
            else
                Put(file, new UTF8Encoding(false).GetBytes(text));
        }

        public static void Put(string file, byte[] data)
        {
            if (File.Exists(file) && File.ReadAllBytes(file).SequenceEqual(data))
                return;
            string temp = file + ".novo";
            File.WriteAllBytes(temp, data);
            for (int i = 0; ; i++)
                try
                {
                    if (File.Exists(file))
                        File.Replace(temp, file, null);
                    else
                        File.Move(temp, file);
                    return;
                }
                catch (IOException)
                {
                    if (i == 20)
                        throw;
                    Thread.Sleep(15);
                } // a barra está lendo: dura poucos milissegundos
        }
    }
}
