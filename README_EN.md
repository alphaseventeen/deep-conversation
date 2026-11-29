# Deep Conversation v1.0

> **Two editions ship together — same features, pick one**
>
> | Product | For | Difference |
> | --- | --- | --- |
> | **深度沟通**（Chinese edition） | Chinese users | Chinese file names, UI, docs, license and author note; the executables are `深度沟通.exe` / `深度沟通控制台.exe` |
> | **Deep Conversation**（this package） | Everyone else | All-English file names and UI, default language English; executables are `Deep Conversation.exe` / `Deep Conversation Console.exe` |
>
> The two editions can live in separate folders without conflict; whichever one you launch last is the one the DSH plugin link points at.

A minimal subtitle bar that sits along the edge of your screen. Press **PrtSc** to send the current screen out; the AI reads it and writes its conclusion back; the subtitle scrolls right to left three times, then returns to standby. Hold **Pause** to speak — release and it transcribes and sends automatically.

In Chinese the product is called **深度沟通** and the settings window is **深度沟通控制台**. This package is the English build: every file name, script message and the default UI language are English.

It contains no AI of its own. **This is a desktop companion**: screenshots, always-on-top windows and global hotkeys all live at the system level, where a plugin cannot reach — so it ships as a small standalone program, and the plugin is just the hand it reaches into your AI client with. Understanding the image is the AI client's job. This release is built for and fully verified against DSH (DeepSeek Harness).

---

## 1. Before you install, check these three things

| Requirement | Notes |
| --- | --- |
| Windows 10 / 11 (64-bit) | Both exes use the .NET Framework 4.x that ships with Windows; no extra runtime needed |
| DSH installed and started at least once | The plugin has to register itself in its config directory, and DSH must be able to hold a normal conversation (model available) |
| A microphone | Needed for the voice feature. The first time, DSH asks the browser for microphone permission — just allow it |

Not required: Python, Node.js, administrator rights, extra runtimes.

---

## 2. Installing takes one step: unzip, double-click

Unzip the archive to **a place you intend to keep it long-term** (don't run it from inside the archive), then double-click **`Deep Conversation.exe`**.

That's it. It does three things by itself:

1. Checks whether DSH already knows about it;
2. If not, wires itself in (a registration plus a link pointing at this folder's `plugin\`, no second copy);
3. When done, the bar shows "已接入 DSH，重启 DSH 后生效" (connected to DSH, takes effect after restarting DSH).

So the first run goes: double-click `Deep Conversation.exe` → **fully quit DSH and start it again** (quit, not minimize — plugins load at startup) → never touch this step again.

If you move the folder later, the next double-click repoints the link to the new location. If you delete the folder, DSH won't find the plugin on next start; unzip a fresh copy and double-click once to recover.

### How to confirm it worked

In the row under the DSH input box, a small pill labelled **深度沟通** appears at the far right, next to the "cache hit xx%" and a percentage.

- "深度沟通已连接" (connected) — the local bridge is up, everything is ready. In Simplified/Traditional Chinese the pill is Chinese; with any other language selected it reads `Deep Conversation connected`
- "深度沟通未开启" (not running) — the plugin is installed but `Deep Conversation.exe` isn't running
- Nothing at all — the plugin didn't load: first make sure DSH was fully quit and restarted; if it's still missing, run `Diagnose.bat` and follow the lines marked `!!` in its report

---

## 3. What it does

**One — the bar itself.** Borderless, transparent, always on top, doesn't steal focus when you click elsewhere, draggable, position saved in `position.txt`. The frame is a rainbow ring that breathes slowly on standby and turns solid red while you hold to talk. The state sits in the middle and is one of three: **待命中** (standby), **读取语音中** (reading audio), **分析中** (analyzing — used both for transcribing and for the AI generating). Subtitles scroll right to left at 150 px/s by default; short lines scroll three times, medium two, long text once, then it returns to standby. Centered notices stay for 3 seconds, e.g. "未识别到语音" (no speech detected), "截图已发送" (screenshot sent).

**Two — screenshots.** Press PrtSc (rebindable) to capture the full screen; it's saved to `Pictures\Deep Conversation\`, a shutter sound plays, and it also lands in the clipboard. The plugin pastes that image into the input box and sends it for you — no Ctrl+V needed. A long press counts once; rapid shots each send their own message.

**Three — voice.** Hold Pause (rebindable) and speak; on release the plugin clicks "stop and recognize", the transcript drops into the draft and sends. You can switch to "click to start, click again to stop" — see section 5. A press shorter than 250 ms counts as a mis-tap; recording is kept to at least 450 ms so page polling can't miss the edge.

**Four — the console.** `Deep Conversation Console.exe` is a separate settings window with eleven items: three hotkeys (screenshot / voice / show-hide), recording mode, scroll speed, bar width and height, font size, bar opacity, text color, font style, language. Everything is written to `config.json`; the bar hot-reloads within half a second, no restart needed. Item-by-item notes are in section 5.

**Five — the local bridge.** `127.0.0.1:49321`, loopback only. It reports state, serves the image, accepts subtitles, and reports what the client is doing right now — see section 8.

**Six — the plugin.** Hangs a small "深度沟通已连接" pill under the DSH input box, polls the bridge every 120 ms, and clicks the client's buttons on edges. Every reply is pushed into the bar as a subtitle.

**Seven — install and self-check.** The plugin is wired in automatically when `Deep Conversation.exe` starts; `Uninstall.bat` undoes it; `Diagnose.bat` runs nine checks, writes the verdict to `diagnose-result.txt`, and you can send that back to locate a problem.

**Eight — boundaries.** No AI inside. Reading the image uses your own DSH and model; close DSH and the keys mean nothing.

---

## 4. Using it

| Key | What happens |
| --- | --- |
| **PrtSc** | Screenshot. Saved to `Pictures\Deep Conversation\`, shutter sound, also copied to the clipboard; a client with the plugin installed pastes and sends it automatically |
| **Hold Pause** | Record (the frame turns red); release to transcribe and send (can be switched to click mode) |
| **Insert** | Collapse / restore the whole bar. Collapsed, it isn't drawn and doesn't take clicks; press again and it comes back exactly as it was |

The screenshot path is fully automatic: press PrtSc once and the image goes in and goes out by itself — no Ctrl+V, no typing. To make it "paste but don't send", see the note at the end of section 8.

**On Windows 11 you must do this**: Settings → Accessibility → Keyboard → turn off "Use the Print Screen key to open Snipping Tool", otherwise PrtSc also pops up the system screenshot tool.

### The two features combine

Press PrtSc to send the screen, and while the bar is still scrolling, hold Pause and add a sentence — "which way should I go here", "what does this number on screen mean". Image and words land in the same conversation, which gets a much better answer than the image alone.

---

## 5. Deep Conversation Console

Double-click **`Deep Conversation Console.exe`**. The window is dark and borderless; **drag it by the title row at the top**; the two buttons at top right are minimize and close.

Click **保存** (Save) when you're done. The bar redraws with the new values within half a second — no restart, no need to close DSH.

| Item | Range / options | Default | When to change it |
| --- | --- | --- | --- |
| Screenshot key | any single key | PrtSc | PrtSc is taken by another app, or your laptop lacks the key |
| Voice key | any single key | Pause | Your laptop needs Fn for Pause, or it clashes with a game hotkey |
| Show / hide bar key | any single key | Insert | You want one key to collapse the bar so it takes neither screen nor clicks; change it if another app wants Insert |
| Recording mode | hold to talk / click to talk | hold to talk | Long sentences tire your finger; or you're dictating while doing something else |
| Scroll speed | −7 slowest … 0 … 7 fastest | 0 (about 150 px/s) | Scrolls too fast to finish reading → go negative; want it done sooner → go positive |
| Bar width and height | width 400–3000, height 40–800 | 1200 × 80 | See the pairings below |
| Font size | 50%–1000% | 100% | Too small to read; or you want a slim edge strip |
| Bar opacity | 0%–100% | 100% | Covers the picture but you don't want to turn it off → 40–60 |
| Text color | white / black | white | On bright backgrounds (web pages, white documents) use black — black text gets a grey outline automatically |
| Font style | Hei (smooth) / Pixel | Hei (smooth) | Pixel is 8 pt SimSun rasterized and scaled 3×, a retro grain that only shows at large sizes |
| Language | 简体中文 / 繁體中文 / English / 日本語 / 한국어 / Français / Deutsch / Русский / Español / Português / Italiano / Polski / العربية / ไทย / Tiếng Việt | 简体中文 | Changes the console text and the bar's four state words (待命中 / 读取语音中 / 分析中 / 截图已保存); AI replies are unaffected. Arabic, Thai and Korean automatically switch to a system font that has those glyphs |

The two buttons at the bottom:

| Control | What it does |
| --- | --- |
| 保存 (Save) | Writes every current value to `config.json`; the bar redraws immediately |
| 恢复默认 (Defaults) | Resets only the three hotkeys to PrtSc / Pause / Insert; leaves everything else alone |

### Suggested pairings

- **Slim edge strip**: width 1200–1600, height 40–56, font 100–150%. For glancing at the conclusion.
- **Large-type notice**: width 1200–1600, height 180–240, font 300–500%. For reading from a distance, or for viewers in a stream recording.
- Raise the height along with the font size, otherwise glyphs poke outside the frame; conversely, a very thin edge strip wants height 40–60.

### A note on opacity

At 0% the bar is fully transparent but **still takes clicks over that area** — it's there, just invisible. To make it truly not interfere, collapse it with Insert instead of setting opacity to 0.

---

## 6. No-throttle mode (advanced)

DSH is a Chromium app. By default, once its window goes to the background or is minimized, it lowers its refresh rate: timers stretch to about a second and animation frames stop. That's fine for a windowed app, but not for key forwarding — press PrtSc and the image may only actually leave once you switch back to the DSH window.

Two scripts, pick one, double-click and follow the prompts:

| Script | What it does |
| --- | --- |
| `DSH Fast Mode.bat` | Adds three launch flags to the DSH shortcuts on desktop / Start menu / taskbar, then restarts DSH. After that, key forwarding is nearly instant even when minimized |
| `DSH Normal Mode.bat` | The reverse: removes the flags and restores DSH's default behaviour |

The flags are `--disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows`.

The cost is that it stays active in the background, which uses a little more battery on a laptop. Run `DSH Normal Mode.bat` any time to go back.

---

## 7. What every file in the folder is for

Read this table — **every file is explained here; there are no mystery files**.

| File | What it is | What happens if you delete it |
| --- | --- | --- |
| `Deep Conversation.exe` | The main program: the bar itself | Nothing works |
| `Deep Conversation Console.exe` | Settings window: keys, appearance, opacity, language | Only the settings UI is lost; the config still applies, you just can't edit it |
| `config.json` | The archive of all your settings | Falls back to factory settings; nothing breaks |
| `shutter.wav` | The "click" you hear on screenshot | Just no sound; everything else works |
| `plugin\` | The plugin's **real body** lives here; DSH only holds a link to it | The plugin can't load; unzip a fresh copy and double-click the exe to restore |
| `install.ps1` / `uninstall.ps1` | The scripts that actually install and remove (the exe also uses `install.ps1` to self-heal) | Self-healing and cleanup stop working |
| `Uninstall.bat` | Double-click to uninstall the plugin (asks you to type YES first) | Keep it as a spare; delete it and you'll have to clean up by hand |
| `Diagnose.bat` / `diagnose.ps1` | Double-click when something's wrong to produce a health report | Just a troubleshooting tool; deleting it doesn't affect use |
| `DSH Fast Mode.bat/.ps1` | Keeps DSH from throttling in the background — see section 6 | Background key forwarding gets about a second slower |
| `DSH Normal Mode.bat/.ps1` | Undoes the above | Same as above |
| `verified-dsh-version.txt` | Records which DSH version this build was verified on, used by diagnostics | Diagnostics lose one check; no effect on use |
| `A note from the author.txt` | A note from the author left in the package | Just text |
| `LICENSE` | Terms: free to use, modifications must stay open, no selling | Just text |
| `README.md` / `README.md` | This document | Just text |

Things that appear by themselves at runtime (**we didn't ship them, and they grow back if deleted**):

| Location | Contents | What happens if you delete it |
| --- | --- | --- |
| `Pictures\Deep Conversation\` | Screenshot archive (fixed folder name, `%USERPROFILE%\Pictures\Deep Conversation`) | Only the history is lost |
| `position.txt` | The bar's window coordinates, recorded when you drag it | Starts from the default position next time |
| `offset.txt` | Fine vertical offset of the text (default 0) | Back to 0 |
| `logs\` | Runtime logs — look here when something breaks | Only the history is lost |
| `diagnose-result.txt` | Exists only after running `Diagnose.bat`; that run's results | Regenerated next time you run diagnostics |

Before zipping this up for someone else, **close `Deep Conversation.exe` first**, otherwise those runtime files ride along in the package.

Fields in `config.json`:

| Field | Meaning | Default |
| --- | --- | --- |
| `shot` | Virtual-key code of the screenshot key | 44 (PrtSc) |
| `voice` | Virtual-key code of the voice key | 19 (Pause) |
| `toggle` | Virtual-key code of the show/hide bar key | 45 (Insert) |
| `speed` | Scroll speed, −7 to 7 | 0 |
| `w` / `h` | Bar width and height (logical pixels, scaled by system DPI) | 1200 / 80 |
| `font` | Font size percentage, 50 to 1000 | 100 |
| `color` | `white` or `black` | `white` |
| `face` | `hei` (Hei) or `song` (Pixel) | `hei` |
| `voiceMode` | `hold` (hold to talk) or `click` (click to start/stop) | `hold` |
| `alpha` | Bar opacity, 0 to 100 | 100 |
| `lang` | one of fifteen: `zh` / `zhTW` / `en` / `ja` / `ko` / `fr` / `de` / `ru` / `es` / `pt` / `it` / `pl` / `ar` / `th` / `vi` | `zh` |

If the file is damaged (for example only half written), the panel ignores that change and keeps the last good values — it won't jump to a strange size.

---

## 8. How it talks to the AI client

The panel opens a minimal HTTP bridge on `127.0.0.1:49321`, loopback only, never exposed:

| Request | Response / behaviour |
| --- | --- |
| `GET /hold` | `{"held":0,"seq":12,"lang":"zh","shot":3,"hits":420,"holdMs":830,"name":"深度沟通_….png"}`: `held` whether the key is down, `seq` increments per press, `shot` per screenshot, `holdMs` how long the last hold lasted, `name` the latest file name, `hits` request counter (for self-checks) |
| `GET /shot/img` | Returns the latest screenshot directly (`Content-Type: image/png`); 404 if there is none |
| `GET /say?t=text` | Makes the bar scroll that sentence; 5000 characters max |
| `GET /say?t=text&c=1` | Shows it centered for three seconds, then it disappears |
| `GET /busy?v=1` / `?v=0` | The page tells the panel "the client is generating", so the bar shows 分析中 |
| `GET /voice?p=recording` / `?p=transcribing` / `?p=` | The three voice stages; the bar shows 读取语音中……, 识别中……, or clears |
| `GET /dbg?t=text` | Writes a single line into `logs\`, for debugging the page side |

The plugin polls `/hold` every 120 ms: when `held` goes 0 → 1 it clicks the client's "start recording", and 1 → 0 clicks "stop and send" — so holding Pause is exactly equivalent to clicking the buttons in the client. When `shot` increases it fetches `/shot/img`, pastes it into the input box via a paste event, then clicks send.

**To turn off auto-send**: remove the `onScreenshot` call in `client.js`, or paste manually with Ctrl+V in the client — the image is already in the clipboard.

To move to a different AI client, all it needs is clickable "record / stop and send" buttons; change the button labels in the plugin and it works.

---

## 9. Uninstalling

Double-click `Uninstall.bat` (it asks you to type YES): it removes the registration from the DSH config and deletes the link in `node_modules`, then restart DSH.
This folder, `plugin\`, your screenshots and `config.json` are all untouched. To reinstall, double-click `Deep Conversation.exe`.

---

## 10. Boundaries and troubleshooting

It does exactly three things: capture the screen, display text, forward keys. Understanding the image is not inside it.

The only network listener in the whole program is loopback port 49321. No uploads, no telemetry. The source is fully public — check it yourself.

### Common symptoms

| Symptom | Most likely cause | What to do |
| --- | --- | --- |
| Pressing keys does nothing, the bar stays on standby | `Deep Conversation.exe` isn't running, or another app is eating the key | Check the process/tray; try another key; confirm the Windows 11 PrtSc setting is off |
| The screenshot only sends after you switch back to DSH | DSH is being throttled in the background | Run `DSH Fast Mode.bat` once — see section 6 |
| The bar is gone | You collapsed it with Insert, opacity is 0, or the process was closed | Press Insert again; if that fails, check Task Manager for `Deep Conversation.exe` |
| Holding to talk does nothing | The system default microphone points at a virtual sound card (common with streaming software such as Maono Arena) | Windows Settings → System → Sound → Input, pick the real microphone; the virtual mix channel is only for when you stream |
| The AI replies but the PC stays silent (read-aloud) | Same thing: the default playback device was taken by a virtual sound card | Settings → System → Sound → Output, pick the real speakers |
| The image was sent but I said nothing | The last press was "paste but don't send", or it landed inside the 1-second wait | Press PrtSc again |
| Two presses in a row only send one | By design: of several rapid shots only the last is used | To send each one, wait until the bar is back on standby before the next press |
| The pill disappeared | A DSH update rewrote the profile's `package.json`, or reinstalling `node_modules` wiped the link | Double-click `Deep Conversation.exe` once, fully quit DSH and reopen |
| The pill is there but replies don't scroll | A message node attribute was renamed | Run `Diagnose.bat` and send `diagnose-result.txt` back to the author |
| The pill is there but holding Pause doesn't talk | The voice button's label was renamed | Same as above |

### Checking after a DSH update

Most updates don't affect it, because it depends on three fairly stable things: the message node's `data-chat-flow-kind`, the voice button's `aria-label`, and the dependency registration in the profile. When it does break, it's almost always one of those three.

`Diagnose.bat` prints the DSH version, dependency registration, plugin file fingerprint, panel process and bridge connectivity together, so you can see at a glance which link broke. `verified-dsh-version.txt` records the DSH version the author verified against — check that line first after a major version jump.

---

## 11. License

See [LICENSE](LICENSE): free to use and modify for non-commercial purposes; distributing a modified version requires the same license and public source; you may not remove the author's attribution; commercial use needs written permission.

Copyright (c) 2026 AlphaSeventeen拾期 ｜ Same name on Bilibili / Douyin / Xiaohongshu ｜ GitHub: alphaseventeen
