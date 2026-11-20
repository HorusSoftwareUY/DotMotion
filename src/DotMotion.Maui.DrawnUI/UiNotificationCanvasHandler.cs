using System.Collections.Concurrent;
using Microsoft.Maui.Handlers;

namespace DotMotion.Rendering;

// A canvas can reach its handler both through CLR notifications and directly from
// BindableObject.OnBindablePropertySet. Protect both routes, including startup and
// resizing. A per-handler mapper also keeps its lazy cache out of MAUI's shared
// ContentView mapper. The chain still reads the app's normal ContentView mappings.
internal sealed class UiNotificationCanvasHandler : ContentViewHandler
{
    readonly ConcurrentDictionary<string, byte> _pending = new();
    int _scheduled;

    public UiNotificationCanvasHandler()
        : base(new PropertyMapper<IContentView, ContentViewHandler>(ContentViewHandler.Mapper)) { }

    // The generic ViewHandler.VirtualView getter throws once disconnected.
    // Read the nullable interface property before deciding whether a queued
    // notification still has a live recipient (MAUI 10.0.80).
    public override void UpdateValue(string property)
    {
        if (((IElementHandler)this).VirtualView is not DrawnDrawingSurface.UiNotificationCanvas canvas || canvas.IsDisposed || canvas.IsDisposing) return;
        if (canvas.Dispatcher.IsDispatchRequired)
        {
            _pending.TryAdd(property, 0);
            if (Interlocked.Exchange(ref _scheduled, 1) == 0) canvas.Dispatcher.Dispatch(Drain);
            return;
        }
        base.UpdateValue(property);
    }

    void Drain()
    {
        Interlocked.Exchange(ref _scheduled, 0);
        if (((IElementHandler)this).VirtualView is not DrawnDrawingSurface.UiNotificationCanvas canvas ||
            canvas.IsDisposed || canvas.IsDisposing || !ReferenceEquals(canvas.Handler, this))
        {
            _pending.Clear();
            return;
        }
        foreach (var property in _pending.Keys)
            if (_pending.TryRemove(property, out _)) base.UpdateValue(property);
    }
}
