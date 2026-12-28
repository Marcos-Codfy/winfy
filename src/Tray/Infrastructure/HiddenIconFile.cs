using System;
using System.IO;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Guarda a última lista de ícones ocultos, para o primeiro clique depois de ligar o computador também ser imediato.</summary>
    sealed class HiddenIconFile : IHiddenMemory
    {
        const int Version = 1,
            Most = 200,
            Largest = 256;
        readonly string file;

        public HiddenIconFile(string path)
        {
            file = path;
        }

        /// <returns>Nulo se não há arquivo ou se ele não serve mais.</returns>
        public HiddenIcon[] Load()
        {
            if (!File.Exists(file))
                return null;
            try
            {
                using (var r = new BinaryReader(File.OpenRead(file)))
                {
                    if (r.ReadInt32() != Version)
                        return null;
                    int count = r.ReadInt32();
                    if (count < 0 || count > Most)
                        return null;
                    var list = new HiddenIcon[count];
                    for (int i = 0; i < count; i++)
                    {
                        var icon = new HiddenIcon
                        {
                            Name = r.ReadString(),
                            Twin = r.ReadInt32(),
                            Order = i,
                            Among = count,
                            Plain = r.ReadBoolean(),
                            Size = r.ReadInt32(),
                        };
                        if (icon.Size < 0 || icon.Size > Largest)
                            return null;
                        var bytes = r.ReadBytes(icon.Size * icon.Size * 4);
                        if (bytes.Length != icon.Size * icon.Size * 4)
                            return null;
                        icon.Pixels = new int[icon.Size * icon.Size];
                        Buffer.BlockCopy(bytes, 0, icon.Pixels, 0, bytes.Length);
                        list[i] = icon;
                    }
                    return list;
                }
            }
            catch (IOException)
            {
                return null;
            } // cortado ou em uso: a leitura do Windows preenche em seguida
        }

        public void Save(HiddenIcon[] icons)
        {
            var memory = new MemoryStream();
            using (var w = new BinaryWriter(memory))
            {
                w.Write(Version);
                w.Write(icons.Length);
                foreach (var i in icons)
                {
                    w.Write(i.Name);
                    w.Write(i.Twin);
                    w.Write(i.Plain);
                    w.Write(i.Size);
                    var bytes = new byte[i.Pixels.Length * 4];
                    Buffer.BlockCopy(i.Pixels, 0, bytes, 0, bytes.Length);
                    w.Write(bytes);
                }
            }
            File.WriteAllBytes(file, memory.ToArray());
        }
    }
}
