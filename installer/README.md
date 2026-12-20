# Richard的门 · Windows 安装器

这一版保留 3.17.0 桌面程序、投屏引擎和 12 个主题。双击单个 EXE，自选位置和桌面快捷方式。安装时无需联网或连接手机，可从 Windows 的「设置 → 应用 → 已安装的应用」卸载。

## 版本与素材

安装版使用 3.17.0 的客户端。仓库主分支保留 3.18.0 的离线工坊「制作」入口，3.17.0 的工坊从项目页单独打开。若需查看 3.17.0 桌面代码，在干净的源码副本中运行 `git apply installer/desktop-3.17.patch`。补丁只涉及桌面入口、版本显示和工坊入口。

这套 3.17.0 安装包沿用原有的 13 段录音，其中蓝橙双门分开使用开门与关门声。音频不属于代码开源许可的范围，部分第三方录音的再分发许可未核实。请在安装器内点击「音效出处」或在应用的「设置 → 关于 → 音效来源」中查看逐项记录。若涉及你的作品，可通过 [Issues](https://github.com/RichardLin-Lab/richards-door/issues) 联系项目维护者，核实后将及时处理。

## 从已核对的桌面构建生成安装器

需 Windows x64、PowerShell 7.2+、.NET Framework 4.8，以及系统自带的 Windows Installer、makecab 和 C# 编译器。项目源码不附带桌面原声素材。以下为维护者打包流程，输入为带有原始 SHA256.txt 清单的 3.17.0 桌面构建目录。脚本校验清单和逐文件摘要，不接受整份工作区或个人配置。普通使用者可直接下载发行页的 EXE。

```powershell
pwsh -File installer/Build-Package.ps1 -DesktopBuild 'D:\Release\3.17.0' -Work 'D:\Build\rd-317'
pwsh -File installer/Build-Setup.ps1 -Work 'D:\Build\rd-317'
```

最终文件位于工作目录的 `out` 子目录。对外只分发其中的安装程序。第二步会校验嵌入的 Windows Installer 数据库，安装后还会再次核对每个文件。安装目录须为空，遇到同名桌面快捷方式时保留原有快捷方式。安装器不会启动投屏、写入设备配置或自动运行应用。
