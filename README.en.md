<h1 align="center"><img src="docs/mark.svg" alt="" width="42" align="absmiddle"> Shrimpen</h1>

<p align="center">Twelve little shrimp-chickens that perch on your Windows desktop.</p>

<p align="center">
  <a href="https://github.com/YibaiWu/Shrimpen/actions/workflows/windows.yml" title="View the Windows build and tests"><img src="docs/platform.svg" height="20" alt="Windows x64 · C# · .NET Framework 4.8"></a>
</p>

<p align="center">
  <a href="https://github.com/YibaiWu/Shrimpen/releases/latest/download/Shrimpen.exe"><strong>Download for Windows</strong></a> ·
  <a href="https://github.com/YibaiWu/Shrimpen/releases/latest">v0.2.1 release notes</a> ·
  <a href="https://github.com/YibaiWu/Shrimpen/releases/latest/download/Shrimpen-Demo.mp4">42-second demo</a> ·
  <a href="README.md">简体中文</a>
</p>

<p align="center">
  <img src="docs/perch.gif" width="800" alt="A shrimp-chicken jumps onto Notepad, rides along and slips back down to the taskbar">
  <br><sub>Drag the window slowly and your pet rides along. Move it too fast and it tumbles back to the taskbar.</sub>
</p>

## Meet your first Shrimpen

Run `Shrimpen.exe`. Pick a pet on the right page of the journal, then drag it out of the photo on the left. Click **跳上窗口** to make it hop onto a window. If it needs more headroom, move the window down a little.

<table>
  <tr><th width="50%">Drag a pet out of the journal</th><th width="50%">Type a greeting</th></tr>
  <tr>
    <td align="center"><img src="docs/album.gif" width="100%" alt="A mint-green Shrimpen leaves the photo, floats and returns"></td>
    <td align="center"><img src="docs/typing.gif" width="100%" alt="An egg tart Shrimpen echoes letters and turns one into a chirp"></td>
  </tr>
  <tr>
    <td>Browsing the journal only previews a pet. Drag it back into the book to put it away.</td>
    <td>Letters pop up first. Some turn into chirps. With sound on, Space, Enter and Backspace each trigger a call.</td>
  </tr>
</table>

## Build a flock

Choose **放养** on the left page, then drag pets from the photo or the portrait grid. Dragging a second pet out during play also starts a flock. Each of the twelve pets can join once. A green dot marks each pet on the desktop.

To put one pet away, drag it back into the journal, click its empty photo or right-click it and choose **收回**. Use **全部收回** to bring them all home. If you exit in flock mode, the app remembers your selection, including an empty desktop.

<img src="docs/flock.png" width="800" alt="The journal shows 12 of 12 pets lined up on a demo taskbar">

Right-click a pet to adjust size or volume. Choose **无重力** to leave pets where you drop them, or **漫游** to select a group in advance. With click-through on, hold <kbd>Alt</kbd> to grab a pet.

## Pick a lead singer

Enable **桌面键盘跟随** and **轻声鸡鸣** in the journal’s **学舌** tab. The first desktop pet responds to your typing, even after others join. Right-click another pet and choose **让它领唱** to change singers. If you return the singer to the journal, a remaining pet takes over.

You can adjust the interval between ordinary typing sounds. Backspace, Enter and Space each trigger an immediate call, once per press. Holding a key down won't repeat the call.

You can also download the [offline field guide](https://github.com/YibaiWu/Shrimpen/releases/latest/download/Shrimpen.html) and open it in a browser. Switch between twelve scenes, hear the calls and watch individual chapters of the demo.

## Running the app

- **Requirements** — Windows 10 or 11 x64 with .NET Framework 4.8 is recommended. The portable app and field guide use Simplified Chinese. This preview is unsigned. The [release page](https://github.com/YibaiWu/Shrimpen/releases/latest) includes SHA-256 checksums.
- **Privacy** — Desktop keyboard reactions and sound are off by default. When enabled, letter keys pressed in other apps can appear above your pet. Key events stay on your device and are never logged. Some apps may not identify password fields correctly. Turn off keyboard reactions before typing sensitive information or sharing your screen.
- **Exit and reset** — Closing the journal leaves the pet running. Left-click its tray icon to reopen the journal or right-click and choose **退出虾鸡桌宠** to quit. After quitting, delete the executable to uninstall. To reset preferences, delete `%LOCALAPPDATA%\ShrimpenYard\quiet-v1.txt`.

## Build from source

Open PowerShell 7 in the repository root on a Windows x64 desktop. The build uses the .NET Framework compiler and embeds the artwork, animations and audio in a single executable.

```powershell
.\build.ps1           # Build and check all 12 pets and 6 calls
.\build\Shrimpen.exe  # Launch the app
```

Run `.\build.ps1 -Test` to rebuild and run the [regression suite](tests/). The [Windows workflow](https://github.com/YibaiWu/Shrimpen/actions/workflows/windows.yml) runs the same tests on pushes to main and pull requests. Release tags are checked against the executable's product version.

<details>
<summary><b>Implementation</b> · Window tracking, animation caching and keyboard input</summary>

- [Rails.cs](src/Rails.cs) walks the window stack to find exposed edges. [World.cs](src/World.cs) accumulates short bursts of movement to decide when a pet loses its footing. Tests simulate drags at 30, 60 and 120 Hz.
- [PetHost.cs](src/PetHost.cs) draws each pet in a separate Win32 layered window. [Actors.cs](src/Actors.cs) decodes 1,440 desktop frames and 576 journal frames on demand, reusing bitmaps to keep the working set small.
- [KeyCaps.cs](src/KeyCaps.cs) handles desktop keyboard events and password-field checks. [AirNotes.cs](src/AirNotes.cs) keeps up to six letter bubbles visible. [Repeat.cs](src/Repeat.cs) limits incidental chirps independently of typing speed.
- To build the [offline guide](showcase/), install Node.js 20 or later and FFmpeg with libwebp. Save the demo as `dist/Shrimpen-Demo.mp4` and run `node showcase/make.mjs`.

</details>

[Journal screenshot](docs/album.png) · [Report an issue](https://github.com/YibaiWu/Shrimpen/issues) · [Code and artwork](NOTICE.md)
