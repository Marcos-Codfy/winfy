using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Winfy.Theme.Application;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>
    /// Conjunto de ícones gravado em disco. Desenhos iguais aos que já estão em uso não são gravados de novo: os caminhos
    /// continuam os mesmos e o Windows não precisa reler nada.
    /// </summary>
    sealed class IconSet : IIconSets
    {
        const string Mark = "conjunto.txt";
        readonly string root;

        public IconSet(string dataDir)
        {
            root = Path.Combine(dataDir, "icones");
        }

        /// <returns>Pasta com um arquivo .ico por ícone.</returns>
        /// <param name="key">Assinatura dos desenhos, calculada pela página.</param>
        public string Write(Dictionary<string, List<KeyValuePair<int, byte[]>>> icons, string key)
        {
            foreach (string name in icons.Keys)
                if (name.Any(c => !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-'))
                    throw new ArgumentException("Nome de ícone inválido: " + name);
            foreach (string needed in new[] { "pasta", "lixeira-vazia", "lixeira-cheia" })
                if (!icons.ContainsKey(needed))
                    throw new ArgumentException("Faltou o ícone " + needed);

            string dir = Path.Combine(root, DateTime.Now.ToString("yyyyMMddHHmmss"));
            Directory.CreateDirectory(dir);
            foreach (var icon in icons)
                System.IO.File.WriteAllBytes(Path.Combine(dir, icon.Key + ".ico"), Pack(icon.Value));
            System.IO.File.WriteAllText(Path.Combine(dir, Mark), key + "\n" + icons.Count); // por último: só vale se tudo foi gravado
            return dir;
        }

        /// <summary>Conjuntos inteiros guardados: assinatura e pasta.</summary>
        public Dictionary<string, string> Stored
        {
            get
            {
                var sets = new Dictionary<string, string>();
                foreach (string dir in ByUse())
                {
                    string mark = Path.Combine(dir, Mark);
                    if (!System.IO.File.Exists(mark))
                        continue;
                    var lines = System.IO.File.ReadAllText(mark).Split('\n');
                    if (lines.Length == 2 && !sets.ContainsKey(lines[0]) && lines[1] == Directory.GetFiles(dir, "*.ico").Length.ToString())
                        sets[lines[0]] = dir;
                }
                return sets;
            }
        }

        /// <summary>Marca o conjunto como o último usado.</summary>
        public void Touch(string dir)
        {
            System.IO.File.SetLastWriteTimeUtc(Path.Combine(dir, Mark), DateTime.UtcNow);
        }

        /// <summary>Apaga os mais antigos. O penúltimo fica: o Explorer pode levar um tempo para trocar e, sem o arquivo, mostraria o ícone amarelo.</summary>
        public void Trim()
        {
            foreach (string dir in ByUse().Skip(2))
                Directory.Delete(dir, true);
        }

        List<string> ByUse()
        {
            return Directory.Exists(root)
                ? Directory.GetDirectories(root).OrderByDescending(d => System.IO.File.GetLastWriteTimeUtc(Path.Combine(d, Mark))).ToList()
                : new List<string>();
        }

        /// <summary>A maior imagem de um ícone, em PNG.</summary>
        public static byte[] Largest(string file)
        {
            var b = System.IO.File.ReadAllBytes(file);
            int best = 0,
                most = -1;
            for (int i = 0; i < BitConverter.ToInt16(b, 4); i++)
            {
                int side = b[6 + 16 * i] == 0 ? 256 : b[6 + 16 * i];
                if (side > most)
                {
                    most = side;
                    best = 6 + 16 * i;
                }
            }
            var png = new byte[BitConverter.ToInt32(b, best + 8)];
            Buffer.BlockCopy(b, BitConverter.ToInt32(b, best + 12), png, 0, png.Length);
            return png;
        }

        static byte[] Pack(List<KeyValuePair<int, byte[]>> images)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write((short)0);
                w.Write((short)1);
                w.Write((short)images.Count);
                int offset = 6 + 16 * images.Count;
                foreach (var i in images)
                {
                    byte side = (byte)(i.Key == 256 ? 0 : i.Key);
                    w.Write(side);
                    w.Write(side);
                    w.Write((short)0);
                    w.Write((short)1);
                    w.Write((short)32);
                    w.Write(i.Value.Length);
                    w.Write(offset);
                    offset += i.Value.Length;
                }
                foreach (var i in images)
                    w.Write(i.Value);
                w.Flush();
                return ms.ToArray();
            }
        }

        /// <summary>Arquivo de um ícone já gravado.</summary>
        public static string File(string dir, string name)
        {
            string file = Path.Combine(dir, name + ".ico");
            if (!System.IO.File.Exists(file))
                throw new ArgumentException("Ícone desconhecido: " + name);
            return file;
        }
    }
}
