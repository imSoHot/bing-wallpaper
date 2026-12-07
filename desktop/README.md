# Windows 必应每日壁纸

适用于 Windows 10/11。将 `BingWallpaper.exe` 放在一个固定目录后双击运行。

1. 点「选择图片」，可以导入带透明背景的 PNG，也支持 JPG 和 BMP。
2. 在「屏幕宽度 %」输入 1–25。LOGO 默认占主屏宽度的 15%，等比缩放并放在右下角。
3. 如需同时更新 Windows 锁屏，勾选「同时设置锁屏背景」。桌面和锁屏使用同一张合成图。
4. 如需每日更新，勾选「开机启动并每日自动更换」，点「保存并立即应用」。

程序在登录 Windows 后启动，每 15 分钟检查必应是否发布新图。关闭设置窗口后程序继续在系统托盘运行。双击托盘图标可重新打开设置。取消自动更换并保存可停用登录启动。

预览下方的「更早一张」和「较新一张」可浏览所选地区最近 8 张必应首页壁纸，「回到今日」可返回当天。选择往期图片后，点「保存并应用当前预览」。开启自动更换时，程序到下一次每日更新或重新启动后会恢复今日壁纸。

壁纸按主屏分辨率合成，Windows 会将同一张壁纸用于其他屏幕。请关闭微软 Bing Wallpaper 或 Windows 聚焦的自动换图功能，以免它们覆盖已合成的壁纸。

## 编译

在仓库根目录用 .NET Framework 4.8 自带的 C# 编译器编译。以下为 PowerShell 命令。

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /win32icon:desktop\BingWallpaper.ico /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /out:BingWallpaper.exe desktop\BingWallpaper.cs
```
