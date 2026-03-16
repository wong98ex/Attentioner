# AttentionerLock (Windows 桌面专注锁定应用)

这是一个原生 `C# WinForms` 桌面应用（`AttentionerLock.exe`），不是脚本应用。

## 主要功能

- 锁定桌面：全屏置顶覆盖（支持多显示器）
- 锁定壁纸：可在设置页选择本地图片作为锁定背景
- 锁定时间：可设置 1-720 分钟
- 倒计时显示：在锁定壁纸上显示实时倒计时（`HH:mm:ss`）
- 倒计时样式：可设置字号、颜色、显示位置（Top/Center/Bottom）
- 提前解锁：锁定期间可输入密码提前结束锁定（支持随机生成密码）
- 专注记录：每次会话结束都会本地记录专注时长
- 提前结束原因：提前解锁时必须填写原因，并记录到历史
- 中英双语：支持中文/English 界面切换
- 快捷键拦截：拦截 Win、Alt+Tab、Alt+F4、Ctrl+Esc、Ctrl+Shift+Esc、Alt+Space 等常见组合

## 快速使用

1. 构建应用

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-win.ps1
```

2. 运行应用

```powershell
.\dist\AttentionerLock.exe
```

也可双击：`Run-AttentionerLock.bat`

## 发布给他人使用

1. 一键生成发布包（自动构建 + 打包）

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\publish-win.ps1 -Version 1.0.0
```

2. 输出目录

- 发布 ZIP：`.\release\AttentionerLock-<version>-win-portable.zip`
- 校验文件：`.\release\AttentionerLock-<version>-win-portable.zip.sha256.txt`
- 更新清单：`.\release\latest.json`

3. 生成安装包（Inno Setup）

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-installer.ps1 -Version 1.0.0
```

输出安装包：`.\release\AttentionerLock-<version>-setup.exe`
（脚本实际会附带时间戳，例如 `AttentionerLock-1.0.0-setup-20260225110000.exe`）

4. 分发建议

- 直接将 ZIP 发给测试用户，解压后双击 `AttentionerLock.exe` 即可运行。
- 或直接分发安装包 `AttentionerLock-<version>-setup.exe`。
- 上传到 GitHub Releases 时，建议同时上传 `.sha256.txt` 供校验完整性。
- 若开启应用内检查更新，请把 `latest.json` 一并发布到可访问 URL。
- 若面向更广泛用户发布，建议后续增加代码签名证书，减少 SmartScreen 告警。

## 配置项

- WallpaperPath：锁屏壁纸路径
- WallpaperSource：背景图片来源（`Auto`/`File`/`Folder`）
- LockMinutes：锁定分钟数
- DailyMinimumMinutes：每日最少学习分钟数（用于时间统计红黄绿判断）
- UnlockPassword：提前解锁密码
- CountdownFontSize：倒计时字号
- CountdownColorHex：倒计时颜色（例如 `#FFFFFF`）
- CountdownPosition：倒计时位置（`Top`/`Center`/`Bottom`）
- Language：界面语言（`zh-CN`/`en-US`）
- UpdateManifestUrl：更新清单地址（例如 `https://your-domain/latest.json`）

配置文件路径：`%APPDATA%\AttentionerLock\config.ini`

专注历史路径：`%APPDATA%\AttentionerLock\focus-history.csv`

## 重要限制

- `Ctrl + Alt + Del` 是 Windows 安全注意序列（SAS），普通用户态程序无法拦截。
- 强制结束进程（例如管理员权限下结束任务）不属于普通应用可完全防护范围。
