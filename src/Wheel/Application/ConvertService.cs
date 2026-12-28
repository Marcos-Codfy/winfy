using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Winfy.Tray.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Application
{
    /// <summary>Faz um arquivo novo a partir de outro. Devolve tudo o que criou.</summary>
    interface IConverter
    {
        bool Handles(FileKind kind, string format);

        /// <param name="target">Nome livre na mesma pasta. O arquivo original nunca é alterado.</param>
        string[] Convert(string source, string format, string target, Action<double> progress, CancellationToken stop);
    }

    /// <summary>Manda para a Lixeira.</summary>
    interface IBin
    {
        void Throw(string path);
    }

    enum ConvertStage
    {
        Working,
        Done,
        Cancelled,
        Failed,
        Undone,
    }

    sealed class ConvertStatus
    {
        public ConvertStage Stage;
        public string Title = "",
            Detail = "";
        public double Ratio;
    }

    /// <summary>Fila de conversões: uma por vez, com andamento, cancelar e desfazer.</summary>
    sealed class ConvertService
    {
        sealed class Job
        {
            public string[] Files;
            public Format Format;
        }

        readonly IConverter[] converters;
        readonly IBin bin;
        readonly IRunner run;
        readonly Queue<Job> waiting = new Queue<Job>();
        CancellationTokenSource stop;
        string[] made = new string[0];
        bool busy;

        /// <summary>Andamento, na linha de execução da tela.</summary>
        public event Action<ConvertStatus> Changed = delegate { };
        public bool Busy
        {
            get { return busy; }
        }

        public ConvertService(IConverter[] converters, IBin bin, IRunner run)
        {
            this.converters = converters;
            this.bin = bin;
            this.run = run;
        }

        public void Add(IEnumerable<string> files, Format format)
        {
            var list = files.Where(f => Formats.For(f).Any(x => x.Id == format.Id)).ToArray();
            if (list.Length == 0)
                return;
            waiting.Enqueue(new Job { Files = list, Format = format });
            Next();
        }

        /// <summary>Para a conversão atual e as que esperam. O arquivo pela metade é apagado.</summary>
        public void Cancel()
        {
            waiting.Clear();
            if (stop != null)
                stop.Cancel();
        }

        /// <summary>Manda para a Lixeira o que a última conversão criou.</summary>
        public void Undo()
        {
            var old = made;
            made = new string[0];
            if (old.Length == 0)
                return;
            run.Work(Guid.NewGuid().ToString(), () =>
            {
                foreach (string f in old)
                    bin.Throw(f);
                run.Screen(() =>
                    Changed(
                        new ConvertStatus
                        {
                            Stage = ConvertStage.Undone,
                            Title =
                                old.Length == 1
                                    ? Path.GetFileName(old[0]) + " foi para a Lixeira"
                                    : old.Length + " arquivos foram para a Lixeira",
                        }
                    )
                );
            });
        }

        void Next()
        {
            if (busy || waiting.Count == 0)
                return;
            busy = true;
            made = new string[0];
            var job = waiting.Dequeue();
            var token = (stop = new CancellationTokenSource()).Token;
            Tell(job, 0, 0);
            // Linha própria: uma conversão de minutos não pode segurar a fila das outras tarefas da barra.
            var t = new Thread(() => Run(job, token))
            {
                IsBackground = true,
                Priority = ThreadPriority.BelowNormal,
                Name = "Winfy conversão",
            };
            t.SetApartmentState(ApartmentState.STA);
            t.Start(); // o Word só trabalha assim
        }

        void Run(Job job, CancellationToken token)
        {
            var done = new List<string>();
            string error = null;
            int failed = 0,
                last = 0;
            for (int i = 0; i < job.Files.Length && !token.IsCancellationRequested; i++)
            {
                string file = job.Files[i];
                int index = i;
                try
                {
                    var c = converters.First(x => x.Handles(Formats.KindOf(file), job.Format.Id));
                    string target = Formats.NewName(file, job.Format.Id, p => File.Exists(p) || Directory.Exists(p));
                    done.AddRange(
                        c.Convert(
                            file,
                            job.Format.Id,
                            target,
                            r =>
                            {
                                int now = run.Now;
                                if (now - last < 60)
                                    return;
                                last = now;
                                run.Screen(() => Tell(job, index, r));
                            },
                            token
                        )
                    );
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    failed++;
                    error = ex.Message;
                }
            }
            bool cancelled = token.IsCancellationRequested;
            run.Screen(() => Finish(job, done.ToArray(), failed, error, cancelled));
        }

        void Tell(Job job, int index, double ratio)
        {
            if (!busy)
                return;
            string name = Path.GetFileName(job.Files[index]);
            Changed(
                new ConvertStatus
                {
                    Stage = ConvertStage.Working,
                    Title = name + " para " + job.Format.Name,
                    Detail = job.Files.Length > 1 ? (index + 1) + " de " + job.Files.Length : "",
                    Ratio = (index + Math.Max(0, Math.Min(1, ratio))) / job.Files.Length,
                }
            );
        }

        void Finish(Job job, string[] files, int failed, string error, bool cancelled)
        {
            busy = false;
            made = files;
            stop.Dispose();
            stop = null;
            var s = new ConvertStatus { Ratio = 1 };
            if (cancelled)
            {
                s.Stage = ConvertStage.Cancelled;
                s.Title = "Conversão cancelada";
                s.Detail = files.Length == 0 ? "" : files.Length + " já prontos";
            }
            else if (files.Length == 0)
            {
                s.Stage = ConvertStage.Failed;
                s.Title = "Não deu para converter";
                s.Detail = error;
            }
            else
            {
                s.Stage = ConvertStage.Done;
                s.Title = files.Length == 1 ? Path.GetFileName(files[0]) + " pronto" : files.Length + " arquivos prontos";
                s.Detail = failed > 0 ? failed + " não converteram" : "Na mesma pasta";
            }
            Changed(s);
            Next();
        }

        public void Dispose()
        {
            Cancel();
        }
    }
}
