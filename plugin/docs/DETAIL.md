# 深度沟通

把系统级按键接进对话：按住 **Pause** 说话，松开后自动停止录音、等待转写、把文字发出去；按 **PrtSc** 截图，图会自动进入输入框并发送；按 **Insert** 收起或放回字幕条。

本插件本身不含语音识别，也不含 AI。转写用的是 DSH 客户端自带的语音输入，看图、写字由你接的那个模型完成——插件只负责「按键 → 录音/截图 → 发送」这一段。

## 需要官方语音插件

**两件事分开看**：界面显示与字幕适配十五种语言，这是本插件自带的；语音录入与识别不在这里，它需要 DSH 官方语音插件，识别语言也受那个插件自带的清单限制。

说话这一半依赖 DSH 官方的语音输入插件（`@deepseek-ai/dsh-experimental-voice-input-bundle`，插件页里叫「语音输入（实验性）」）。

- 它必须是**开启**状态，否则按住 Pause 只会调起录音，没有转写，屏幕上看不出报错。
- 它的首次使用需要安装本地转写依赖，装好之前同样不会出字；先在 DSH 设置里手动按一次麦克风，确认能出字，再装本插件最省事。
- 本插件不替代它，也不转发音频：按键、录音、停止、等结果，这四步都是点它自己的按钮完成的。

## 依赖

需要 Deep Conversation 深度沟通.exe 在同时运行：它轮询按键、起本地桥 127.0.0.1:49321，并把状态推给面板。关掉它，本插件就只剩一个「深度沟通未开启」的角标。

按键用 15 毫秒一次的 `GetAsyncKeyState` 轮询读取（跑在独立线程，字幕条滚动时也不会被饿死），不用全局钩子——钩子会被部分游戏的保护机制拦掉，轮询不会。

## 用法

1. 先启动 Deep Conversation 深度沟通.exe，输入框下方状态行右侧会出现「深度沟通已连接」角标。
2. 按住 Pause 说话，松开即结束；也可以在控制台把「录音模式」改成按一下开始、再按一下结束。
3. 按 PrtSc 截图，图会同时进剪贴板。
4. 按 Insert 收起或放回字幕条；托盘里的黑天鹅图标左键也是同一件事。
5. 托盘图标右键：打开控制台、退出。

三个键都能在 Deep Conversation Console 深度沟通控制台.exe 里改，改完点保存，面板半秒内生效，不用重启。

> 想用 PrtSc 又要它不触发系统截图：双击「Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat」。Windows 11 上等效于 设置 → 辅助功能 → 键盘 → 关掉「使用打印屏幕键打开截图工具」。

## 控制台能改什么

- 三个按键（截图 / 语音 / 显隐字幕条）
- 录音模式：按住说话，或按一下开始、再按一下结束
- 截图保存路径：留空则存到「图片」里的默认文件夹，选了就立刻生效
- 滚动速度、字幕条宽高、字号、透明度、字体颜色、字体风格
- 界面语言，共十五种

## 支持的十五种语言

简体中文、繁體中文、English、日本語、한국어、Français、Deutsch、Русский、Español、العربية、ไทย、Tiếng Việt、Italiano、Português、Polski。

切换后，控制台与字幕条的状态文字（待命中 / 读取语音中 / 分析中 / 截图已保存）一起跟着变。程序名按语言分工：简体中文与繁体中文显示「深度沟通」「深度沟通控制台」，其余十三种语言显示「Deep Conversation」「Deep Conversation Console」。

两处不随语言变，是固定的中英双语：托盘图标悬停提示（`Deep Conversation 深度沟通`）与托盘右键菜单（`Open Console 打开控制台` / `Exit 退出`），这样无论界面切到哪种语言，鼠标移上去都认得出来。

阿拉伯语、泰语、韩语会自动换用系统里带这些字形的字体（Segoe UI / Leelawadee UI / Malgun Gothic），否则宋体渲染成方块。

## 行为细节

- 按键零延迟：按下立刻通知页面开始录音，不先等「最短按住时间」。
- 误碰的处理放在事后：整段按住不足 250 毫秒时，页面点「取消」，不发送。
- 松开后如果「停止并识别」按钮还没渲染出来，会每 100 毫秒重试一次，最多 5 秒。
- 截图：贴进输入框后等约 1 秒再发送。这段等待是给 DSH 处理原图（解码、缩略图、挂附件）留的余量；图特别大时可能不够，表现为发出的消息里没有图。
- 面板状态跟着真实状态走：按住显「读取语音中」，等转写显「分析中」，DSH 真正在生成也显「分析中」（页面用 MutationObserver 观察 DSH 的流式标记后推给面板），其余时间「待命中」。
- 回复稳定后整段推进字幕条，从右往左滚。点一下条可以清空，再点一次重播上一条。
- 角标样式跟随状态栏：与旁边「缓存命中」等胶囊等高同字号，中性与 DSH 自身控件一致。

## 边界

- 依赖 DSH 客户端内部的两处结构：流式标记 `data-streaming` 与消息节点 `data-chat-flow-kind`。DSH 大版本更新后若改名，字幕和「分析中」可能失效，用「Diagnose 诊断（Double-click双击）.bat」可以定位。
- 语音识别完全交给官方插件，本插件不训练、不下发、不上传任何音频。
- 不提供唤醒词、常开麦克风、语音合成。
- 字幕条透明度调到 0% 仍然占点击区域，不会自动穿透。

---

# Deep Conversation

Wire system-level keys into the conversation: hold **Pause** to talk — the plugin stops the recording on release, waits for transcription, and sends the text; press **PrtSc** to take a screenshot, which lands in the composer and is sent automatically; press **Insert** to hide or bring back the subtitle bar.

This plugin contains no speech recognition and no AI of its own. Transcription is done by DSH's built-in voice input, and reading images or writing replies is done by whichever model you have connected — the plugin only covers the stretch from keypress to recording/screenshot to send.

## Requires the official voice plugin

Keep these two apart: the interface and the subtitle bar support fifteen languages on their own; voice capture and recognition are a different matter — they need DSH's official voice plugin, and the languages you can pick there are limited by that plugin's own list.

The talking half depends on DSH's official voice input plugin (`@deepseek-ai/dsh-experimental-voice-input-bundle`, listed as "Voice input (experimental)" on the plugins page).

- It must be **enabled**. Otherwise holding Pause only starts a recording, transcribes nothing, and shows no error on screen.
- Its first use installs local transcription dependencies. Until that finishes it also produces no text. The easiest order is: press the microphone once inside DSH, confirm text comes out, then install this plugin.
- This plugin does not replace it or forward audio: keypress, recording, stopping and waiting for the result are all done by clicking its own buttons.

## Dependency

Deep Conversation 深度沟通.exe must be running at the same time: it polls the keys, hosts the local bridge on 127.0.0.1:49321, and pushes state to the bar. Close it and this plugin is reduced to a "Deep Conversation OFF" badge.

Keys are read by polling `GetAsyncKeyState` every 15 ms (on a dedicated thread, so a scrolling subtitle bar cannot starve it). No global hook — hooks get blocked by some games' protection, polling does not.

## How to use

1. Start Deep Conversation 深度沟通.exe first; a "Deep Conversation ON" badge appears at the right of the status row under the composer.
2. Hold Pause to talk, release to finish; or switch "Recording mode" in the console to press-to-start, press-again-to-stop.
3. Press PrtSc to take a screenshot; the image also goes to the clipboard.
4. Press Insert to hide or restore the subtitle bar; left-clicking the black-swan icon in the tray does the same thing.
5. Right-click the tray icon: open the console, quit.

All three keys can be changed in Deep Conversation Console 深度沟通控制台.exe. Save and the bar picks it up within half a second — no restart.

> If you want to keep using PrtSc without the system screenshot tool firing: double-click "Disable Windows PrtSc 关闭Windows截图接管（Double-click双击）.bat". On Windows 11 that is equivalent to Settings → Accessibility → Keyboard → turn off "Use the Print screen key to open Snipping Tool".

## What the console can change

- The three keys (screenshot / voice / toggle subtitle bar)
- Recording mode: hold to talk, or press once to start and again to stop
- Screenshot folder: leave empty for the default folder under Pictures; a chosen folder takes effect immediately
- Scroll speed, bar width and height, font size, opacity, text colour, font style
- Interface language, fifteen in total

## The fifteen supported languages

简体中文, 繁體中文, English, 日本語, 한국어, Français, Deutsch, Русский, Español, العربية, ไทย, Tiếng Việt, Italiano, Português, Polski.

Switching a language changes the console and the bar's status words (idle / reading voice / analysing / screenshot saved) together. Program names are split by language: Simplified and Traditional Chinese show 深度沟通 and 深度沟通控制台; the other thirteen show Deep Conversation and Deep Conversation Console.

Two things deliberately do not follow the language and stay bilingual: the tray tooltip (`Deep Conversation 深度沟通`) and the tray right-click menu (`Open Console 打开控制台` / `Exit 退出`). That way the icon is recognisable no matter which UI language is active.

Arabic, Thai and Korean automatically switch to system fonts that carry those glyphs (Segoe UI / Leelawadee UI / Malgun Gothic); otherwise SimSun renders them as boxes.

## Behaviour details

- Zero key latency: pressing notifies the page to start recording immediately, with no "minimum hold time" wait.
- Accidental taps are handled afterwards: if the whole hold is under 250 ms the page clicks Cancel and nothing is sent.
- On release, if the "stop and transcribe" button has not rendered yet, it retries every 100 ms for up to 5 seconds.
- Screenshot: after pasting into the composer it waits about 1 second before sending. That wait is headroom for DSH to process the original image (decode, thumbnail, attach); very large images may exceed it, which shows up as a sent message with no image.
- The bar follows real state: hold shows "reading voice", waiting for transcription shows "analysing", DSH actually generating also shows "analysing" (the page watches DSH's streaming marker with a MutationObserver and pushes it to the bar), and the rest of the time it is idle.
- Once a reply settles, the whole text is pushed onto the bar and scrolls right to left. Click the bar once to clear it, again to replay the previous message.
- The badge matches the status bar: same height and font size as the neighbouring "cache hit" pills, neutral like DSH's own controls.

## Boundaries

- Depends on two internal structures of the DSH client: the streaming marker `data-streaming` and the message node `data-chat-flow-kind`. If a major DSH update renames them, the subtitle bar and the "analysing" state may stop working; "Diagnose 诊断（Double-click双击）.bat" helps locate it.
- Speech recognition is entirely the official plugin's job. This plugin does not train on, download or upload any audio.
- No wake word, no always-on microphone, no speech synthesis.
- A subtitle bar at 0% opacity still occupies its click area; it does not become click-through.
