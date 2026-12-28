using System;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    sealed class ColorTool : Tool
    {
        readonly IPicker picker;
        readonly IClipboard clipboard;

        public ColorTool(IPicker picker, IClipboard clipboard)
            : base("dropper", "Conta-gotas")
        {
            this.picker = picker;
            this.clipboard = clipboard;
        }

        public override string Note
        {
            get { return "Pega a cor sob o ponteiro"; }
        }

        public override void Use(IntPtr front, ISay say)
        {
            picker.Color(c =>
            {
                string hex = "#" + (c.ToArgb() & 0xFFFFFF).ToString("X6");
                clipboard.Put(hex);
                say.Say("Cor " + hex + " copiada", "RGB " + c.R + ", " + c.G + ", " + c.B);
            });
        }
    }
}
