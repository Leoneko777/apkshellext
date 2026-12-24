# ApkShellext

![version](https://img.shields.io/badge/version-v1.0.0-blue.svg?style=flat)

一个 Windows 资源管理器外壳扩展：在资源管理器中为应用安装包显示**应用图标**、**信息提示**、**缩略图**和**右键菜单**。

> 本仓库是 [kkguo/apkshellext](https://github.com/kkguo/apkshellext) 的社区合并分支（fork），由 [Leoneko777](https://github.com/Leoneko777) 维护，**不是原项目的官方版本**。

## 支持的格式

| 扩展名 | 说明 |
| --- | --- |
| `.apk` | Android 安装包 |
| `.apks` | Android App Bundle（bundletool）生成的拆分安装包集 |
| `.xapk` | 常见的 Android 复合安装包（APKPure 等） |
| `.apkm` | APKMirror 使用的 Android 拆分安装包集 |
| `.ipa` | iOS 应用包 |
| `.appx` / `.appxbundle` | Windows 应用包（不支持 `.xap`） |
| `.aab` | Android App Bundle（实验性） |

对于 `.apks` / `.xapk` / `.apkm`：会从包内按优先级自动选出主 APK（`base.apk` > `base-master.apk` > `standalone.apk` > `main.apk` > 其它），读取它的图标和元数据。

## 功能

- [x] 在资源管理器中显示应用图标（尽量取最高分辨率；支持 PNG/JPG/WebP、自适应图标、VectorDrawable、shape、layer-list 等）
- [x] 可自定义的信息提示（InfoTip）
- [x] 右键菜单：按模式批量重命名、跳转应用商店、导出 XML、打开设置等
- [x] 应用类型角标（overlay）
- [x] 多语言界面（沿用上游语言包）

## v1.0.0 更新

- 以 **1595901624** 的 v3.0.0 为基线：升级到 **.NET Framework 4.8**，修复下载 `.apk` 后在 Chrome/Edge 打开下载页导致浏览器崩溃的问题。
- 移植 **snownico0722** 的 `.xapk` / `.apks` / `.apkm` 支持：新增 `ApkBundleReader`，从复合包中挑选 base APK 交给原 `ApkReader` 解析。
- 图标、信息提示、缩略图、右键菜单四个处理器均支持新扩展名。
- 打开文件时使用 `FileShare.ReadWrite | FileShare.Delete`，避免占用正在下载或待删除的包。


## 安装 / 卸载

1. 到 [Releases](https://github.com/Leoneko777/apkshellext/releases) 下载发布包。
2. 解压到一个**固定的文件夹**（安装后不要移动或删除）。
3. 右键 `install.bat` → **以管理员身份运行**（脚本会分别用 64 位和 32 位 regasm 注册）。
4. 若资源管理器未刷新图标，运行 `restart_explorer.bat`，或手动重启资源管理器。

卸载：右键 `uninstall.bat` → 以管理员身份运行。


## 项目来源与致谢

本项目合并自以下开源项目：

- 原项目：[kkguo/apkshellext](https://github.com/kkguo/apkshellext)（作者 [kkguo](https://github.com/kkguo)）
- 崩溃修复 / .NET 4.8 基线：[1595901624/apkshellext](https://github.com/1595901624/apkshellext)（v3.0.0，分支 `ApkShellext2_hy`）
- `.xapk/.apks/.apkm` 支持与健壮性修复参考：[snownico0722/apkshellext](https://github.com/snownico0722/apkshellext)

### 第三方库

| 库 | 用途 |
| --- | --- |
| [SharpShell](https://github.com/dwmkerr/sharpshell) | Shell 扩展库 |
| [SharpZip](https://github.com/icsharpcode/SharpZipLib) | C# Zip 实现 |
| [Iteedee.ApkReader](https://github.com/hylander0/Iteedee.ApkReader) | 原始 APK 读取思路（当前未直接使用） |
| [PlistCS](https://github.com/animetrics/PlistCS) | iOS plist 读取 |
| [PNGDecrush](https://github.com/MikeWeller/PNGDecrush) | PNG 解压（crusher）库 |
| [Ionic.Zlib](https://github.com/jstedfast/Ionic.Zlib) | PNGDecrush 使用的 Zip 实现 |
| [QRCoder](https://github.com/codebude/QRCoder) | 二维码生成 |
| [Ultimate Social](https://www.iconfinder.com/iconsets/ultimate-social) | 图标集 |
| [SVG](https://github.com/vvvv/SVG) | SVG 渲染 |
| [WebP-Wrapper](https://github.com/JosePineiro/WebP-wrapper) | WebP 解码 |
| [Thanasis Georgiou](https://github.com/sakisds) | 项目网页 |

## 许可证

[MIT](LICENSE) © 2015 Jingang Guo (kkguo) 及各位贡献者。
