# MissGPT · GPT小姐

住在 Windows 桌角的白龙小姐。平时安静地望着鼠标，偶尔从屏幕边缘探出头。摸摸她的头，再碰碰龙角，看看她的反应有什么不同。

**[下载安装版](https://github.com/CaoWenzhao/MissGPT/releases/latest/download/MissGPT-win-Setup.exe)**　·　[免安装 ZIP](https://github.com/CaoWenzhao/MissGPT/releases/latest/download/MissGPT-win-Portable.zip)　·　[下载页](https://caowenzhao.github.io/MissGPT/)　·　[更新记录](https://github.com/CaoWenzhao/MissGPT/releases)

![白龙小姐的四种神态，从探头到被摸摸头](docs/preview.png)

## 第一次见面

适用于 Windows 10 / 11 x64，需要 .NET Framework 4.8。两个版本都免费，日常互动离线可用，无需账号或 API 密钥。

- **安装版**适合每天使用。运行 `MissGPT-win-Setup.exe`，以后可从开始菜单打开。开机自启可选。
- **免安装版**适合先试试。把 ZIP 完整解压到可写目录，运行最外层的 `GPT小姐.exe`。请保留同目录的文件。
- **已有旧版**时，先从系统托盘退出旧版，再启动新版本。旧版没有「检查更新」菜单的话，需要手动升级一次。

发行程序尚未使用 Windows 代码签名证书，系统可能提示「未知发布者」。请从本仓库的 [Releases](https://github.com/CaoWenzhao/MissGPT/releases/latest) 下载，可用同页的 `SHA256SUMS.txt` 核对文件。

## 和她玩一会儿

| 试一试 | 会发生什么 |
| --- | --- |
| 摸摸头或轻点龙角 | 摸头时她会扑两下小龙翼，尾尖也会一高一低翘两下。碰到角就抬眼看你 |
| 按住裙摆往上提，松手 | 她会慢慢跟着鼠标飞。停稳后，她会用额头碰一下指针，再退到旁边悬停 |
| 起飞后右键点她或贴着轮廓点一下 | 直接飞回起飞前的桌角。还按着左键提着她时也可以右键取消 |
| 把飞着的她拖到屏幕底边放下 | 她会回到原来的桌角 |
| 右键 → 偏好设置 → 显示小龙尾 | 单独开关尾巴，不影响小龙翼和跟飞 |
| 右键 → 偏好设置 → 显示小龙翼 | 关闭后隐藏龙翼并停用跟飞，重启后保留选择 |
| 鼠标靠近，按住 😋 先往上拖 | 小道具会展开，停一停再看她的表情 |
| 滚动滚轮，或在地面上横拖裙摆到屏幕另一半 | 调整大小，或换一个桌角 |
| 落地后右键点她，或随时右键点托盘图标 | 切换微像素和细腻画面，选择显示器、全屏隐藏或鼠标穿透 |
| 双击托盘图标 | 叫回藏起来的她，也能解除鼠标穿透 |

跟飞范围是她所在显示器的工作区。鼠标停在屏幕边缘、空间不够时，她会在附近等你。她用额头蹭指针时，左键可以点到下面的窗口，右键依然能叫她回家。主动开启「鼠标穿透」时，左右键都会穿过她。飞行中会收起小道具，回到桌角后照常使用。

## 更新与隐私

从 2.0.0 起，安装版和免安装版都可以从右键菜单里选择「检查更新」。默认每天向 GitHub 查询一次稳定版，可在「偏好设置」中关闭。看到新版后，由你确认是否下载并重启。下载前验证更新清单签名，下载后核对更新包的大小和 SHA-256。

飞行时，指针靠近她才会启用临时的 Windows 鼠标钩子，用来处理轮廓附近的右键按下和对应的松开。它不采集移动轨迹。指针离开、开始返航或开启「鼠标穿透」时，程序会停止接收新的返航请求。Windows 若不允许启用这项功能，仍可使用托盘菜单中的「飞回桌角」。

位置、显示偏好等设置保存在本机的 `%LOCALAPPDATA%\LilacDesktop`。程序不上传桌面内容、鼠标轨迹或设置。无法连接 GitHub 时，日常互动照常可用。

## 本地构建

在 Windows 上准备支持 .NET Framework 4.8 的 .NET SDK 和目标包。使用 PowerShell 7 在仓库目录运行以下命令。

```powershell
dotnet restore MissGPT.csproj --locked-mode
dotnet build MissGPT.csproj -c Release --no-restore
.\bin\Release\net48\MissGPT.exe
```

执行离线场景测试和打包时，先退出本地调试程序。

```powershell
dotnet restore tests\MissGPT.Checks.csproj --locked-mode
dotnet build tests\MissGPT.Checks.csproj -c Release --no-restore
.\tests\bin\Release\net48\MissGPT.Checks.exe
.\scripts\pack.ps1
```

打包脚本通过本地工具清单还原 Velopack，输出到 `artifacts/<版本号>/packages`。直接编译的程序可以查看发行页。独立发行的分支请替换应用标识、更新源和验证公钥，以免与本项目的更新混用。

## 反馈与许可

遇到问题可以[提交 Issue](https://github.com/CaoWenzhao/MissGPT/issues)，附上系统版本、桌宠版本、安装方式和复现步骤。截图前请遮住个人信息。

代码使用 [MIT 许可证](LICENSE)。角色图像、图标和贴图适用[美术使用说明](ASSETS.md)。另见[第三方许可](THIRD-PARTY-NOTICES.md)。
