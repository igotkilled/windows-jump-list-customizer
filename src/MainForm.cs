using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace JumpListCustomizerApp
{
    public class MainForm : Form
    {
        private readonly string configPath;
        private AppConfigData appConfig;
        private AppTheme theme;

        private List<PinnedAppInfo> allPinnedApps = new List<PinnedAppInfo>();
        private List<PinnedAppInfo> filteredApps = new List<PinnedAppInfo>();
        private List<JumpListItemInfo> currentAppItems = new List<JumpListItemInfo>();
        private List<SteamGameEntry> currentSteamGames = new List<SteamGameEntry>();
        private readonly Dictionary<string, Image> appIconCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        private int hoveredAppIndex = -1;
        private int hoveredItemIndex = -1;
        private bool suppressBgToggleEvent = false;

        // Header controls
        private PictureBox picHeaderIcon;
        private Label lblAppTitle;
        private Label lblVersionPill;
        private Label lblSubtitle;
        private FluentButton btnThemeToggle;
        private FluentButton btnAbout;

        // OS-Wide card controls
        private FluentCard cardOs;
        private Label lblOsTitle;
        private Label lblWatcherPill;
        private Label lblOsMax;
        private NumericUpDown numOsMax;
        private FluentToggleSwitch tglOsRecent;
        private FluentToggleSwitch tglOsRestart;
        private FluentToggleSwitch tglAutoBackground;
        private FluentButton btnApplyOs;

        // Left sidebar controls
        private FluentCard cardApps;
        private Label lblAppsTitle;
        private Label lblAppsCountPill;
        private FluentSearchBox txtSearchApps;
        private ListBox lstApps;
        private FluentButton btnRefreshApps;

        // Right detail controls
        private FluentCard cardDetail;
        private PictureBox picSelectedApp;
        private Label lblSelectedAppName;
        private Label lblSelectedAppMeta;
        private Panel pnlDetailDivider;
        private FluentCard cardAppSettingsStrip;
        private FluentToggleSwitch tglAppEnableRecent;
        private Label lblAppMax;
        private NumericUpDown numAppMax;

        private Panel pnlSteamTasks;
        private Label lblSteamTasks;
        private readonly Dictionary<string, FluentChipToggle> steamTaskChips = new Dictionary<string, FluentChipToggle>(StringComparer.OrdinalIgnoreCase);

        private Label lblItemsHeader;
        private Label lblItemsHint;
        private LinkLabel lnkSelectAll;
        private LinkLabel lnkClearSelection;
        private ListBox lstAppItems;
        private ContextMenuStrip ctxItemsMenu;

        private FluentButton btnRemoveItem;
        private FluentButton btnClearApp;
        private FluentButton btnSaveApp;

        // Bottom status strip
        private Label lblStatusLeft;
        private LinkLabel lnkStatusRight;
        private ToolTip toolTip;

        public MainForm()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            configPath = JumpListService.ResolveConfigPath(exeDir);
            appConfig = JumpListService.LoadAppConfigFromFile(configPath);
            theme = ResolveTheme();

            BuildUi();
            ApplyThemeToAll();
            PerformModernLayout();

            PopulateAppsList();

            if (tglAutoBackground.Checked)
            {
                JumpListService.EnsureBackgroundWatcher(true);
            }
            UpdateWatcherBadge();
        }

        private AppTheme ResolveTheme()
        {
            if (string.Equals(appConfig.Theme, "dark", StringComparison.OrdinalIgnoreCase))
                return AppTheme.Create(true);
            if (string.Equals(appConfig.Theme, "light", StringComparison.OrdinalIgnoreCase))
                return AppTheme.Create(false);
            return AppTheme.Create(AppTheme.SystemPrefersDark());
        }

        private void BuildUi()
        {
            this.Text = "Windows 11 Jump List Customizer";
            this.ClientSize = new Size(1060, 740);
            this.MinimumSize = new Size(940, 660);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = DwmHelper.CreateUiFont(9.5f);
            this.DoubleBuffered = true;

            toolTip = new ToolTip();

            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                this.Icon = Icon.ExtractAssociatedIcon(exePath);
            }
            catch { }

            this.HandleCreated += (s, e) => DwmHelper.ApplyWindowChrome(this, theme.IsDark);
            this.Resize += (s, e) => PerformModernLayout();

            int osMax;
            bool isCustomMax;
            bool osRecent;
            JumpListService.GetOsJumpListSettings(out osMax, out isCustomMax, out osRecent);

            // --- HEADER ---
            picHeaderIcon = new PictureBox
            {
                Size = new Size(34, 34),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (var ico = Icon.ExtractAssociatedIcon(exePath))
                {
                    if (ico != null) picHeaderIcon.Image = ico.ToBitmap();
                }
            }
            catch { }
            this.Controls.Add(picHeaderIcon);

            lblAppTitle = new Label
            {
                Text = "Jump List Customizer",
                Font = DwmHelper.CreateUiFont(14f, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblAppTitle);

            lblVersionPill = new Label
            {
                Text = " v1.0 ",
                Font = DwmHelper.CreateUiFont(8f, FontStyle.Bold),
                AutoSize = true,
                Padding = new Padding(4, 2, 4, 2)
            };
            this.Controls.Add(lblVersionPill);

            lblSubtitle = new Label
            {
                Text = "Customize Windows 11 Taskbar Jump Lists OS-wide and per pinned app",
                Font = DwmHelper.CreateUiFont(8.8f),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblSubtitle);

            btnThemeToggle = new FluentButton
            {
                Text = theme.IsDark ? "Light Mode" : "Dark Mode",
                Size = new Size(102, 32),
                ButtonStyle = FluentButtonStyle.Secondary,
                Font = DwmHelper.CreateUiFont(8.8f, FontStyle.Bold)
            };
            btnThemeToggle.Click += (s, e) => ToggleTheme();
            this.Controls.Add(btnThemeToggle);

            btnAbout = new FluentButton
            {
                Text = "About",
                Size = new Size(80, 32),
                ButtonStyle = FluentButtonStyle.Secondary,
                Font = DwmHelper.CreateUiFont(8.8f, FontStyle.Bold)
            };
            btnAbout.Click += (s, e) => ShowAboutDialog();
            this.Controls.Add(btnAbout);

            // --- TOP CARD: OS-WIDE SETTINGS ---
            cardOs = new FluentCard { CornerRadius = 10 };
            this.Controls.Add(cardOs);

            lblOsTitle = new Label
            {
                Text = "OS-Wide Settings & Background Auto-Watcher",
                UseMnemonic = false,
                Font = DwmHelper.CreateUiFont(10f, FontStyle.Bold),
                AutoSize = true
            };
            cardOs.Controls.Add(lblOsTitle);

            lblWatcherPill = new Label
            {
                Text = "Watcher Active",
                Font = DwmHelper.CreateUiFont(8f, FontStyle.Bold),
                AutoSize = true,
                Padding = new Padding(6, 2, 6, 2)
            };
            cardOs.Controls.Add(lblWatcherPill);

            lblOsMax = new Label
            {
                Text = "Global Max Limit:",
                Font = DwmHelper.CreateUiFont(9.2f),
                AutoSize = true
            };
            cardOs.Controls.Add(lblOsMax);

            numOsMax = new NumericUpDown
            {
                Minimum = 5,
                Maximum = 60,
                Value = Math.Max(5, Math.Min(60, isCustomMax ? osMax : 25)),
                Width = 64,
                Font = DwmHelper.CreateUiFont(9.5f),
                BorderStyle = BorderStyle.FixedSingle
            };
            cardOs.Controls.Add(numOsMax);

            tglOsRecent = new FluentToggleSwitch
            {
                Text = "Enable Recent Items OS-Wide",
                Checked = osRecent
            };
            cardOs.Controls.Add(tglOsRecent);

            tglOsRestart = new FluentToggleSwitch
            {
                Text = "Restart Explorer on Apply",
                Checked = false
            };
            cardOs.Controls.Add(tglOsRestart);

            bool bgInitial = appConfig.AutoMaintainBackground.HasValue
                ? appConfig.AutoMaintainBackground.Value
                : (JumpListService.IsStartupRegistered() || true);
            if (!appConfig.AutoMaintainBackground.HasValue)
            {
                appConfig.AutoMaintainBackground = bgInitial;
            }

            suppressBgToggleEvent = true;
            tglAutoBackground = new FluentToggleSwitch
            {
                Text = "Auto-maintain ALL app Jump Lists in background & start with Windows",
                Checked = bgInitial
            };
            suppressBgToggleEvent = false;
            tglAutoBackground.CheckedChanged += (s, e) =>
            {
                if (suppressBgToggleEvent) return;
                appConfig.AutoMaintainBackground = tglAutoBackground.Checked;
                SaveAppConfig();
                JumpListService.EnsureBackgroundWatcher(tglAutoBackground.Checked);
                UpdateWatcherBadge();
                SetStatus(tglAutoBackground.Checked
                    ? "Background auto-watcher enabled and registered to start with Windows."
                    : "Background auto-watcher stopped and removed from Windows startup.");
            };
            cardOs.Controls.Add(tglAutoBackground);

            btnApplyOs = new FluentButton
            {
                Text = "Apply OS-Wide",
                Size = new Size(150, 40),
                ButtonStyle = FluentButtonStyle.Primary
            };
            btnApplyOs.Click += BtnApplyOs_Click;
            cardOs.Controls.Add(btnApplyOs);

            // --- LEFT CARD: PINNED APPS ---
            cardApps = new FluentCard { CornerRadius = 10 };
            this.Controls.Add(cardApps);

            lblAppsTitle = new Label
            {
                Text = "Pinned Taskbar Apps",
                Font = DwmHelper.CreateUiFont(10f, FontStyle.Bold),
                AutoSize = true
            };
            cardApps.Controls.Add(lblAppsTitle);

            lblAppsCountPill = new Label
            {
                Text = "0",
                Font = DwmHelper.CreateUiFont(8f, FontStyle.Bold),
                AutoSize = true,
                Padding = new Padding(6, 2, 6, 2)
            };
            cardApps.Controls.Add(lblAppsCountPill);

            txtSearchApps = new FluentSearchBox
            {
                PlaceholderText = "Filter pinned apps..."
            };
            txtSearchApps.SearchTextChanged += (s, e) => ApplyAppFilter();
            cardApps.Controls.Add(txtSearchApps);

            lstApps = new ListBox
            {
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 42,
                IntegralHeight = false,
                Font = DwmHelper.CreateUiFont(9.5f)
            };
            lstApps.DrawItem += LstApps_DrawItem;
            lstApps.SelectedIndexChanged += (s, e) => LoadSelectedAppDetails();
            lstApps.MouseMove += (s, e) =>
            {
                int idx = lstApps.IndexFromPoint(e.Location);
                if (idx != hoveredAppIndex) { hoveredAppIndex = idx; lstApps.Invalidate(); }
            };
            lstApps.MouseLeave += (s, e) =>
            {
                if (hoveredAppIndex != -1) { hoveredAppIndex = -1; lstApps.Invalidate(); }
            };
            cardApps.Controls.Add(lstApps);

            btnRefreshApps = new FluentButton
            {
                Text = "Refresh Pinned Apps",
                Height = 34,
                ButtonStyle = FluentButtonStyle.Secondary,
                Font = DwmHelper.CreateUiFont(9f, FontStyle.Bold)
            };
            btnRefreshApps.Click += (s, e) =>
            {
                PopulateAppsList();
                SetStatus("Refreshed pinned taskbar apps (" + allPinnedApps.Count + " detected).");
            };
            cardApps.Controls.Add(btnRefreshApps);

            // --- RIGHT CARD: SELECTED APP DETAILS ---
            cardDetail = new FluentCard { CornerRadius = 10 };
            this.Controls.Add(cardDetail);

            picSelectedApp = new PictureBox
            {
                Size = new Size(32, 32),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            cardDetail.Controls.Add(picSelectedApp);

            lblSelectedAppName = new Label
            {
                Text = "Select an app on the left",
                Font = DwmHelper.CreateUiFont(13f, FontStyle.Bold),
                AutoSize = true
            };
            cardDetail.Controls.Add(lblSelectedAppName);

            lblSelectedAppMeta = new Label
            {
                Text = "AppID: -",
                Font = DwmHelper.CreateUiFont(8.4f),
                AutoEllipsis = true,
                Height = 18
            };
            cardDetail.Controls.Add(lblSelectedAppMeta);

            pnlDetailDivider = new Panel { Height = 1 };
            cardDetail.Controls.Add(pnlDetailDivider);

            cardAppSettingsStrip = new FluentCard { CornerRadius = 8 };
            cardDetail.Controls.Add(cardAppSettingsStrip);

            tglAppEnableRecent = new FluentToggleSwitch
            {
                Text = "Allow Recent Jump List items (turn off to block history)",
                Checked = true
            };
            cardAppSettingsStrip.Controls.Add(tglAppEnableRecent);

            lblAppMax = new Label
            {
                Text = "Max Items:",
                Font = DwmHelper.CreateUiFont(9.2f, FontStyle.Bold),
                AutoSize = true
            };
            cardAppSettingsStrip.Controls.Add(lblAppMax);

            numAppMax = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 50,
                Value = 20,
                Width = 64,
                Font = DwmHelper.CreateUiFont(9.5f),
                BorderStyle = BorderStyle.FixedSingle
            };
            cardAppSettingsStrip.Controls.Add(numAppMax);

            // Steam tasks strip (visible only for Steam)
            pnlSteamTasks = new Panel { Visible = false };
            cardDetail.Controls.Add(pnlSteamTasks);

            lblSteamTasks = new Label
            {
                Text = "Steam Tasks to Show (toggle off unused tasks to save vertical space):",
                Font = DwmHelper.CreateUiFont(8.6f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(0, 0)
            };
            pnlSteamTasks.Controls.Add(lblSteamTasks);

            var taskDefs = new[]
            {
                new { Key = "Store", Label = "Store" },
                new { Key = "Library", Label = "Library" },
                new { Key = "Friends", Label = "Friends" },
                new { Key = "BigPicture", Label = "Big Picture" },
                new { Key = "SteamVR", Label = "SteamVR" },
                new { Key = "ExitSteam", Label = "Exit Steam" }
            };
            foreach (var td in taskDefs)
            {
                var chip = new FluentChipToggle
                {
                    Text = td.Label,
                    Checked = appConfig.SteamTasks.Contains(td.Key, StringComparer.OrdinalIgnoreCase)
                };
                pnlSteamTasks.Controls.Add(chip);
                steamTaskChips[td.Key] = chip;
            }

            // Items header & multi-select helpers
            lblItemsHeader = new Label
            {
                Text = "Jump List Items",
                Font = DwmHelper.CreateUiFont(9.6f, FontStyle.Bold),
                AutoSize = true
            };
            cardDetail.Controls.Add(lblItemsHeader);

            lblItemsHint = new Label
            {
                Text = "Ctrl+Click or Shift+Click to multi-select",
                Font = DwmHelper.CreateUiFont(8.3f),
                AutoSize = true
            };
            cardDetail.Controls.Add(lblItemsHint);

            lnkSelectAll = new LinkLabel
            {
                Text = "Select All",
                Font = DwmHelper.CreateUiFont(8.5f, FontStyle.Bold),
                AutoSize = true,
                LinkBehavior = LinkBehavior.HoverUnderline
            };
            lnkSelectAll.LinkClicked += (s, e) =>
            {
                if (!HasSelectableItems()) return;
                lstAppItems.BeginUpdate();
                for (int i = 0; i < lstAppItems.Items.Count; i++) lstAppItems.SetSelected(i, true);
                lstAppItems.EndUpdate();
                UpdateSelectionActionState();
            };
            cardDetail.Controls.Add(lnkSelectAll);

            lnkClearSelection = new LinkLabel
            {
                Text = "Clear Selection",
                Font = DwmHelper.CreateUiFont(8.5f),
                AutoSize = true,
                LinkBehavior = LinkBehavior.HoverUnderline
            };
            lnkClearSelection.LinkClicked += (s, e) =>
            {
                lstAppItems.ClearSelected();
                UpdateSelectionActionState();
            };
            cardDetail.Controls.Add(lnkClearSelection);

            lstAppItems = new ListBox
            {
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 34,
                SelectionMode = SelectionMode.MultiExtended,
                IntegralHeight = false,
                Font = DwmHelper.CreateUiFont(9.2f)
            };
            lstAppItems.DrawItem += LstAppItems_DrawItem;
            lstAppItems.SelectedIndexChanged += (s, e) => UpdateSelectionActionState();
            lstAppItems.MouseMove += (s, e) =>
            {
                int idx = lstAppItems.IndexFromPoint(e.Location);
                if (idx != hoveredItemIndex) { hoveredItemIndex = idx; lstAppItems.Invalidate(); }
            };
            lstAppItems.MouseLeave += (s, e) =>
            {
                if (hoveredItemIndex != -1) { hoveredItemIndex = -1; lstAppItems.Invalidate(); }
            };
            lstAppItems.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete)
                {
                    RemoveSelectedItem();
                    e.Handled = true;
                }
                else if (e.Control && e.KeyCode == Keys.A && HasSelectableItems())
                {
                    lstAppItems.BeginUpdate();
                    for (int i = 0; i < lstAppItems.Items.Count; i++) lstAppItems.SetSelected(i, true);
                    lstAppItems.EndUpdate();
                    UpdateSelectionActionState();
                    e.Handled = true;
                }
            };
            lstAppItems.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    int idx = lstAppItems.IndexFromPoint(e.Location);
                    if (idx >= 0 && !lstAppItems.GetSelected(idx))
                    {
                        lstAppItems.ClearSelected();
                        lstAppItems.SetSelected(idx, true);
                    }
                    UpdateSelectionActionState();
                }
            };
            cardDetail.Controls.Add(lstAppItems);

            ctxItemsMenu = new ContextMenuStrip();
            var miRemove = ctxItemsMenu.Items.Add("Remove / Toggle Selected Items");
            miRemove.Click += (s, e) => RemoveSelectedItem();
            lstAppItems.ContextMenuStrip = ctxItemsMenu;

            btnRemoveItem = new FluentButton
            {
                Text = "Remove Selected",
                Size = new Size(160, 36),
                ButtonStyle = FluentButtonStyle.Secondary,
                Enabled = false
            };
            btnRemoveItem.Click += (s, e) => RemoveSelectedItem();
            cardDetail.Controls.Add(btnRemoveItem);

            btnClearApp = new FluentButton
            {
                Text = "Clear All",
                Size = new Size(112, 36),
                ButtonStyle = FluentButtonStyle.Danger
            };
            btnClearApp.Click += BtnClearApp_Click;
            cardDetail.Controls.Add(btnClearApp);

            btnSaveApp = new FluentButton
            {
                Text = "Apply & Save",
                Size = new Size(156, 36),
                ButtonStyle = FluentButtonStyle.Primary
            };
            btnSaveApp.Click += BtnSaveApp_Click;
            cardDetail.Controls.Add(btnSaveApp);

            // --- STATUS STRIP ---
            lblStatusLeft = new Label
            {
                Text = "Ready  \u2022  Settings stored in %APPDATA%\\JumpListCustomizer",
                Font = DwmHelper.CreateUiFont(8.4f),
                AutoEllipsis = true,
                Height = 20,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblStatusLeft);

            lnkStatusRight = new LinkLabel
            {
                Text = "v1.0  \u2022  Coded with AI  \u2022  About",
                Font = DwmHelper.CreateUiFont(8.4f),
                AutoSize = true,
                LinkBehavior = LinkBehavior.HoverUnderline,
                BackColor = Color.Transparent
            };
            lnkStatusRight.LinkClicked += (s, e) => ShowAboutDialog();
            this.Controls.Add(lnkStatusRight);
        }

        private void ToggleTheme()
        {
            bool nextDark = !theme.IsDark;
            appConfig.Theme = nextDark ? "dark" : "light";
            SaveAppConfig();
            theme = AppTheme.Create(nextDark);
            ApplyThemeToAll();
            PerformModernLayout();
            SetStatus("Switched to " + (nextDark ? "Dark" : "Light") + " Mode.");
        }

        private void ShowAboutDialog()
        {
            using (var dlg = new AboutForm(theme))
            {
                dlg.ShowDialog(this);
            }
        }

        private void ApplyThemeToAll()
        {
            this.BackColor = theme.WindowBg;
            this.ForeColor = theme.TextPrimary;
            DwmHelper.ApplyWindowChrome(this, theme.IsDark);

            // Header
            lblAppTitle.ForeColor = theme.TextPrimary;
            lblVersionPill.BackColor = theme.BadgeBg;
            lblVersionPill.ForeColor = theme.Accent;
            lblSubtitle.ForeColor = theme.TextSecondary;
            btnThemeToggle.Text = theme.IsDark ? "Light Mode" : "Dark Mode";
            btnThemeToggle.Theme = theme;
            btnAbout.Theme = theme;

            // OS card
            cardOs.CardBackColor = theme.CardBg;
            cardOs.BorderColor = theme.CardBorder;
            lblOsTitle.BackColor = theme.CardBg;
            lblOsTitle.ForeColor = theme.TextPrimary;
            lblOsMax.BackColor = theme.CardBg;
            lblOsMax.ForeColor = theme.TextSecondary;
            numOsMax.BackColor = theme.InputBg;
            numOsMax.ForeColor = theme.TextPrimary;
            tglOsRecent.Theme = theme;
            tglOsRestart.Theme = theme;
            tglAutoBackground.Theme = theme;
            btnApplyOs.Theme = theme;
            UpdateWatcherBadge();

            // Apps card
            cardApps.CardBackColor = theme.CardBg;
            cardApps.BorderColor = theme.CardBorder;
            lblAppsTitle.BackColor = theme.CardBg;
            lblAppsTitle.ForeColor = theme.TextPrimary;
            lblAppsCountPill.BackColor = theme.BadgeBg;
            lblAppsCountPill.ForeColor = theme.BadgeText;
            txtSearchApps.ApplyTheme(theme);
            lstApps.BackColor = theme.CardBg;
            lstApps.ForeColor = theme.TextPrimary;
            btnRefreshApps.Theme = theme;

            // Detail card
            cardDetail.CardBackColor = theme.CardBg;
            cardDetail.BorderColor = theme.CardBorder;
            lblSelectedAppName.BackColor = theme.CardBg;
            lblSelectedAppName.ForeColor = theme.TextPrimary;
            lblSelectedAppMeta.BackColor = theme.CardBg;
            lblSelectedAppMeta.ForeColor = theme.TextMuted;
            pnlDetailDivider.BackColor = theme.Divider;

            cardAppSettingsStrip.CardBackColor = theme.CardAltBg;
            cardAppSettingsStrip.BorderColor = theme.Divider;
            tglAppEnableRecent.Theme = theme;
            lblAppMax.BackColor = theme.CardAltBg;
            lblAppMax.ForeColor = theme.TextSecondary;
            numAppMax.BackColor = theme.InputBg;
            numAppMax.ForeColor = theme.TextPrimary;

            pnlSteamTasks.BackColor = theme.CardBg;
            lblSteamTasks.BackColor = theme.CardBg;
            lblSteamTasks.ForeColor = theme.TextSecondary;
            foreach (var chip in steamTaskChips.Values) chip.Theme = theme;

            lblItemsHeader.BackColor = theme.CardBg;
            lblItemsHeader.ForeColor = theme.TextPrimary;
            lblItemsHint.BackColor = theme.CardBg;
            lblItemsHint.ForeColor = theme.TextMuted;
            lnkSelectAll.BackColor = theme.CardBg;
            lnkSelectAll.LinkColor = theme.Accent;
            lnkSelectAll.ActiveLinkColor = theme.AccentHover;
            lnkClearSelection.BackColor = theme.CardBg;
            lnkClearSelection.LinkColor = theme.TextSecondary;
            lnkClearSelection.ActiveLinkColor = theme.TextPrimary;

            lstAppItems.BackColor = theme.CardBg;
            lstAppItems.ForeColor = theme.TextPrimary;

            btnRemoveItem.Theme = theme;
            btnClearApp.Theme = theme;
            btnSaveApp.Theme = theme;

            // Status bar
            lblStatusLeft.ForeColor = theme.TextMuted;
            lnkStatusRight.LinkColor = theme.TextMuted;
            lnkStatusRight.ActiveLinkColor = theme.Accent;

            this.Invalidate(true);
        }

        private void PerformModernLayout()
        {
            if (cardOs == null || this.ClientSize.Width < 400 || this.ClientSize.Height < 400) return;

            int pad = 18;
            int contentW = this.ClientSize.Width - (pad * 2);

            // --- HEADER ---
            picHeaderIcon.Location = new Point(pad, 14);
            lblAppTitle.Location = new Point(picHeaderIcon.Right + 12, 10);
            lblVersionPill.Location = new Point(lblAppTitle.Right + 8, lblAppTitle.Top + 4);
            lblSubtitle.Location = new Point(picHeaderIcon.Right + 13, lblAppTitle.Bottom + 1);

            btnAbout.Location = new Point(this.ClientSize.Width - pad - btnAbout.Width, 16);
            btnThemeToggle.Location = new Point(btnAbout.Left - 8 - btnThemeToggle.Width, 16);

            // --- TOP CARD: OS-WIDE SETTINGS ---
            int osTop = 62;
            int osInnerPad = 16;
            cardOs.Location = new Point(pad, osTop);

            lblOsTitle.Location = new Point(osInnerPad, 12);
            lblWatcherPill.Location = new Point(lblOsTitle.Right + 10, 13);

            int row1Y = lblOsTitle.Bottom + 12;
            lblOsMax.Location = new Point(osInnerPad, row1Y + 4);
            numOsMax.Location = new Point(lblOsMax.Right + 8, row1Y + 1);

            tglOsRecent.Width = tglOsRecent.GetPreferredWidth();
            tglOsRecent.Location = new Point(numOsMax.Right + 22, row1Y);

            tglOsRestart.Width = tglOsRestart.GetPreferredWidth();
            tglOsRestart.Location = new Point(tglOsRecent.Right + 18, row1Y);

            int row2Y = Math.Max(numOsMax.Bottom, tglOsRecent.Bottom) + 10;
            tglAutoBackground.Width = Math.Min(tglAutoBackground.GetPreferredWidth(), contentW - btnApplyOs.Width - 52);
            tglAutoBackground.Location = new Point(osInnerPad, row2Y);

            int osCardHeight = tglAutoBackground.Bottom + 14;
            cardOs.Size = new Size(contentW, osCardHeight);
            btnApplyOs.Location = new Point(cardOs.Width - osInnerPad - btnApplyOs.Width, (cardOs.Height - btnApplyOs.Height) / 2 + 6);

            // --- STATUS BAR ---
            int statusY = this.ClientSize.Height - 28;
            lnkStatusRight.Location = new Point(this.ClientSize.Width - pad - lnkStatusRight.Width, statusY + 2);
            lblStatusLeft.Location = new Point(pad, statusY + 2);
            lblStatusLeft.Width = Math.Max(120, lnkStatusRight.Left - pad - 16);

            // --- TWO-COLUMN WORKSPACE ---
            int splitTop = cardOs.Bottom + 14;
            int splitHeight = Math.Max(300, statusY - splitTop - 10);

            int leftWidth = Math.Max(280, Math.Min(330, (int)(contentW * 0.31)));
            cardApps.Location = new Point(pad, splitTop);
            cardApps.Size = new Size(leftWidth, splitHeight);

            lblAppsTitle.Location = new Point(14, 14);
            lblAppsCountPill.Location = new Point(cardApps.Width - 14 - lblAppsCountPill.Width, 14);
            txtSearchApps.Location = new Point(14, lblAppsTitle.Bottom + 10);
            txtSearchApps.Size = new Size(cardApps.Width - 28, 34);

            btnRefreshApps.Location = new Point(14, cardApps.Height - 14 - btnRefreshApps.Height);
            btnRefreshApps.Size = new Size(cardApps.Width - 28, 34);

            int appsListTop = txtSearchApps.Bottom + 10;
            lstApps.Location = new Point(10, appsListTop);
            lstApps.Size = new Size(cardApps.Width - 20, Math.Max(80, btnRefreshApps.Top - appsListTop - 10));

            // --- RIGHT CARD: SELECTED APP DETAILS ---
            int detailLeft = cardApps.Right + 14;
            int detailWidth = contentW - leftWidth - 14;
            cardDetail.Location = new Point(detailLeft, splitTop);
            cardDetail.Size = new Size(detailWidth, splitHeight);

            int dPad = 18;
            int dInnerW = cardDetail.Width - (dPad * 2);

            picSelectedApp.Location = new Point(dPad, 14);
            lblSelectedAppName.Location = new Point(picSelectedApp.Right + 12, 12);
            lblSelectedAppMeta.Location = new Point(picSelectedApp.Right + 13, lblSelectedAppName.Bottom + 2);
            lblSelectedAppMeta.Width = Math.Max(120, cardDetail.Width - lblSelectedAppMeta.Left - dPad);

            pnlDetailDivider.Location = new Point(dPad, Math.Max(picSelectedApp.Bottom, lblSelectedAppMeta.Bottom) + 12);
            pnlDetailDivider.Width = dInnerW;

            // Settings strip
            cardAppSettingsStrip.Location = new Point(dPad, pnlDetailDivider.Bottom + 12);
            cardAppSettingsStrip.Size = new Size(dInnerW, 46);

            numAppMax.Location = new Point(cardAppSettingsStrip.Width - 14 - numAppMax.Width, (cardAppSettingsStrip.Height - numAppMax.Height) / 2);
            lblAppMax.Location = new Point(numAppMax.Left - 8 - lblAppMax.Width, (cardAppSettingsStrip.Height - lblAppMax.Height) / 2);
            tglAppEnableRecent.Location = new Point(12, (cardAppSettingsStrip.Height - tglAppEnableRecent.Height) / 2);
            tglAppEnableRecent.Width = Math.Max(160, lblAppMax.Left - 24);

            // Steam tasks chips
            pnlSteamTasks.Location = new Point(dPad, cardAppSettingsStrip.Bottom + 10);
            int chipX = 0;
            int chipY = lblSteamTasks.Bottom + 6;
            foreach (var chip in steamTaskChips.Values)
            {
                chip.Width = chip.GetPreferredWidth();
                if (chipX > 0 && chipX + chip.Width > dInnerW)
                {
                    chipX = 0;
                    chipY += chip.Height + 6;
                }
                chip.Location = new Point(chipX, chipY);
                chipX += chip.Width + 8;
            }
            pnlSteamTasks.Size = new Size(dInnerW, chipY + 28);

            // Items section
            int itemsHeaderY = pnlSteamTasks.Visible ? (pnlSteamTasks.Bottom + 10) : (cardAppSettingsStrip.Bottom + 14);
            lblItemsHeader.Location = new Point(dPad, itemsHeaderY);
            lblItemsHint.Location = new Point(lblItemsHeader.Right + 10, itemsHeaderY + 2);

            lnkClearSelection.Location = new Point(cardDetail.Width - dPad - lnkClearSelection.Width, itemsHeaderY + 2);
            lnkSelectAll.Location = new Point(lnkClearSelection.Left - 12 - lnkSelectAll.Width, itemsHeaderY + 2);

            // Footer buttons
            int footerY = cardDetail.Height - 16 - btnSaveApp.Height;
            btnRemoveItem.Location = new Point(dPad, footerY);
            btnClearApp.Location = new Point(btnRemoveItem.Right + 10, footerY);
            btnSaveApp.Location = new Point(cardDetail.Width - dPad - btnSaveApp.Width, footerY);

            int itemsListTop = lblItemsHeader.Bottom + 8;
            lstAppItems.Location = new Point(dPad - 2, itemsListTop);
            lstAppItems.Size = new Size(dInnerW + 4, Math.Max(80, footerY - itemsListTop - 12));
        }

        private void SetStatus(string message)
        {
            if (lblStatusLeft != null)
            {
                lblStatusLeft.Text = message;
            }
        }

        private void UpdateWatcherBadge()
        {
            if (lblWatcherPill == null) return;
            bool active = tglAutoBackground != null && tglAutoBackground.Checked;
            if (active)
            {
                lblWatcherPill.Text = "\u25CF Watcher Active";
                lblWatcherPill.BackColor = theme.SuccessBg;
                lblWatcherPill.ForeColor = theme.Success;
            }
            else
            {
                lblWatcherPill.Text = "\u25CB Watcher Paused";
                lblWatcherPill.BackColor = theme.BadgeBg;
                lblWatcherPill.ForeColor = theme.TextMuted;
            }
        }

        private void SaveAppConfig()
        {
            JumpListService.SaveAppConfigToFile(configPath, appConfig);
            if (tglAutoBackground != null && tglAutoBackground.Checked)
            {
                JumpListService.SignalBackgroundReload();
            }
        }

        private Image GetCachedAppIcon(PinnedAppInfo app)
        {
            if (app == null) return null;
            Image img;
            if (appIconCache.TryGetValue(app.Hash, out img)) return img;
            img = DwmHelper.ExtractIconFromPaths(app.TargetPath, app.ShortcutPath);
            appIconCache[app.Hash] = img;
            return img;
        }

        private void PopulateAppsList()
        {
            string prevHash = GetSelectedApp() != null ? GetSelectedApp().Hash : null;
            allPinnedApps = JumpListService.DiscoverPinnedTaskbarApps();
            foreach (var app in allPinnedApps)
            {
                var items = JumpListService.GetAppJumpListItems(app, 40);
                app.ItemCount = items.Count;
            }
            ApplyAppFilter(prevHash);
        }

        private void ApplyAppFilter(string preserveHash = null)
        {
            if (preserveHash == null && GetSelectedApp() != null)
                preserveHash = GetSelectedApp().Hash;

            string q = (txtSearchApps.SearchText ?? "").Trim();
            filteredApps = string.IsNullOrEmpty(q)
                ? allPinnedApps.ToList()
                : allPinnedApps.Where(a => (a.Name ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            lblAppsCountPill.Text = filteredApps.Count.ToString();
            lblAppsCountPill.Location = new Point(cardApps.Width - 14 - lblAppsCountPill.Width, 14);

            lstApps.BeginUpdate();
            lstApps.Items.Clear();
            int targetIdx = 0;
            for (int i = 0; i < filteredApps.Count; i++)
            {
                lstApps.Items.Add(filteredApps[i].Name);
                if (preserveHash != null && string.Equals(filteredApps[i].Hash, preserveHash, StringComparison.OrdinalIgnoreCase))
                    targetIdx = i;
            }
            lstApps.EndUpdate();

            if (lstApps.Items.Count > 0)
            {
                lstApps.SelectedIndex = targetIdx;
            }
            else
            {
                LoadSelectedAppDetails();
            }
        }

        private PinnedAppInfo GetSelectedApp()
        {
            int idx = lstApps != null ? lstApps.SelectedIndex : -1;
            if (idx >= 0 && idx < filteredApps.Count) return filteredApps[idx];
            return null;
        }

        private bool HasSelectableItems()
        {
            var app = GetSelectedApp();
            if (app == null) return false;
            if (string.Equals(app.Hash, JumpListNative.SteamAppHash, StringComparison.OrdinalIgnoreCase))
                return currentSteamGames.Count > 0;
            return currentAppItems.Count > 0;
        }

        private void UpdateSelectionActionState()
        {
            int count = HasSelectableItems() ? lstAppItems.SelectedIndices.Count : 0;
            btnRemoveItem.Enabled = count > 0;
            btnRemoveItem.Text = count > 0 ? ("Remove Selected (" + count + ")") : "Remove Selected";
            btnRemoveItem.Invalidate();
        }

        private Bitmap CreateMonogramBitmap(string appName, int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var path = DwmHelper.CreateRoundedRect(new RectangleF(1, 1, size - 2, size - 2), size * 0.25f))
                using (var b = new SolidBrush(theme.BadgeBg))
                    g.FillPath(b, path);
                string ch = !string.IsNullOrEmpty(appName) ? appName.Substring(0, 1).ToUpperInvariant() : "?";
                using (var f = DwmHelper.CreateUiFont(size * 0.42f, FontStyle.Bold))
                    TextRenderer.DrawText(g, ch, f, new Rectangle(0, 0, size, size), theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            return bmp;
        }

        private void LoadSelectedAppDetails()
        {
            var app = GetSelectedApp();
            if (app == null)
            {
                picSelectedApp.Image = null;
                lblSelectedAppName.Text = "No matching app selected";
                lblSelectedAppMeta.Text = "Select a pinned taskbar app from the left panel";
                lstAppItems.Items.Clear();
                UpdateSelectionActionState();
                return;
            }

            Image appImg = GetCachedAppIcon(app);
            picSelectedApp.Image = appImg != null ? appImg : CreateMonogramBitmap(app.Name, 32);
            lblSelectedAppName.Text = app.Name;
            string metaText = "AppID: " + (string.IsNullOrEmpty(app.Aumid) ? "(Default)" : app.Aumid) + "   \u2022   Hash: " + app.Hash;
            lblSelectedAppMeta.Text = metaText;
            toolTip.SetToolTip(lblSelectedAppMeta, metaText);

            tglAppEnableRecent.Checked = !app.RecentDisabled;

            int savedMax = appConfig.DefaultAppMaxItems > 0 ? appConfig.DefaultAppMaxItems : 20;
            if (string.Equals(app.Name, "Playnite", StringComparison.OrdinalIgnoreCase))
                savedMax = JumpListService.GetPlayniteQuickLaunchLimit();
            if (appConfig.Apps != null && appConfig.Apps.ContainsKey(app.Hash))
                savedMax = appConfig.Apps[app.Hash].MaxItems;

            numAppMax.Value = Math.Max(0, Math.Min(50, savedMax));

            bool isSteam = string.Equals(app.Hash, JumpListNative.SteamAppHash, StringComparison.OrdinalIgnoreCase);
            pnlSteamTasks.Visible = isSteam;
            PerformModernLayout();

            lstAppItems.BeginUpdate();
            lstAppItems.Items.Clear();
            if (isSteam)
            {
                lblItemsHeader.Text = "Steam Recent Games";
                currentSteamGames = JumpListService.GetSteamRecentGames(35);
                if (currentSteamGames.Count == 0)
                {
                    lstAppItems.Items.Add("(No recently played Steam games detected)");
                }
                else
                {
                    int i = 1;
                    foreach (var g in currentSteamGames)
                    {
                        string dt = DateTimeOffset.FromUnixTimeSeconds(g.LastPlayed).LocalDateTime.ToString("yyyy-MM-dd");
                        lstAppItems.Items.Add(i + ". " + g.Name + "  (" + dt + ")");
                        i++;
                    }
                }
            }
            else
            {
                lblItemsHeader.Text = "Jump List Items";
                currentAppItems = JumpListService.GetAppJumpListItems(app, 40);
                if (currentAppItems.Count == 0)
                {
                    lstAppItems.Items.Add("(No recent or custom Jump List items currently recorded for this app)");
                }
                else
                {
                    int i = 1;
                    foreach (var it in currentAppItems)
                    {
                        lstAppItems.Items.Add(i + ". " + it.Title);
                        i++;
                    }
                }
            }
            lstAppItems.EndUpdate();
            PerformModernLayout();
            UpdateSelectionActionState();
        }

        private void LstApps_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= filteredApps.Count) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var app = filteredApps[e.Index];
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool hovered = e.Index == hoveredAppIndex;

            using (var bg = new SolidBrush(theme.CardBg))
                g.FillRectangle(bg, e.Bounds);

            var rowRect = new RectangleF(e.Bounds.X + 4, e.Bounds.Y + 2, e.Bounds.Width - 8, e.Bounds.Height - 4);
            if (selected || hovered)
            {
                using (var path = DwmHelper.CreateRoundedRect(rowRect, 7f))
                using (var fb = new SolidBrush(selected ? theme.ListRowSelected : theme.ListRowHover))
                    g.FillPath(fb, path);
            }

            if (selected)
            {
                var barRect = new RectangleF(rowRect.X + 2, rowRect.Y + 9, 3.5f, rowRect.Height - 18);
                using (var barPath = DwmHelper.CreateRoundedRect(barRect, 2f))
                using (var ab = new SolidBrush(theme.Accent))
                    g.FillPath(ab, barPath);
            }

            // Icon or clean monogram
            int iconX = (int)rowRect.X + 12;
            int iconY = e.Bounds.Y + (e.Bounds.Height - 20) / 2;
            var iconImg = GetCachedAppIcon(app);
            if (iconImg != null)
            {
                g.DrawImage(iconImg, new Rectangle(iconX, iconY, 20, 20));
            }
            else
            {
                var monoRect = new RectangleF(iconX, iconY, 20, 20);
                using (var mb = new SolidBrush(theme.BadgeBg))
                    g.FillEllipse(mb, monoRect);
                string ch = !string.IsNullOrEmpty(app.Name) ? app.Name.Substring(0, 1).ToUpperInvariant() : "?";
                using (var mf = DwmHelper.CreateUiFont(8f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(g, ch, mf, new Rectangle(iconX, iconY, 20, 20), theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }

            // Right status badge
            string badgeText = app.RecentDisabled ? "Off" : app.ItemCount.ToString();
            Color badgeBg = app.RecentDisabled ? theme.DangerBg : (app.ItemCount > 0 ? theme.BadgeBg : Color.Transparent);
            Color badgeFg = app.RecentDisabled ? theme.Danger : (app.ItemCount > 0 ? theme.BadgeText : theme.TextMuted);

            using (var bf = DwmHelper.CreateUiFont(8f, FontStyle.Bold))
            {
                Size bsz = TextRenderer.MeasureText(badgeText, bf);
                int bw = Math.Max(26, bsz.Width + 10);
                int bh = 20;
                int bx = (int)rowRect.Right - bw - 8;
                int by = e.Bounds.Y + (e.Bounds.Height - bh) / 2;
                if (badgeBg != Color.Transparent)
                {
                    using (var bp = DwmHelper.CreateRoundedRect(new RectangleF(bx, by, bw, bh), 10f))
                    using (var bb = new SolidBrush(badgeBg))
                        g.FillPath(bb, bp);
                }
                TextRenderer.DrawText(g, badgeText, bf, new Rectangle(bx, by, bw, bh), badgeFg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                // App name
                var nameRect = new Rectangle(iconX + 28, e.Bounds.Y, Math.Max(40, bx - (iconX + 34)), e.Bounds.Height);
                using (var nf = DwmHelper.CreateUiFont(9.4f, selected ? FontStyle.Bold : FontStyle.Regular))
                {
                    TextRenderer.DrawText(g, app.Name, nf, nameRect, theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            }
        }

        private void LstAppItems_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstAppItems.Items.Count) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool hovered = e.Index == hoveredItemIndex;
            string text = lstAppItems.Items[e.Index].ToString();

            using (var bg = new SolidBrush(theme.CardBg))
                g.FillRectangle(bg, e.Bounds);

            var app = GetSelectedApp();
            bool selectable = HasSelectableItems();
            var rowRect = new RectangleF(e.Bounds.X + 2, e.Bounds.Y + 2, e.Bounds.Width - 6, e.Bounds.Height - 4);

            if (selectable)
            {
                Color rowBg = selected
                    ? theme.ListRowSelected
                    : (hovered ? theme.ListRowHover : (e.Index % 2 == 1 ? theme.CardAltBg : theme.CardBg));
                using (var path = DwmHelper.CreateRoundedRect(rowRect, 6f))
                using (var fb = new SolidBrush(rowBg))
                    g.FillPath(fb, path);

                if (selected)
                {
                    var barRect = new RectangleF(rowRect.X + 2, rowRect.Y + 6, 3f, rowRect.Height - 12);
                    using (var barPath = DwmHelper.CreateRoundedRect(barRect, 1.5f))
                    using (var ab = new SolidBrush(theme.Accent))
                        g.FillPath(ab, barPath);
                }
            }

            if (!selectable)
            {
                TextRenderer.DrawText(g, text, lstAppItems.Font, new Rectangle((int)rowRect.X + 10, e.Bounds.Y, (int)rowRect.Width - 20, e.Bounds.Height), theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }

            string tagText = null;
            Color tagBg = theme.BadgeBg;
            Color tagFg = theme.BadgeText;

            if (app != null && string.Equals(app.Hash, JumpListNative.SteamAppHash, StringComparison.OrdinalIgnoreCase) && e.Index < currentSteamGames.Count)
            {
                var game = currentSteamGames[e.Index];
                bool isExcluded = appConfig.SteamRemovedAppIds.Contains(game.AppId, StringComparer.OrdinalIgnoreCase);
                if (isExcluded)
                {
                    tagText = "Excluded";
                    tagBg = theme.DangerBg;
                    tagFg = theme.Danger;
                }
                else if (e.Index < (int)numAppMax.Value)
                {
                    tagText = "Shown";
                    tagBg = theme.SuccessBg;
                    tagFg = theme.Success;
                }
                else
                {
                    tagText = "Hidden";
                    tagBg = theme.BadgeBg;
                    tagFg = theme.TextMuted;
                }
            }
            else if (e.Index < currentAppItems.Count)
            {
                string src = currentAppItems[e.Index].SourceType ?? "";
                tagText = src.StartsWith("Custom", StringComparison.OrdinalIgnoreCase) ? "Custom" : "Auto";
                tagBg = theme.BadgeBg;
                tagFg = theme.BadgeText;
            }

            int rightEdge = (int)rowRect.Right - 8;
            if (!string.IsNullOrEmpty(tagText))
            {
                using (var bf = DwmHelper.CreateUiFont(7.8f, FontStyle.Bold))
                {
                    Size bsz = TextRenderer.MeasureText(tagText, bf);
                    int bw = Math.Max(54, bsz.Width + 14);
                    int bh = 20;
                    int bx = rightEdge - bw;
                    int by = e.Bounds.Y + (e.Bounds.Height - bh) / 2;
                    using (var bp = DwmHelper.CreateRoundedRect(new RectangleF(bx, by, bw, bh), 10f))
                    using (var bb = new SolidBrush(tagBg))
                        g.FillPath(bb, bp);
                    TextRenderer.DrawText(g, tagText, bf, new Rectangle(bx, by, bw, bh), tagFg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    rightEdge = bx - 8;
                }
            }

            var textRect = new Rectangle((int)rowRect.X + 12, e.Bounds.Y, Math.Max(40, rightEdge - ((int)rowRect.X + 12)), e.Bounds.Height);
            TextRenderer.DrawText(g, text, lstAppItems.Font, textRect, theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void BtnApplyOs_Click(object sender, EventArgs e)
        {
            try
            {
                JumpListService.SetOsJumpListSettings((int)numOsMax.Value, tglOsRecent.Checked, tglOsRestart.Checked);
                appConfig.DefaultAppMaxItems = (int)numOsMax.Value;
                SaveAppConfig();
                SetStatus("Applied OS-wide limit (" + numOsMax.Value + " items; Recent tracking " + (tglOsRecent.Checked ? "Enabled" : "Disabled") + ").");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to apply OS-wide settings: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RemoveSelectedItem()
        {
            var app = GetSelectedApp();
            if (app == null || !HasSelectableItems() || lstAppItems.SelectedIndices.Count == 0) return;

            var selectedIndices = lstAppItems.SelectedIndices.Cast<int>().OrderBy(i => i).ToList();

            if (string.Equals(app.Hash, JumpListNative.SteamAppHash, StringComparison.OrdinalIgnoreCase))
            {
                var validGames = selectedIndices
                    .Where(i => i >= 0 && i < currentSteamGames.Count)
                    .Select(i => currentSteamGames[i])
                    .ToList();
                if (validGames.Count == 0) return;

                bool anyNotExcluded = validGames.Any(g => !appConfig.SteamRemovedAppIds.Contains(g.AppId, StringComparer.OrdinalIgnoreCase));
                foreach (var game in validGames)
                {
                    if (anyNotExcluded)
                    {
                        if (!appConfig.SteamRemovedAppIds.Contains(game.AppId, StringComparer.OrdinalIgnoreCase))
                            appConfig.SteamRemovedAppIds.Add(game.AppId);
                    }
                    else
                    {
                        appConfig.SteamRemovedAppIds.RemoveAll(x => string.Equals(x, game.AppId, StringComparison.OrdinalIgnoreCase));
                    }
                }

                SaveAppConfig();
                string steamDir = JumpListService.GetSteamInstallDir();
                string steamExe = !string.IsNullOrEmpty(steamDir)
                    ? Path.Combine(steamDir, "steam.exe")
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Steam\steam.exe");
                if (File.Exists(steamExe))
                {
                    var candidates = JumpListService.GetSteamRecentGames((int)numAppMax.Value + 25);
                    JumpListNative.UpdateSteamJumpList(steamExe, candidates, (int)numAppMax.Value + 2, appConfig.SteamRemovedAppIds, appConfig.SteamTasks);
                }

                PopulateAppsList();
                SetStatus((anyNotExcluded ? "Excluded " : "Restored ") + validGames.Count + " Steam item(s).");
            }
            else
            {
                var validItems = selectedIndices
                    .Where(i => i >= 0 && i < currentAppItems.Count)
                    .Select(i => currentAppItems[i])
                    .ToList();
                if (validItems.Count == 0) return;

                if (!appConfig.Apps.ContainsKey(app.Hash))
                {
                    appConfig.Apps[app.Hash] = new PerAppConfigEntry
                    {
                        Name = app.Name,
                        Aumid = app.Aumid,
                        MaxItems = (int)numAppMax.Value,
                        RecentEnabled = tglAppEnableRecent.Checked
                    };
                }
                if (appConfig.Apps[app.Hash].ExcludedItemKeys == null)
                    appConfig.Apps[app.Hash].ExcludedItemKeys = new List<string>();

                int removedCount = 0;
                foreach (var targetItem in validItems)
                {
                    string key = targetItem.GetUniqueKey();
                    if (!appConfig.Apps[app.Hash].ExcludedItemKeys.Contains(key, StringComparer.OrdinalIgnoreCase))
                        appConfig.Apps[app.Hash].ExcludedItemKeys.Add(key);

                    if (JumpListNative.RemoveItemAtOffset(targetItem.FilePath, targetItem.Offset))
                        removedCount++;
                }

                if (removedCount > 0)
                {
                    SaveAppConfig();
                    PopulateAppsList();
                    SetStatus("Removed " + removedCount + " item(s) from " + app.Name + "'s Jump List.");
                }
            }
        }

        private void BtnClearApp_Click(object sender, EventArgs e)
        {
            var app = GetSelectedApp();
            if (app == null) return;

            var confirm = MessageBox.Show(
                "Clear all Jump List history for " + app.Name + "?",
                "Confirm Clear",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            if (confirm != DialogResult.Yes) return;

            if (!string.IsNullOrEmpty(app.Aumid))
                JumpListNative.DeleteCustomDestinationList(app.Aumid);

            if (File.Exists(app.AutoFile))
            {
                try
                {
                    File.SetAttributes(app.AutoFile, File.GetAttributes(app.AutoFile) & ~FileAttributes.ReadOnly);
                    File.Delete(app.AutoFile);
                }
                catch { }
            }
            if (File.Exists(app.CustomFile))
            {
                try
                {
                    File.SetAttributes(app.CustomFile, File.GetAttributes(app.CustomFile) & ~FileAttributes.ReadOnly);
                    File.Delete(app.CustomFile);
                }
                catch { }
            }

            PopulateAppsList();
            SetStatus("Cleared Jump List history for " + app.Name + ".");
        }

        private void BtnSaveApp_Click(object sender, EventArgs e)
        {
            var app = GetSelectedApp();
            if (app == null) return;

            int targetCount = (int)numAppMax.Value;
            bool allowRecent = tglAppEnableRecent.Checked;

            try
            {
                List<string> existingExcluded = (appConfig.Apps.ContainsKey(app.Hash) && appConfig.Apps[app.Hash].ExcludedItemKeys != null)
                    ? appConfig.Apps[app.Hash].ExcludedItemKeys
                    : new List<string>();

                appConfig.Apps[app.Hash] = new PerAppConfigEntry
                {
                    Name = app.Name,
                    Aumid = app.Aumid,
                    MaxItems = targetCount,
                    RecentEnabled = allowRecent,
                    ExcludedItemKeys = existingExcluded
                };

                if (allowRecent && (targetCount + 3) > (int)numOsMax.Value)
                {
                    numOsMax.Value = Math.Min(60, targetCount + 3);
                    JumpListService.SetOsJumpListSettings((int)numOsMax.Value, true, false);
                }

                if (!allowRecent || targetCount == 0)
                {
                    if (File.Exists(app.AutoFile))
                    {
                        File.SetAttributes(app.AutoFile, File.GetAttributes(app.AutoFile) & ~FileAttributes.ReadOnly);
                    }
                    File.WriteAllBytes(app.AutoFile, new byte[0]);
                    File.SetAttributes(app.AutoFile, FileAttributes.ReadOnly);
                    SaveAppConfig();
                    PopulateAppsList();
                    SetStatus("Disabled and locked Recent Jump List history for " + app.Name + ".");
                    return;
                }
                else
                {
                    if (File.Exists(app.AutoFile) && (File.GetAttributes(app.AutoFile) & FileAttributes.ReadOnly) != 0)
                    {
                        File.SetAttributes(app.AutoFile, File.GetAttributes(app.AutoFile) & ~FileAttributes.ReadOnly);
                        if (new FileInfo(app.AutoFile).Length == 0)
                        {
                            File.Delete(app.AutoFile);
                        }
                    }
                }

                if (string.Equals(app.Hash, JumpListNative.SteamAppHash, StringComparison.OrdinalIgnoreCase))
                {
                    var enabledTasks = new List<string>();
                    foreach (var kvp in steamTaskChips)
                    {
                        if (kvp.Value.Checked) enabledTasks.Add(kvp.Key);
                    }
                    appConfig.SteamTasks = enabledTasks;
                    SaveAppConfig();

                    string steamDir = JumpListService.GetSteamInstallDir();
                    string steamExe = !string.IsNullOrEmpty(steamDir)
                        ? Path.Combine(steamDir, "steam.exe")
                        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Steam\steam.exe");
                    var candidates = JumpListService.GetSteamRecentGames(targetCount + 25);
                    var res = JumpListNative.UpdateSteamJumpList(steamExe, candidates, targetCount + 2, appConfig.SteamRemovedAppIds, enabledTasks);
                    PopulateAppsList();
                    SetStatus("Synced " + res.AddedCount + " recent games & " + enabledTasks.Count + " tasks to Steam's Jump List.");
                    return;
                }

                if (string.Equals(app.Name, "Playnite", StringComparison.OrdinalIgnoreCase))
                {
                    JumpListService.SetPlayniteQuickLaunchLimit(targetCount);
                }

                int removed = JumpListNative.EnforceAppItemCap(app, targetCount, existingExcluded);
                SaveAppConfig();
                PopulateAppsList();
                SetStatus("Saved " + app.Name + " (Max " + targetCount + " items" + (removed > 0 ? "; trimmed " + removed + " excess" : "") + ").");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving app settings: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (var img in appIconCache.Values)
                {
                    if (img != null) { try { img.Dispose(); } catch { } }
                }
                appIconCache.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
