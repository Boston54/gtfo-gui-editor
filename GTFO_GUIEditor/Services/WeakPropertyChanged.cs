using System;
using System.ComponentModel;

namespace GTFO_GUIEditor.Services;

/// <summary>
/// Subscribes to <see cref="INotifyPropertyChanged.PropertyChanged"/> without the source keeping the
/// subscriber alive. Use for long-lived sources (singletons such as editor settings) so short-lived
/// view models can be garbage collected. The relay unsubscribes itself once the target is collected.
/// </summary>
public static class WeakPropertyChanged
{
    /// <param name="handler">Must not capture <paramref name="target"/>; use a static lambda.</param>
    public static void Subscribe<TTarget>(
        INotifyPropertyChanged source,
        TTarget target,
        Action<TTarget, PropertyChangedEventArgs> handler)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(handler);

        var weakTarget = new WeakReference<TTarget>(target);
        PropertyChangedEventHandler? relay = null;
        relay = (_, e) =>
        {
            if (weakTarget.TryGetTarget(out var liveTarget))
            {
                handler(liveTarget, e);
            }
            else
            {
                source.PropertyChanged -= relay;
            }
        };
        source.PropertyChanged += relay;
    }
}
