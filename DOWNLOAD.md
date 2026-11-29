# Download & Verify

These are the only official sources for the two editions. **Any build from anywhere else is not guaranteed to be the original.**

| Channel | Best for | Link | Status |
| --- | --- | --- | --- |
| **GitHub Releases** | Everyone, fastest, verifiable | TBD | not published yet |
| **MEGA** | Outside China | TBD | not published yet |
| **Baidu Netdisk** | Users in China | TBD (code: TBD) | not published yet |
| **Patreon** | People who want to support the author | TBD | not published yet |

## The two packages

| Package | Product | Size |
| --- | --- | --- |
| `深度沟通-v1.0-中文版.zip` | 深度沟通 (Chinese edition) | 75 KB |
| `DeepConversation-v1.0-English.zip` | Deep Conversation (English edition) | 73.5 KB |

Both editions have identical features — pick one.

## Verify (worth doing once)

Compare the SHA256 after downloading; if it matches, the package is the original:

The checksums live in `SHA256.txt` next to the archives (also repeated in the GitHub Release notes) — they are not embedded in the package, because any change inside the package changes them.

On Windows: hold Shift and right-click inside the folder → "Open PowerShell window here" → run

```
Get-FileHash .\DeepConversation-v1.0-English.zip -Algorithm SHA256
```

Only unzip after it matches. If it doesn't, don't run it — download again.

## Version notes

- This build targets DSH `0.2.2-rc.5` (recorded in `verified-dsh-version.txt` inside the package).
- If the plugin doesn't appear after a DSH upgrade, run the bundled diagnostic (`Diagnose.bat` in this package, `诊断.bat` in the Chinese one) — it tells you which check failed.
