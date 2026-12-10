# Windows 必应每日壁纸

[下载 Windows 客户端](https://github.com/imSoHot/bing-wallpaper/releases/latest) · [更新日志](CHANGELOG.md)

适用于 Windows 10/11。运行安装包后程序会安装到 `%LOCALAPPDATA%\Programs\WeWallpaper`，主程序名为 `WeWallpaper_版本号.exe`（版本号为三段式，如 `0.9.1`）。新版首次启动会自动让旧版从系统托盘退出。

1. 壁纸来源为 bing.wdbyte.com 中文站（必应每日壁纸），点「选择LOGO」可导入 PNG、JPG 或 BMP。
2. 首次运行默认启用内置的 Welleast LOGO，宽度为主屏的 30%。可在下拉列表中选择 10%、15%、20%、25% 或 30%，也可在预览图内拖动 LOGO。Windows 10 下 LOGO 默认位于桌面右下角，Windows 11 下默认位于下方居中，均可手动调整。
3. 如需同时更新 Windows 锁屏，勾选「同时设置锁屏背景」。桌面和锁屏使用同一张壁纸，但可用预览区左侧的「桌面预览 / 锁屏预览」下拉框分别定位各自的 LOGO。
4. 点「保存并生效」应用当前预览并保存图源。默认开启「登录后自动更新」，取消勾选并保存即可关闭。

点「保存当前壁纸」可将预览连同启用的水印另存为 JPG，保存对话框默认打开 Windows 的「图片」文件夹。

自动更新在登录 Windows 时运行，之后每 15 分钟检查所选图源。关闭设置窗口后程序继续在系统托盘运行。双击托盘图标可重新打开设置。

「更早一张」和「较新一张」可浏览最近 30 天的壁纸，「回到今日」返回最新图片。拖动 LOGO 时，预览内会显示水平和垂直中央辅助线，松开鼠标后自动隐藏。

壁纸按主屏分辨率合成，Windows 会将同一张壁纸用于其他屏幕。请关闭微软 Bing Wallpaper 或 Windows 聚焦的自动换图功能，以免它们覆盖已合成的壁纸。

## 编译

在仓库根目录用 PowerShell 运行构建脚本。发布构建传入 `-Version 0.9.1`，生成 `WeWallpaper_0.9.1.exe`。版本号采用三段式（主版本.次版本.修订号），今后发布沿用此规则。省略版本号时，文件名使用精确到秒的北京时间后缀。可用 `-OutputDirectory` 指定已有的输出目录。

```powershell
.\desktop\Build.ps1
```
