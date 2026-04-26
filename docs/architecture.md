# SpotWin Architecture

## Runtime Model

SpotWin is an unpackaged WinUI 3 desktop app. It starts without showing a main window, initializes the search index in the background, registers the global keyboard hook, and pre-warms the search window so the first visible activation is fast.

The app uses a tray icon only as a practical control surface for opening or exiting the background process. The tray implementation lives in a small WinForms helper assembly, because enabling WinForms directly in a WinUI 3 project causes the WPF XAML build pipeline to run and fail with `MC6000`.

## Version Choice

The project targets .NET 8 because it is the most conservative WinUI 3 baseline and still matches the current Windows App SDK documentation examples. Windows App SDK 1.8 is the stable channel chosen for production work. .NET 9 does not provide enough value here to justify taking on extra tooling variance. Moving to .NET 10 LTS later should be straightforward once WinUI tooling in the target environment is validated.

## Hotkey Strategy

`RegisterHotKey` cannot represent a modifier-only chord such as `Win + Alt`; it requires a non-modifier virtual key. SpotWin therefore uses `WH_KEYBOARD_LL`.

The hook does not immediately fire when both modifiers are down. It schedules a short debounce and cancels if any non-modifier key appears first. That keeps common `Win + Alt + key` shortcuts available to other apps. Once the pure chord is accepted, the service suppresses the modifier key-up messages so Windows does not open the Start menu or menu focus as a side effect.

Some Windows-reserved or elevated-app scenarios may still take precedence. The app does not request `uiAccess`, because that would require signing and installation in a trusted location and is not worth the security and deployment cost for the MVP.

## Search Strategy

The MVP uses a lightweight in-process index:

- Start Menu shortcuts from the current user and all-users program folders.
- A curated list of Windows settings URIs.
- User files from Desktop, Documents, and Downloads, capped to avoid background CPU and IO spikes.

This keeps activation fast and avoids the COM/OLE DB deployment surface of Windows Search for the first version. A later provider can add Windows Search API queries behind the same `SearchIndexService` boundary for deeper file coverage.

## Windowing

The WinUI window is created once and hidden between activations. This trades a small amount of memory for a much better hotkey-to-input latency profile. The top-level HWND is configured as a tool window, borderless, rounded, and topmost during activation, then hidden on `Esc` or deactivation.

## Packaging

Unpackaged WinUI 3 apps cannot be published as a single-file executable. The project uses a self-contained publish profile and a WiX MSI scaffold that installs the publish directory. This avoids requiring end users to install .NET or Windows App Runtime separately.
