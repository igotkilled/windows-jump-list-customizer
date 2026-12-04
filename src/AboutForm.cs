using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace JumpListCustomizerApp
{
    public class AboutForm : Form
    {
        public AboutForm(AppTheme theme)
        {
            this.Text = "About Jump List Customizer";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = theme.WindowBg;
            this.ForeColor = theme.TextPrimary;
            this.Font = DwmHelper.CreateUiFont(9.5f);
            this.ClientSize = new Size(500, 415);

            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                this.Icon = Icon.ExtractAssociatedIcon(exePath);
            }
            catch { }

            this.HandleCreated += (s, e) => DwmHelper.ApplyWindowChrome(this, theme.IsDark);

            int pad = 20;
            int cardW = this.ClientSize.Width - (pad * 2);

            // Top identity header
            var picIcon = new PictureBox
            {
                Location = new Point(pad, pad),
                Size = new Size(48, 48),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (var ico = Icon.ExtractAssociatedIcon(exePath))
                {
                    if (ico != null) picIcon.Image = ico.ToBitmap();
                }
            }
            catch { }
            this.Controls.Add(picIcon);

            var lblTitle = new Label
            {
                Text = "Jump List Customizer",
                Font = DwmHelper.CreateUiFont(14f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                BackColor = Color.Transparent,
                Location = new Point(picIcon.Right + 14, pad),
                AutoSize = true
            };
            this.Controls.Add(lblTitle);

            var lblVersion = new Label
            {
                Text = "Version 1.0  \u2022  Open Source (MIT License)",
                Font = DwmHelper.CreateUiFont(9f, FontStyle.Bold),
                ForeColor = theme.Accent,
                BackColor = Color.Transparent,
                Location = new Point(picIcon.Right + 15, lblTitle.Bottom + 3),
                AutoSize = true
            };
            this.Controls.Add(lblVersion);

            var lblDesc = new Label
            {
                Text = "Customize Windows 11 Taskbar Jump List limits OS-wide and per pinned app, batch-remove individual items, and automatically maintain your preferences in the background.",
                Font = DwmHelper.CreateUiFont(9f),
                ForeColor = theme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(pad, picIcon.Bottom + 14),
                MaximumSize = new Size(cardW, 0),
                AutoSize = true
            };
            this.Controls.Add(lblDesc);

            // AI Disclosure Card
            var aiCard = new FluentCard
            {
                Location = new Point(pad, lblDesc.Bottom + 12),
                Size = new Size(cardW, 82),
                CardBackColor = theme.CardBg,
                BorderColor = theme.CardBorder,
                CornerRadius = 10
            };
            this.Controls.Add(aiCard);

            var lblAiHeader = new Label
            {
                Text = "Built with AI Assistance",
                Font = DwmHelper.CreateUiFont(9.5f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                BackColor = theme.CardBg,
                Location = new Point(14, 12),
                AutoSize = true
            };
            aiCard.Controls.Add(lblAiHeader);

            var lblAiBody = new Label
            {
                Text = "This application was coded with AI. It is released as free, open-source software under the MIT License so anyone can inspect, build, and improve it.",
                Font = DwmHelper.CreateUiFont(8.8f),
                ForeColor = theme.TextSecondary,
                BackColor = theme.CardBg,
                Location = new Point(14, lblAiHeader.Bottom + 4),
                Size = new Size(cardW - 28, 42)
            };
            aiCard.Controls.Add(lblAiBody);

            // Author & Contact Card
            var contactCard = new FluentCard
            {
                Location = new Point(pad, aiCard.Bottom + 12),
                Size = new Size(cardW, 96),
                CardBackColor = theme.CardBg,
                BorderColor = theme.CardBorder,
                CornerRadius = 10
            };
            this.Controls.Add(contactCard);

            var lblContactHeader = new Label
            {
                Text = "Author & Support Contact",
                UseMnemonic = false,
                Font = DwmHelper.CreateUiFont(9.5f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                BackColor = theme.CardBg,
                Location = new Point(14, 12),
                AutoSize = true
            };
            contactCard.Controls.Add(lblContactHeader);

            var lblAuthor = new Label
            {
                Text = "Creator:  James Savoie",
                Font = DwmHelper.CreateUiFont(9f),
                ForeColor = theme.TextSecondary,
                BackColor = theme.CardBg,
                Location = new Point(14, lblContactHeader.Bottom + 6),
                AutoSize = true
            };
            contactCard.Controls.Add(lblAuthor);

            var lblEmailPrefix = new Label
            {
                Text = "Contact:",
                Font = DwmHelper.CreateUiFont(9f),
                ForeColor = theme.TextSecondary,
                BackColor = theme.CardBg,
                Location = new Point(14, lblAuthor.Bottom + 4),
                AutoSize = true
            };
            contactCard.Controls.Add(lblEmailPrefix);

            var lnkEmail = new LinkLabel
            {
                Text = "james.savoie+support@gmail.com",
                Font = DwmHelper.CreateUiFont(9f, FontStyle.Bold),
                LinkColor = theme.Accent,
                ActiveLinkColor = theme.AccentHover,
                VisitedLinkColor = theme.Accent,
                BackColor = theme.CardBg,
                Location = new Point(lblEmailPrefix.Right + 6, lblEmailPrefix.Top),
                AutoSize = true,
                LinkBehavior = LinkBehavior.HoverUnderline
            };
            lnkEmail.LinkClicked += (s, e) =>
            {
                try { Process.Start("mailto:james.savoie+support@gmail.com?subject=Jump%20List%20Customizer%20v1.0"); }
                catch { }
            };
            contactCard.Controls.Add(lnkEmail);

            // Footer buttons
            int btnY = contactCard.Bottom + 18;
            var btnOpenData = new FluentButton
            {
                Text = "Open Settings Folder",
                Location = new Point(pad, btnY),
                Size = new Size(168, 36),
                ButtonStyle = FluentButtonStyle.Secondary,
                Theme = theme
            };
            btnOpenData.Click += (s, e) =>
            {
                try { Process.Start("explorer.exe", JumpListService.GetAppDataDir()); }
                catch { }
            };
            this.Controls.Add(btnOpenData);

            var btnClose = new FluentButton
            {
                Text = "Close",
                Location = new Point(this.ClientSize.Width - pad - 104, btnY),
                Size = new Size(104, 36),
                ButtonStyle = FluentButtonStyle.Primary,
                Theme = theme
            };
            btnClose.Click += (s, e) => this.Close();
            this.Controls.Add(btnClose);

            this.ClientSize = new Size(500, btnClose.Bottom + 20);
        }
    }
}
