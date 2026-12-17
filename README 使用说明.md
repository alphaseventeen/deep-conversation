# Deep Conversation 深度沟通 v1.0

A desktop companion that feeds screenshots and speech into DSH, and shows the answer on an always-on-top subtitle bar. One package, fifteen interface languages.

一个桌面端伴侣：把截图和语音送进 DSH，再用一条置顶字幕条把答案显示出来。一个安装包，十五种界面语言。

---

# English

It does exactly three things: **one key sends the current screen to the AI**, **hold one key to send what you say**, **the AI's answer comes back on a subtitle bar**.

---

## 1. One package, 15 languages

There is only one download. On first launch the interface language follows your Windows display language (Chinese system -> Simplified or Traditional Chinese, Japanese -> Japanese, otherwise English). You can change it any time in the console; 15 languages are available.

|                    | Value                                                                                                              |
| ------------------ | ------------------------------------------------------------------------------------------------------------------ |
| Programs           | `Deep Conversation 深度沟通.exe` (main), `Deep Conversation Console 深度沟通控制台.exe` (settings)                 |
| Default screenshot folder | `Pictures\深度沟通\` for a Chinese interface, `Pictures\Deep Conversation\` otherwise; change it in the console |
| Manual             | this file - English first, Chinese below                                                                           |

---

## 2. Before you start

1. **DeepSeek Harness desktop is installed and signed in.**
2. **Windows 10 or Windows 11.** Administrator rights are not required, but recommended.

---

## 3. Installing is one step: unzip, double-click

Unzip the package anywhere you like (for example `D:\深度沟通`; avoid special characters in the path), then **double-click `Deep Conversation 深度沟通.exe`**.

On first launch it links its plugin into your DSH profile and checks dependencies. When a subtitle bar appears at the top of the screen, it is running.

### How to confirm it worked

- A small badge appears below the DSH composer: **Deep Conversation ON**, with a speech-bubble icon.
- Open the console and you see twelve settings.
- Press `Print Screen` once, and a new png appears in `Pictures\Deep Conversation\`.

All three good means you are done.

> A badge reading **Deep Conversation OFF** does not mean the install is broken - it only means **the subtitle bar program is not running**. Double-click `Deep Conversation 深度沟通.exe`.

---

## 4. What it does

| Feature                 | How                          | What you get                                                                                                     |
| ----------------------- | ---------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| **Screenshot analysis** | press `Print Screen`         | the image is saved and copied to the clipboard; about 1 second later it is placed into the DSH composer and sent |
| **Voice input**         | hold `Pause`, speak, release | transcribed and sent automatically                                                                               |
| **Always-on-top bar**   | automatic                    | replies scroll across it, no window switching                                                                    |
| **Status badge**        | automatic                    | sits below the DSH composer, shows the connection state                                                          |
| **Tray icon**           | automatic                    | by the clock: left-click toggles the bar, right-click opens the console or quits                                 |

Every key can be rebound in the console.

The three keys are read by polling key state every 15 ms (on a dedicated thread). **No global keyboard hook is installed** — some games' protection blocks hooks; polling is not blocked.

---

## 5. Using it

### Ask with a screenshot

1. Leave the thing you want to ask about on screen - a web page, an error dialog, a game, a PDF.
2. Press `Print Screen`.
3. About a second later the image appears in the DSH composer and is sent.
4. The answer shows up in the conversation and on the subtitle bar.

**Why one second:** the image has to be written to disk, put on the clipboard, and then picked up by the plugin. That second is a guard for the attachment; forcing it earlier loses the image.

### Press to talk

Hold `Pause`, speak, release to send. Don't like holding? Set **Recording mode** to **Click** in the console, and it becomes press-to-start, press-to-stop.

**The speaking half depends on DSH's own voice input plugin** (listed as "Voice Input (experimental)", package `@deepseek-ai/dsh-experimental-voice-input-bundle`):

- It must be **switched on**; otherwise holding `Pause` only starts a recording with no transcription, and nothing shows up on screen as an error.
- Its first use needs the local transcription dependency installed — until then it also produces no text. Press the microphone once in DSH settings to confirm text comes out, then install this plugin.
- This plugin neither replaces it nor forwards audio: key, record, stop, wait for result — all four steps press its own buttons.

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

Double-click the console exe. After changing anything, click **Save**; almost every setting takes effect **immediately**, with no restart.

| Item                | Range                         | Default                              | When to change it                             |
| ------------------- | ----------------------------- | ------------------------------------ | --------------------------------------------- |
| Screenshot key      | any key                       | `Print Screen`                       | when another app fights for the key           |
| Voice key           | any key                       | `Pause`                              | same                                          |
| Show / hide bar key | any key                       | `Insert`                             | same                                          |
| Screenshot folder   | any folder                    | empty = the default folder           | when you want shots elsewhere                 |
| Recording mode      | Hold to talk / Click          | Hold to talk                         | long sentences you don't want to hold through |
| Scroll speed        | -7 (slowest) to 7 (fastest)   | 0                                    | when it feels too fast or too slow            |
| Bar size            | width 400 - 3000, height 40 - 800 | 1200 x 80                        | new monitor, or a thin edge strip             |
| Font size           | 50% - 1000%                   | 100%                                 | text too small to read                        |
| Bar opacity         | 0% - 100%                     | 100%                                 | want it more see-through                      |
| Text colour         | White / Black                 | White                                | black on light backgrounds                    |
| Font style          | Hei / Pixel                   | Hei                                  | pick Pixel for the dot-matrix look            |
| Language            | 15 languages                  | follows the system                   | switches the console and the bar together     |

Two buttons at the bottom:

- **Save** - writes `config.json`.
- **Defaults** - resets the three hotkeys to `Print Screen` / `Pause` / `Insert`, clears the screenshot folder, and restores every appearance value.

### Changing language

English, 简体中文, 繁體中文, 日本語, 한국어, Français, Deutsch, Русский, Español, العربية, ไทย, Tiếng Việt, Italiano, Português, Polski.

Arabic, Thai and Korean automatically switch to a system font that has those glyphs.

### One note about opacity

At 0% the bar is invisible but **still takes the clicks in that area**. To get it fully out of the way, collapse it with `Insert`.

---

## 7. Where screenshots go

By default they are saved in `Pictures\Deep Conversation\` (paste `%USERPROFILE%\Pictures\Deep Conversation` into the Explorer address bar to open it).

To change it: click the **Screenshot folder** row in the console -> pick a folder -> click Save. **No restart needed**; half a second later new shots land in the new folder.

- A folder that doesn't exist is created automatically.
- Clear the field to go back to the default folder.

---

## 8. Optional: turn off the Windows Print Screen takeover

Windows 11 sends `Print Screen` to the system screenshot tool by default. On some machines that entry point is broken - **no window appears, but the key is swallowed**, which looks exactly like "the key does nothing".

To remove that conflict completely, double-click **`Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat`**. After that, `Print Screen` belongs to Deep Conversation alone.

- To undo, double-click `Restore Windows PrtSc 恢复Windows截图接管（Double-click双击）.bat`.
- Neither file needs administrator rights.
- System screenshots still work with `Win + Shift + S`.
- **This step is optional**: everything works without it; it only removes one source of conflicts.

### Another cause of "the key does nothing": other software grabs it

`Print Screen` is the one key every program wants. **WPS Office, QQ, DingTalk, Snipaste, PixPin, LightShot and most screen recorders** install a global keyboard hook and consume the key before it ever reaches Deep Conversation.

The symptom is identical to the one above: **nothing happens, and there is not a single line in the log** - because the key never arrived.

The quickest way to tell them apart: **try a different key.** In the console set the screenshot key to `F9`, save, and press it.

- The new key works immediately -> the old key was taken by another program.
- The new key also does nothing -> the problem is inside Deep Conversation; see the troubleshooting section.

Two fixes, pick either:

1. **Rebind** (recommended): Console -> Screenshot key -> press `F9` -> Save. `F9` and `F10` are almost never taken on a desktop.
2. **Turn off the other program's hotkey**: for example WPS -> Settings -> Shortcuts -> Screenshot, and unbind `Print Screen`.

> Known to grab `Print Screen`: WPS Office, QQ, TIM, DingTalk, Snipaste, PixPin, LightShot, and most screen recorders.

---

## 9. Optional: DSH no-throttle mode

When DSH is minimised or in the background, the browser engine stretches timers to about one second, which looks like "it only sends when I switch back to DSH". Three launch parameters avoid that.

| File                                                   | What it does                                                                                        |
| ------------------------------------------------------ | --------------------------------------------------------------------------------------------------- |
| `Disable DSH Throttling 关闭DSH降频模式（Double-click双击）.bat` | adds the no-throttle parameters to the desktop, Start-menu and taskbar shortcuts, then restarts DSH |
| `Restore DSH Normal 恢复DSH纯净模式（Double-click双击）.bat`     | removes the parameters and returns to a normal launch                                               |

**This step is optional**: everything works without it; you just get the occasional hiccup in the background.

The terminal prints the result: green `Done. DSH is running in fast mode.` means success; red means the flags did not stick, and it will tell you to open DSH once from the desktop shortcut by hand.

---

## 10. What's in the folder

| File                                                    | What it is                                                             |
| ------------------------------------------------------- | ---------------------------------------------------------------------- |
| `Deep Conversation 深度沟通.exe`                        | main program: subtitle bar, screenshot, voice, status badge, tray icon |
| `Deep Conversation Console 深度沟通控制台.exe`         | the settings window                                                    |
| `Install 安装.bat` / `install.ps1`                      | link the DSH plugin (the main program also does this on start)         |
| `Uninstall 卸载（Double-click双击）.bat` / `uninstall.ps1` | unlink it                                                           |
| `Diagnose 诊断（Double-click双击）.bat` / `diagnose.ps1` | nine-point self-check, writes `Diagnose result 诊断结果.txt`           |
| `verified-dsh-version 已验证版本.txt`                   | the DSH version this build was verified against                        |
| `SHA256.txt`                                            | hashes of the current exe and plugin files                             |
| `config.json`                                           | all settings. Delete it to return to defaults                          |
| `shutter.wav`                                           | the shutter sound                                                      |
| `LICENSE`                                               | licence terms                                                          |
| `A note from the author 作者的一段话.txt`               | source and usage statement                                             |
| `stability patch 稳定性补丁\`                           | optional switches, see sections 8 and 9                                |
| `plugin\`                                               | the DSH plugin itself, linked into the profile                         |
| `logs\`                                                 | runtime logs - look here first when something breaks                   |
| `Position 位置.txt`                                     | last position of the subtitle bar; delete it to reset                  |
| `README 使用说明.md`                                    | this file                                                              |

### How to verify the download

`SHA256.txt` lists the hashes of the two exe files and the plugin. Compare before you run anything:

```powershell
certutil -hashfile "Deep Conversation 深度沟通.exe" SHA256
```

If it does not match the line in `SHA256.txt`, the download is corrupt or has been modified - delete it and download again. For the archive itself, check the hash shown on the release page.

---

## 11. How it talks to the AI client

Deep Conversation opens a bridge on this machine: `http://127.0.0.1:49321`. The DSH plugin reads state and screenshots through it.

| Endpoint                 | What it does                                                     |
| ------------------------ | ---------------------------------------------------------------- |
| `GET /hold`              | current state: `held` `seq` `lang` `shot` `hits` `holdMs` `name` |
| `GET /shot/img`          | the most recent screenshot                                       |
| `GET /say?t=text&c=1`    | make the bar show and scroll text (5000 characters max)          |
| `GET /busy?v=1`          | tell the bar the AI is thinking (shows "thinking")               |
| `GET /voice?p=recording` | voice state: recording / transcribing / idle                     |
| `GET /dbg?t=text`        | write a debug line to the log                                    |

Reachable from this machine only. Nothing is exposed outside.

---

## 12. Uninstalling

Double-click `Uninstall 卸载（Double-click双击）.bat`, type `YES` and press Enter. It removes the plugin link and its registration from DSH; **the folder itself is left alone**. To reinstall, just start `Deep Conversation 深度沟通.exe` again.

To clean up completely, also delete these two locations if they exist:

- `Pictures\Deep Conversation\` (your screenshot archive)
- `%LOCALAPPDATA%\DeepTalk\hold-talk` (leftover copy from older versions; the uninstall script cleans it automatically)

---

## 13. Boundaries and troubleshooting

It does not take over your mouse or keyboard, does not read your files, and does not upload anything. Screenshots stay on your machine; the only upload happens when the plugin puts the image into the DSH composer and your own AI client sends it.

### Common symptoms

| Symptom                                              | Cause / fix                                                                                                                                                                                                                                                                                  |
| ---------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Pressing `Print Screen` does nothing                 | (1) Windows grabbed the key -> run `Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat`; (2) the subtitle bar program is not running -> double-click `Deep Conversation 深度沟通.exe`; (3) another app (WPS, QQ, Snipaste, a recorder) grabbed the key -> try rebinding to `F9` in the console |
| Screenshots don't respond while the bar is scrolling | fixed (key polling moved to its own thread); upgrade to the current version                                                                                                                                                                                                                  |
| Screenshots fail when nothing has focus              | same fix; also run `Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat` once                                                                                                                                                                                                  |
| It only sends when I switch back to DSH              | background throttling -> run `Disable DSH Throttling 关闭DSH降频模式（Double-click双击）.bat`                                                                                                                                                                                                |
| The subtitle bar disappeared                         | `Insert` was pressed; press it again                                                                                                                                                                                                                                                        |
| The bar doesn't scroll anything                      | no new reply yet, or `滚动.txt` in `%TEMP%` is locked by another program                                                                                                                                                                                                                     |
| Voice doesn't work                                   | wrong default recording device; try the other recording mode in the console                                                                                                                                                                                                                  |
| Several shots in a row, only the last is handled     | by design - one image per request                                                                                                                                                                                                                                                            |
| Badge says **Deep Conversation OFF**                 | the subtitle bar program is not running; double-click `Deep Conversation 深度沟通.exe`                                                                                                                                                                                                       |
| The badge is gone entirely                           | DSH was restarted and the plugin did not load -> restart DSH                                                                                                                                                                                                                                 |

### Where to look first

1. The date-named log files in `logs\` - the last few lines usually say what happened.
2. Run `Diagnose 诊断（Double-click双击）.bat` and send me `Diagnose result 诊断结果.txt`.
3. `verified-dsh-version 已验证版本.txt` records the DSH version this build was tested against; after a DSH upgrade they may no longer match.

---

# 中文

截图和语音快速接入 DSH、并把答案用弹幕条送出来的桌面端伴侣。

它只做三件事：**一键把当前屏幕的截图递给 AI**、**按住按键把说的话转述给 AI**、**AI 把答案用字幕条传递出来**。

---

## 一、一个包，十五种语言

现在只有一个下载包。首次启动时，界面语言跟随 Windows 显示语言（中文系统 → 简体或繁体中文，日文系统 → 日文，其余 → 英文），之后可在控制台随时改，共十五种。

|        | 说明                                                                            |
| ------ | ------------------------------------------------------------------------------- |
| 程序名 | 主程序 `Deep Conversation 深度沟通.exe`、设置窗口 `Deep Conversation Console 深度沟通控制台.exe` |
| 截图默认目录 | 中文界面为 `图片\深度沟通\`，其余语言为 `Pictures\Deep Conversation\`；可在控制台改 |
| 说明文档 | 本文件——英文在前，中文在后                                                      |

---

## 二、装之前，先确认这两样

1. **已经装好并登录了 Deepseek Harness 桌面版**。
2. **Windows 10 或 Windows 11**。不需要管理员权限，但推荐。

---

## 三、装好只要一步：解压，双击

把压缩包解压到任意目录（建议 `D:\深度沟通`，路径别带特殊符号），然后**双击 `Deep Conversation 深度沟通.exe`**。

第一次启动它会自己把插件链接挂进 DSH 的 profile 里，同时检查依赖。看到屏幕上方出现一条字幕条，就说明它起来了。

### 怎么确认装成功了

- DSH 输入框下方出现一个小角标：**深度沟通已连接**（带对话气泡图标）。
- 打开控制台，能看到十二项设置。
- 按一次 `PrtSc`，`图片\深度沟通\` 里多一张 png。

三样都正常就是装好了。

> 角标显示「深度沟通未开启」不代表装坏了，只代表**字幕条程序没在跑**。双击 `Deep Conversation 深度沟通.exe` 即可。

---

## 四、功能一览

| 功能        | 怎么用               | 得到什么                                                     |
| ----------- | -------------------- | ------------------------------------------------------------ |
| **截图分析** | 按 `PrtSc`          | 图存进文件夹并进剪贴板，约 1 秒后自动贴进 DSH 输入框并发送 |
| **语音输入** | 按住 `Pause` 说，松手 | 说完自动转写、自动发送                                     |
| **置顶字幕条** | 自动              | AI 的回复滚动显示，不切窗口也能看                           |
| **状态角标** | 自动               | 常驻 DSH 输入框下方，显示连接状态                           |
| **托盘图标** | 自动               | 时钟旁的气泡图标：左键显隐字幕条，右键开控制台或退出       |

这些键都能在控制台里改成别的键。

三个键由程序每 15 毫秒读取一次按键状态（在独立线程里），**不装全局键盘钩子**——有些游戏的保护机制会拦掉钩子，轮询不会被拦。

---

## 五、用起来

### 截图提问

1. 把要问的画面留在屏幕上（网页、报错窗、游戏、PDF 都行）。
2. 按 `PrtSc`。
3. 约一秒后，DSH 的输入框里出现这张图，并自动发送。
4. 答案同时出现在对话区和字幕条上。

**为什么是一秒**：图片要先存盘、进剪贴板，再由插件贴进输入框。这一秒是留给附件就绪的保护，强行提前会丢图。

### 按住说话

按住 `Pause` 开始说，松手即发。不想按住？控制台把「录音模式」改成「点击」，就变成按一下开始、再按一下结束。

**说话这一半依赖 DSH 官方的语音输入插件**（插件页里叫「语音输入（实验性）」，包名 `@deepseek-ai/dsh-experimental-voice-input-bundle`）：

- 它必须是**开启状态**，否则按住 `Pause` 只会调起录音，没有转写，而且屏幕上看不出报错。
- 它首次使用需要安装本地转写依赖，装好之前同样不会出字；先在 DSH 设置里手动按一次麦克风确认能出字，再装本插件最省事。
- 本插件不替代它，也不转发音频：按键、录音、停止、等结果，四步都是点它自己的按钮完成的。

### 两个功能可以连着用

先 `PrtSc` 截一张，等它贴进输入框；再按住 `Pause` 补一句「这里报错怎么修」。图和话会进同一条对话，比只发图准得多。

### 字幕条显隐

按 `Insert` 收起整条，再按一次放出来。收起后不占屏幕、不挡点击。

Windows 右下角通知区域还有一个图标（对话气泡），鼠标停上去只显示「深度沟通」四个字。

- **左键单击** = 按一次 `Insert`，收起或放出字幕条
- **右键** = 系统标准菜单，两项：打开控制台 / 退出
- 图标如果没直接显示，点任务栏那个 `^` 展开就能看到

---

## 六、深度沟通控制台

双击控制台程序。改完点「保存」，绝大部分设置**立刻生效**，不用重启。

| 项目                 | 范围                      | 默认                 | 什么时候改            |
| -------------------- | ------------------------- | -------------------- | --------------------- |
| 截图分析按键         | 任意键                    | `PrtSc`              | 和别的软件抢键时      |
| 语音输入按键         | 任意键                    | `Pause`              | 同上                  |
| 显示 / 隐藏字幕条按键 | 任意键                   | `Insert`             | 同上                  |
| 截图保存路径         | 任意文件夹                | 空＝默认目录         | 想存到别处            |
| 录音模式             | 按住说话 / 点击           | 按住说话             | 长句子不想一直按着    |
| 弹幕速度             | -7（最慢）～ 7（最快）    | 0                    | 觉得滚太快或太慢      |
| 字幕条宽高           | 宽 400～3000 · 高 40～800 | 1200 × 80            | 换显示器、想贴边      |
| 字体大小             | 50% ～ 1000%              | 100%                 | 字太小看不清          |
| 字幕条透明度         | 0% ～ 100%                | 100%                 | 想更透、少挡画面      |
| 字体颜色             | 白色 / 黑色               | 白色                 | 浅色背景下用黑色      |
| 字体风格             | 黑体 / 像素体             | 黑体                 | 喜欢点阵味就用像素体  |
| 语言                 | 十五种                    | 跟随系统             | 界面和字幕条一起换    |

底部两个按钮：

- **保存**：写入 `config.json`。
- **恢复默认**：三个热键回 `PrtSc` / `Pause` / `Insert`，并清空截图路径，外观值一并回默认。

### 换语言

简体中文、繁體中文、English、日本語、한국어、Français、Deutsch、Русский、Español、العربية、ไทย、Tiếng Việt、Italiano、Português、Polski。

阿拉伯、泰、韩会自动换成系统里带这些字形的字体。

### 透明度的一点提醒

透明度调到 0%，字幕条**仍然占着那块位置的点击**（它只是看不见了）。想彻底不挡，用 `Insert` 收起。

---

## 七、截图保存路径

默认存在 `图片\深度沟通\`（在文件资源管理器地址栏输 `%USERPROFILE%\Pictures\深度沟通` 可直接打开）。

想换位置：控制台点「截图保存路径」那一行 → 选文件夹 → 点保存。**不用重启**，半秒后新的截图就落到新目录。

- 目录不存在会自动创建。
- 把这一项清空，就回到默认目录。

---

## 八、可选：关掉 Windows 自带的 PrtSc 截图

Windows 11 默认把 `PrtSc` 交给系统截图工具。有些机器上那个入口是坏的——**不弹窗，但把按键吞掉**，表现就是「按了没反应」。

想彻底避开这个冲突，双击 **`Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat`**。之后 `PrtSc` 只归深度沟通。

- 想还原，双击 `Restore Windows PrtSc 恢复Windows截图接管（Double-click双击）.bat`。
- 这两个文件不需要管理员权限。
- 关掉之后系统截图还能用 `Win + Shift + S`。
- **这一步是可选的**：不跑也能用，跑了只是少一处冲突。

### 按键被别的软件抢走，也会「按了没反应」

`PrtSc` 是所有软件都爱抢的公共键。**WPS、QQ、钉钉、Snipaste、各类录屏和截图工具**都可能装一个全局键盘钩子，在按键到达深度沟通之前就把它处理掉。

此时的表现和上面那种情况一模一样：**按了没反应，而且日志里一条记录都没有**——因为键根本没到我们这里。

判断方法很简单：**换一个键试**。在控制台把截图键改成 `F9`，保存，再按。

- 新键立刻有反应 → 说明原来那个键被别的软件占用了。
- 新键也没反应 → 那才是深度沟通自己的问题，看最后一节的排查。

解决办法二选一：

1. **改键**（推荐）：控制台 → 截图分析按键 → 按 `F9` → 保存。`F9`、`F10` 在桌面场景下几乎没人抢。
2. **关掉那个软件的截图快捷键**：例如 WPS 的「设置 → 快捷键 → 截图」，把 `PrtSc` 解绑。

> 已知常占用 `PrtSc` 的软件：WPS Office、QQ、TIM、钉钉、Snipaste、PixPin、LightShot，以及大部分录屏工具。

---

## 九、可选：DSH 不降频模式

DSH 最小化或在后台时，浏览器内核会把定时器拉长到约一秒，表现是「切回 DSH 才发出去」。加上三个启动参数就能避免。

| 文件                                                     | 作用                                 |
| ------------------------------------------------------ | ---------------------------------- |
| `Disable DSH Throttling 关闭DSH降频模式（Double-click双击）.bat` | 给桌面、开始菜单、任务栏三个快捷方式加上不降频参数，然后重启 DSH |
| `Restore DSH Normal 恢复DSH纯净模式（Double-click双击）.bat`     | 把参数撤掉，恢复常规启动                       |

**这一步是可选的**：不跑也能用，只是后台时按键转发会偶尔出现不稳定的情况。

跑完终端会打印结果：绿字 `完成。DSH 已按不降频方式运行。` 表示成功；红字表示参数没带上，会被提示改用桌面快捷方式手动开一次。

---

## 十、文件夹里每样东西是干什么的

| 文件                                                      | 作用                                   |
| ------------------------------------------------------- | ------------------------------------ |
| `Deep Conversation 深度沟通.exe`                        | 主程序：字幕条、截图、语音、状态角标、托盘图标 |
| `Deep Conversation Console 深度沟通控制台.exe`         | 设置窗口                                 |
| `Install 安装.bat` / `install.ps1`                      | 把插件接到 DSH（主程序启动时也会自动做一次） |
| `Uninstall 卸载（Double-click双击）.bat` / `uninstall.ps1` | 断开连接                             |
| `Diagnose 诊断（Double-click双击）.bat` / `diagnose.ps1` | 九项自检，结果写进 `Diagnose result 诊断结果.txt` |
| `verified-dsh-version 已验证版本.txt`                   | 这一版验证过的 DSH 版本号              |
| `SHA256.txt`                                            | 当前 exe 与插件文件的哈希              |
| `config.json`                                           | 全部设置，删掉即恢复默认                |
| `shutter.wav`                                           | 快门声                                  |
| `LICENSE`                                               | 许可条款                                |
| `A note from the author 作者的一段话.txt`               | 来源与使用说明                          |
| `stability patch 稳定性补丁\`                           | 可选开关，见第八、第九节                 |
| `plugin\`                                               | 插件本体，被链接进 DSH 的 profile       |
| `logs\`                                                 | 运行日志，出问题先看这里                 |
| `Position 位置.txt`                                     | 字幕条上次的位置，删掉即回到默认         |
| `README 使用说明.md`                                    | 本文件                                  |

### 怎么确认下载没被改过

`SHA256.txt` 里列着两个 exe 和插件的哈希，跑之前先对一下：

```powershell
certutil -hashfile "Deep Conversation 深度沟通.exe" SHA256
```

和 `SHA256.txt` 里那行不一致，说明下载损坏或被改过，删掉重下。压缩包本身的哈希看发布页。

---

## 十一、和 AI 客户端怎么接

深度沟通在本机开了一个桥：`http://127.0.0.1:49321`。DSH 插件通过它取状态、取截图。

| 端点                     | 作用                                                     |
| ------------------------ | -------------------------------------------------------- |
| `GET /hold`              | 当前状态：`held` `seq` `lang` `shot` `hits` `holdMs` `name` |
| `GET /shot/img`          | 取最近一张截图                                            |
| `GET /say?t=文本&c=1`    | 让字幕条显示文本并滚动（上限 5000 字）                    |
| `GET /busy?v=1`          | 告诉字幕条现在在思考（显示「分析中」）                    |
| `GET /voice?p=recording` | 语音状态：录音 / 转写 / 空闲                              |
| `GET /dbg?t=文本`        | 写调试信息到日志                                          |

只有本机可访问，不对外。

---

## 十二、卸载

双击 `Uninstall 卸载（Double-click双击）.bat`，输入 `YES` 回车。它会删掉 DSH 里的插件链接和登记项；**这个文件夹本身不动**，想重装再双击一次 `Deep Conversation 深度沟通.exe` 就会接回去。

想彻底清干净，再删这两个位置（如果存在）：

- `图片\深度沟通\`（截图存档）
- `%LOCALAPPDATA%\DeepTalk\hold-talk`（旧版插件副本残留，卸载脚本会自动清理）

---

## 十三、它的边界与故障排查

它不接管你的鼠标键盘，不读你的文件，不上传任何东西。截图只存在本地，真正的上传发生在插件把图贴进 DSH 输入框时，由你自己的 AI 客户端完成。

### 常见现象

| 现象                       | 原因 / 处理                                                                                                                                                              |
| -------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 按 `PrtSc` 没反应          | ①Windows 抢了键 → 跑 `Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat`；②字幕条程序没在跑 → 双击 `Deep Conversation 深度沟通.exe`；③别的软件（WPS、QQ、Snipaste、录屏工具）抢了键 → 控制台改成 `F9` 试一下 |
| 弹幕在滚的时候截图没反应   | 已修（按键轮询挪到独立线程），升级到当前版本即可                                                                                                                         |
| 没焦点时截图失灵           | 同上，跑一次 `Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat`                                                                                          |
| 要切回 DSH 才发出去        | 后台降频 → 跑 `Disable DSH Throttling 关闭DSH降频模式（Double-click双击）.bat`                                                                                            |
| 字幕条不见了               | 按过 `Insert`，再按一次                                                                                                                                                  |
| 字幕条不滚字幕             | 没有新的回复；或 `%TEMP%` 里 `滚动.txt` 被别的程序占用                                                                                                                    |
| 不能说话                   | 系统默认录音设备不对；控制台里换录音模式试试                                                                                                                              |
| 连拍好几张只处理最后一张   | 设计如此，一次只发一张                                                                                                                                                    |
| 角标显示「未开启」         | 字幕条程序没跑，双击 `Deep Conversation 深度沟通.exe`                                                                                                                     |
| 角标不见了                 | DSH 重启过，插件没加载 → 重启 DSH                                                                                                                                         |

### 出问题先看哪里

1. `logs\` 里按日期命名的日志文件，最后几行通常写着原因。
2. 跑一次 `Diagnose 诊断（Double-click双击）.bat`，把 `Diagnose result 诊断结果.txt` 发我。
3. `verified-dsh-version 已验证版本.txt` 记的是验证过的 DSH 版本，DSH 升级后可能对不上。
