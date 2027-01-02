# Web build

## Build and play on this PC

Close the Unity editor for the folder you build, then:

```powershell
.\tools\build-web.ps1
```

```powershell
node tools\serve-web.js
```

Open http://localhost:8070. The build lands in `C:\UnityBuilds\web`, the log in
`C:\UnityBuilds\web-logs`. Add `-Development` for a development build.
Opening `index.html` as a file does not work.

## What a host must do

The files are Brotli-compressed with no fallback in the loader, so a host must:

- serve over HTTPS (localhost is fine for testing);
- send `Content-Encoding: br` for every `.br` file;
- send the type of the file inside: `application/wasm`, `application/javascript`,
  `application/octet-stream` for `.data`.

A host where you cannot set headers, such as GitHub Pages, needs
**Decompression Fallback** turned on in Player Settings (slower start).

## Rules for code that runs in a browser

- No `Task.Delay`, `Task.Run`, threads or `System.Threading.Timer`: the tab hangs
  or the timer never fires. Wait with a `Task.Yield()` loop or a coroutine.
- Copy text with `FlagBandits.UI.SystemClipboard.Copy`.
- `Application.Quit` does nothing: hide Quit buttons.
- Call `PlayerPrefs.Save()` after writing: a closed tab gives no quit event.

## Audit of 2027-01-02 (from reading code, not yet tested in a browser)

Line numbers are those of `main` at `0d213df`.

### Fixed

| Problem | Where |
| --- | --- |
| `Task.Delay` would freeze the tab when joining before other players had arrived | `NetworkBootstrap.cs:413` |
| Copy buttons did not reach the browser clipboard | `RoomManager.cs:428`, `PrivateRoomController.cs:430` |
| 60 FPS cap driven by a timer instead of the browser's own pace | `SettingsStore.cs:154` |

### Already handled

- No Quit popup or age-question close button on web: `MenuController.cs:482`,
  `AgeGateUI.cs:48`.
- The real-money shop is hidden on web: `EconomySettings.cs:86`.
- Game code only reads or writes files in editor scripts.
  `NetworkRoomState.cs:619` only cuts up a string.
- Saved values are written with `PlayerPrefs.Save()` straight away.
- No game key uses Ctrl or Alt, so none of them is a browser shortcut.
- Weapon test keys F6–F8 are editor-only: `WeaponLoadout.cs:148`.

### To check or improve, worst first

1. **A hidden tab stalls the match.** Browsers run background tabs about once a
   second, and the Master Client runs flags, bots and timer. Proposal (STRONG
   tier): when its page is hidden, pass the role on with
   `NetworkRunner.SetMasterClient`, and test that the match carries on.
2. **Esc with a locked mouse.** The browser probably keeps the first Esc for
   itself, so the pause menu needs a second press (`ThirdPersonCamera.cs:229`,
   `GameHudUI.cs:144`). Proposal: open the menu when the mouse lock is lost.
3. **Touch laptops** switch to phone controls after one touch and stay there
   (`MobileInputState.cs:31`, `MobileControlsUI.cs:326`).
4. **Web page**: Unity's default template, a fixed 960×600 box with a Unity
   footer on desktop, and no landscape lock on phones. Proposal: own template
   that fills the window.
5. **Errors are harder to see.** Only explicitly thrown exceptions are caught on
   web, so a null reference is not reported the way it is in the editor.
6. **Memory**: starts at 32 MB and may grow to 2048 MB. Check a low-end phone.
7. **Photon** must connect through secure WebSockets.
8. **Shaders** found by name at run time must be in the build:
   `NetworkGrenade.cs:385`, `PlayerShooter.cs:62`, `WeaponLoadout.cs:385`,
   `WeaponVisuals.cs:125`, `NetworkMortar.cs:852`, `NetworkPickup.cs:343`,
   `NetworkShooter.cs:45`, `BotLeavePuff.cs:60`.
9. **Fonts** are filled in at run time: check for missing letters.
10. **Saved data** (age answer, name, coins, settings) lives in browser storage
    and is gone if the player clears site data.
11. **Size**: `com.unity.visualscripting` and `com.unity.timeline` are installed;
    check in the build log whether they add to the download.

Sound is blocked until the first click. The menus are clicked before a match, so
match sound should work.
