using System;
using System.Drawing;
using Winfy.Desktop.Application;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Congela a imagem da tela para a pessoa marcar uma área ou escolher um ponto. A imagem só vive enquanto isso.</summary>
    sealed class ScreenPicker : IPicker, IDisposable
    {
        readonly IScreenPhoto photo;
        PickForm open;

        public ScreenPicker(IScreenPhoto photo)
        {
            this.photo = photo;
        }

        public void Area(Action<Bitmap> done)
        {
            Show(new AreaForm(photo, done));
        }

        public void Color(Action<Color> done)
        {
            Show(new ColorForm(photo, done));
        }

        void Show(PickForm f)
        {
            Dispose();
            open = f;
            f.FormClosed += delegate
            {
                if (open == f)
                    open = null;
            };
            f.Show();
            f.Activate();
        }

        public void Dispose()
        {
            if (open != null)
                open.Close();
            open = null;
        }
    }
}
