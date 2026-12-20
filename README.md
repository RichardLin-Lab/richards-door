<p align="center"><img src="studio/assets/mark10.png" width="76" height="76" alt=""></p>
<h1 align="center">Richard的门</h1>
<p align="center"><strong>一根数据线，在电脑上操控安卓手机。</strong><br>
<sub>Windows x64　×　Android　 ·　 3.17.0 桌面安装版　 ·　 基于 scrcpy</sub></p>

<p align="center">
  <a href="https://github.com/RichardLin-Lab/richards-door/releases/download/v3.17.0-desktop.1/RichardsDoor-3.17.0-Setup-x64.exe"><strong>↓　下载 Windows 安装程序　·　47.1 MB</strong></a>
 　&nbsp; <a href="https://github.com/RichardLin-Lab/richards-door/releases/tag/v3.17.0-desktop.1">发行说明与校验值</a>
</p>

<p align="center">
  <a href="studio/README.md"><strong>编译客户端</strong></a>　 ·　
  <a href="studio/使用说明.txt">连接设备</a>　 ·　
  <a href="studio/工坊说明.md">制作门框</a>　 ·　
  <a href="FAQ.md">常见问题</a>
</p>

用鼠标翻手机相册，用键盘回消息，修好的照片直接拖回手机。桌面版内置 12 扇门，每一扇都有自己的入场动画和音效。

## 下载和安装

1. [下载单个 EXE 安装器](https://github.com/RichardLin-Lab/richards-door/releases/download/v3.17.0-desktop.1/RichardsDoor-3.17.0-Setup-x64.exe)。适用于 Windows x64，需 .NET Framework 4.8，安装器尚未签名。
2. 选择安装位置和是否创建桌面快捷方式，点击「立即安装」。无需解压，安装时无需联网。
3. 安装完成后打开「Richard的门」。需要卸载时，在 Windows 设置的「应用」中找到它即可。

**版本怎么选？** 想用通灵术、神威和飞雷神，请下载上面的 **3.17.0 桌面安装版**。3.18.0 是此前发布的工坊预览版，主分支保留了它的「制作」入口和九款基础音效。两个版本的区别见 [安装器说明](installer/README.md)。

[![三种门框示例，从左到右为落日轨道、寒潮和紫微星图](docs/media/doors.jpg)](examples/)

## 从源码开始

```sh
git clone https://github.com/RichardLin-Lab/richards-door.git
cd richards-door
```

- **想自己编译**　按 [Windows 构建指南](studio/README.md) 准备依赖，依次编译桌面界面、原生客户端和安卓服务。打包后，在输出目录运行 `Richard的门.exe`，保留同目录的 DLL、`assets` 和 `core`。
- **想先做一扇门**　用浏览器打开源码根目录的 [`index.html`](index.html)，选一个示例进入工坊。无需编译，也不用接手机。

### 第一次连接

1. 在安卓手机或平板上开启「开发者选项 → USB 调试」，用支持数据传输的 USB 线连接电脑。
2. 在设备上确认调试授权。只授权你信任的电脑。
3. 回到电脑，点「打开投屏」。想下次插线就投屏，可在「设置 → 画面与声音」中打开自动投屏，并保持程序运行。

| 你想做的事 | 怎么操作 |
| --- | --- |
| 移动或缩放窗口 | 拖住门框移动，拉外沿或四角等比缩放 |
| 把文件发到手机 | 将照片、视频或其他文件拖进投屏窗口。安装 APK 前会再次询问 |
| 从手机取文件 | 右键点击门框，找到文件后拖到电脑文件夹 |
| 连接两台设备 | 在主界面顶栏切换设备，分别打开投屏。文件可以从一台拖到另一台 |

<details>
<summary>无线连接、黑屏与视频通话</summary>

Android 11 及以上可在「无线调试」中使用配对码。手机和电脑必须能互相访问，校园网隔离时可改用 USB。

部分受保护的页面会黑屏，请在手机上操作。视频通话时如果卡顿，可在「画面与声音」里降低画质，或暂时关闭投屏。

[完整使用说明](studio/使用说明.txt)　·　[反馈问题](https://github.com/RichardLin-Lab/richards-door/issues/new?template=bug.md)　·　[私下报告安全问题](SECURITY.md)

</details>

## 做一扇自己的门

在 [离线工坊](creator/index.html) 里选基础门、调颜色、改速度，也可以叠加自己的透明 PNG。导出 `.door`，拖进客户端的「设置 → 传送门」就能用。要和朋友分享，发这一个文件就够了。

[![离线造门工坊，左边预览门框，右边调整图案和颜色](docs/media/studio.jpg)](studio/工坊说明.md)

| [落日轨道](examples/落日轨道.door) | [寒潮](examples/寒潮.door) | [紫微星图](examples/紫微星图.door) |
| :---: | :---: | :---: |
| 暖色光轨沿海面流动 | 冰蓝晶棱依次亮起 | 星点绕过四角 |
| 海上门 · `#ffb16b` | 碎镜门 · `#6dceff` | 瞳孔门 · `#ae9afa` |

[造门指南](studio/工坊说明.md)　·　[示例参数](examples/)　·　[分享你的设计](https://github.com/RichardLin-Lab/richards-door/issues/new?template=door.md)

## 项目结构

| 目录 | 内容 |
| --- | --- |
| [`studio/`](studio/) | Windows 界面、门框渲染、主题加载与打包 |
| [`app/`](app/) · [`server/`](server/) | 基于 scrcpy 的原生客户端与安卓服务端 |
| [`creator/`](creator/) · [`examples/`](examples/) | 单文件工坊与可以改编的主题 |
| [`tools/`](tools/) | 主题检查与桌面界面测试 |

[参与开发](CONTRIBUTING.md)　·　[变更记录](CHANGELOG.md)　·　[上游修改](UPSTREAM.md)

感谢 Romain Vimont 和 [Genymobile/scrcpy](https://github.com/Genymobile/scrcpy) 的贡献者。本项目基于 scrcpy v5.1 开发。详见 [许可证](LICENSE) 和 [第三方组件与素材说明](THIRD_PARTY_NOTICES.md)。

---

**Richard’s Door** mirrors Android phones and tablets on Windows. Use your mouse and keyboard, drag files in either direction, or design a custom frame in the offline editor. [Build instructions](studio/README.md) and the app interface are in Chinese.
