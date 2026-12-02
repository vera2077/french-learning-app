# App icon

Original icon artwork for French Learning, generated locally with Pillow from
`tools/generate_app_icon.py`. No third-party artwork, fonts, or network-fetched
assets are used.

The mark follows the app's paper-and-ink palette: a deep-teal rounded tile,
cream open-book pages, a darker teal book cover/spine, and a restrained
terracotta bookmark.

Files:

- `app-icon.svg` — editable vector source
- `app-icon.png` — 1024×1024 transparent master
- `app-icon.ico` — Windows icon with 16, 24, 32, 48, 64, 128, and 256 px entries

Regenerate from the repository root:

```powershell
python tools\generate_app_icon.py
```

Integration:

- `FrenchLearningApp.csproj` embeds the ICO as the Windows application icon and as a WPF resource.
- `MainWindow.xaml` uses the embedded resource for the window/taskbar icon.
- The portable package embeds the icon in the executable; no separate icon file is required at runtime.

SHA-256:

- `app-icon.ico`: `B67261C5EF01EEF3994857ED476DC8FAB1F6044144098151F42E1EC3564662C9`
- `app-icon.png`: `9C7612300D11BCBB832F33F5FB477F685934F7C333A0D96B08721BC6C1E24C13`
- `app-icon.svg`: `5C3279D652D9E810763718BA48F8C3E49B9888B697184D4D9D377DAC31B4D3AF`
