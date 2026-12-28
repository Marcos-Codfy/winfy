using System;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>25 minutos de foco, com aviso e som no fim.</summary>
    sealed class FocusTool : Tool
    {
        const int Minutes = 25;
        DateTime end;

        public FocusTool()
            : base("timer", "Cronômetro") { }

        public override string Note
        {
            get { return On ? "Faltam " + (int)Math.Ceiling((end - DateTime.UtcNow).TotalMinutes) + " min" : "Foco de 25 minutos"; }
        }
        public override bool On
        {
            get { return end != default(DateTime); }
        }

        public override void Use(IntPtr front, ISay say)
        {
            if (On)
            {
                end = default(DateTime);
                say.Say("Foco encerrado", "");
                return;
            }
            end = DateTime.UtcNow.AddMinutes(Minutes);
            say.Say("Foco de 25 minutos começou", "Termina às " + DateTime.Now.AddMinutes(Minutes).ToString("HH:mm"));
        }

        public override void Second(ISay say)
        {
            if (!On || DateTime.UtcNow < end)
                return;
            end = default(DateTime);
            System.Media.SystemSounds.Exclamation.Play();
            say.Say("Os 25 minutos acabaram", "Hora de uma pausa");
        }
    }
}
