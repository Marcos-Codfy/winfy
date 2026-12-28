using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Documentos pelo Word instalado, em uma cópia própria e invisível. Macros não rodam.</summary>
    sealed class WordConverter : IConverter
    {
        public bool Handles(FileKind kind, string format)
        {
            return kind == FileKind.Word;
        }

        public string[] Convert(string source, string format, string target, Action<double> progress, CancellationToken stop)
        {
            var type = Type.GetTypeFromProgID("Word.Application");
            if (type == null)
                throw new InvalidOperationException("Documentos precisam do Word instalado.");
            object word = null,
                documents = null,
                document = null;
            string folder = Path.GetDirectoryName(target),
                stem = Path.GetFileNameWithoutExtension(target);
            try
            {
                word = Activator.CreateInstance(type);
                progress(.3);
                stop.ThrowIfCancellationRequested();
                Set(word, "Visible", false);
                Set(word, "DisplayAlerts", 0);
                Set(word, "AutomationSecurity", 3);
                documents = Get(word, "Documents");
                // Com uma senha qualquer, documento protegido dá erro em vez de abrir uma pergunta escondida.
                document = Call(documents, "Open", source, false, true, false, "winfy");
                progress(.6);
                stop.ThrowIfCancellationRequested();
                if (format == "pdf")
                    Call(document, "ExportAsFixedFormat", target, 17);
                else if (format == "txt")
                    Call(document, "SaveAs2", target, 7, false, "", false, "", false, false, false, false, false, 65001);
                else
                {
                    var web = Get(document, "WebOptions");
                    Set(web, "Encoding", 65001);
                    Marshal.ReleaseComObject(web);
                    Call(document, "SaveAs2", target, 10);
                }
            }
            catch (TargetInvocationException ex)
            {
                if (File.Exists(target))
                    File.Delete(target);
                throw new InvalidOperationException(
                    "O Word não abriu o documento: " + (ex.InnerException ?? ex).Message.Split('\r', '\n')[0]
                );
            }
            finally
            {
                try
                {
                    if (document != null)
                        Call(document, "Close", 0);
                }
                catch (TargetInvocationException) { }
                try
                {
                    if (word != null)
                        Call(word, "Quit", 0);
                }
                catch (TargetInvocationException) { }
                foreach (var o in new[] { document, documents, word })
                    if (o != null)
                        Marshal.ReleaseComObject(o);
            }
            // A página para navegador guarda as imagens em uma pasta ao lado.
            return new[] { target }
                .Concat(
                    format == "html"
                        ? Directory
                            .GetDirectories(folder, stem + "_*")
                            .Where(d => new[] { "_arquivos", "_files", "_ficheiros" }.Any(x => d.EndsWith(stem + x)))
                        : new string[0]
                )
                .ToArray();
        }

        static object Get(object o, string name)
        {
            return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null);
        }

        static void Set(object o, string name, object value)
        {
            o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new[] { value });
        }

        static object Call(object o, string name, params object[] a)
        {
            return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, a);
        }
    }
}
