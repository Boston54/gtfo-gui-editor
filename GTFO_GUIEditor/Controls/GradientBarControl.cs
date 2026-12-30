using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using GTFO_GUIEditor.Models;

namespace GTFO_GUIEditor.Controls;

public class GradientBarControl : Control
{
    public static readonly StyledProperty<AppearanceSettings?> AppearanceProperty =
        AvaloniaProperty.Register<GradientBarControl, AppearanceSettings?>(nameof(Appearance));

    public AppearanceSettings? Appearance
    {
        get => GetValue(AppearanceProperty);
        set => SetValue(AppearanceProperty, value);
    }

    private const double HandleWidth = 14.0;
    private const double HandleHeight = 32.0;
    private const double TrackHeight = 24.0;
    private const double CornerRadius = 4.0;
    private const double HandleCornerRadius = 3.0;
    private const double SelectedOuterThickness = 2.5;
    private const double SelectedInnerInset = 1.5;
    private const double UnselectedOuterThickness = 1.5;
    private const double UnselectedInnerInset = 0.5;

    // Drawing resources are immutable and shared, so Render does not allocate them per frame.
    private static readonly IPen TrackPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44)), 1.0);
    private static readonly IPen SelectedOuterPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(0x00, 0xA2, 0xFF)), SelectedOuterThickness);
    private static readonly IPen SelectedInnerPen = new ImmutablePen(new ImmutableSolidColorBrush(Colors.White), 1.0);
    private static readonly IPen UnselectedOuterPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A)), UnselectedOuterThickness);
    private static readonly IPen UnselectedInnerPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)), 1.0);

    private GradientKeyframe? _draggingKeyframe;
    private bool _isDragging;
    private AppearanceSettings? _hookedAppearance;
    private ObservableCollection<GradientKeyframe>? _hookedGradient;

    static GradientBarControl()
    {
        AffectsRender<GradientBarControl>(AppearanceProperty);
    }

    public GradientBarControl()
    {
        ClipToBounds = false;
        Cursor = new Cursor(StandardCursorType.Hand);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AppearanceProperty)
        {
            UnhookAppearance(_hookedAppearance);
            HookAppearance(change.GetNewValue<AppearanceSettings?>());
            InvalidateVisual();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        HookAppearance(Appearance);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        UnhookAppearance(_hookedAppearance);
        _isDragging = false;
        _draggingKeyframe = null;
    }

    private void HookAppearance(AppearanceSettings? appearance)
    {
        if (appearance == null || appearance == _hookedAppearance) return;

        UnhookAppearance(_hookedAppearance);
        _hookedAppearance = appearance;

        _hookedAppearance.PropertyChanged += OnAppearancePropertyChanged;
        HookGradient(_hookedAppearance.HeightmapGradient);
    }

    private void UnhookAppearance(AppearanceSettings? appearance)
    {
        if (appearance == null) return;

        appearance.PropertyChanged -= OnAppearancePropertyChanged;
        if (_hookedAppearance == appearance)
        {
            UnhookGradient();
            _hookedAppearance = null;
        }
    }

    // The gradient collection can be replaced on the settings object, so track the instance we
    // actually subscribed to rather than reading the live property when unsubscribing.
    private void HookGradient(ObservableCollection<GradientKeyframe>? gradient)
    {
        UnhookGradient();
        if (gradient == null) return;

        _hookedGradient = gradient;
        gradient.CollectionChanged += OnGradientCollectionChanged;
        foreach (var kf in gradient)
        {
            kf.PropertyChanged += OnKeyframePropertyChanged;
        }
    }

    private void UnhookGradient()
    {
        if (_hookedGradient == null) return;

        _hookedGradient.CollectionChanged -= OnGradientCollectionChanged;
        foreach (var kf in _hookedGradient)
        {
            kf.PropertyChanged -= OnKeyframePropertyChanged;
        }
        _hookedGradient = null;
    }

    private void OnAppearancePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppearanceSettings.HeightmapGradient) && _hookedAppearance != null)
        {
            HookGradient(_hookedAppearance.HeightmapGradient);
        }
        InvalidateVisual();
    }

    private void OnGradientCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            // Reset does not report removed items; resubscribe from scratch.
            HookGradient(_hookedGradient);
            InvalidateVisual();
            return;
        }

        if (e.NewItems != null)
        {
            foreach (GradientKeyframe kf in e.NewItems)
            {
                kf.PropertyChanged += OnKeyframePropertyChanged;
            }
        }
        if (e.OldItems != null)
        {
            foreach (GradientKeyframe kf in e.OldItems)
            {
                kf.PropertyChanged -= OnKeyframePropertyChanged;
            }
        }
        InvalidateVisual();
    }

    private void OnKeyframePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        double w = Bounds.Width;
        double h = Bounds.Height;
        if (w <= 0 || h <= 0) return;

        double trackY = (h - TrackHeight) / 2.0;
        var trackRect = new Rect(0, trackY, w, TrackHeight);

        // Draw track with gradient background
        var trackBrush = Appearance?.HeightmapGradientBrush ?? Brushes.DarkSlateGray;
        context.DrawRectangle(trackBrush, TrackPen, new RoundedRect(trackRect, CornerRadius));

        var keyframes = Appearance?.HeightmapGradient;
        if (keyframes == null || keyframes.Count == 0)
            return;

        double effectiveWidth = Math.Max(0.0, w - HandleWidth);
        double handleY = (h - HandleHeight) / 2.0;

        var selected = Appearance!.SelectedKeyframe;
        bool selectedIsPresent = false;

        // Draw unselected handles first, then the selected handle on top
        for (int i = 0; i < keyframes.Count; i++)
        {
            var kf = keyframes[i];
            if (kf == selected)
            {
                selectedIsPresent = true;
                continue;
            }
            DrawHandle(context, kf, effectiveWidth, handleY, isSelected: false);
        }

        if (selected != null && selectedIsPresent)
        {
            DrawHandle(context, selected, effectiveWidth, handleY, isSelected: true);
        }
    }

    private static void DrawHandle(DrawingContext context, GradientKeyframe kf, double effectiveWidth, double handleY, bool isSelected)
    {
        double x = Math.Clamp(kf.Position, 0.0, 1.0) * effectiveWidth;
        var handleRect = new Rect(x, handleY, HandleWidth, HandleHeight);
        var roundedRect = new RoundedRect(handleRect, HandleCornerRadius);

        // Fill with keyframe color
        context.DrawRectangle(new ImmutableSolidColorBrush(kf.Color), null, roundedRect);

        if (isSelected)
        {
            // Outer accent border
            context.DrawRectangle(null, SelectedOuterPen, roundedRect);

            // Inner contrast white border
            var innerRect = new Rect(x + SelectedInnerInset, handleY + SelectedInnerInset,
                Math.Max(1.0, HandleWidth - 2 * SelectedInnerInset), Math.Max(1.0, HandleHeight - 2 * SelectedInnerInset));
            context.DrawRectangle(null, SelectedInnerPen, new RoundedRect(innerRect, Math.Max(1.0, HandleCornerRadius - 1.0)));
        }
        else
        {
            // Dark outer outline
            context.DrawRectangle(null, UnselectedOuterPen, roundedRect);

            // Light inner border
            var innerRect = new Rect(x + UnselectedInnerInset, handleY + UnselectedInnerInset,
                Math.Max(1.0, HandleWidth - 2 * UnselectedInnerInset), Math.Max(1.0, HandleHeight - 2 * UnselectedInnerInset));
            context.DrawRectangle(null, UnselectedInnerPen, new RoundedRect(innerRect, Math.Max(1.0, HandleCornerRadius - 0.5)));
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        var currentPoint = e.GetCurrentPoint(this);
        if (!currentPoint.Properties.IsLeftButtonPressed || Appearance?.HeightmapGradient == null)
            return;

        var p = e.GetPosition(this);
        double effectiveWidth = Math.Max(1.0, Bounds.Width - HandleWidth);
        double handleY = (Bounds.Height - HandleHeight) / 2.0;

        var keyframes = Appearance.HeightmapGradient.ToList();
        GradientKeyframe? hit = null;

        // Check if selected keyframe was clicked first
        if (Appearance.SelectedKeyframe != null && keyframes.Contains(Appearance.SelectedKeyframe))
        {
            double x = Math.Clamp(Appearance.SelectedKeyframe.Position, 0.0, 1.0) * effectiveWidth;
            var r = new Rect(x - 2, handleY - 2, HandleWidth + 4, HandleHeight + 4);
            if (r.Contains(p))
            {
                hit = Appearance.SelectedKeyframe;
            }
        }

        // Check remaining keyframes in reverse order
        if (hit == null)
        {
            for (int i = keyframes.Count - 1; i >= 0; i--)
            {
                var kf = keyframes[i];
                double x = Math.Clamp(kf.Position, 0.0, 1.0) * effectiveWidth;
                var r = new Rect(x - 2, handleY - 2, HandleWidth + 4, HandleHeight + 4);
                if (r.Contains(p))
                {
                    hit = kf;
                    break;
                }
            }
        }

        if (hit != null)
        {
            Appearance.SelectedKeyframe = hit;
            _draggingKeyframe = hit;
            _isDragging = true;
            e.Pointer.Capture(this);
            e.Handled = true;
            InvalidateVisual();
        }
        else if (keyframes.Count > 0)
        {
            // Clicked on track: select closest keyframe
            var closest = keyframes.OrderBy(k => Math.Abs(k.Position * effectiveWidth + HandleWidth / 2.0 - p.X)).First();
            Appearance.SelectedKeyframe = closest;
            _draggingKeyframe = closest;
            _isDragging = true;
            e.Pointer.Capture(this);
            e.Handled = true;
            InvalidateVisual();
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_isDragging && _draggingKeyframe != null && Appearance != null)
        {
            var p = e.GetPosition(this);
            double effectiveWidth = Math.Max(1.0, Bounds.Width - HandleWidth);
            double newPos = Math.Clamp((p.X - HandleWidth / 2.0) / effectiveWidth, 0.0, 1.0);
            _draggingKeyframe.Position = Math.Round(newPos, 3);
            e.Handled = true;
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (_isDragging)
        {
            _isDragging = false;
            _draggingKeyframe = null;
            e.Pointer.Capture(null);
            e.Handled = true;
            InvalidateVisual();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        _isDragging = false;
        _draggingKeyframe = null;
        InvalidateVisual();
    }
}
