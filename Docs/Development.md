# 开发与验证

[项目首页](../README.md) · [使用指南](Guide.md) · [旧版本索引](History.md)

## 本地构建

项目以 C#、WPF 和 Win32 实现，目标为 .NET Framework 4.8 x64。构建 Windows 应用只需要这一个仓库。请从 `main` 检出源代码，以下路径均相对于仓库根目录。

在 Windows x64 上安装 .NET 10 SDK，使用 PowerShell 7 运行。脚本也支持将 SDK 解压到 `.build\dotnet`。首次构建需要从 NuGet 获取 .NET Framework 参考程序集、Microsoft.Web.WebView2 和 Windows 10 1809 的 Microsoft.Windows.SDK.Contracts，打包时在 `.build/tools` 安装 WiX 4.0.6。

```powershell
.\build.ps1
.\build.ps1 -Test
.\build.ps1 -Scale
.\build.ps1 -Screenshots
.\build.ps1 -Web
.\build.ps1 -Package
```

只运行 `.\build.ps1` 会生成 `App\bin\Release\net48\OpenClipboard.exe`。上面的开关可以组合使用。首次构建需要网络，安装版用户只需按[安装说明](../README.md)操作。

## 测试与截图

运行 `.\build.ps1 -Screenshots` 会把测试界面写入 `.build/previews`。更新首页的键盘演示时，在 `-Test` 或 `-Screenshots` 后另运行 `node Tests/make-tour.cjs`（Node.js 22.2 及以上，无需安装 npm 包）。它会在隔离桌面实际搜索样本、切换选中项、预览并核对剪贴板图片尺寸，再把中英文界面保存为动画 PNG 和静态首帧。检查四步画面后，将 `tour.png`、`tour-en.png`、`tour-still.png`、`tour-en-still.png` 和从应用图标提取的 `icon.png` 从 `.build/previews` 复制到 `Docs`。

### 常用测试

- `--languages` 核对两种语言的文案参数、历史搜索、分组条件与持久化。`--panel --english --screenshots` 生成英文示例并检查可见文字和读屏名称。两组测试都包含在打包流程中。
- 新版本的 `Packaging/Notes/<版本>.md` 先写中文，再用 `## English` 分隔英文说明。每种语言用 `- ` 列出改动，应用内按界面语言离线读取。0.66.0 及以前的英文摘要存放在 `Packaging/Notes/English.md`。
- `-Test` 在临时目录验证加密持久化、去重、保留上限、窗口交互和搜索。Win32 剪贴板和 WPF 窗口交互分别在独立进程、窗口站和桌面运行，避免测试键位受到桌面上实际按键的影响。可以单独用 `--clipboard` 或 `--panel` 运行这两组测试。无法创建隔离环境时测试会失败，不会改写交互桌面的剪贴板。 使用 `--panel --rich` 单独测试富文本预览的配色、查找、滚动、切换和跨窗口选区。 使用 `--panel --cards` 单独测试来源图标、缓存、三种布局的拖动预览和取消后选区。
- `--panel --side` 检查分组标签、侧栏的插入线、隐藏分组、边缘连续滚动、取消和保留多选。
- `--images` 检查图片组、图文拖放格式、读取超时和取消。`--clipboard` 通过第二个进程分别用原生 OLE 和 WPF 接收图文，核对文字样式、顺序与图片字节。
- `--layout` 验证不同缩放比例、负坐标屏幕、尺寸限制和加密保存。`--panel --quick-list` 在隔离桌面检查预览切换、边缘双击、尺寸恢复和选区。
- `--panel --tray` 验证托盘显隐、暂停状态、热键冲突回退、浮窗标题栏和固定后切换窗口。可加 `--english` 或 `--screenshots`。
- `--panel --memory` 验证实际 Windows 通知注册，再用可控信号检查低内存、恢复、提醒、草稿与缓存上限。可加 `--english` 或 `--screenshots`。`--panel --thumbnails` 检查图片和文件快照的队列、回收和滚动。
- `--recovery` 检查异常记录、历史库与日志保留、损坏判定和指向切换。用 `--panel --recovery` 检查恢复界面，追加 `--english` 可检查英文。手动运行 `Tests\bin\Release\net48\OpenClipboard.Tests.exe --review-recovery` 会在当前桌面打开一个临时库的恢复窗口，退出或确认后自动检查旧文件并清理测试目录。
- `--restart` 在独立的测试进程注册并读回 Windows 恢复设置，检查正常退出、异常中断和标记冲突。`--panel --restart` 检查设置、失败回退、建议、重试和暂停状态，不会更改已安装应用的恢复偏好。
- `--panel --captions` 在三种布局和深浅主题间切换，测量实际字号、行宽、命中位置、长文本首尾摘要、组合字符和命中配色。
- `--panel --side` 从 366 × 418 逐步拉宽，检查分组切换、搜索、多选、快贴编号、两种窗口的独立记忆和侧栏键盘导航。
- `--panel --suspend` 检查独立窗口最小化和还原，包含无障碍控件读过的图片和富文本预览、缓存回收、草稿、焦点、视口、反向选区和后台修改。`--clipboard` 另用原生剪贴板核对最小化期间的收录。
- `-Scale` 单独测量 10,000 条合成文本的导入、重开、搜索、反序取用、两种窗口的选区恢复和缩选。另测 10,000 个文件按顺序拆分、倒序重复收录以及完整的 CF_HDROP 读写。使用临时加密数据库和屏幕外的实际 WPF 控件。核对完整内容与顺序，耗时仅供本机对照。
- 用记事本和 Chrome 实测时，可以运行 `node Tests/serve-paste-target.cjs`，在本机浏览器打开输出的回环地址。复制页面底部的示例，点击按钮选中输入框的占位文字，按呼出快捷键选取历史。检查原生粘贴事件计数只增加一次，括号两侧保留，普通回贴保留粗体，Shift + Enter 只发送纯文本。结束时按 Ctrl + C 停止本机服务。
- 点击「选中仅 HTML 样本」再按 **Ctrl + C**，检查网页只提交 `text/html`。在应用中选择该条记录，分别回贴到网页富文本框和记事本，检查两行正文、`&` 和表情符号，富文本框还应保留粗体、斜体、下划线。
- 点击「选中属性列表 XML」并复制。按 **Ctrl + Shift + I** 打开查看器，选中 Unicode 文本并按 **Enter**，核对「星光」、两个标签、布尔值和数据大小。用 **Ctrl + H** 检查原始字节，切回预览后可用 **Ctrl + C** 将展开结果复制到记事本。
- 用 `node Tests/large-text.cjs` 生成 4 行长文。用示例空间的 **Ctrl + I** 导入，搜索 `OC-WIN-621-41` 后全选 4 条，粘贴到上述测试页的多行输入区。页面会检查实际粘贴事件、原文、顺序和占位符两侧。可用同一页面的两张图验证逐张粘贴时间、顺序与透明度。
- 在测试页依次复制透明图、带格式的「图文标题」、顺序图，选中富文本占位符。呼出面板选中三条后按 **Enter**。核对单次原生事件、图文顺序、换行、两侧文字、加粗、斜体和三个透明度样本。也可用 **Ctrl + C** 后在目标程序按 **Ctrl + V**。
- 在测试页点「选中带图片的文章」后按 **Ctrl + C**。在详情中选第一张图和「晨光落在湖面。」复制，粘回富文本区核对透明度、斜体和图片数量。单独选中第二张图片再复制，检查是否只得到一张 216 × 84 的图片。
- `-Screenshots` 同时在 `.build\previews` 生成模拟数据界面图。修改应用图标后可运行 `Packaging\MakeIcon.ps1` 从矢量资源重新生成 ICO。
- `-Web` 用本机 WebView2 运行时和临时回环站点检查网页加载、Cookie 隔离、页内跳转、取消、下载拦截、关闭后释放和 WPF 预览切换。无需登录浏览器或访问历史中的真实网址。 另起独立的本机 HTTPS 站点核对标题请求和解析，用一次性证书测试，不修改系统信任设置。可分别用测试程序的 `--titles`、`--title-tls` 和 `--web` 运行。
- `-Package` 先运行测试，生成 `dist` 中的 MSI、ZIP 和 SHA-256。安装版和免安装版使用相同的应用二进制。当前实测环境为 Windows Server 2025 x64。
- 单独运行 `Tests\SignInInstaller.ps1` 可验证登录启动的 MSI 功能。需先构建测试程序和 WiX 工具。脚本安装三个使用独立产品编号的测试版本，在本机临时目录检查快捷方式目标、移走源包后的切换、升级迁移和完整卸载。不会写入本机启动文件夹。
- 本机安装刚打包的版本后，在仓库根目录用 PowerShell 7 运行 `Packaging\VerifyInstalled.ps1 -Running`，核对 Git 提交、MSI 注册、开始菜单快捷方式、安装文件、ZIP 和当前会话中的运行实例。省略 `-Running` 可在退出后校验。脚本不会启动或修改应用。

## 发布 Windows 探索版

1. 更新 `App/OpenClipboard.csproj` 的三段版本号和 `Packaging/Notes/<版本>.md`。中英文首页的下载链接会自动匹配最新安装包，无需逐版修改。保留安装包的 UpgradeCode、用户数据目录和协议标识，以便覆盖升级。
2. 将提交推到本仓库 `main`。确认工作区干净，在 Windows x64 上运行下列命令。检查发布前需要已登录且对本仓库有权限的 GitHub CLI。

   ```powershell
   .\build.ps1 -Package -Web -Scale
   .\Packaging\Release.ps1
   ```

3. 用 `dist` 中的 MSI 做一次覆盖升级，检查托盘、搜索和回贴。启动已安装的应用，再运行 `.\Packaging\VerifyInstalled.ps1 -Running`。对照[手册](Guide.md)验证 ZIP 也能独立运行。
4. 运行 `.\Packaging\Release.ps1 -Publish` 发布。脚本只面向 `vibecodingworks/open-clipboard-for-windows`。默认模式会检查中英文首页是否都包含正确的 MSI、ZIP 动态下载链接和发布记录入口，并验证本地文件与远端提交，不上传附件。显式发布时，脚本以 `windows-<版本>-preview` 创建预发布，不设为 Latest。上传后会核对四份附件的 SHA-256 和标签指向的提交。

旧版安装包和历史标签仍在[原项目](History.md)。单独维护 Windows 版本无需在原项目开分支、打标签或发布。
