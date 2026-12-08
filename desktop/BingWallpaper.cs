using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BingWallpaperDesktop
{
    public sealed class Settings
    {
        public string Logo { get; set; }
        public int Width { get; set; }
        public bool Enabled { get; set; }
        public bool Automatic { get; set; }
        public bool LockScreen { get; set; }
        public string Region { get; set; }
        public float? LogoX { get; set; }
        public float? LogoY { get; set; }
    }

    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            bool first;
            using (var mutex = new Mutex(true, "Local\\BingWallpaperWatermark", out first))
            {
                if (!first) return;
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new WallpaperForm(Array.IndexOf(args, "--background") >= 0));
            }
        }
    }

    internal sealed class WallpaperForm : Form
    {
        private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BingWallpaperWatermark");
        private static readonly string SettingsPath = Path.Combine(Folder, "settings.json");
        private static readonly string LogoPath = Path.Combine(Folder, "logo.png");
        private static readonly string OriginalPath = Path.Combine(Folder, "original.jpg");
        private static readonly string HistoryPath = Path.Combine(Folder, "history-preview.jpg");
        private const int OldestOffset = 7;
        private const int MaxLogoWidth = 30;
        private static readonly Color ControlBackground = Color.FromArgb(228, 237, 248);
        private static readonly Color ControlText = Color.FromArgb(31, 61, 93);
        private static readonly Color ControlBorder = Color.FromArgb(162, 188, 214);
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private readonly PictureBox preview = new PictureBox();
        private readonly Panel previewArea = new Panel();
        private readonly CheckBox enabled = new CheckBox();
        private readonly CheckBox automatic = new CheckBox();
        private readonly CheckBox lockScreen = new CheckBox();
        private static readonly int[] LogoWidths = { 10, 15, 20, 25, MaxLogoWidth };
        private static readonly string[] MarketCodes = { "zh-CN", "en-US", "ja-JP", "en-GB" };
        private readonly ComboBox width = new ComboBox();
        private int SelectedWidth { get { return LogoWidths[width.SelectedIndex]; } }
        private string SelectedMarket { get { return MarketCodes[region.SelectedIndex]; } }
        private readonly ComboBox region = new ComboBox();
        private readonly Label status = new Label();
        private readonly Button apply = new Button();
        private readonly Button export = new Button { Text = "保存当前壁纸", AutoSize = true };
        private readonly Button choose = new Button();
        private readonly Button older = new Button { Text = "更早一张", AutoSize = true };
        private readonly Button newer = new Button { Text = "较新一张", AutoSize = true };
        private readonly Button today = new Button { Text = "回到今日", AutoSize = true };
        private readonly Label previewDate = new Label { Text = "今日壁纸", Dock = DockStyle.Fill, AutoEllipsis = true, Margin = new Padding(12, 4, 0, 0) };
        private readonly ToolTip previewDetails = new ToolTip();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private Settings settings;
        private bool busy, exiting, starting;
        private string lastApplied = "";
        private int previewOffset;
        private string previewMarket;
        private string previewPath = OriginalPath;
        private Image previewLogo;
        private PointF? logoPosition;
        private Point dragOffset;
        private DailyImage historyImage;
        private DailyImage dailyPreview;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SystemParametersInfo(uint action, uint parameter, string path, uint flags);

        public WallpaperForm(bool background)
        {
            Directory.CreateDirectory(Folder);
            InstallDefaultLogo(LogoPath);
            settings = LoadSettings();
            if (settings.LogoX.HasValue && settings.LogoY.HasValue)
                logoPosition = new PointF(settings.LogoX.Value, settings.LogoY.Value);
            starting = true;
            Text = "Bing每日壁纸-Welleast";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
            Font = new Font("Microsoft YaHei UI", 10);
            BackColor = Color.FromArgb(245, 247, 250);
            Size screen = Screen.PrimaryScreen.Bounds.Size;
            Size workArea = Screen.PrimaryScreen.WorkingArea.Size;
            const int detailsHeight = 76;
            const int optionsHeight = 38;
            const int actionsHeight = 40;
            const int statusHeight = 28;
            const int controlsHeight = detailsHeight + optionsHeight + actionsHeight + statusHeight;
            int availableHeight = Math.Max(0, workArea.Height - SystemInformation.CaptionHeight - 2 * SystemInformation.FrameBorderSize.Height);
            int initialWidth = Math.Min(860, Math.Min(workArea.Width - 24,
                30 + (int)(Math.Max(0, availableHeight - controlsHeight - 30) * (double)screen.Width / screen.Height)));
            initialWidth = Math.Max(660, initialWidth);
            ClientSize = new Size(initialWidth, Math.Min(availableHeight,
                (int)Math.Ceiling((initialWidth - 30) * (double)screen.Height / screen.Width) + controlsHeight + 30));
            MinimumSize = new Size(680, 500);
            StartPosition = FormStartPosition.CenterScreen;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 5 };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, detailsHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionsHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, actionsHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, statusHeight));
            Controls.Add(layout);
            previewArea.Dock = DockStyle.Fill;
            preview.SizeMode = PictureBoxSizeMode.StretchImage;
            preview.Visible = false;
            previewArea.Controls.Add(preview);
            previewArea.Resize += delegate { ResizePreview(); };
            preview.Paint += PaintPreviewLogo;
            preview.MouseDown += BeginLogoDrag;
            preview.MouseMove += MoveLogo;
            preview.MouseUp += delegate { preview.Capture = false; };
            Disposed += delegate
            {
                if (previewLogo != null) previewLogo.Dispose();
                if (preview.Image != null) preview.Image.Dispose();
                previewDetails.Dispose();
            };
            layout.Controls.Add(previewArea, 0, 0);
            var navigation = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            navigation.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var navigationButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            navigationButtons.Controls.AddRange(new Control[] { older, newer, today });
            navigation.Controls.Add(navigationButtons, 0, 0);
            navigation.Controls.Add(previewDate, 1, 0);
            layout.Controls.Add(navigation, 0, 1);
            var options = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            enabled.Text = "启用 LOGO"; enabled.AutoSize = true; enabled.Checked = settings.Enabled;
            choose.Text = "选择图片"; choose.AutoSize = true;
            width.DropDownStyle = ComboBoxStyle.DropDownList;
            width.Width = 72;
            foreach (int percent in LogoWidths) width.Items.Add(percent + "%");
            width.SelectedIndex = (Math.Max(10, Math.Min(MaxLogoWidth, settings.Width)) - 10 + 2) / 5;
            width.AccessibleName = "LOGO 占屏幕宽度百分比";
            region.DropDownStyle = ComboBoxStyle.DropDownList;
            region.Items.AddRange(new object[] { "中国大陆", "美国", "日本", "英国" });
            region.SelectedIndex = Math.Max(0, Array.IndexOf(MarketCodes, settings.Region));
            settings.Region = SelectedMarket;
            options.Controls.AddRange(new Control[] { enabled, choose, new Label { Text = "LOGO 宽度", AutoSize = true, Margin = new Padding(16, 6, 3, 0) }, width, new Label { Text = "地区", AutoSize = true, Margin = new Padding(16, 6, 3, 0) }, region });
            layout.Controls.Add(options, 0, 2);
            var actionRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
            var saveButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            automatic.Text = "开机启动并每日自动更换"; automatic.AutoSize = true; automatic.Checked = settings.Automatic;
            lockScreen.Text = "同时设置锁屏背景"; lockScreen.AutoSize = true; lockScreen.Checked = settings.LockScreen;
            apply.Text = "保存并应用";
            apply.AutoSize = true;
            actions.Controls.AddRange(new Control[] { automatic, lockScreen });
            saveButtons.Controls.AddRange(new Control[] { export, apply });
            actionRow.Controls.Add(actions, 0, 0);
            actionRow.Controls.Add(saveButtons, 1, 0);
            layout.Controls.Add(actionRow, 0, 3);
            foreach (Button button in new[] { older, newer, today, choose, export, apply })
            {
                button.FlatStyle = FlatStyle.Flat;
                button.BackColor = ControlBackground;
                button.ForeColor = ControlText;
                button.FlatAppearance.BorderColor = ControlBorder;
            }
            foreach (ComboBox dropdown in new[] { width, region })
            {
                dropdown.FlatStyle = FlatStyle.Flat;
                dropdown.BackColor = ControlBackground;
                dropdown.ForeColor = ControlText;
            }
            status.Dock = DockStyle.Fill; status.ForeColor = Color.FromArgb(60, 75, 90); status.Text = "请选择 LOGO 并应用壁纸。";
            layout.Controls.Add(status, 0, 4);
            choose.Click += ChooseLogo;
            enabled.CheckedChanged += delegate { RefreshPreview(); };
            width.SelectedIndexChanged += delegate { preview.Invalidate(); };
            export.Click += delegate { ExportWallpaper(); };
            apply.Click += async delegate { await SaveAndApply(); };
            older.Click += async delegate { await BrowseWallpaper(previewOffset + 1); };
            newer.Click += async delegate { await BrowseWallpaper(previewOffset - 1); };
            today.Click += async delegate { await BrowseWallpaper(0); };
            region.SelectedIndexChanged += async delegate { await BrowseWallpaper(0); };
            SetControlsBusy(false);
            tray.Icon = Icon; tray.Text = Text; tray.Visible = true;
            var menu = new ContextMenuStrip();
            menu.Items.Add("打开设置", null, delegate { ShowSettings(); });
            menu.Items.Add("立即更新", null, async delegate { await UpdateWallpaper(true); });
            menu.Items.Add("退出", null, delegate { exiting = true; Close(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowSettings(); };
            timer.Interval = 15 * 60 * 1000;
            timer.Tick += async delegate { if (settings.Automatic) await UpdateWallpaper(false); };
            timer.Start();
            FormClosing += delegate(object sender, FormClosingEventArgs e) { if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } else { timer.Stop(); tray.Visible = false; tray.Dispose(); } };
            Shown += async delegate
            {
                starting = false;
                RefreshPreview();
                if (background && settings.Automatic) Hide();
                if (settings.Automatic) await UpdateWallpaper(false);
                else await BrowseWallpaper(0);
            };
        }

        private Settings LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var saved = json.Deserialize<Settings>(File.ReadAllText(SettingsPath));
                    if (saved != null && !string.IsNullOrEmpty(saved.Region)) return saved;
                }
            }
            catch (IOException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return new Settings { Width = MaxLogoWidth, Enabled = true, Region = "zh-CN", Automatic = false };
        }

        private static void InstallDefaultLogo(string path)
        {
            if (File.Exists(path)) return;
            using (var resource = typeof(WallpaperForm).Assembly.GetManifestResourceStream("Welleast.DefaultLogo.png"))
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                resource.CopyTo(output);
        }

        private void ShowSettings() { Show(); WindowState = FormWindowState.Normal; Activate(); }

        private void ChooseLogo(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog { Filter = "图片 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                try
                {
                    using (var source = Image.FromFile(dialog.FileName))
                    using (var copy = new Bitmap(source)) copy.Save(LogoPath, ImageFormat.Png);
                    settings.Logo = LogoPath;
                    enabled.Checked = true;
                    RefreshPreview();
                }
                catch (Exception ex) { status.Text = "无法导入 LOGO · " + ex.Message; }
            }
        }

        private void ExportWallpaper()
        {
            if (busy || preview.Image == null) return;
            using (var dialog = new SaveFileDialog
            {
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                FileName = "Bing-" + SelectedMarket + "-" + FormatDay(previewOffset == 0 ? dailyPreview : historyImage) + ".jpg",
                Filter = "JPEG 图片 (*.jpg)|*.jpg",
                DefaultExt = "jpg"
            })
            {
                SetControlsBusy(true);
                try
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    using (var result = Compose(preview.Image, LogoPath, enabled.Checked, SelectedWidth, preview.Image.Size, logoPosition))
                        result.Save(dialog.FileName, ImageFormat.Jpeg);
                    status.Text = "壁纸已保存 · " + dialog.FileName;
                }
                catch (Exception ex) { status.Text = "保存壁纸失败 · " + ex.Message; }
                finally { SetControlsBusy(false); }
            }
        }

        private async Task SaveAndApply()
        {
            if (busy) return;
            if (previewMarket != null && previewMarket != SelectedMarket)
            {
                status.Text = "请先加载所选地区的壁纸预览。";
                return;
            }
            if (enabled.Checked && !File.Exists(LogoPath)) { status.Text = "请先选择 LOGO 图片，或关闭水印。"; return; }
            settings.Enabled = enabled.Checked; settings.Width = SelectedWidth;
            settings.Region = SelectedMarket; settings.Automatic = automatic.Checked;
            settings.LockScreen = lockScreen.Checked;
            settings.LogoX = logoPosition.HasValue ? (float?)logoPosition.Value.X : null;
            settings.LogoY = logoPosition.HasValue ? (float?)logoPosition.Value.Y : null;
            try
            {
                File.WriteAllText(SettingsPath, json.Serialize(settings));
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (settings.Automatic) key.SetValue("BingWallpaperWatermark", "\"" + Application.ExecutablePath + "\" --background");
                    else key.DeleteValue("BingWallpaperWatermark", false);
                }
                await UpdateWallpaper(true, previewOffset > 0 && previewMarket == settings.Region ? historyImage : null);
            }
            catch (Exception ex) { status.Text = "保存失败 · " + ex.Message; }
        }

        private static Bitmap Compose(Image source, string logoPath, bool addLogo, int widthPercent, Size screen, PointF? position = null)
        {
            var bitmap = new Bitmap(screen.Width, screen.Height, PixelFormat.Format24bppRgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                double scale = Math.Max((double)screen.Width / source.Width, (double)screen.Height / source.Height);
                int imageWidth = (int)Math.Ceiling(source.Width * scale), imageHeight = (int)Math.Ceiling(source.Height * scale);
                graphics.DrawImage(source, (screen.Width - imageWidth) / 2, (screen.Height - imageHeight) / 2, imageWidth, imageHeight);
                if (addLogo && File.Exists(logoPath))
                using (var logo = Image.FromFile(logoPath))
                {
                    graphics.DrawImage(logo, LogoBounds(logo.Size, widthPercent, screen, position));
                }
            }
            return bitmap;
        }

        private static Rectangle LogoBounds(Size logo, int widthPercent, Size screen, PointF? position)
        {
            int margin = Math.Max(1, screen.Width / 50);
            int maxWidth = Math.Max(1, screen.Width * Math.Max(1, Math.Min(MaxLogoWidth, widthPercent)) / 100);
            double scale = Math.Min((double)maxWidth / logo.Width, (double)Math.Max(1, screen.Height - 2 * margin) / logo.Height);
            int logoWidth = Math.Max(1, (int)(logo.Width * scale));
            int logoHeight = Math.Max(1, (int)(logo.Height * scale));
            int horizontalTravel = screen.Width - logoWidth;
            int verticalTravel = screen.Height - logoHeight;
            return new Rectangle(
                position.HasValue ? (int)Math.Round(horizontalTravel * ClampFraction(position.Value.X)) : Math.Max(0, horizontalTravel - margin),
                position.HasValue ? (int)Math.Round(verticalTravel * ClampFraction(position.Value.Y)) : Math.Max(0, verticalTravel - margin),
                logoWidth, logoHeight);
        }

        private static float ClampFraction(float value) { return Math.Max(0, Math.Min(1, value)); }

        private Rectangle PreviewLogoBounds()
        {
            if (previewLogo == null || preview.Image == null || preview.Width == 0 || preview.Height == 0)
                return Rectangle.Empty;
            Size screen = preview.Image.Size;
            Rectangle bounds = LogoBounds(previewLogo.Size, SelectedWidth, screen, logoPosition);
            return Rectangle.FromLTRB(bounds.Left * preview.Width / screen.Width, bounds.Top * preview.Height / screen.Height,
                bounds.Right * preview.Width / screen.Width, bounds.Bottom * preview.Height / screen.Height);
        }

        private void PaintPreviewLogo(object sender, PaintEventArgs e)
        {
            Rectangle bounds = PreviewLogoBounds();
            if (bounds.Width == 0 || bounds.Height == 0) return;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(previewLogo, bounds);
        }

        private void BeginLogoDrag(object sender, MouseEventArgs e)
        {
            Rectangle bounds = PreviewLogoBounds();
            if (busy || e.Button != MouseButtons.Left || !bounds.Contains(e.Location)) return;
            dragOffset = new Point(e.X - bounds.X, e.Y - bounds.Y);
            preview.Capture = true;
        }

        private void MoveLogo(object sender, MouseEventArgs e)
        {
            Rectangle bounds = PreviewLogoBounds();
            if (!busy && preview.Capture && e.Button == MouseButtons.Left && !bounds.IsEmpty)
            {
                logoPosition = new PointF(
                    ClampFraction((float)(e.X - dragOffset.X) / Math.Max(1, preview.Width - bounds.Width)),
                    ClampFraction((float)(e.Y - dragOffset.Y) / Math.Max(1, preview.Height - bounds.Height)));
                preview.Invalidate();
            }
            preview.Cursor = !busy && (preview.Capture || bounds.Contains(e.Location)) ? Cursors.SizeAll : Cursors.Default;
        }

        private void RefreshPreview()
        {
            if (starting || !File.Exists(previewPath)) return;
            try
            {
                using (var source = Image.FromFile(previewPath))
                {
                    var old = preview.Image;
                    preview.Image = Compose(source, LogoPath, false, SelectedWidth, Screen.PrimaryScreen.Bounds.Size);
                    if (old != null) old.Dispose();
                    if (previewLogo != null) previewLogo.Dispose();
                    previewLogo = null;
                    if (enabled.Checked && File.Exists(LogoPath))
                        using (var logo = Image.FromFile(LogoPath)) previewLogo = new Bitmap(logo);
                    ResizePreview();
                    preview.Visible = true;
                }
            }
            catch (Exception ex) { status.Text = "预览失败 · " + ex.Message; }
        }

        private void ResizePreview()
        {
            if (preview.Image == null) return;
            var bounds = previewArea.ClientSize;
            var image = preview.Image.Size;
            double scale = Math.Min((double)bounds.Width / image.Width, (double)bounds.Height / image.Height);
            int fittedWidth = (int)Math.Round(image.Width * scale);
            int fittedHeight = (int)Math.Round(image.Height * scale);
            preview.SetBounds((bounds.Width - fittedWidth) / 2, (bounds.Height - fittedHeight) / 2, fittedWidth, fittedHeight);
        }

        private static void SetLockScreen(string path)
        {
            const string script = @"
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$fileOperation = [Windows.Storage.StorageFile, Windows.Storage, ContentType=WindowsRuntime]::GetFileFromPathAsync($env:BING_WALLPAPER_LOCK_IMAGE)
$methods = [System.WindowsRuntimeSystemExtensions].GetMethods()
$asTask = $methods | Where-Object { $_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetGenericArguments().Length -eq 1 -and $_.GetParameters().Length -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' }
$fileTask = $asTask.MakeGenericMethod([Windows.Storage.StorageFile]).Invoke($null, @($fileOperation))
$file = $fileTask.GetAwaiter().GetResult()
$operation = [Windows.System.UserProfile.LockScreen, Windows.System.UserProfile, ContentType=WindowsRuntime]::SetImageFileAsync($file)
$asActionTask = $methods | Where-Object { $_.Name -eq 'AsTask' -and -not $_.IsGenericMethod -and $_.GetParameters().Length -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction' }
$actionTask = $asActionTask.Invoke($null, @($operation))
$actionTask.GetAwaiter().GetResult()
";
            var startInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoLogo -NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(script)),
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.EnvironmentVariables["BING_WALLPAPER_LOCK_IMAGE"] = path;
            using (var process = Process.Start(startInfo))
            {
                if (!process.WaitForExit(30000))
                {
                    process.Kill();
                    throw new IOException("桌面已更新，Windows 锁屏设置超时。");
                }
                if (process.ExitCode != 0)
                    throw new IOException("桌面已更新，Windows 未能设置锁屏背景。");
            }
        }

        private void SetControlsBusy(bool value)
        {
            busy = value;
            apply.Enabled = choose.Enabled = region.Enabled = enabled.Enabled = width.Enabled = !value;
            older.Enabled = !value && previewOffset < OldestOffset;
            newer.Enabled = today.Enabled = !value && previewOffset > 0;
            export.Enabled = !value && preview.Image != null && previewMarket == SelectedMarket;
        }

        private async Task BrowseWallpaper(int offset)
        {
            if (busy || offset < 0 || offset > OldestOffset) return;
            string market = SelectedMarket;
            SetControlsBusy(true);
            status.Text = "正在加载壁纸预览…";
            try
            {
                var item = await Task.Run(delegate
                {
                    using (var client = CreateBingClient())
                    {
                        var image = LoadDailyImage(client, market, offset);
                        byte[] bytes = DownloadImage(client, image);
                        using (var stream = new MemoryStream(bytes))
                        using (var source = Image.FromStream(stream, false, true))
                            File.WriteAllBytes(HistoryPath, bytes);
                        return image;
                    }
                });
                previewOffset = offset;
                previewPath = HistoryPath;
                previewMarket = market;
                historyImage = offset == 0 ? null : item;
                if (offset == 0) dailyPreview = item;
                ShowImageDetails(item, market, offset == 0);
                status.Text = "可拖动预览中的 LOGO，保存后应用大小和位置。";
                RefreshPreview();
            }
            catch (Exception ex) { status.Text = "加载 " + market + " 预览失败 · " + ex.Message; }
            finally { SetControlsBusy(false); }
        }

        private static WebClient CreateBingClient()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var client = new WebClient { Encoding = Encoding.UTF8 };
            client.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0 BingWallpaperDesktop";
            return client;
        }

        private DailyImage LoadDailyImage(WebClient client, string market, int offset)
        {
            string locale = Uri.EscapeDataString(market);
            client.Headers[HttpRequestHeader.AcceptLanguage] = market;
            return ParseDailyImage(client.DownloadString(
                "https://www.bing.com/HPImageArchive.aspx?format=js&idx=" + offset + "&n=1&mkt=" + locale + "&setmkt=" + locale));
        }

        private static byte[] DownloadImage(WebClient client, DailyImage image)
        {
            return client.DownloadData("https://www.bing.com" + image.urlbase + "_UHD.jpg");
        }

        private static string FormatDay(DailyImage image)
        {
            if (image == null) return DateTime.Today.ToString("yyyy-MM-dd");
            DateTime date;
            return DateTime.TryParseExact(image.enddate, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out date) ? date.ToString("yyyy-MM-dd") : image.enddate;
        }

        private void ShowImageDetails(DailyImage image, string market, bool isToday)
        {
            string heading = (isToday ? "今日壁纸" : "往期壁纸") + " · 发布日期 " + FormatDay(image) + " · " + region.Items[Array.IndexOf(MarketCodes, market)];
            if (!string.IsNullOrWhiteSpace(image.title)) heading = image.title.Trim() + " · " + heading;
            string description = string.IsNullOrWhiteSpace(image.copyright) ? "" : image.copyright.Trim();
            int creditStart = description.LastIndexOf(" (©", StringComparison.Ordinal);
            if (creditStart >= 0)
                description = description.Substring(0, creditStart) + Environment.NewLine +
                    description.Substring(creditStart + 2).TrimEnd(')');
            previewDate.Text = description.Length == 0 ? heading : heading + Environment.NewLine + description;
            previewDetails.SetToolTip(previewDate, previewDate.Text);
        }

        private async Task UpdateWallpaper(bool force, DailyImage selected = null)
        {
            if (busy) return;
            SetControlsBusy(true);
            string previousStatus = status.Text;
            status.Text = "正在应用必应壁纸…";
            string market = settings.Region;
            bool addLogo = settings.Enabled;
            bool updateLockScreen = settings.LockScreen;
            int logoWidth = settings.Width;
            PointF? savedPosition = settings.LogoX.HasValue && settings.LogoY.HasValue
                ? (PointF?)new PointF(settings.LogoX.Value, settings.LogoY.Value) : null;
            Size screen = Screen.PrimaryScreen.Bounds.Size;
            DailyImage currentPreview = previewMarket == market ? dailyPreview : null;
            try
            {
                var applied = await Task.Run(delegate
                {
                    using (var client = CreateBingClient())
                    {
                        var item = selected ?? LoadDailyImage(client, market, 0);
                        string identity = item.enddate + market + screen.ToString();
                        if (!force && lastApplied == identity) return null;
                        byte[] bytes = selected == null ? DownloadImage(client, item) : File.ReadAllBytes(HistoryPath);
                        string output = Path.Combine(Folder, "wallpaper-" + Guid.NewGuid().ToString("N") + ".jpg");
                        using (var stream = new MemoryStream(bytes))
                        using (var source = Image.FromStream(stream))
                        using (var result = Compose(source, LogoPath, addLogo, logoWidth, screen, savedPosition)) result.Save(output, ImageFormat.Jpeg);
                        if (selected == null) File.WriteAllBytes(OriginalPath, bytes);
                        using (var desktop = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                        { desktop.SetValue("WallpaperStyle", "10"); desktop.SetValue("TileWallpaper", "0"); }
                        if (!SystemParametersInfo(20, 0, output, 3)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                        if (updateLockScreen) SetLockScreen(output);
                        if (selected == null) lastApplied = identity;
                        else if (currentPreview != null) lastApplied = currentPreview.enddate + market + screen.ToString();
                        CleanOldWallpapers(Folder, output);
                        return item;
                    }
                });
                if (applied == null)
                {
                    status.Text = previousStatus;
                    return;
                }
                if (selected == null)
                {
                    if (previewOffset == 0 && SelectedMarket == market)
                    {
                        previewPath = OriginalPath;
                        previewMarket = market;
                        ShowImageDetails(applied, market, true);
                        dailyPreview = applied;
                    }
                }
                status.Text = "已应用 " + FormatDay(applied) + " 的必应壁纸";
                if (updateLockScreen) status.Text += " · 桌面和锁屏";
            }
            catch (Exception ex) { status.Text = "更新失败 · " + ex.Message; }
            finally { RefreshPreview(); SetControlsBusy(false); }
        }

        private static void CleanOldWallpapers(string folder, string current)
        {
            try
            {
                foreach (string old in Directory.GetFiles(folder, "wallpaper-*.jpg"))
                {
                    if (string.Equals(old, current, StringComparison.OrdinalIgnoreCase)) continue;
                    try { File.Delete(old); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private DailyImage ParseDailyImage(string body)
        {
            DailyArchive archive;
            try
            {
                archive = json.Deserialize<DailyArchive>(body.TrimStart('\uFEFF'));
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException("必应壁纸接口返回了无法读取的数据。", ex);
            }
            if (archive == null || archive.images == null || archive.images.Length == 0 ||
                archive.images[0] == null || string.IsNullOrEmpty(archive.images[0].enddate) ||
                string.IsNullOrEmpty(archive.images[0].urlbase))
                throw new InvalidDataException("必应壁纸接口未返回今日图片。");
            return archive.images[0];
        }

        public sealed class DailyArchive
        {
            public DailyImage[] images { get; set; }
        }

        public sealed class DailyImage
        {
            public string enddate { get; set; }
            public string urlbase { get; set; }
            public string title { get; set; }
            public string copyright { get; set; }
        }
    }
}
