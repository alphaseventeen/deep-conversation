# Deep Conversation v1.0

A desktop companion that feeds screenshots and speech into DSH, and shows the answer in a subtitle bar.

It does exactly three things: **one key sends the screen in**, **one key sends your voice in**, **the answer comes back on an always-on-top subtitle bar**.

---

## 1. Two editions

|  | Chinese edition | Overseas edition |
| --- | --- | --- |
| Programs | `深度沟通.exe`, `深度沟通控制台.exe` | `Deep Conversation.exe`, `Deep Conversation Console.exe` |
| Interface language | Simplified Chinese by default (15 available) | English by default (15 available) |
| Default screenshot folder | `Pictures\深度沟通\` | `Pictures\Deep Conversation\` |
| Manual | `使用说明.md` | this file |

Both editions are **functionally identical**. Only the file names and the default language differ. You only need one of them on a machine.

---

## 2. Before you start

1. **DeepSeek Harness desktop is installed and signed in.**
2. **Windows 10 or Windows 11.** Administrator rights are not required, but recommended.

---

## 3. Installing is one step: unzip, double-click

Unzip the package anywhere you like (for example `D:\Deep Conversation`; avoid special characters in the path), then **double-click `Deep Conversation.exe`**.

On first launch it links its plugin into your DSH profile and checks dependencies. When a subtitle bar appears at the top of the screen, it is running.

### How to confirm it worked

- A small badge appears below the DSH composer: **Deep Conversation ON**, with a speech-bubble icon.
- Open `Deep Conversation Console.exe` and you see twelve settings.
- Press `Print Screen` once, and a new png appears in `Pictures\Deep Conversation\`.

All three good means you are done.

> A badge reading **Deep Conversation OFF** does not mean the install is broken — it only means **the subtitle bar program is not running**. Double-click `Deep Conversation.exe`.

---

## 4. What it does

| Feature | How | What you get |
| --- | --- | --- |
| **Screenshot analysis** | press `Print Screen` | the image is saved and copied to the clipboard; about 1 second later it is placed into the DSH composer and sent |
| **Voice input** | hold `Pause`, speak, release | transcribed and sent automatically |
| **Always-on-top bar** | automatic | replies scroll across it in a pixel font, no window switching |
| **Status badge** | automatic | sits in the status bar, shows the connection state |
| **Tray icon** | automatic | speech-bubble icon by the clock: left-click toggles the bar, right-click opens the console or quits |

Every key can be rebound in the console.

---

## 5. Using it

### Ask with a screenshot

1. Leave the thing you want to ask about on screen — a web page, an error dialog, a game, a PDF.
2. Press `Print Screen`.
3. About a second later the image appears in the DSH composer and is sent.
4. The answer shows up in the conversation and on the subtitle bar.

**Why one second:** the image has to be written to disk, put on the clipboard, and then picked up by the plugin. That second is a guard for the attachment; forcing it earlier loses the image.

### Press to talk

Hold `Pause`, speak, release to send. Don't like holding? Set **Recording mode** to **Click** in the console, and it becomes press-to-start, press-to-stop.

### The two work together

Press `Print Screen` for a shot, wait for it to land in the composer, then hold `Pause` and add one line: "how do I fix this error?" The image and the words go into the same conversation, which is far more accurate than the image alone.

### Show / hide the bar

Press `Insert` to collapse the whole bar, press again to bring it back. While collapsed it takes no space and does not block clicks.

There is also a tray icon (speech bubble) in the Windows notification area. Hovering it shows just the name, **Deep Conversation**.

- **Left-click** = one `Insert` press: collapse or restore the bar
- **Right-click** = the standard system menu with two items: Open console / Quit
- If the icon is hidden, expand the overflow area (`^`) next to the clock

---

## 6. The console

Double-click `Deep Conversation Console.exe`. After changing anything, click **Save**; almost every setting takes effect **immediately**, with no restart.

| Item | Range | Default | When to change it |
| --- | --- | --- | --- |
| Screenshot key | any key | `Print Screen` | when another app fights for the key |
| Voice key | any key | `Pause` | same |
| Show / hide bar key | any key | `Insert` | same |
| Screenshot folder | any folder | empty = `Pictures\Deep Conversation` | when you want shots elsewhere |
| Recording mode | Hold to talk / Click | Hold to talk | long sentences you don't want to hold through |
| Scroll speed | -7 (slowest) to 7 (fastest) | 0 | when it feels too fast or too slow |
| Bar size | width 400–3000, height 40–800 | 1200 × 80 | new monitor, or a thin edge strip |
| Font size | 50% – 1000% | 100% | text too small to read |
| Bar opacity | 0% – 100% | 100% | want it more see-through |
| Text colour | White / Black | White | black on light backgrounds |
| Font style | Hei / Pixel | Hei | pick Pixel for the dot-matrix look |
| Language | 15 languages | English | switches the console and the bar together |

Two buttons at the bottom:

- **Save** — writes `config.json`.
- **Defaults** — resets the three hotkeys to `Print Screen` / `Pause` / `Insert`, clears the screenshot folder, and restores every appearance value.

### Changing language

English, 简体中文, 繁體中文, 日本語, 한국어, Français, Deutsch, Русский, Español, العربية, ไทย, Tiếng Việt, Italiano, Português, Polski.

Arabic, Thai and Korean automatically switch to a system font that has those glyphs.

### One note about opacity

At 0% the bar is invisible but **still takes the clicks in that area**. To get it fully out of the way, collapse it with `Insert`.

---

## 7. Where screenshots go

By default they are saved in `Pictures\Deep Conversation\` (paste `%USERPROFILE%\Pictures\Deep Conversation` into the Explorer address bar to open it).

To change it: click the **Screenshot folder** row in the console → pick a folder → click Save. **No restart needed**; half a second later new shots land in the new folder.

- A folder that doesn't exist is created automatically.
- Clear the field to go back to the default folder.

---

## 8. Optional: turn off the Windows Print Screen takeover

Windows 11 sends `Print Screen` to the system screenshot tool by default. On some machines that entry point is broken — **no window appears, but the key is swallowed**, which looks exactly like "the key does nothing".

To remove that conflict completely, double-click **`Disable Windows PrtSc.bat`**. After that, `Print Screen` belongs to Deep Conversation alone.

- To undo, double-click `Restore Windows PrtSc.bat`.
- Neither file needs administrator rights.
- System screenshots still work with `Win + Shift + S`.
- **This step is optional**: everything works without it; it only removes one source of conflicts.

### Another cause of "the key does nothing": other software grabs it

`Print Screen` is the one key every program wants. **WPS Office, QQ, DingTalk, Snipaste, PixPin, LightShot and most screen recorders** install a global keyboard hook and consume the key before it ever reaches Deep Conversation.

The symptom is identical to the one above: **nothing happens, and there is not a single line in the log** — because the key never arrived.

The quickest way to tell them apart: **try a different key.** In the console set the screenshot key to `F9`, save, and press it.

- The new key works immediately → the old key was taken by another program.
- The new key also does nothing → the problem is inside Deep Conversation; see the troubleshooting section.

Two fixes, pick either:

1. **Rebind** (recommended): Console → Screenshot key → press `F9` → Save. `F9` and `F10` are almost never taken on a desktop.
2. **Turn off the other program's hotkey**: for example WPS → Settings → Shortcuts → Screenshot, and unbind `Print Screen`.

> Known to grab `Print Screen`: WPS Office, QQ, TIM, DingTalk, Snipaste, PixPin, LightShot, and most screen recorders.

---

## 9. Optional: DSH no-throttle mode

When DSH is minimised or in the background, the browser engine stretches timers to about one second, which looks like "it only sends when I switch back to DSH". Three launch parameters avoid that.

| File | What it does |
| --- | --- |
| `DSH Fast Mode.bat` | adds the no-throttle parameters to the desktop, Start-menu and taskbar shortcuts, then restarts DSH |
| `DSH Normal Mode.bat` | removes the parameters and returns to a normal launch |

**This step is optional**: everything works without it; you just get the occasional hiccup in the background.

The terminal prints the result: green `Done. DSH is running in fast mode.` means success; red means the flags did not stick, and it will tell you to open DSH once from the desktop shortcut by hand.

---

## 10. What's in the folder

| File | What it is |
| --- | --- |
| `Deep Conversation.exe` | main program: subtitle bar, screenshot, voice, status badge, tray icon |
| `Deep Conversation Console.exe` | the settings window |
| `install.ps1` / `uninstall.ps1` | link / unlink the DSH plugin; called by the main program |
| `Diagnose.bat` / `diagnose.ps1` | nine-point self-check, writes `diagnose-result.txt` |
| `verified-dsh-version.txt` | the DSH version this build was verified against |
| `config.json` | all settings. Delete it to return to defaults |
| `shutter.wav` | the shutter sound |
| `LICENSE` | licence terms |
| `A note from the author.txt` | source and usage statement |
| `Uninstall.bat` | one-click uninstall |
| `Disable Windows PrtSc.bat` | optional, see section 8 |
| `Restore Windows PrtSc.bat` | optional, see section 8 |
| `DSH Fast Mode.bat` / `.ps1` | optional, see section 9 |
| `DSH Normal Mode.bat` / `.ps1` | optional, see section 9 |
| `plugin\` | the DSH plugin itself, linked into the profile |
| `logs\` | runtime logs — look here first when something breaks |
| `position.txt` | last position of the subtitle bar; delete it to reset |

### Size check: how to tell you got the original

Compare the sizes before you run anything. If they do not match, do not install — the download is either incomplete or someone has added something to it.

| Item | Chinese edition | English edition |
| --- | --- | --- |
| Zip | about 117 KB | about 114 KB |
| Unpacked | 26 files | 28 files |
| Main exe | 64,512 bytes | 64,512 bytes |
| Console exe | 66,560 bytes | 67,072 bytes |

The exe sizes are the most direct signal that nothing has been added — they only change when the code changes. For the exact archive size and unpacked total, see the release page and `SHA256.txt`: the documentation itself gets updated, so the package size moves with it. This build is **v1.0**.

For a stricter check, compare the hash yourself:

```powershell
Get-FileHash .\DeepConversation-v1.0-English.zip -Algorithm SHA256
```

It must match the line in `SHA256.txt` exactly. If it does not, the download is corrupt or has been modified — delete it and download again.

Fields in `config.json`:

| Field | Meaning |
| --- | --- |
| `shot` / `voice` / `toggle` | virtual key codes of the three hotkeys (44 = Print Screen, 19 = Pause, 45 = Insert) |
| `speed` | scroll speed, -7 to 7 |
| `w` / `h` | bar width and height |
| `font` | font size percentage |
| `alpha` | opacity percentage |
| `color` | `white` / `black` |
| `face` | `hei` / `pixel` |
| `voiceMode` | `hold` / `click` |
| `lang` | `zh` `zhTW` `en` `ja` `ko` `fr` `de` `ru` `es` `pt` `it` `pl` `ar` `th` `vi` |
| `shotDir` | screenshot folder; empty string means default |

---

## 11. How it talks to the AI client

Deep Conversation opens a bridge on this machine: `http://127.0.0.1:49321`. The DSH plugin reads state and screenshots through it.

| Endpoint | What it does |
| --- | --- |
| `GET /hold` | current state: `held` `seq` `lang` `shot` `hits` `holdMs` `name` |
| `GET /shot/img` | the most recent screenshot |
| `GET /say?t=text&c=1` | make the bar show and scroll text (5000 characters max) |
| `GET /busy?v=1` | tell the bar the AI is thinking (shows "thinking") |
| `GET /voice?p=recording` | voice state: recording / transcribing / idle |
| `GET /dbg?t=text` | write a debug line to the log |

Reachable from this machine only. Nothing is exposed outside.

---

## 12. Uninstalling

Double-click `Uninstall.bat` and type y. It removes the plugin link and its registration from DSH; **the folder itself is left alone**. To reinstall, just start `Deep Conversation.exe` again.

To clean up completely, also delete these two locations if they exist:

- `Pictures\Deep Conversation\` (your screenshot archive)
- `%LOCALAPPDATA%\DeepTalk\hold-talk` (leftover copy from older versions; `Uninstall.bat` cleans it automatically)

---

## 13. Boundaries and troubleshooting

It does not take over your mouse or keyboard, does not read your files, and does not upload anything. Screenshots stay on your machine; the only upload happens when the plugin puts the image into the DSH composer and your own AI client sends it.

### Common symptoms

| Symptom | Cause / fix |
| --- | --- |
| Pressing `Print Screen` does nothing | (1) Windows grabbed the key → run `Disable Windows PrtSc.bat`; (2) the subtitle bar program is not running → double-click `Deep Conversation.exe`; (3) another app (WPS, QQ, Snipaste, a recorder) grabbed the key → try rebinding to `F9` in the console |
| Screenshots don't respond while the bar is scrolling | fixed (key polling moved to its own thread); upgrade to the current version |
| Screenshots fail when nothing has focus | same fix; also run `Disable Windows PrtSc.bat` once |
| It only sends when I switch back to DSH | background throttling → run `DSH Fast Mode.bat` |
| The subtitle bar disappeared | `Insert` was pressed; press it again |
| The bar doesn't scroll anything | no new reply yet, or `滚动.txt` in `%TEMP%` is locked by another program |
| Voice doesn't work | wrong default recording device; try the other recording mode in the console |
| Several shots in a row, only the last is handled | by design — one image per request |
| Badge says **Deep Conversation OFF** | the subtitle bar program is not running; double-click `Deep Conversation.exe` |
| The badge is gone entirely | DSH was restarted and the plugin did not load → restart DSH |

### Where to look first

1. The date-named log files in `logs\` — the last few lines usually say what happened.
2. Run `Diagnose.bat` and send me `diagnose-result.txt`.
3. `verified-dsh-version.txt` records the DSH version this build was tested against; after a DSH upgrade they may no longer match.
