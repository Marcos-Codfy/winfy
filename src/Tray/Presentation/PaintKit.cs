using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Fontes e desenhos prontos, guardados enquanto a aparência não muda.</summary>
    sealed class PaintKit : IDisposable
    {
        public readonly TrayLook Look;
        readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        readonly Dictionary<string, GraphicsPath> paths = new Dictionary<string, GraphicsPath>();

        public PaintKit(TrayLook look)
        {
            Look = look;
        }

        public Font Font(float px, bool strong)
        {
            string key = px + "|" + strong;
            Font f;
            if (!fonts.TryGetValue(key, out f))
                fonts[key] = f = new Font(strong ? "Segoe UI Semibold" : "Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel);
            return f;
        }

        public GraphicsPath Path(string data)
        {
            GraphicsPath p;
            if (!paths.TryGetValue(data, out p))
                paths[data] = p = VectorPath.Parse(data);
            return p;
        }

        public void Dispose()
        {
            foreach (var f in fonts.Values)
                f.Dispose();
            foreach (var p in paths.Values)
                p.Dispose();
        }
    }
}
