# Windows x64 构建

本目录构建 Richard的门预览版。只想做门时，直接用浏览器打开仓库中的 `creator/index.html` 即可。

## 构建环境

- Windows x64，PowerShell 7，.NET Framework 4.8（含系统 WPF 与 C# 编译器），JDK 17。确保 `java`、`javac`、`jar`、`curl.exe` 和 `tar.exe` 可用。
- 将 [scrcpy-win64-v5.1](https://github.com/Genymobile/scrcpy/releases/tag/v5.1) 官方压缩包解到 `%LOCALAPPDATA%\Programs\scrcpy-win64-v5.1`。可对照[上游 Windows 说明](../doc/windows.md)核对压缩包。脚本会检查其中的 server 文件摘要。
- 首次编译需联网获取编译器、头文件和 Android 工具。使用已有缓存可以离线构建。打开 PowerShell 7，位于仓库根目录，逐条运行，出错时请先排查。

```powershell
pwsh -File studio/deps.ps1
pwsh -File studio/build.ps1 -Public
pwsh -File studio/native.ps1
pwsh -File studio/android.ps1
pwsh -File studio/build.ps1 -Test -Public
pwsh -File studio/package.ps1 -Public -SideBySide
```

`build.ps1` 先编译界面与黑洞渲染器并准备运行库。`native.ps1` 编译原生客户端并执行离线输入与拖放测试。`android.ps1` 编译经过修改的安卓服务。`-Test` 仅构建界面测试，不覆盖主程序。

便携版位于 `build-studio/public/Richard的门/releases/3.18.0/`。打包要求新的输出目录，不改桌面快捷方式。请勿直接分发含测试工具的 `build-studio`。更改编译参数或头文件后建议用新工作目录构建。

## 复核

```powershell
pwsh -File tools/Test-Doors.ps1
pwsh -File tools/Test-Desktop.ps1
```

第一个检查调用实际的 DoorKit 加载器，第二个将测试程序、假设备和所需资源复制进独立的临时目录。测试不需要手机，第二项会短暂创建 WPF 窗口。工坊源文件是 `creator/index.html`，改动后同步到 `studio/assets/DoorStudio.html`。

完整的使用流程见[使用说明](使用说明.txt)。本目录是衍生桌面程序，根目录上游 Meson / Gradle 脚本只用于对应的 scrcpy 部分。
