<p align="center">
  <img src="Docs/icon.png" width="64" height="64" alt="">
</p>
<h1 align="center">Open Clipboard for Windows</h1>
<p align="center">
  按 <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>V</kbd>，找回复制过的文字、图片和文件，直接粘贴到光标处。
</p>
<p align="center">
  <a href="https://vibecodingworks.github.io/.github/?latest=open-clipboard-for-windows/windows-x64"><strong>下载 MSI 安装包</strong></a> &nbsp;·&nbsp; <a href="https://vibecodingworks.github.io/.github/?latest=open-clipboard-for-windows/windows-x64-zip">免安装 ZIP</a> &nbsp;·&nbsp; <a href="https://github.com/vibecodingworks/open-clipboard-for-windows/releases">更新与校验</a>
  <br>
  <sub>最新探索版　·　Windows 10 1809 及以上 x64　·　.NET Framework 4.8</sub>
</p>
<p align="center">
  <a href="README.en.md">English</a> &nbsp;·&nbsp; <a href="Docs/Guide.md">使用指南</a> &nbsp;·&nbsp; <a href="Docs/Development.md">开发与验证</a> &nbsp;·&nbsp; <a href="https://github.com/vibecodingworks/open-clipboard">macOS 版</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="Docs/tour-still.png">
    <img src="Docs/tour.png" width="760" alt="按 Ctrl + Shift + V 呼出历史，搜索「湖畔」，按向下键选中「湖畔日落」，空格预览，回车取用">
  </picture>
  <br>
  <sub><a href="Docs/tour.png">示例动画</a> &nbsp;·&nbsp; <a href="Docs/dark.png">深色模式</a> &nbsp;·&nbsp; <a href="Docs/grid.png">图片网格</a> &nbsp;·&nbsp; <a href="Docs/standalone.png">独立窗口</a> &nbsp;·&nbsp; <a href="Docs/inline-preview.png">图文预览</a></sub>
</p>

## 第一次粘贴

1. **安装并打开。** 运行 MSI，从开始菜单打开 **Open Clipboard**。使用 ZIP 时，请将整个压缩包解压到新文件夹，再运行 `OpenClipboard.exe`。程序和安装包暂未签名，可在发布页核对 SHA-256。
2. **试着连续复制两段文字。** 应用只记录启动后复制的内容。想保留启动前的那一条，可以右键托盘图标，选择「保存当前剪贴板」。
3. **回到要输入的地方。** 按 **Ctrl + Shift + V**，输入第一段里的几个字。也可以搜来源应用、文件名，或用 **↑ / ↓** 选一条记录。
4. **看一眼底栏的粘贴目标。** 按 **Enter** 或双击，把第一段粘贴回来。用托盘或开始菜单直接打开时，回车只会复制。目标改变或权限不足时，检查剪贴板内容后可用 **Ctrl + V** 手动粘贴。

**更改呼出键**　从 0.91.0 起，默认按 **Ctrl + Shift + V** 呼出历史。升级时会替换旧默认键，保留其他自定义组合。在「设置 → 通用 → 快捷键与快贴」中可直接录制，也可从「常用呼出键」选择 **Win + Shift + V** 或 **Win + V**。如果系统已占用该组合，会保留原设置。

**从旧版升级**　保存编辑内容，从托盘或设置退出应用，再直接运行新 MSI。沿用原来的历史和分组，无需卸载或迁移数据库。

## 用键盘整理和取用

| 想做什么 | 默认操作 |
| --- | --- |
| 确认长文、图片或 PDF 的内容 | **空格** 预览，**Esc** 返回 |
| 选择带编号的记录 | 按住 **Alt** 显示编号，按 **1–9** 或 **0** 取用 |
| 只复制，或者只粘贴文字 | **Ctrl + C** 只复制。列表单选时按 **Ctrl + Shift + Insert** 粘贴纯文本 |
| 给截图起个方便检索的名字 | **Ctrl + T** 改标题，**Enter** 保存 |
| 修改文字或在图片上做标记 | **Ctrl + E** 编辑，**Ctrl + S** 保存 |
| 一次取用多条 | 在列表中按 **Shift + ↑ / ↓** 连选，或按住 **Ctrl** 点击，再按 **Enter** |
| 把常用回复放在一起 | **Ctrl + P** 置顶，**Ctrl + M** 调整分组 |
| 查看当前快捷键 | **F1** 打开帮助，包括自定义和冲突时的备用键 |

填表时，可以从目标窗口呼出面板，点右上角的图钉，连续取用多条记录。想整理积累的素材，按 **Ctrl + Shift + Space** 切到独立窗口，按 **Ctrl + B** 展开分组侧栏。更多用法见[完整指南](Docs/Guide.md)。

## 本地数据与跨平台迁移

历史默认保存在 `%LOCALAPPDATA%\OpenClipboard\Windows`。正文、图片、来源和设置用当前 Windows 账户的 DPAPI 加密。时间、大小等部分信息仍可见，同一账户下运行的软件可能读取数据。复制敏感内容前，可以从托盘暂停记录，或在设置中[排除指定应用](Docs/apps.png)。

- **在这台电脑备份**　使用 `.ocwin`。更换 Windows 账户或重装系统后可能无法解密。
- **和 Mac 交换历史**　在「设置 → 数据管理」导入或导出 `.ocarchive`。这种归档**没有加密**，文件记录只保存路径。请妥善保管。参阅 [Mac 操作对照](Docs/Parity.md)和[归档兼容性测试](Tests/Compatibility/README.md)。

## 开发与反馈

从 0.89.0 起，Windows 版在本仓库独立维护和发版。此前的 96 个探索版可在[旧版本与源码对照表](Docs/History.md)中查找。

在 Windows x64 上安装 .NET 10 SDK 和 PowerShell 7，在仓库根目录运行以下命令即可测试并生成 MSI 和 ZIP。

```powershell
.\build.ps1 -Test -Package
```

[开发与验证](Docs/Development.md)涵盖隔离测试、截图和发布流程。[提交问题](https://github.com/vibecodingworks/open-clipboard-for-windows/issues/new)时，请附 Windows 版本、应用版本、目标程序和复现步骤。用示例文字或图片替代私人剪贴板内容。
