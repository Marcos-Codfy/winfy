using System;
using System.Runtime.InteropServices;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Pede ao Windows para não apagar a tela nem suspender. Vale enquanto o Winfy estiver aberto.</summary>
    sealed class AwakeTool : Tool
    {
        bool on;

        public AwakeTool()
            : base("awake", "Não dormir") { }

        public override string Note
        {
            get { return on ? "Ligado, clique para desligar" : "O PC não apaga a tela"; }
        }
        public override bool On
        {
            get { return on; }
        }

        public override void Use(IntPtr front, ISay say)
        {
            on = !on;
            SetThreadExecutionState(on ? 0x80000003 : 0x80000000);
            say.Say(on ? "O PC não vai dormir" : "O PC volta a dormir sozinho", on ? "Até você desligar aqui" : "");
        }

        public override void Dispose()
        {
            if (on)
                SetThreadExecutionState(0x80000000);
            on = false;
        }

        [DllImport("kernel32.dll")]
        static extern uint SetThreadExecutionState(uint flags); // vale para a linha de execução da tela, que vive o tempo todo
    }
}
