# 造字器 iOS（Zizukuru for iOS）

桌面版造字器核心的 iOS 原生重写（UIKit + SkiaSharp），产物是**未签名 .ipa**，
在 Windows 上用 **Sideloadly** 配自己的 Apple ID 就能装进 iPhone。

为什么不能在 Windows 上直接“转”出 ipa：ipa 必须 ARM64 原生编译 + Apple 证书签名。
桌面版是 .NET Framework 4.0 + WinForms，iOS 上没有对应运行时，所以这里是同一套
ZK1~ 字码格式 + 渲染数学的重新实现，字码与电脑版互通。

## 文件结构（单层，方便网页上传）

| 文件 | 作用 |
| --- | --- |
| `Zizukuru.iOS.csproj` | iOS 工程（net8.0-ios，未签名） |
| `Part.cs` `ZCode.cs` `Charsets.cs` `GlyphFont.cs` `BoardRenderer.cs` | 核心：部件模型、ZK1~ 字码、10 类字符集、字体选择、SkiaSharp 渲染 |
| `CanvasView.cs` `MainViewController.cs` `AppDelegate.cs` | 界面：画布、点选拖动双指缩放旋转、字符格、工具条、字码面板、导出 |
| `Info.plist` | App 信息与图标声明 |
| `AppIcon.png` | 1024×1024 图标 |
| `.github/workflows/ios.yml` | GitHub Actions：macOS runner 编译并打包 ipa |

## 出包

推送到 `main` 自动跑，或在 Actions 里手动 `Run workflow`。跑完在 Actions → 该次运行 →
Artifacts 下载 `Zizukuru-ipa`，里面是 `Zizukuru-2.4.3-unsigned.ipa`。

## 装到 iPhone

1. 装 [Sideloadly](https://sideloadly.io/) 和 **iTunes（Microsoft Store 版）**（提供驱动）。
2. iPhone 连电脑并信任该电脑。
3. Sideloadly：选 ipa → 填自己的 Apple ID → Start，输入密码和双重认证验证码。
4. 手机：设置 → 通用 → VPN与设备管理 → 信任开发者证书。
5. 免费账号 **7 天过期**，到期用 Sideloadly 重装一次即可（App 数据不丢）。
   iOS ≤ 16.6.1（或 17.0）且装了 **TrollStore** 的话可以永久免签名安装。

## 这一版的范围

已有：10 类字符集打字、拖动、双指缩放/旋转、左转右转、删除清空、ZK1~ 字码复制与导入、
导出 1024×1024 透明 PNG（系统分享/存相册）。

尚未移植：17 种多语言界面、字体选择、裁剪、折线工具、进制皮肤。

## 排错

- **`The iOS SDK version ... does not match`**：runner 的 Xcode 与 workload 不匹配，
  在 workflow 里把 `runs-on` 换成 `macos-15`，或在装 workload 前固定 Xcode 版本。
- **`NETSDK1147` 安装 workload 失败**：微软 feed 偶发抽风，重跑一次。
- **`找不到 .app`**：看「编译未签名 App」那一步的完整日志，publish 报错被打包步骤盖住了。
- **Sideloadly 报 `Provision.cpp:166`**：需要 App 专用密码，去 appleid.apple.com 生成后再填。
- **装上闪退**：多半是 `MinimumOSVersion` 高于手机系统，把 Info.plist 里的 15.0 调低。
