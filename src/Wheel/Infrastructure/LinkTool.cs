using System;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Abre um recurso do Windows pelo link dele. Funciona até com um programa de administrador na frente.</summary>
    sealed class LinkTool : Tool
    {
        readonly string note,
            link;

        public LinkTool(string icon, string name, string note, string link)
            : base(icon, name)
        {
            this.note = note;
            this.link = link;
        }

        public override string Note
        {
            get { return note; }
        }

        public override void Use(IntPtr front, ISay say)
        {
            try
            {
                using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(link) { UseShellExecute = true })) { }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                say.Say("Não foi possível abrir", "Falta a Ferramenta de Captura do Windows");
            }
        }
    }
}
