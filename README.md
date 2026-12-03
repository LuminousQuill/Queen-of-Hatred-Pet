# 憎恶女王桌宠

当前版本 **v0.1.0** · Windows x64 · WPF 普通版

把《脑叶公司》的憎恶女王带到桌面上。她会在任务栏上走动，也会悬浮在空中追逐星杖。心情好时，轻点她会收到一个飞吻。心情低落时，可以点亮她捧在手里的暗星。

[下载 Windows 普通版](https://github.com/LuminousQuill/Queen-of-Hatred-Pet/releases) · [完整操作说明](desktop/使用说明.txt)

## 开始使用

1. 在 Releases 的版本附件中下载 `Queen-of-Hatred-Pet-Windows-x64.zip`。
2. 解压到任意文件夹，双击 `MagicGirlLove.exe`。运行需要 Windows x64 和 .NET Framework 4.8。
3. 左键拖动人物或随身星杖，右键打开工作盘。想先看一次演出，可以选「沟通」→「请求表演星星魔法」。

## 工作盘

| 指令 | 在桌面上能做什么 |
| --- | --- |
| 本能 | 调整桌宠大小、音量、置顶和自行移动。 |
| 洞察 | 选择一段专注时间。她会逐点连出星图，计时结束时留下一颗可点击的星星。时间越长，星星越大。 |
| 沟通 | 请求表演星星魔法。心情为优时可请求「阿卡纳律动」，心情满时可请求「阿卡纳光破斩」。 |
| 压迫 | 抑制异想体的行为，直到手动取消。压迫期间心情下降会加快。 |

![洞察中，异想体伸出双手，星图在她面前逐点连成](docs/assets/insight.png)

待机时，她会按心情从本地台词中抽取一句，首轮和后续每轮都随机等待 6–10 分钟。轮到她说话时若正在表演，会等回到待机。日常台词和启动开场白各自计时。

## 提取 E.G.O

提升心情可以积攒 PE-BOX。首次花费 70 PE-BOX 即可在「洞察」中提取独立星杖。右键星杖选择「以爱与憎之名」，蓄力期间拖动杖尾可以调整射向。选「放回」即可收起，下次可以免费取回。

![独立星杖的右键菜单，包含「以爱与憎之名」和「放回」](docs/assets/ego-menu.png)

## 从源码构建

在 Windows x64 安装 .NET Framework 4.8、Python 3.9 或更高版本和 FFmpeg，使 PowerShell 能直接运行 `python` 和 `ffmpeg`。在仓库根目录运行：

```powershell
.\desktop\build.ps1
```

成品在 `release-build/app/`，其中包含可执行文件与中文使用说明。

## 版本下载

<!-- release-catalog:start -->
[查看版本及下载附件](https://github.com/LuminousQuill/Queen-of-Hatred-Pet/releases)
<!-- release-catalog:end -->

## 原作与素材

本项目为非官方同人桌宠。角色原型出自 Project Moon 的《脑叶公司》，部分演出使用《脑叶公司》和《边狱公司》的原作音效。相关原作权利归原权利人所有。
