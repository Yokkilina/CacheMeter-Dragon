# CacheMeter Dragon · 银紫龙娘

Windows 上的 Codex 提示词缓存与额度监视器。每 2 秒读取本地记录，支持置顶、精简窗口和会话切换。无需 API Key。

![完整版，使用模拟数据](docs/preview.png)
![精简版，使用模拟数据](docs/mini.png)

## 下载与运行

从仓库的 **Releases** 页面选择一个版本。安装包和便携版功能相同。

- **CacheMeter-Dragon-Setup-v1.1.1.exe** 提供中文安装向导、开始菜单入口、可选桌面快捷方式和卸载程序，仅为当前用户安装。
- **CacheMeter-Dragon-v1.1.1.exe** 双击运行即可。

需要 Windows 10 或 11，建议使用 .NET Framework 4.8。发行文件未签名，可以用 PowerShell 的 `Get-FileHash` 核对 SHA256SUMS.txt。安装前请先退出旧版监视器。

## 读懂窗口

默认跟随最近写入用量记录的会话。展开顶部列表可以锁定会话。多个会话同时运行时，最新活跃的会话可能与当前打开的聊天不同。

- **累计命中率** 取最新有效累计计数，计算 cached_input_tokens ÷ input_tokens。上次请求单独计算。柱状图从左到右展示最近最多 20 条有效统计。
- **5 小时和每周剩余** 根据本机所有会话近期的 Codex 额度记录估算，显示 100% 减去已用百分比。悬停查看记录时间，重置时间按系统时区显示。缺失或已过期时显示横线。切换账号后可能暂时看到先前账号的数据。
- **隐私** 程序读取 CODEX_HOME 下的 sessions 和 session_index.jsonl，默认位置为用户目录下的 .codex。界面可能显示会话名称和 ID 前缀，分享截图前请检查。监视器不上传日志，也不主动请求远程额度。日志格式变化可能影响统计。

## 从源码构建

在 64 位 Windows 上安装 .NET Framework 4.8，使用 PowerShell 7 在仓库根目录运行以下命令。

~~~powershell
pwsh -File build.ps1
pwsh -File tests/demo.ps1
~~~

生成的便携版位于 dist。测试在临时目录创建模拟日志，核对两种模式的数值，并更新 docs 中的示例截图。图标已包含在仓库中，修改 avatar.png 后可运行 icon.ps1 重新生成。

如需安装包，请安装 [Inno Setup](https://jrsoftware.org/isdl.php) 并把 ISCC.exe 加入 PATH，再运行以下命令。构建脚本下载并验证 Inno Setup 仓库中的简体中文语言文件，保留其原始署名。

~~~powershell
pwsh -File package.ps1
~~~

## 可选的 Codex 插件

安装 Node.js 20 或更新版本后，可从仓库根目录运行以下命令。请保留本地仓库作为插件源。

~~~powershell
codex plugin marketplace add .
codex plugin add cache-meter@cache-tools-local
~~~

在新会话使用 `$cache-rate` 查看命中率。也可以直接运行 `node plugins/cache-meter/skills/cache-rate/meter.mjs --recent`。图形监视器可以独立使用。

## 许可

代码采用 [MIT 许可证](LICENSE)。龙娘插画和图标基于用户提供的参考图生成，不在代码的 MIT 授权范围内。第三方组件和语言文件遵循各自的许可。本项目与 OpenAI 无隶属关系。
