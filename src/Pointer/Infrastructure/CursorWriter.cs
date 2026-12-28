using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Winfy.Pointer.Domain;

namespace Winfy.Pointer.Infrastructure
{
    /// <summary>Converte imagens para os formatos binários do Windows.</summary>
    public static class CursorWriter
    {
        const int TypeIcon = 1,
            TypeCursor = 2;

        public static byte[] Write(CursorAsset asset)
        {
            if (asset.Frames.Count == 0)
                throw new ArgumentException("Cursor sem quadros: " + asset.Role);
            return asset.Frames.Count == 1 ? Container(asset, asset.Frames[0], TypeCursor) : Animated(asset);
        }

        public static byte[] WriteIcon(CursorAsset asset)
        {
            return Container(asset, asset.Frames[0], TypeIcon);
        }

        static byte[] Container(CursorAsset asset, CursorImage[] images, int type)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write((short)0);
                w.Write((short)type);
                w.Write((short)images.Length);
                int offset = 6 + 16 * images.Length;
                var bodies = new List<byte[]>();
                foreach (var img in images)
                {
                    byte[] body = Bitmap(img);
                    bodies.Add(body);
                    w.Write((byte)img.Size);
                    w.Write((byte)img.Size);
                    w.Write((short)0);
                    if (type == TypeCursor)
                    {
                        w.Write((short)Math.Round(asset.HotX * img.Size / CursorAsset.Grid));
                        w.Write((short)Math.Round(asset.HotY * img.Size / CursorAsset.Grid));
                    }
                    else
                    {
                        w.Write((short)1);
                        w.Write((short)32);
                    }
                    w.Write(body.Length);
                    w.Write(offset);
                    offset += body.Length;
                }
                foreach (var body in bodies)
                    w.Write(body);
                w.Flush();
                return ms.ToArray();
            }
        }

        // BMP de 32 bits, de baixo para cima, seguido da máscara de 1 bit.
        static byte[] Bitmap(CursorImage img)
        {
            int n = img.Size,
                stride = (n + 31) / 32 * 4;
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(40);
                w.Write(n);
                w.Write(n * 2);
                w.Write((short)1);
                w.Write((short)32);
                w.Write(0);
                w.Write(n * n * 4 + stride * n);
                w.Write(0);
                w.Write(0);
                w.Write(0);
                w.Write(0);
                var mask = new byte[stride * n];
                for (int row = 0; row < n; row++)
                {
                    int y = n - 1 - row;
                    for (int x = 0; x < n; x++)
                    {
                        int i = (y * n + x) * 4;
                        w.Write(img.Rgba[i + 2]);
                        w.Write(img.Rgba[i + 1]);
                        w.Write(img.Rgba[i]);
                        w.Write(img.Rgba[i + 3]);
                        if (img.Rgba[i + 3] == 0)
                            mask[row * stride + x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                }
                w.Write(mask);
                w.Flush();
                return ms.ToArray();
            }
        }

        static byte[] Animated(CursorAsset asset)
        {
            if (asset.Jiffies < 1)
                throw new ArgumentException("Velocidade de animação inválida.");
            using (var frames = new MemoryStream())
            using (var fw = new BinaryWriter(frames))
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                Tag(fw, "fram");
                foreach (var images in asset.Frames)
                    Chunk(fw, "icon", Container(asset, images, TypeCursor));
                fw.Flush();

                Tag(w, "RIFF");
                w.Write(0);
                Tag(w, "ACON");
                Tag(w, "anih");
                w.Write(36);
                w.Write(36);
                w.Write(asset.Frames.Count);
                w.Write(asset.Frames.Count);
                w.Write(0);
                w.Write(0);
                w.Write(0);
                w.Write(0);
                w.Write(asset.Jiffies);
                w.Write(1);
                Chunk(w, "LIST", frames.ToArray());
                w.Flush();
                ms.Position = 4;
                w.Write((int)ms.Length - 8);
                w.Flush();
                return ms.ToArray();
            }
        }

        static void Tag(BinaryWriter w, string tag)
        {
            w.Write(Encoding.ASCII.GetBytes(tag));
        }

        static void Chunk(BinaryWriter w, string tag, byte[] data)
        {
            Tag(w, tag);
            w.Write(data.Length);
            w.Write(data);
            if (data.Length % 2 == 1)
                w.Write((byte)0);
        }
    }
}
