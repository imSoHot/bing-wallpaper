# v0.99

- 壁纸来源改为 bing.wdbyte.com 中文站，支持浏览最近 30 天壁纸。
- 因仅保留单一图源，删除图源（Bing）下拉选择框。
- 新增系统版本检测：Windows 10 下 LOGO 默认位于桌面右下角，Windows 11 下默认位于上方居中。

# v0.95

- 安装目录由 `BingWallpaper-Welleast` 更名为 `WeWallpaper`，主程序与安装包文件名统一为 `WeWallpaper_版本号.exe`。
- 新版启动时自动检测并从系统托盘退出旧版进程。

# v0.94

- 移除 Wikimedia Commons 更新源，壁纸来源统一为 Bing 每日壁纸。

# v0.93

- 窗口标题和安装包快捷方式统一命名为「每日壁纸 Welleast」。
- 拖动 LOGO 时预览显示水平和垂直中央辅助线，松开鼠标后自动隐藏；桌面与锁屏可通过「桌面预览 / 锁屏预览」下拉框分别定位 LOGO。

# v0.9

- 首次运行默认启用内置 Welleast LOGO，宽度为主屏的 30%。
- 提供 WinRAR 静默安装包 ZIP，解压后运行 `we-bing-wallpaper-0.9.exe` 即可为当前用户安装。

# v0.8

## Windows 客户端

- 统一按钮和下拉框的浅蓝灰配色，将壁纸保存和应用按钮移到右下角，并压缩底部留白。
- 移除顶部标题区，启动时尽量扩大壁纸预览。预览旁显示必应提供的主题、地点说明、摄影署名和发布日期。
- 地区名称改为中文，按所选地区请求必应首页壁纸，后台更新与手动预览使用独立缓存。
- LOGO 可在预览中拖动定位，宽度可选 10%、15%、20%、25% 和 30%。
- 新增「保存当前壁纸」，可将带水印的预览另存为 JPG，默认打开 Windows「图片」文件夹。
- 窗口标题改为「Bing每日壁纸-Welleast」。构建文件名包含北京时间，精确到秒。

## 下载

在 [v0.8 Releases 页面](https://github.com/imSoHot/bing-wallpaper/releases/tag/v0.8) 的 Assets 中下载 Windows 客户端 `.exe`。运行新版前请从系统托盘退出旧版。
