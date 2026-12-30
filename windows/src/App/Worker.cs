using System;
using System.Collections.Concurrent;
using System.Threading;
using Kit;

namespace Vetrata;

/// Does things one after another on a thread of its own, for work that may have to wait for other programs.
sealed class Worker
{
    readonly BlockingCollection<Action> all = [];
    public Worker(string name)
    {
        var t = new Thread(() => { foreach (var a in all.GetConsumingEnumerable()) try { a(); } catch (Exception e) { Host.Log($"{name}: {e.Message}"); } }) { IsBackground = true, Name = name };
        t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    public void Do(Action a) => all.Add(a);
}
