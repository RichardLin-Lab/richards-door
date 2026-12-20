# Richard的门 · 致谢与第三方文件

感谢把手机画面带到桌面的开发者、字体和声音的创作者。

| 组件 | 版本及来源 | 本项目的使用方式 |
| --- | --- | --- |
| scrcpy | [Genymobile/scrcpy v5.1](https://github.com/Genymobile/scrcpy/tree/v5.1)，提交 `3d624f8bab1295f3e8afc104296024128f62189a` | 基于 Apache 2.0 的客户端和安卓服务，已修改。Copyright (C) 2018 Genymobile，Copyright (C) 2018–2026 Romain Vimont。见 `licenses/Apache-2.0.txt` |
| SDL | [3.4.22](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22) | Windows 运行库。见 `licenses/SDL/` |
| libusb | [1.0.30](https://github.com/libusb/libusb/tree/v1.0.30) | Windows 运行库。见 `licenses/libusb/` |
| FFmpeg | [FFmpeg 项目](https://ffmpeg.org/)，构建头文件 9.1 | avcodec、avformat、avutil 和 swresample。`licenses/FFmpeg/` 收录上游许可文本，对应二进制需按实际构建配置核对 |
| Android Debug Bridge | [Android Platform Tools](https://developer.android.com/tools/releases/platform-tools) | adb.exe、AdbWinApi.dll 和 AdbWinUsbApi.dll 随上游 Windows 包提供 |
| 得意黑 | [atelierAnchor / Smiley Sans 2.0.1](https://github.com/atelier-anchor/smiley-sans/releases/tag/v2.0.1) | SIL Open Font License 1.1。字体与许可位于程序 assets 或源码 studio/assets |
| 3.18.0 工坊预览版音效 | 逐项作者、原文件名和链接见源码 `studio/sounds/来源.txt` | 九款主题使用项目记录为 CC0 的基础录音与混音。 |
| 3.17.0 桌面安装版音效 | 安装器「音效出处」或应用「设置 → 关于 → 音效来源」 | 12 扇门使用 13 段音频，含授权状态未核实的第三方剪辑。详见 `core/sounds/来源.txt` 和 `core/sounds/原声出处.txt`。 |

Windows 包使用上游 [scrcpy-win64-v5.1](https://github.com/Genymobile/scrcpy/releases/tag/v5.1) 中的 ADB 和动态库，原生客户端和安卓端从本项目源码编译。对上游代码的修改包括窗口与门框交互、输入状态、文件拖放、控制协议及安卓端同步。原许可和各文件原有声明保留。

所有作品名称仅说明灵感来源。本项目与相关作品方没有隶属关系。第三方录音及素材保留各自的权利，不随程序源码的开源许可一同授权。部分录音的公开分发许可尚未核实。若涉及你的作品，请通过 [Issues](https://github.com/RichardLin-Lab/richards-door/issues) 联系，核实后将及时下架或替换。
