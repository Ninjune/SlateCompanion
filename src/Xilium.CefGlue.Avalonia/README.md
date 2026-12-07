# Xilium.CefGlue.Avalonia (vendored)

The Avalonia control of [CefGlue](https://github.com/Deon-Berlin/CefGlue) (package `CefGlue.Next.Avalonia` 156.8078.80,
source at commit `7b75d2f3`), MIT licensed (`LICENSE.txt`), kept here because the published package is built for
Avalonia 11 and doesn't load with Avalonia 12. The assembly keeps its name: `Xilium.CefGlue.Common` gives it access to
its internals by that name.

Changes for Avalonia 12:

- `AvaloniaBrowserProcessHandler`: Chromium's message-pump work is scheduled with a `DispatcherTimer` (no ReactiveUI).
- `AvaloniaControl`: `FocusChangedEventArgs` for focus events; `ContextMenu.Placement`.
- `ExtendedAvaloniaPopup`: `WindowDecorations.None`.
- `ExtendedAvaloniaNativeControlHost`, `AvaloniaOffScreenControlHost`: bounds and window state are followed with
  `PropertyChanged` instead of property observables; scaling comes from `TopLevel.RenderScaling`.
- `AvaloniaPopup`: shown with its top-level window as owner.
- Drag and drop between the page and other apps isn't passed on (`StartDrag` and `GetDragData` return nothing).

Slate Companion uses it with windowless (offscreen) rendering only; see `src/SlateCompanion/Core/Chromium.cs`.
