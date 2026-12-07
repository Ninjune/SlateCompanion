using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;

namespace SlateCompanion.UI;

/// <summary>
/// Dragging things inside the app (an ingredient into the cooking pot, a weapon onto Link, an item onto a loadout
/// slot): press and move to drag, press and let go without moving to click. Drop targets light up while something
/// they take is over them.
/// The app does the dragging itself, not the system's drag and drop: what's dragged follows the pointer as a picture,
/// the pointer stays an ordinary hand, and nothing shows a "not allowed" sign while it passes over the rest of the
/// window (the system's drag showed one everywhere but on a drop target, and on some systems even there).
/// </summary>
public static class Drag
{
    /// <summary>(kept for the window's file drop, which leaves the app's own drags alone)</summary>
    public static readonly DataFormat<string> Item = DataFormat.CreateInProcessFormat<string>("slatecompanion-item");

    sealed record DropTarget(Border Border, Func<string, bool> Accepts, Action<string> Drop, Action<bool> Light);
    static readonly List<WeakReference<DropTarget>> targets = [];
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Border, DropTarget> keep = new();

    /// <summary>
    /// Makes <paramref name="c"/> draggable with <paramref name="payload"/>; a click without moving calls
    /// <paramref name="click"/>. <paramref name="picture"/> is what follows the pointer (else a picture of the control).
    /// </summary>
    public static void Source(Control c, string payload, Action? click = null, IImage? picture = null)
    {
        IPointer? pointer = null;
        Point start = default;
        bool dragging = false;
        Control? ghost = null;
        Panel? layer = null;
        DropTarget? over = null;
        c.Cursor = new Cursor(StandardCursorType.Hand);

        void End(bool drop)
        {
            if (ghost != null && layer != null) layer.Children.Remove(ghost);
            ghost = null; layer = null;
            c.Opacity = 1;
            var t = over; over = null;
            t?.Light(false);
            if (drop && t != null && t.Accepts(payload)) t.Drop(payload);
            dragging = false;
            if (pointer?.Captured == c) pointer.Capture(null);
            pointer = null;
        }

        c.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(c).Properties.IsLeftButtonPressed) return;
            pointer = e.Pointer; start = e.GetPosition(c); dragging = false;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel | Avalonia.Interactivity.RoutingStrategies.Bubble, true);

        c.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (pointer == null || e.Pointer != pointer) return;
            if (!dragging)
            {
                var p = e.GetPosition(c);
                if (Math.Abs(p.X - start.X) + Math.Abs(p.Y - start.Y) < 6) return;
                if (OverlayLayer.GetOverlayLayer(c) is not { } ol) return;
                dragging = true;
                layer = ol;
                pointer.Capture(c);  // (the moves and the release come here, wherever the pointer goes)
                ghost = Ghost(c, picture);
                layer.Children.Add(ghost);
                c.Opacity = 0.5;
            }
            if (ghost == null || layer == null) return;
            var at = e.GetPosition(layer);
            Canvas.SetLeft(ghost, at.X - ghost.Width / 2);
            Canvas.SetTop(ghost, at.Y - ghost.Height / 2);
            var now = TargetAt(c, e, payload);
            if (now != over) { over?.Light(false); over = now; over?.Light(true); }
            e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel | Avalonia.Interactivity.RoutingStrategies.Bubble, true);

        c.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (dragging) { End(drop: true); e.Handled = true; return; }
            // Only a source with a click of its own takes the release: marking it handled otherwise (this runs in the
            // tunnel phase, before the controls inside) kept buttons inside the card, like a pouch item's Equip, from
            // ever getting their click.
            if (pointer != null && click != null) { pointer = null; click(); e.Handled = true; }
            pointer = null;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel | Avalonia.Interactivity.RoutingStrategies.Bubble, true);

        // the pointer taken away (another window, Escape on some systems): the drag ends where it is, dropping nothing
        c.AddHandler(InputElement.PointerCaptureLostEvent, (_, _) => { if (dragging) End(drop: false); }, Avalonia.Interactivity.RoutingStrategies.Direct, true);
        c.KeyDown += (_, e) => { if (dragging && e.Key == Key.Escape) { End(drop: false); e.Handled = true; } };
        c.DetachedFromVisualTree += (_, _) => { if (dragging) End(drop: false); };
    }

    /// <summary>What follows the pointer: the item's picture, or a picture of the whole control, a little see-through.</summary>
    static Control Ghost(Control c, IImage? picture)
    {
        IImage? img = picture;
        double w, h;
        if (img != null) { w = h = 56; }
        else
        {
            w = Math.Max(1, c.Bounds.Width); h = Math.Max(1, c.Bounds.Height);
            var scale = TopLevel.GetTopLevel(c)?.RenderScaling ?? 1;
            var rtb = new RenderTargetBitmap(new PixelSize((int)Math.Ceiling(w * scale), (int)Math.Ceiling(h * scale)), new Vector(96 * scale, 96 * scale));
            rtb.Render(c);
            img = rtb;
        }
        return new Border
        {
            Width = w + 8, Height = h + 8, Padding = new Thickness(4), CornerRadius = new CornerRadius(picture != null ? 32 : 10),
            Background = picture != null ? new SolidColorBrush(Look.Parse("#C0071116")) : null,
            BorderBrush = picture != null ? Ui.Brush("Glow") : null, BorderThickness = new Thickness(picture != null ? 1.5 : 0),
            Opacity = 0.9, IsHitTestVisible = false,
            BoxShadow = BoxShadows.Parse("0 6 18 0 #80000000"),
            Child = new Image { Source = img, Stretch = Stretch.Uniform },
        };
    }

    /// <summary>The drop target under the pointer that takes this payload (a target of the same window, showing).</summary>
    static DropTarget? TargetAt(Control source, PointerEventArgs e, string payload)
    {
        var top = TopLevel.GetTopLevel(source);
        lock (targets)
        {
            targets.RemoveAll(w => !w.TryGetTarget(out _));
            foreach (var w in targets)
            {
                if (!w.TryGetTarget(out var t) || !t.Border.IsEffectivelyVisible || TopLevel.GetTopLevel(t.Border) != top) continue;
                var p = e.GetPosition(t.Border);
                if (p.X >= 0 && p.Y >= 0 && p.X < t.Border.Bounds.Width && p.Y < t.Border.Bounds.Height && t.Accepts(payload)) return t;
            }
        }
        return null;
    }

    /// <summary>Makes <paramref name="target"/> take drops it <paramref name="accepts"/>; <paramref name="drop"/> gets the payload.</summary>
    public static void Target(Border target, Func<string, bool> accepts, Action<string> drop)
    {
        IBrush? before = null;
        bool lit = false;
        void Light(bool on)
        {
            if (on == lit) return;
            lit = on;
            if (on) { before = target.BorderBrush; target.BorderBrush = Ui.Brush("Orange"); }
            else target.BorderBrush = before;
        }
        var t = new DropTarget(target, accepts, drop, Light);
        // (kept alive by the control itself, so the list's weak reference lives exactly as long as the target does)
        keep.AddOrUpdate(target, t);
        lock (targets) targets.Add(new WeakReference<DropTarget>(t));
        target.DetachedFromVisualTree += (_, _) => Light(false);
    }
}
