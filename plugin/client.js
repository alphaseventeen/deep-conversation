window.__ModuleLoader__.load({
  id: '@local/deep-conversation',
  factory(require) {
    const React = require('react');
    const h = React.createElement;

    // 按键由「深度沟通」的全局钩子负责：按下 Pause = 截图 + 开始录音，抬起 = 停止并发送。
    // 页面这边只轮询它的本地桥，拿到按下/抬起的边沿，然后点语音插件的按钮。
    const BRIDGE_URL = 'http://127.0.0.1:49321/hold';
    const BRIDGE_BASE = 'http://127.0.0.1:49321';
    const POLL_MS = 120;
    // 诊断通道：把一句话写进面板日志（放在工厂作用域，供 onScreenshot / watchBusy 共用）
    const dbg = (m) => { try { void fetch(BRIDGE_BASE + '/dbg?t=' + encodeURIComponent(String(m)), { cache: 'no-store' }); } catch (e) { } };
    const SEND_TIMEOUT_MS = 30000;

    const START_LABELS = ['开始录音', '重新录音', 'Start recording', 'Record again', '听写', 'Dictate'];
    const STOP_LABELS = ['停止并识别', 'Stop and transcribe'];
    const SEND_LABELS = ['发送', '发送消息', 'Send', 'Send message'];

    function log(...args) {
      console.info('[deep-conversation]', ...args);
    }

    // 角标文案跟着控制台里选的语言走：简中＝中文，繁中＝繁体，其余一律英文
    const BADGE = {
      zh: {
        online: '深度沟通已连接',
        onlineTitle: '按住 Pause 录音并自动发送，PrtSc 截图',
        offline: '深度沟通未开启',
        offlineTitle: '没有连上深度沟通的本地桥，先启动 Deep Conversation 深度沟通.exe',
      },
      zhTW: {
        online: '深度溝通已連接',
        onlineTitle: '按住 Pause 錄音並自動傳送，PrtSc 截圖',
        offline: '深度溝通未開啟',
        offlineTitle: '沒有連上深度溝通的本機橋，先啟動 深度溝通.exe',
      },
      en: {
        online: 'Deep Conversation ON',
        onlineTitle: 'Hold Pause to record and send; PrtSc to screenshot',
        offline: 'Deep Conversation OFF',
        offlineTitle: 'Local bridge unreachable — start Deep Conversation 深度沟通.exe first',
      },
    };

    function badgeFor(lang) {
      if (lang === 'zh') return BADGE.zh;
      if (lang === 'zhTW') return BADGE.zhTW;
      return BADGE.en;
    }

    // 让深度沟通的滚动条显示一句话（例如识别失败的原因）
    function sayToPanel(text, center) {
      const url =
        BRIDGE_BASE + '/say?t=' + encodeURIComponent(text) + (center ? '&c=1' : '');
      fetch(url, { cache: 'no-store' }).catch(() => {});
    }

    function buttons() {
      return Array.from(document.querySelectorAll('button[aria-label]'));
    }

    function findButton(labels) {
      for (const button of buttons()) {
        const label = (button.getAttribute('aria-label') || '').trim();
        if (labels.includes(label)) return button;
      }
      return null;
    }

    function visible(node) {
      return node && node.offsetParent !== null;
    }

    function composerInput() {
      for (const area of document.querySelectorAll('textarea')) {
        if (!visible(area) || area.disabled || area.readOnly) continue;
        return { el: area, kind: 'textarea' };
      }
      for (const node of document.querySelectorAll('[contenteditable="true"]')) {
        if (!visible(node)) continue;
        return { el: node, kind: 'contenteditable' };
      }
      return null;
    }

    function readValue(input) {
      if (!input) return '';
      if (input.kind === 'textarea') return (input.el.value || '').trim();
      return (input.el.innerText || input.el.textContent || '').trim();
    }

    function sendButton() {
      for (const button of buttons()) {
        const label = (button.getAttribute('aria-label') || '').trim();
        if (label && !button.disabled && SEND_LABELS.includes(label)) return button;
      }
      return null;
    }

    function dispatchEnter(el) {
      const options = {
        key: 'Enter',
        code: 'Enter',
        keyCode: 13,
        which: 13,
        bubbles: true,
        cancelable: true,
        composed: true,
      };
      el.focus();
      el.dispatchEvent(new KeyboardEvent('keydown', options));
      el.dispatchEvent(new KeyboardEvent('keyup', options));
    }

    function submit(input) {
      const button = sendButton();
      if (button) {
        button.click();
        return '发送按钮';
      }
      dispatchEnter(input.el);
      return '回车';
    }


    // ---------- 截图自动发送 ----------
    // 面板每截一张图 shot 加一，这里发现变化就取回那张 PNG，
    // 当成附件塞进输入框再发送（走模拟粘贴/拖放，DSH 改界面时最先失效）
    async function fetchShot(name) {
      const r = await fetch(BRIDGE_BASE + '/shot/img', { cache: 'no-store' });
      if (!r.ok) throw new Error('取图失败 HTTP ' + r.status);
      const blob = await r.blob();
      const fileName = name || 'shot.png';
      try {
        return new File([blob], fileName, { type: blob.type || 'image/png' });
      } catch (e) {
        const f = blob;
        f.name = fileName;
        return f;
      }
    }

    function pasteFile(el, file) {
      let sent = false;
      try {
        const dt = new DataTransfer();
        dt.items.add(file);
        el.focus();
        const ev = new ClipboardEvent('paste', { clipboardData: dt, bubbles: true, cancelable: true });
        el.dispatchEvent(ev);
        sent = true;
      } catch (e) {
        log('粘贴事件失败：', String(e && e.message));
      }
      return sent;
    }

    function dropFile(el, file) {
      try {
        const dt = new DataTransfer();
        dt.items.add(file);
        for (const type of ['dragenter', 'dragover', 'drop']) {
          const ev = new DragEvent(type, { dataTransfer: dt, bubbles: true, cancelable: true });
          (el || document).dispatchEvent(ev);
        }
        return true;
      } catch (e) {
        log('拖放事件失败：', String(e && e.message));
        return false;
      }
    }


    // 状态栏图标：一条描边的对话气泡，里面三根竖条；尺寸 1.1em、线宽 1.5，与旁边「缓存命中」的圆柱图标等重
    function BarIcon() {
      // 与旁边胶囊同一套中性色：描边和竖条都取 currentColor，深色主题自动变白、浅色自动变黑
      return h('svg', {
        width: '1.1em', height: '1.1em', viewBox: '0 0 32 32', fill: 'none',
        style: { flex: '0 0 auto', display: 'block' },
      },
        h('rect', { x: 2.2, y: 3.2, width: 27.6, height: 21.6, rx: 8.6, stroke: 'currentColor', strokeWidth: 2.2 }),
        h('polygon', { points: '9,24 16.5,24 9.6,30.4', fill: 'currentColor' }),
        h('rect', { x: 12, y: 8.2, width: 8, height: 2.8, rx: 1.4, fill: 'currentColor' }),
        h('rect', { x: 10, y: 12.6, width: 12, height: 2.8, rx: 1.4, fill: 'currentColor' }),
        h('rect', { x: 11.6, y: 17, width: 8.8, height: 2.8, rx: 1.4, fill: 'currentColor' })
      );
    }
    function Badge(props) {
      // 尺寸不再猜：挂载后去量同排胶囊的真实字号与高度，原样复制，邻居变了就跟着变
      const ref = React.useRef(null);
      const [cal, setCal] = React.useState({ fs: 0, h: 0 });
      React.useEffect(() => {
        function sync() {
          const el = ref.current;
          if (!el) return;
          let node = el.parentElement;
          for (let up = 0; up < 3 && node; up++) {
            const kids = Array.prototype.slice.call(node.children);
            if (kids.length > 1) {
              let best = null;
              for (let i = 0; i < kids.length; i++) {
                const k = kids[i];
                if (k === el || k.contains(el)) continue;
                const r = k.getBoundingClientRect();
                if (r.height < 14 || r.height > 90 || r.width < 24) continue;
                if (!best || r.height > best.h) {
                  const cs = window.getComputedStyle(k);
                  best = { h: r.height, fs: parseFloat(cs.fontSize) || 0,
                    bg: cs.backgroundColor, bd: cs.borderTopColor + '/' + cs.borderTopWidth,
                    rad: cs.borderTopLeftRadius, col: cs.color };
                }
              }
              if (best && best.h) {
                setCal(function (prev) {
                  return Math.abs(prev.h - best.h) < 0.6 && Math.abs(prev.fs - best.fs) < 0.6
                    && prev.bg === best.bg && prev.bd === best.bd ? prev : best;
                });
                return;
              }
            }
            node = node.parentElement;
          }
        }
        sync();
        const t = setInterval(sync, 1000);
        return function () { clearInterval(t); };
      }, []);
      const st = {
        display: 'inline-flex',
        alignItems: 'center',
        gap: '0.4em',
        height: cal.h ? Math.round(cal.h) + 'px' : '1.75em',
        padding: '0 0.85em',
        boxSizing: 'border-box',
        fontSize: cal.fs ? cal.fs + 'px' : 'inherit',
        lineHeight: '1',
        verticalAlign: 'middle',
        color: 'inherit',
        opacity: 0.9,
        // 优先照抄旁边胶囊算出来的底色/描边/圆角；量不到时退回按当前文字色推导
        background: cal.bg && cal.bg !== 'rgba(0, 0, 0, 0)' ? cal.bg : 'color-mix(in srgb, currentColor 10%, transparent)',
        border: cal.bd ? '1px solid ' + (cal.bd.split('/')[0] || 'transparent') : '1px solid color-mix(in srgb, currentColor 26%, transparent)',
        borderRadius: cal.rad && cal.rad !== '0px' ? cal.rad : '999px',
        userSelect: 'none',
        pointerEvents: 'none',
        whiteSpace: 'nowrap',
      };
      return h('span', { ref: ref, title: props.title, style: st }, h(BarIcon, null), props.text);
    }

    return {
      inject: ['slots'],
      apply(ctx) {
        let lastSeq = -1;
        let lastHeld = 0;
        let waiting = null;
        let online = false;
        let setStatus = null;
        let currentBadge = null;   // 记住最后一次状态：轮询可能早于角标挂载

        function stopWaiting() {
          if (waiting !== null) {
            clearInterval(waiting);
            waiting = null;
          }
        }

        function setBadge(text, title) {
          currentBadge = { text, title };
          if (setStatus) setStatus(currentBadge);
        }

        log('已加载，桥 =', BRIDGE_URL);

        function waitForTranscriptAndSend(baseline) {
          stopWaiting();
          const started = Date.now();
          waiting = setInterval(() => {
            const input = composerInput();
            if (!input) {
              stopWaiting();
              log('找不到输入框，无法发送');
              sayToPanel('找不到输入框，没有发出去', true);
              return;
            }
            const text = readValue(input);
            // 草稿变了就是识别成功，直接发（不再看页面上的提示文字，
            // 那句「未识别到语音」会残留在 DOM 里，老让它提前退出 - m16060）
            if (text && text !== baseline) {
              stopWaiting();
              log(
                '准备发送：输入框类型=' + input.kind,
                '按钮=' + buttons().map((b) => (b.getAttribute('aria-label') || '') + (b.disabled ? '(禁用)' : '')).filter(Boolean).join(' | '),
              );
              const how = submit(input);
              log('已用' + how + '发送：', text.slice(0, 40));
              return;
            }
            const recording = !!findButton(STOP_LABELS);
            if (!recording && Date.now() - started > 6000) {
              stopWaiting();
              log('录音已收起 6 秒仍没有文字，判定没识别到');
              sayToPanel(panelLang === 'en' ? 'No speech detected' : '未识别到语音', true);
              return;
            }
            if (Date.now() - started > 20000) {
              stopWaiting();
              log('等待转写超时，未发送');
              sayToPanel('语音识别超时，没有发出去');
            }
          }, 200);
        }

        function onPress() {
          setVoicePhase('recording');
          const trigger = findButton(START_LABELS);
          if (!trigger) {
            log(
              '没找到录音按钮，页面按钮 aria-label：',
              buttons()
                .map((b) => b.getAttribute('aria-label'))
                .filter(Boolean)
                .join(' | '),
            );
            return;
          }
          if (trigger.disabled) log('录音按钮处于禁用状态');
          stopWaiting();
          trigger.click();
          log('开始录音');
          // 点完确认一下有没有真的进录音态，没有就把页面上的按钮名打出来
          setTimeout(() => {
            if (!findButton(STOP_LABELS)) {
              log(
                '点开始后 1 秒仍没有停止按钮，当前按钮：',
                buttons()
                  .map((b) => b.getAttribute('aria-label'))
                  .filter(Boolean)
                  .join(' | '),
              );
            }
          }, 1000);
        }

        // 按得太短（<250ms）＝误碰：点取消，不发（m21374 把防误碰从「延迟开始」改成「事后丢弃」）
        function onCancel() {
          setVoicePhase('');
          const cancel = findButton(['取消', 'Cancel']);
          if (cancel) { cancel.click(); log('按住太短，已取消这次录音'); }
          else log('按住太短，但没找到取消按钮');
        }

        // 松开时录音界面可能还没渲染完，重试最多 2 秒再放弃（用户 m16036）
        function onRelease() {
          setVoicePhase('transcribing');
          const input = composerInput();
          const baseline = readValue(input);
          let tries = 0;
          const attempt = () => {
            const stop = findButton(STOP_LABELS);
            if (stop) {
              stop.click();
              log('停止并识别，原草稿 =', JSON.stringify(baseline.slice(0, 40)));
              waitForTranscriptAndSend(baseline);
              return;
            }
            if (++tries > 50) {
              log('5 秒内始终没有停止按钮，这次不算录音');
              return;
            }
            setTimeout(attempt, 100);
          };
          attempt();
        }


        let lastShot = null;
        let shotQueue = Promise.resolve();

        async function onScreenshot(name) {
          try {
            const input = composerInput();
            if (!input) {
              log('截图到了，但找不到输入框');
              sayToPanel('找不到输入框，截图没有发出去', true);
              return;
            }
            const file = await fetchShot(name);
            log('取到截图', file.name, file.size, '字节');
            // 只走一条路：粘贴发出去就不再拖放，避免同一张图进两次（m16920）
            const pasted = pasteFile(input.el, file);
            if (!pasted) {
              log('粘贴事件没发出去，改用拖放');
              dropFile(input.el, file);
            }
            await new Promise((r) => setTimeout(r, 500));
            await new Promise((r) => setTimeout(r, 500));
            const how = submit(input);
            log('截图已用' + how + '发送：', file.name);
          } catch (error) {
            const msg = String(error && error.message);
            log('截图发送失败：', msg);
            // 面板刚重启时 shot 归零，会先撞一次 404：这不是用户的事，别弹提示（m18373 审查）
            if (msg.indexOf('HTTP 404') < 0) sayToPanel('截图没有发出去', true);
          }
        }

        // ---- 把 AI 的回复整段推进滚动条（m17207）----
        // 只有一条判定：不是流式输出、内容跟上一次不一样，就推过去。
        let lastReply = null;   // null = 还没初始化过

        function readLatestReply() {
          // DSH 的节点 kind 只有 user / turn-process / context / assistant-step / tool-call / turn-tail，
          // 回复正文在 assistant-step 里，所以取「最后一条 user 之后」的所有 assistant-step 拼起来。
          const nodes = Array.prototype.slice.call(document.querySelectorAll('[data-chat-flow-kind]'));
          let lastUser = -1;
          nodes.forEach((el, i) => {
            if (el.getAttribute('data-chat-flow-kind') === 'user') lastUser = i;
          });
          const parts = [];
          for (let i = lastUser + 1; i < nodes.length; i++) {
            if (nodes[i].getAttribute('data-chat-flow-kind') !== 'assistant-step') continue;
            if (nodes[i].hasAttribute('data-streaming') || nodes[i].querySelector('[data-streaming]')) return '';
            const piece = (nodes[i].innerText || '').trim();
            if (piece) parts.push(piece);
          }
          if (!parts.length) return '';
          return parts
            .join('\n')
            .split('\n')
            .filter((line) => !/^已完成，用时/.test(line.trim()))
            .join('\n')
            .trim();
        }

        function watchReplies() {
          const text = readLatestReply();
          // 首轮只记下现状、不推：插件被重新加载（改配置/装插件会让 DSH 重读）时，
          // 屏幕上那条旧回复会原样再推一遍，看着像重复推送（m19097）
          if (lastReply === null) { lastReply = text || ''; return; }
          if (!text || text === lastReply) return;
          lastReply = text;
          const clipped = text.length > 5000 ? text.slice(0, 5000) + '……' : text;
          log('推回复到滚动条', clipped.length, '字');
          sayToPanel(clipped);
        }


        // ---- 把语音阶段推给面板：录音中 / 转写中 / 结束（m17453）----
        let lastPhase = null;

        function setVoicePhase(phase) {
          if (phase === lastPhase) return;
          lastPhase = phase;
          fetch(BRIDGE_BASE + '/voice?p=' + encodeURIComponent(phase), { cache: 'no-store' }).catch(() => {});
        }

        // ---- DSH 在思考 → 面板显示「分析中」----
        let lastBusy = null;

        let busyDbg = 0;
        async function watchBusy() {
          try {
            const busy = !!document.querySelector('[data-streaming]');
            if (busyDbg++ % 10 === 0) {
              try {
                const steps = document.querySelectorAll('[data-chat-flow-kind="assistant-step"]').length;
                const strip = document.querySelectorAll('[data-streaming]').length;
                dbg('watchBusy streaming=' + (busy ? 1 : 0) + ' n=' + strip + ' steps=' + steps + ' last=' + (lastBusy ? 1 : 0));
              } catch (e2) { }
            }
            if (busy !== lastBusy) {
              lastBusy = busy;
              if (busy) setVoicePhase('');   // 开始思考＝这条已经发出去了，语音阶段收尾
              await fetch(BRIDGE_BASE + '/busy?v=' + (busy ? 1 : 0), { cache: 'no-store' });
            }
          } catch (e) {}
        }

        let panelLang = 'zh';   // 面板告诉我们的界面语言
        let badgeLang = '';     // 上次画角标时用的语言

        function paintBadge(onlineState) {
          const t = badgeFor(panelLang);
          if (onlineState) setBadge(t.online, t.onlineTitle);
          else setBadge(t.offline, t.offlineTitle);
          badgeLang = panelLang;
        }

        async function poll() {
          try {
            const response = await fetch(BRIDGE_URL, { cache: 'no-store' });
            const data = await response.json();
            if (!online) {
              online = true;
              paintBadge(true);
              log('桥已连接');
            }
            if (typeof data.lang === 'string' && data.lang) panelLang = data.lang;
            if (online && badgeLang !== panelLang) paintBadge(true);
            const shot = Number(data.shot) || 0;
            if (lastShot === null) lastShot = shot;
            else if (shot !== lastShot) {
              lastShot = shot;
              // 排队发送：连拍时第二张要等第一张发完，否则两张会挤进同一条消息
              shotQueue = shotQueue.then(() => onScreenshot(data.name)).catch(() => {});
            }
            const held = Number(data.held) || 0;
            const seq = Number(data.seq) || 0;
            if (seq === lastSeq) return;
            const rising = held === 1 && lastHeld === 0;
            const falling = held === 0 && lastHeld === 1;
            lastSeq = seq;
            lastHeld = held;
            if (rising) onPress();
            else if (falling) { if ((Number(data.holdMs) || 0) < 250) onCancel(); else onRelease(); }
          } catch (error) {
            if (online) {
              online = false;
              paintBadge(false);
              log('桥断开：', String(error && error.message));
            }
          }
        }

        ctx.effect(() => {
          const timer = setInterval(poll, POLL_MS);
          void poll();
          const replyTimer = setInterval(watchReplies, 700);
          // 「分析中」改为监听页面变化（m21302），带诊断：把回调次数与异常写进面板日志
          let mutCount = 0;
          let busyPending = null;
          const scheduleBusy = () => {
            if (busyPending) return;
            busyPending = setTimeout(() => {
              busyPending = null;
              try { void watchBusy(); } catch (e) { dbg('watchBusy threw: ' + String(e && e.message)); }
            }, 80);
          };
          let busyObserver = null;
          try {
            busyObserver = new MutationObserver(() => {
              mutCount++;
              if (mutCount <= 3 || mutCount % 200 === 0) dbg('mut #' + mutCount);
              scheduleBusy();
            });
            busyObserver.observe(document.body, {
              childList: true, subtree: true, characterData: true,
              attributes: true, attributeFilter: ['data-streaming'],
            });
            dbg('observer started, body=' + (document.body ? 'ok' : 'null'));
          } catch (e) { dbg('observer failed: ' + String(e && e.message)); }
          const busyTimer = busyObserver ? null : setInterval(watchBusy, 500);
          dbg('mode=' + (busyObserver ? 'observer' : 'poll'));
          // 「分析中」由页面按 DSH 是否真的在思考来推送，不再由截图触发（m17391）
          void watchBusy();
          return () => {
            clearInterval(timer);
            clearInterval(replyTimer);
            clearInterval(busyTimer);
          };
        });

        function BadgeHost() {
          const [state, setLocal] = React.useState(
            currentBadge || { text: badgeFor(panelLang).offline, title: badgeFor(panelLang).offlineTitle },
          );
          React.useEffect(() => {
            setStatus = setLocal;
            if (currentBadge) setLocal(currentBadge);
            return () => {
              setStatus = null;
            };
          }, []);
          return h(Badge, { text: state.text, title: state.title });
        }

        ctx.slots.inject('conversation.composer.dock', () =>
          ctx.slots.register(
            { name: 'conversation.composer.dock', id: 'deep-conversation-badge', order: 60 },
            BadgeHost,
          ),
        );
      },
    };
  },
});
