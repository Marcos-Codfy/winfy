using System;
using System.IO;

namespace Winfy.Common
{
    /// <summary>Registro de erros em erros.log. É a única pista do que falhou no processo da barra, que não mostra janelas.</summary>
    public sealed class ErrorLog
    {
        readonly string file;

        public ErrorLog(string dataDir)
        {
            file = Path.Combine(dataDir, "erros.log");
        }

        public void Write(Exception ex)
        {
            File.AppendAllText(file, DateTime.Now + " " + ex + Environment.NewLine);
        }
    }
}
