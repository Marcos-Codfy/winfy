using System;
using System.Drawing;
using Winfy.Desktop.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Faz o vidro de uma janela a partir do que está atrás dela na tela.</summary>
    sealed class GlassMaker
    {
        readonly IScreenReader reader;
        readonly TrayLook look;

        public GlassMaker(IScreenReader reader, TrayLook look)
        {
            this.reader = reader;
            this.look = look;
        }

        /// <param name="own">Janela a deixar de fora da leitura, ou zero se ela ainda não está na tela.</param>
        /// <returns>Pontos atrás da janela, ou nulo com a tela bloqueada.</returns>
        public int[] Read(Rectangle bounds, IntPtr own)
        {
            return reader.Read(bounds, own);
        }

        /// <param name="behind">Resultado de Read; nulo usa um fundo preto.</param>
        /// <param name="bounds">Lugar da janela na tela.</param>
        /// <param name="screen">Monitor dela: fora dele não há o que ler.</param>
        /// <param name="panes">Placas de vidro, em coordenadas da janela.</param>
        /// <param name="scale">1 em 100%.</param>
        public GlassSheet Make(
            int[] behind,
            Rectangle bounds,
            Rectangle screen,
            Rectangle[] panes,
            double radius,
            float scale,
            double lift = 0
        )
        {
            var valid = Rectangle.Intersect(bounds, screen);
            valid.Offset(-bounds.X, -bounds.Y);
            return new GlassSheet(behind ?? new int[bounds.Width * bounds.Height], bounds.Size, valid, panes, radius, look, scale, lift);
        }
    }
}
