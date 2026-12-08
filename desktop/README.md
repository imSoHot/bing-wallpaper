# Windows 必应每日壁纸

[下载 Windows 客户端](https://github.com/imSoHot/bing-wallpaper/releases/latest) · [更新日志](CHANGELOG.md)

适用于 Windows 10/11。将 `BingWallpaper.exe` 放在一个固定目录后双击运行。

1. 点「选择图片」，可以导入带透明背景的 PNG，也支持 JPG 和 BMP。
2. 在「LOGO 宽度」下拉列表中选择 10%、15%、20%、25% 或 30%。默认是 15%。可在预览图内拖动 LOGO。
3. 如需同时更新 Windows 锁屏，勾选「同时设置锁屏背景」。桌面和锁屏使用同一张合成图。
4. 点「保存并应用」更新壁纸。如需每日更新，先勾选「开机启动并每日自动更换」。

点「保存当前壁纸」可将预览连同启用的水印另存为 JPG，保存对话框默认打开 Windows 的「图片」文件夹。

程序在登录 Windows 后启动，每 15 分钟检查必应是否发布新图。关闭设置窗口后程序继续在系统托盘运行。双击托盘图标可重新打开设置。取消自动更换并保存可停用登录启动。

预览下方的「更早一张」和「较新一张」可浏览所选地区最近 8 张必应首页壁纸，「回到今日」可返回当天。开启自动更换时，程序到下一次每日更新或重新启动后会恢复今日壁纸。

壁纸按主屏分辨率合成，Windows 会将同一张壁纸用于其他屏幕。请关闭微软 Bing Wallpaper 或 Windows 聚焦的自动换图功能，以免它们覆盖已合成的壁纸。

## 编译

在仓库根目录用 PowerShell 运行构建脚本。脚本使用 .NET Framework 4.8 自带的 C# 编译器，在 `desktop` 目录生成 `BingWallpaper-Welleast-yyyyMMdd-HHmmss.exe`。文件名中的时间为北京时间，精确到秒。可用 `-OutputDirectory` 指定已有的输出目录。

```powershell
.\desktop\Build.ps1
```
