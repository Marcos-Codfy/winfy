using System;
using System.Collections.Generic;

namespace Winfy.Pointer.Domain
{
    /// <summary>Uma imagem quadrada em RGBA (alfa não pré-multiplicado).</summary>
    public sealed class CursorImage
    {
        public readonly int Size;
        public readonly byte[] Rgba;

        public CursorImage(int size, byte[] rgba)
        {
            if (size < 1 || size > 255)
                throw new ArgumentException("Tamanho de imagem inválido: " + size);
            if (rgba == null || rgba.Length != size * size * 4)
                throw new ArgumentException("Imagem com quantidade de bytes errada.");
            Size = size;
            Rgba = rgba;
        }
    }

    /// <summary>Um cursor completo: um quadro (.cur) ou vários (.ani).</summary>
    public sealed class CursorAsset
    {
        /// <summary>Lado da grade em que o ponto de clique é informado.</summary>
        public const int Grid = 32;

        public string Role;
        public double HotX,
            HotY;
        public int Jiffies; // duração de cada quadro, em 1/60 s
        public List<CursorImage[]> Frames = new List<CursorImage[]>();

        public string FileName
        {
            get { return Role.ToLowerInvariant() + (Frames.Count > 1 ? ".ani" : ".cur"); }
        }
    }
}
