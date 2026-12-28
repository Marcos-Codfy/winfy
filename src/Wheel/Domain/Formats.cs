using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Winfy.Wheel.Domain
{
    enum FileKind
    {
        None,
        Video,
        Animation,
        Audio,
        Image,
        Pdf,
        Word,
    }

    /// <summary>Formato de saída, com o que a pessoa precisa saber antes de soltar.</summary>
    sealed class Format
    {
        public readonly string Id,
            Name,
            Note,
            Quality;

        public Format(string id, string name, string note, string quality)
        {
            Id = id;
            Name = name;
            Note = note;
            Quality = quality;
        }
    }

    /// <summary>Que formatos cada arquivo aceita e como se chama o arquivo novo.</summary>
    static class Formats
    {
        public const string Same = "Sem perda",
            Near = "Quase sem perda",
            Loss = "Com perda";
        static readonly Dictionary<FileKind, string[]> Inputs = new Dictionary<FileKind, string[]>
        {
            { FileKind.Video, new[] { "mp4", "webm", "mkv", "mov", "avi", "m4v", "wmv", "flv", "mpg", "mpeg", "3gp", "ts", "mts" } },
            { FileKind.Animation, new[] { "gif" } },
            { FileKind.Audio, new[] { "mp3", "opus", "wav", "flac", "m4a", "ogg", "aac", "wma", "aiff", "aif", "oga" } },
            { FileKind.Image, new[] { "png", "jpg", "jpeg", "webp", "avif", "ico", "bmp", "tif", "tiff", "jfif" } },
            { FileKind.Pdf, new[] { "pdf" } },
            { FileKind.Word, new[] { "docx", "doc", "rtf", "odt" } },
        };
        static readonly Dictionary<FileKind, Format[]> Outputs = new Dictionary<FileKind, Format[]>
        {
            {
                FileKind.Video,
                new[]
                {
                    F("mp4", "MP4", "Abre em qualquer lugar", Near),
                    F("webm", "WebM", "Leve, para sites", Near),
                    F("mkv", "MKV", "Só troca a embalagem", Same),
                    F("mov", "MOV", "Para edição", Near),
                    F("gif", "GIF", "Sem som, 256 cores", Loss),
                    F("mp3", "MP3", "Só o áudio, 320 kbps", Loss),
                    F("wav", "WAV", "Só o áudio, inteiro", Same),
                }
            },
            {
                FileKind.Animation,
                new[]
                {
                    F("mp4", "MP4", "Abre em qualquer lugar", Near),
                    F("webm", "WebM", "Leve, para sites", Near),
                    F("png", "PNG", "Só o primeiro quadro", Same),
                }
            },
            {
                FileKind.Audio,
                new[]
                {
                    F("mp3", "MP3", "Toca em tudo, 320 kbps", Loss),
                    F("opus", "Opus", "Melhor som por tamanho", Near),
                    F("wav", "WAV", "Para edição", Same),
                    F("flac", "FLAC", "Inteiro, menor que WAV", Same),
                    F("m4a", "M4A", "Para iPhone e carro", Near),
                    F("ogg", "OGG", "Para jogos e Linux", Near),
                }
            },
            {
                FileKind.Image,
                new[]
                {
                    F("png", "PNG", "Mantém transparência", Same),
                    F("jpg", "JPG", "Abre em tudo", Near),
                    F("webp", "WebP", "Leve, para sites", Near),
                    F("avif", "AVIF", "O menor de todos", Near),
                    F("ico", "ICO", "Ícone do Windows", Loss),
                    F("pdf", "PDF", "Uma página", Near),
                }
            },
            {
                FileKind.Pdf,
                new[]
                {
                    F("png", "PNG", "Uma imagem por página", Near),
                    F("jpg", "JPG", "Imagens mais leves", Loss),
                    F("txt", "TXT", "Lê o texto das páginas", Loss),
                }
            },
            {
                FileKind.Word,
                new[]
                {
                    F("pdf", "PDF", "Igual ao original", Near),
                    F("txt", "TXT", "Só o texto", Loss),
                    F("html", "HTML", "Página para navegador", Loss),
                }
            },
        };
        static readonly string[] Packed = { "mp3", "opus", "ogg", "oga", "m4a", "aac", "wma" };
        static readonly string[][] Twins = { new[] { "jpg", "jpeg", "jfif" }, new[] { "ogg", "oga" }, new[] { "mp4", "m4v" } };

        static Format F(string id, string name, string note, string quality)
        {
            return new Format(id, name, note, quality);
        }

        public static string Extension(string path)
        {
            return Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        }

        public static FileKind KindOf(string path)
        {
            string e = Extension(path);
            return Inputs.Where(p => p.Value.Contains(e)).Select(p => p.Key).FirstOrDefault();
        }

        /// <summary>Formatos oferecidos: nunca o que o arquivo já é. De um áudio já comprimido, "sem perda" não recupera nada, e o aviso diz isso.</summary>
        public static Format[] For(string path)
        {
            Format[] all;
            string e = Extension(path);
            if (!Outputs.TryGetValue(KindOf(path), out all))
                return new Format[0];
            bool packed = Packed.Contains(e);
            return all.Where(f => f.Id != e && !Twins.Any(t => t.Contains(f.Id) && t.Contains(e)))
                .Select(f =>
                    packed && f.Quality == Same ? F(f.Id, f.Name, "Não recupera o que o " + e.ToUpperInvariant() + " perdeu", Same) : f
                )
                .ToArray();
        }

        /// <summary>Arquivos que vão juntos: os do mesmo tipo do primeiro que tem conversão.</summary>
        public static string[] Together(IEnumerable<string> paths)
        {
            var known = paths.Where(p => KindOf(p) != FileKind.None).ToArray();
            return known.Where(p => KindOf(p) == KindOf(known[0])).ToArray();
        }

        /// <summary>Nome do arquivo novo, na mesma pasta e sem apagar nenhum que já exista.</summary>
        public static string NewName(string path, string extension, Func<string, bool> taken)
        {
            string stem = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path)),
                end = extension == "" ? "" : "." + extension,
                name = stem + end;
            for (int i = 2; taken(name); i++)
                name = stem + " (" + i + ")" + end;
            return name;
        }
    }
}
