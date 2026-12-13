using LiveSplit.Localization;
using LiveSplit.Options;
using LiveSplit.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace LiveSplit.View;

public partial class LayoutSettingsControl : UserControl
{
    private static string T(string source) => UiLocalizer.Translate(source, LanguageResolver.ResolveCurrentCultureLanguage());

    public LayoutSettingsControl()
    {
        InitializeComponent();
    }

    public Options.LayoutSettings Settings { get; set; }
    public new ILayout Layout { get; set; }

    private Image originalBackgroundImage { get; set; }
    private List<Image> originalBackgroundImages { get; set; }
    private Image originalSplitIcon { get; set; }
    private Image originalLastSubsplitIcon { get; set; }

    public string TimerFont => SettingsHelper.FormatFont(Settings.TimerFont);
    public string MainFont => SettingsHelper.FormatFont(Settings.TimesFont);
    public string SplitNamesFont => SettingsHelper.FormatFont(Settings.TextFont);

    public float Opacity { get => Settings.Opacity * 100f; set => Settings.Opacity = value / 100f; }
    public float ImageOpacity { get => Settings.ImageOpacity * 100f; set => Settings.ImageOpacity = value / 100f; }
    public float ImageBlur { get => Settings.ImageBlur * 100f; set => Settings.ImageBlur = value / 100f; }
    public int SlideshowTimingSeconds
    {
        get => Math.Min((int)nmcSlideshowTiming.Maximum, Math.Max(1, Settings.SlideshowTiming));
        set => Settings.SlideshowTiming = Math.Min((int)nmcSlideshowTiming.Maximum, Math.Max(1, value));
    }

    public LayoutSettingsControl(Options.LayoutSettings settings, ILayout layout)
    {
        InitializeComponent();
        Settings = settings;
        Layout = layout;
        chkBestSegments.DataBindings.Add("Checked", Settings, "ShowBestSegments", false, DataSourceUpdateMode.OnPropertyChanged);
        chkAlwaysOnTop.DataBindings.Add("Checked", Settings, "AlwaysOnTop", false, DataSourceUpdateMode.OnPropertyChanged);
        chkAntiAliasing.DataBindings.Add("Checked", Settings, "AntiAliasing", false, DataSourceUpdateMode.OnPropertyChanged);
        chkDropShadows.DataBindings.Add("Checked", Settings, "DropShadows", false, DataSourceUpdateMode.OnPropertyChanged);
        chkRainbow.DataBindings.Add("Checked", Settings, "UseRainbowColor", false, DataSourceUpdateMode.OnPropertyChanged);
        chkTransparentBackground.DataBindings.Add("Checked", Settings, "TransparentBackground", false, DataSourceUpdateMode.OnPropertyChanged);
        chkTransparentBlurBackground.DataBindings.Add("Checked", Settings, "TransparentBlurBackground", false, DataSourceUpdateMode.OnPropertyChanged);
        chkGrayscaleImage.DataBindings.Add("Checked", Settings, "GrayscaleImage", false, DataSourceUpdateMode.OnPropertyChanged);
        chkScaleImagesToFit.DataBindings.Add("Checked", Settings, "ScaleImagesToFit", false, DataSourceUpdateMode.OnPropertyChanged);
        chkRandomizeSlideshow.DataBindings.Add("Checked", Settings, "RandomizeSlideshow", false, DataSourceUpdateMode.OnPropertyChanged);
        chkShowLastSubsplitIcons.DataBindings.Add("Checked", Settings, "ShowLastSubsplitIcons", false, DataSourceUpdateMode.OnPropertyChanged);
        btnTextColor.DataBindings.Add("BackColor", Settings, "TextColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnBackground.DataBindings.Add("BackColor", Settings, "BackgroundColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnBackground2.DataBindings.Add("BackColor", Settings, "BackgroundColor2", false, DataSourceUpdateMode.OnPropertyChanged);
        btnThinSep.DataBindings.Add("BackColor", Settings, "ThinSeparatorsColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnSeparators.DataBindings.Add("BackColor", Settings, "SeparatorsColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnPB.DataBindings.Add("BackColor", Settings, "PersonalBestColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnGlod.DataBindings.Add("BackColor", Settings, "BestSegmentColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnAheadGaining.DataBindings.Add("BackColor", Settings, "AheadGainingTimeColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnAheadLosing.DataBindings.Add("BackColor", Settings, "AheadLosingTimeColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnBehindGaining.DataBindings.Add("BackColor", Settings, "BehindGainingTimeColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnBehindLosing.DataBindings.Add("BackColor", Settings, "BehindLosingTimeColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnNotRunning.DataBindings.Add("BackColor", Settings, "NotRunningColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnPausedColor.DataBindings.Add("BackColor", Settings, "PausedColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnTextOutlineColor.DataBindings.Add("BackColor", Settings, "TextOutlineColor", false, DataSourceUpdateMode.OnPropertyChanged);
        btnShadowsColor.DataBindings.Add("BackColor", Settings, "ShadowsColor", false, DataSourceUpdateMode.OnPropertyChanged);
        lblTimer.DataBindings.Add("Text", this, "TimerFont", false, DataSourceUpdateMode.OnPropertyChanged);
        lblText.DataBindings.Add("Text", this, "SplitNamesFont", false, DataSourceUpdateMode.OnPropertyChanged);
        lblTimes.DataBindings.Add("Text", this, "MainFont", false, DataSourceUpdateMode.OnPropertyChanged);
        trkOpacity.DataBindings.Add("Value", this, "Opacity", false, DataSourceUpdateMode.OnPropertyChanged);
        chkMousePassThroughWhileRunning.DataBindings.Add("Checked", Settings, "MousePassThroughWhileRunning", false, DataSourceUpdateMode.OnPropertyChanged);
        chkAllowResizing.DataBindings.Add("Checked", Settings, "AllowResizing", false, DataSourceUpdateMode.OnPropertyChanged);
        chkAllowMoving.DataBindings.Add("Checked", Settings, "AllowMoving", false, DataSourceUpdateMode.OnPropertyChanged);
        trkImageOpacity.DataBindings.Add("Value", this, "ImageOpacity", false, DataSourceUpdateMode.OnPropertyChanged);
        trkBlur.DataBindings.Add("Value", this, "ImageBlur", false, DataSourceUpdateMode.OnPropertyChanged);
        nmcSlideshowTiming.DataBindings.Add("Value", this, "SlideshowTimingSeconds", false, DataSourceUpdateMode.OnPropertyChanged);
        nmcImageXAxis.DataBindings.Add("Value", Settings, "ImageXAxis", false, DataSourceUpdateMode.OnPropertyChanged);
        nmcImageYAxis.DataBindings.Add("Value", Settings, "ImageYAxis", false, DataSourceUpdateMode.OnPropertyChanged);
        nmcImageZoomPan.Value = Settings.ImageZoomPan;
        nmcImageZoomPan.ValueChanged += (_, _) => Settings.ImageZoomPan = (int)nmcImageZoomPan.Value;

        cmbBackgroundType.SelectedItem = GetBackgroundTypeString(Settings.BackgroundType);
        originalBackgroundImage = Settings.BackgroundImage;
        originalBackgroundImages = Settings.BackgroundImages;
        originalSplitIcon = Settings.SplitIcon;
        originalLastSubsplitIcon = Settings.LastSubsplitIcon;

        chkTransparentBackground.CheckedChanged += chkTransparentBackground_CheckedChanged;
        chkTransparentBlurBackground.CheckedChanged += chkTransparentBlurBackground_CheckedChanged;
    }

    private string GetBackgroundTypeString(BackgroundType type)
    {
        return type switch
        {
            BackgroundType.HorizontalGradient => "Horizontal Gradient",
            BackgroundType.VerticalGradient => "Vertical Gradient",
            BackgroundType.Transparent => "Transparent",
            BackgroundType.Image => "Image",
            BackgroundType.Slideshow => "Slideshow",
            BackgroundType.SplitIcons => "Split Icons",
            _ => "Solid Color",
        };
    }

    private void cmbGradientType_SelectedIndexChanged(object sender, EventArgs e)
    {
        string selectedItem = cmbBackgroundType.SelectedItem.ToString();
        btnBackground.Visible = selectedItem is not "Solid Color" and not "Transparent" and not "Image" and not "Slideshow" and not "Split Icons";
        btnBackground2.Visible = selectedItem is not "Transparent" and not "Split Icons";
        btnBackground2.DataBindings.Clear();
        lblImageOpacity.Enabled = lblBlur.Enabled = trkImageOpacity.Enabled = trkBlur.Enabled = chkGrayscaleImage.Enabled = chkScaleImagesToFit.Enabled = lblImageXAxis.Enabled = nmcImageXAxis.Enabled = lblImageYAxis.Enabled = nmcImageYAxis.Enabled = lblImageZoomPan.Enabled = nmcImageZoomPan.Enabled = selectedItem is "Image" or "Slideshow" or "Split Icons";
        chkShowLastSubsplitIcons.Enabled = selectedItem == "Split Icons";
        lblSlideshowTiming.Enabled = nmcSlideshowTiming.Enabled = chkRandomizeSlideshow.Enabled = selectedItem == "Slideshow";
        UpdateTransparencyOptionsEnabled();
        if (selectedItem is "Image" or "Slideshow" or "Split Icons")
        {
            Image backgroundImage = selectedItem == "Image"
                ? Settings.BackgroundImage
                : selectedItem == "Slideshow" && Settings.BackgroundImages.Count > 0 ? Settings.BackgroundImages[0] : null;

            btnBackground2.BackgroundImage = backgroundImage;
            btnBackground2.BackColor = Color.Transparent;

            var backgroundText = selectedItem == "Image" ? "Image" : selectedItem == "Slideshow" ? "Image(s)" : "Split Icon";
            lblBackground.Text = T(backgroundText + ":");

            var grayscaleText = selectedItem == "Image" ? "Grayscale Image" : selectedItem == "Slideshow" ? "Grayscale Image(s)" : "Grayscale Split Icons";
            chkGrayscaleImage.Text = T(grayscaleText);
        }
        else
        {
            btnBackground2.BackgroundImage = null;
            btnBackground2.DataBindings.Add("BackColor", Settings, btnBackground.Visible ? "BackgroundColor2" : "BackgroundColor", false, DataSourceUpdateMode.OnPropertyChanged);
            lblBackground.Text = T((selectedItem == "Transparent" ? selectedItem : "Color") + ":");
        }

        Settings.BackgroundType = (BackgroundType)Enum.Parse(typeof(BackgroundType), selectedItem.Replace(" ", ""));
    }

    private void ColorButtonClick(object sender, EventArgs e)
    {
        SettingsHelper.ColorButtonClick((Button)sender, this);
    }

    private void BackgroundColorButtonMouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            if (cmbBackgroundType.SelectedItem.ToString() == "Image" && Settings.BackgroundImage != null)
            {
                var menu = new ContextMenu();
                menu.MenuItems.Add(new MenuItem(T("Clear Image"), (_, _) =>
                {
                    if (Settings.BackgroundImage != originalBackgroundImage)
                    {
                        Settings.BackgroundImage.Dispose();
                    }
                    Settings.BackgroundImage = ((Button)sender).BackgroundImage = null;
                }));
                menu.Show((Control)sender, new Point(e.X, e.Y));
                return;
            }

            if (cmbBackgroundType.SelectedItem.ToString() == "Slideshow" && Settings.BackgroundImages.Count > 0)
            {
                var menu = new ContextMenu();
                menu.MenuItems.Add(new MenuItem(T("Clear Image(s)"), (_, _) =>
                {
                    if (Settings.BackgroundImages != null && Settings.BackgroundImages != originalBackgroundImages)
                    {
                        foreach (var backgroundImage in Settings.BackgroundImages)
                        {
                            if (backgroundImage != null && backgroundImage != originalBackgroundImage)
                            {
                                backgroundImage.Dispose();
                            }
                        }
                    }
                    Settings.BackgroundImages.Clear();
                    ((Button)sender).BackgroundImage = null;
                }));
                menu.Show((Control)sender, new Point(e.X, e.Y));
                return;
            }
        }

        if (cmbBackgroundType.SelectedItem.ToString() == "Image")
        {
            var dialog = new OpenFileDialog
            {
                Filter = T("Image Files|*.BMP;*.JPG;*.GIF;*.JPEG;*.PNG|All files (*.*)|*.*"),
                Title = T("Set Background Image...")
            };
            DialogResult result = dialog.ShowDialog();
            if (result == DialogResult.OK)
            {
                try
                {
                    var image = Image.FromFile(dialog.FileName);
                    if (Settings.BackgroundImage != null && Settings.BackgroundImage != originalBackgroundImage)
                    {
                        Settings.BackgroundImage.Dispose();
                    }

                    Settings.BackgroundImage = ((Button)sender).BackgroundImage = image;
                }
                catch (Exception ex)
                {
                    Log.Error(ex);
                    MessageBox.Show(T("Could not load image!"), T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        else if (cmbBackgroundType.SelectedItem.ToString() == "Slideshow")
        {
            var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Filter = T("Image Files|*.BMP;*.JPG;*.GIF;*.JPEG;*.PNG|All files (*.*)|*.*"),
                Title = T("Set Background Image(s)...")
            };
            DialogResult result = dialog.ShowDialog();
            if (result == DialogResult.OK)
            {
                try
                {
                    if (Settings.BackgroundImages != null && Settings.BackgroundImages != originalBackgroundImages)
                    {
                        foreach (var backgroundImage in Settings.BackgroundImages)
                        {
                            if (backgroundImage != null
                                && (originalBackgroundImages == null || !originalBackgroundImages.Contains(backgroundImage)))
                            {
                                backgroundImage.Dispose();
                            }
                        }
                    }

                    Settings.BackgroundImages ??= [];
                    foreach (var fileName in dialog.FileNames)
                    {
                        var image = Image.FromFile(fileName);
                        Settings.BackgroundImages.Add(image);
                    }

                    ((Button)sender).BackgroundImage = Settings.BackgroundImages.Count > 0 ? Settings.BackgroundImages[0] : null;
                }
                catch (Exception ex)
                {
                    Log.Error(ex);
                    MessageBox.Show(T("Could not load image(s)!"), T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        else
        {
            SettingsHelper.ColorButtonClick((Button)sender, this);
        }
    }

    private void btnTimer_Click(object sender, EventArgs e)
    {
        // Scale down font in dialog so that size is closer to other font settings, and to allow more granular control over size
        var timerFont = new Font(Settings.TimerFont.FontFamily.Name, Settings.TimerFont.Size / 50f * 18f, Settings.TimerFont.Style, GraphicsUnit.Pixel);
        CustomFontDialog.FontDialog dialog = SettingsHelper.GetFontDialog(timerFont, 7, 20);
        dialog.FontChanged += (s, ev) => updateTimerFont(((CustomFontDialog.FontChangedEventArgs)ev).NewFont);
        dialog.ShowDialog(this);
        lblTimer.Text = TimerFont;
    }

    private void updateTimerFont(Font timerFont)
    {
        // Scale font back up to the size the Timer component expects
        Settings.TimerFont = new Font(timerFont.FontFamily.Name, timerFont.Size / 18f * 50f, timerFont.Style, GraphicsUnit.Pixel);
    }

    private void btnTimes_Click(object sender, EventArgs e)
    {
        CustomFontDialog.FontDialog dialog = SettingsHelper.GetFontDialog(Settings.TimesFont, 11, 26);
        dialog.FontChanged += (s, ev) => Settings.TimesFont = ((CustomFontDialog.FontChangedEventArgs)ev).NewFont;
        dialog.ShowDialog(this);
        lblTimes.Text = MainFont;
    }

    private void btnTextFont_Click(object sender, EventArgs e)
    {
        CustomFontDialog.FontDialog dialog = SettingsHelper.GetFontDialog(Settings.TextFont, 11, 26);
        dialog.FontChanged += (s, ev) => Settings.TextFont = ((CustomFontDialog.FontChangedEventArgs)ev).NewFont;
        dialog.ShowDialog(this);
        lblText.Text = SplitNamesFont;
    }

    private void chkRainbow_CheckedChanged(object sender, EventArgs e)
    {
        label9.Enabled = btnGlod.Enabled = !chkRainbow.Checked;
    }

    private void chkAntiAliasing_CheckedChanged(object sender, EventArgs e)
    {
        lblOutlines.Enabled = btnTextOutlineColor.Enabled = chkAntiAliasing.Checked;
    }

    private void LayoutSettingsControl_Load(object sender, EventArgs e)
    {
        chkRainbow_CheckedChanged(null, null);
        chkAntiAliasing_CheckedChanged(null, null);
        chkTransparentBackground_CheckedChanged(null, null);
        chkTransparentBlurBackground_CheckedChanged(null, null);
    }

    private void chkTransparentBackground_CheckedChanged(object sender, EventArgs e)
    {
        UpdateTransparencyOptionsEnabled();
    }

    private void chkTransparentBlurBackground_CheckedChanged(object sender, EventArgs e)
    {
        UpdateTransparencyOptionsEnabled();
    }

    private void UpdateTransparencyOptionsEnabled()
    {
        bool supportsTransparency = cmbBackgroundType.SelectedItem is "Horizontal Gradient" or "Vertical Gradient" or "Transparent" or "Image" or "Slideshow" or "Split Icons";
        chkTransparentBackground.Enabled = supportsTransparency && !chkTransparentBlurBackground.Checked;
        chkTransparentBlurBackground.Enabled = supportsTransparency && !chkTransparentBackground.Checked;
    }

    private void trkImageOpacity_ValueChanged(object sender, EventArgs e)
    {
        lblImageOpacity.Text = $"{T("Image Opacity: ")} {trkImageOpacity.Value}";
    }

    private void trkBlur_ValueChanged(object sender, EventArgs e)
    {
        lblBlur.Text = $"{T("Image Blur: ")} {trkBlur.Value}";
    }
}
