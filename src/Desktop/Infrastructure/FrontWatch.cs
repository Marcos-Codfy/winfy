using System;
using Winfy.Desktop.Application;

namespace Winfy.Desktop.Infrastructure
{
    sealed class FrontWatch : IFrontWatch
    {
        readonly WinEvents events;
        public event Action Changed = delegate { };

        public FrontWatch()
        {
            events = new WinEvents(w => Changed()).Watch(WinEvents.Foreground).Watch(WinEvents.MoveEnd);
        }

        public void Dispose()
        {
            events.Dispose();
        }
    }
}
