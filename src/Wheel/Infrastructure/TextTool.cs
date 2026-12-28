using System;
using Winfy.Tray.Application;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    sealed class TextTool : Tool
    {
        readonly IPicker picker;
        readonly IClipboard clipboard;
        readonly IRunner run;

        public TextTool(IPicker picker, IClipboard clipboard, IRunner run)
            : base("ocr", "Copiar texto")
        {
            this.picker = picker;
            this.clipboard = clipboard;
            this.run = run;
        }

        public override string Note
        {
            get { return "Marque uma área da tela"; }
        }

        public override void Use(IntPtr front, ISay say)
        {
            picker.Area(image => run.Work("ler texto", () =>
                {
                    string text,
                        error = null;
                    try
                    {
                        using (image)
                            text = ScreenText.Read(image).Trim();
                    }
                    catch (InvalidOperationException ex)
                    {
                        text = "";
                        error = ex.Message;
                    }
                    run.Screen(() =>
                    {
                        if (text == "")
                        {
                            say.Say("Nenhum texto encontrado", error ?? "Marque uma área com letras");
                            return;
                        }
                        clipboard.Put(text);
                        say.Say("Texto copiado", text.Replace("\r\n", " "));
                    });
                }));
        }
    }
}
