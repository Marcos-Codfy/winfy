using System;
using Winfy.App.Infrastructure;
using Winfy.Pointer.Application;
using Winfy.Theme.Application;

namespace Winfy.App.Presentation
{
    /// <summary>O que a janela usa para atender a página. É montado em Program.cs.</summary>
    sealed class WindowServices
    {
        public ICursors Cursors;
        public ThemeService Theme;
        public IComputer Computer;
        public ConfigStore Configs;
        public IStepLog Steps;
        public Action<Exception> Log;
        public bool Admin;
    }
}
