using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageSetupUI
    {

        public new bool IsLoaded = false;

        public readonly string[] ThemeColors = new[] { "天空蓝", "龙猫蓝", "死机蓝" };

        public PageSetupUI()
        {
            this.InitializeComponent();
            // 还是石山控件，不支持 ItemsSource Binding，虽然龙猫确实就没考虑 MVVM
            // 或者说，支持了一半（内容用了原生的 ComboBoxItem 而不是自定义的 MyComboBoxItem）
            foreach (var color in ThemeColors)
            {
                this.ComboLightColor.Items.Add(new PCL.MyComboBoxItem() { Content = color });
                this.ComboDarkColor.Items.Add(new PCL.MyComboBoxItem() { Content = color });
            }

            this.Loaded += PageSetupUI_Loaded;
            this.Loaded += (_, __) => HiddenRefresh();
        }

        private void PageSetupUI_Loaded(object sender, RoutedEventArgs e)
        {

            // 重复加载部分
            this.PanBack.ScrollToHome();
            PCL.ModSecret.ThemeCheckAll(true);

            if (PCL.ModSecret.ThemeDontClick != 0)
            {
                string NewText;
                switch (PCL.ModSecret.ThemeDontClick)
                {
                    case 1:
                        {
                            NewText = "眼瞎白";
                            break;
                        }
                    case 2:
                        {
                            NewText = "真·滑稽彩";
                            break;
                        }

                    default:
                        {
                            NewText = "？？？";
                            break;
                        }
                }
                foreach (var Control in this.PanLauncherTheme.Children)
                {
                    if (Control is PCL.MyRadioBox && ((PCL.MyRadioBox)Control).IsEnabled)
                    {
                        ((PCL.MyRadioBox)Control).Text = NewText;
                    }
                }
            }

            /* TODO ERROR: Skipped IfDirectiveTrivia
            #If DEBUG Then
            */
            if (PCL.ModSecret.EnableCustomTheme)
            {
                this.LabLauncherDelta.Visibility = Visibility.Visible;
                this.SliderLauncherDelta.Visibility = Visibility.Visible;
                this.LabLauncherLight.Visibility = Visibility.Visible;
                this.SliderLauncherLight.Visibility = Visibility.Visible;
            }
            /* TODO ERROR: Skipped EndIfDirectiveTrivia
            #End If
            */
            PCL.ModAnimation.AniControlEnabled += 1;
            Reload(); // #4826，在每次进入页面时都刷新一下
            PCL.ModAnimation.AniControlEnabled -= 1;

            // 非重复加载部分
            if (IsLoaded)
                return;
            IsLoaded = true;

            SliderLoad();

            this.PanLauncherHide.Visibility = Visibility.Visible;

            // 设置解锁

            if (!this.RadioLauncherTheme8.IsEnabled)
                this.LabLauncherTheme8Copy.ToolTip = "社区版不包含主题功能，请使用官方快照版";
            this.RadioLauncherTheme8.ToolTip = "社区版不包含主题功能，请使用官方快照版";
            if (!this.RadioLauncherTheme9.IsEnabled)
                this.LabLauncherTheme9Copy.ToolTip = "社区版不包含主题功能，请使用官方快照版";
            this.RadioLauncherTheme9.ToolTip = "社区版不包含主题功能，请使用官方快照版";
            // 极客蓝的处理在 ThemeCheck 中

        }
        public void Reload()
        {
            try
            {
                // 启动器
                this.SliderLauncherOpacity.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiLauncherTransparent"));
                this.SliderLauncherHue.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiLauncherHue"));
                this.SliderLauncherSat.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiLauncherSat"));
                this.SliderLauncherDelta.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiLauncherDelta"));
                this.SliderLauncherLight.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiLauncherLight"));
                // If Setup.Get("UiLauncherTheme") <= 14 Then CType(FindName("RadioLauncherTheme" & Setup.Get("UiLauncherTheme")), MyRadioBox).Checked = True
                this.CheckLauncherLogo.Checked = (bool?)PCL.ModBase.Setup.Get("UiLauncherLogo");
                this.ComboDarkMode.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiDarkMode"));
                this.ComboDarkColor.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiDarkColor"));
                this.ComboLightColor.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiLightColor"));

                // 字体设置
                this.ComboUiFont.SelectedFontTag = Conversions.ToString(PCL.ModBase.Setup.Get("UiFont"));
                this.ComboUiMotdFont.SelectedFontTag = Conversions.ToString(PCL.ModBase.Setup.Get("UiMotdFont"));

                this.CheckBlur.Checked = (bool?)PCL.ModBase.Setup.Get("UiBlur");
                this.SliderBlurValue.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiBlurValue"));
                this.SliderBlurSamplingRate.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiBlurSamplingRate"));
                this.ComboBlurType.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiBlurType"));
                this.PanBlurValue.Visibility = this.CheckBlur.Checked == true ? Visibility.Visible : Visibility.Collapsed;
                this.CheckLockWindowSize.Checked = (bool?)PCL.ModBase.Setup.Get("UiLockWindowSize");

                // 背景图片
                this.SliderBackgroundOpacity.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiBackgroundOpacity"));
                this.SliderBackgroundBlur.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiBackgroundBlur"));
                this.ComboBackgroundSuit.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiBackgroundSuit"));
                this.CheckBackgroundColorful.Checked = (bool?)PCL.ModBase.Setup.Get("UiBackgroundColorful");
                var autoPauseVideo = PCL.ModBase.Setup.Get("UiAutoPauseVideo");
                this.CheckAutoPauseVideo.Checked = (bool?)autoPauseVideo;
                if (PCL.ModVideoBack.IsGaming == true)
                {
                    if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(autoPauseVideo, true, false)))
                    {
                        this.BtnBackgroundRefresh.IsEnabled = false;
                    }
                }
                BackgroundRefresh(false, false);

                // 标题栏
                ((PCL.MyRadioBox)this.FindName(Conversions.ToString(Operators.ConcatenateObject("RadioLogoType", PCL.ModBase.Setup.Get("UiLogoType"))))).Checked = true;
                this.CheckLogoLeft.Visibility = this.RadioLogoType0.Checked ? Visibility.Visible : Visibility.Collapsed;
                this.PanLogoText.Visibility = this.RadioLogoType2.Checked ? Visibility.Visible : Visibility.Collapsed;
                this.PanLogoChange.Visibility = this.RadioLogoType3.Checked ? Visibility.Visible : Visibility.Collapsed;
                this.TextLogoText.Text = Conversions.ToString(PCL.ModBase.Setup.Get("UiLogoText"));
                this.CheckLogoLeft.Checked = (bool?)PCL.ModBase.Setup.Get("UiLogoLeft");

                // 背景音乐
                this.CheckMusicRandom.Checked = (bool?)PCL.ModBase.Setup.Get("UiMusicRandom");
                this.CheckMusicAuto.Checked = (bool?)PCL.ModBase.Setup.Get("UiMusicAuto");
                this.CheckMusicStop.Checked = (bool?)PCL.ModBase.Setup.Get("UiMusicStop");
                this.CheckMusicStart.Checked = (bool?)PCL.ModBase.Setup.Get("UiMusicStart");
                this.CheckMusicSMTC.Checked = (bool?)PCL.ModBase.Setup.Get("UiMusicSMTC");
                this.SliderMusicVolume.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiMusicVolume"));
                MusicRefreshUI();

                // 主页
                try
                {
                    this.ComboCustomPreset.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiCustomPreset"));
                }
                catch
                {
                    PCL.ModBase.Setup.Reset("UiCustomPreset");
                } ((PCL.MyRadioBox)this.FindName(Conversions.ToString(Operators.ConcatenateObject("RadioCustomType", PCL.ModBase.Setup.Load("UiCustomType", forceReload: true))))).Checked = true;
                this.TextCustomNet.Text = Conversions.ToString(PCL.ModBase.Setup.Get("UiCustomNet"));

                // 功能隐藏
                this.CheckHiddenPageDownload.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenPageDownload");
                this.CheckHiddenPageLink.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenPageLink");
                this.CheckHiddenPageSetup.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenPageSetup");
                this.CheckHiddenPageOther.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenPageOther");
                this.CheckHiddenFunctionSelect.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenFunctionSelect");
                this.CheckHiddenFunctionModUpdate.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenFunctionModUpdate");
                this.CheckHiddenFunctionHidden.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenFunctionHidden");
                this.CheckHiddenSetupLaunch.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenSetupLaunch");
                this.CheckHiddenSetupUI.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenSetupUi");
                this.CheckHiddenSetupSystem.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenSetupSystem");
                this.CheckHiddenOtherAbout.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenOtherAbout");
                this.CheckHiddenOtherFeedback.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenOtherFeedback");
                this.CheckHiddenOtherVote.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenOtherVote");
                this.CheckHiddenOtherHelp.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenOtherHelp");
                this.CheckHiddenOtherTest.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenOtherTest");
                this.CheckHiddenVersionEdit.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionEdit");
                this.CheckHiddenVersionExport.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionExport");
                this.CheckHiddenVersionSave.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionSave");
                this.CheckHiddenVersionScreenshot.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionScreenshot");
                this.CheckHiddenVersionMod.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionMod");
                this.CheckHiddenVersionResourcePack.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionResourcePack");
                this.CheckHiddenVersionShader.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionShader");
                this.CheckHiddenVersionSchematic.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionSchematic");
                this.CheckHiddenVersionServer.Checked = (bool?)PCL.ModBase.Setup.Get("UiHiddenVersionServer");
            }

            catch (NullReferenceException ex)
            {
                PCL.ModBase.Log(ex, "个性化设置项存在异常，已被自动重置", PCL.ModBase.LogLevel.Msgbox);
                Reset();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "重载个性化设置时出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 初始化
        public void Reset()
        {
            try
            {
                PCL.ModBase.Setup.Reset("UiLauncherTransparent");
                PCL.ModBase.Setup.Reset("UiLauncherTheme");
                PCL.ModBase.Setup.Reset("UiLauncherLogo");
                PCL.ModBase.Setup.Reset("UiLauncherHue");
                PCL.ModBase.Setup.Reset("UiLauncherSat");
                PCL.ModBase.Setup.Reset("UiLauncherDelta");
                PCL.ModBase.Setup.Reset("UiLauncherLight");
                PCL.ModBase.Setup.Reset("UiLockWindowSize");
                PCL.ModBase.Setup.Reset("UiBlur");
                PCL.ModBase.Setup.Reset("UiBlurValue");
                PCL.ModBase.Setup.Reset("UiBlurSamplingRate");
                PCL.ModBase.Setup.Reset("UiBlurType");
                PCL.ModBase.Setup.Reset("UiBackgroundColorful");
                PCL.ModBase.Setup.Reset("UiBackgroundOpacity");
                PCL.ModBase.Setup.Reset("UiBackgroundBlur");
                PCL.ModBase.Setup.Reset("UiBackgroundSuit");
                PCL.ModBase.Setup.Reset("UiDarkMode");
                PCL.ModBase.Setup.Reset("UiFont");
                PCL.ModBase.Setup.Reset("UiLogoType");
                PCL.ModBase.Setup.Reset("UiLogoText");
                PCL.ModBase.Setup.Reset("UiLogoLeft");
                PCL.ModBase.Setup.Reset("UiMusicVolume");
                PCL.ModBase.Setup.Reset("UiMusicStop");
                PCL.ModBase.Setup.Reset("UiMusicStart");
                PCL.ModBase.Setup.Reset("UiMusicRandom");
                PCL.ModBase.Setup.Reset("UiMusicSMTC");
                PCL.ModBase.Setup.Reset("UiMusicAuto");
                PCL.ModBase.Setup.Reset("UiCustomType");
                PCL.ModBase.Setup.Reset("UiCustomPreset");
                PCL.ModBase.Setup.Reset("UiCustomNet");
                PCL.ModBase.Setup.Reset("UiHiddenPageDownload");
                PCL.ModBase.Setup.Reset("UiHiddenPageLink");
                PCL.ModBase.Setup.Reset("UiHiddenPageSetup");
                PCL.ModBase.Setup.Reset("UiHiddenPageOther");
                PCL.ModBase.Setup.Reset("UiHiddenFunctionSelect");
                PCL.ModBase.Setup.Reset("UiHiddenFunctionModUpdate");
                PCL.ModBase.Setup.Reset("UiHiddenFunctionHidden");
                PCL.ModBase.Setup.Reset("UiHiddenSetupLaunch");
                PCL.ModBase.Setup.Reset("UiHiddenSetupUi");
                PCL.ModBase.Setup.Reset("UiHiddenSetupSystem");
                PCL.ModBase.Setup.Reset("UiHiddenOtherAbout");
                PCL.ModBase.Setup.Reset("UiHiddenOtherFeedback");
                PCL.ModBase.Setup.Reset("UiHiddenOtherVote");
                PCL.ModBase.Setup.Reset("UiHiddenOtherHelp");
                PCL.ModBase.Setup.Reset("UiHiddenOtherTest");
                PCL.ModBase.Setup.Reset("UiHiddenVersionEdit");
                PCL.ModBase.Setup.Reset("UiHiddenVersionExport");
                PCL.ModBase.Setup.Reset("UiHiddenVersionSave");
                PCL.ModBase.Setup.Reset("UiHiddenVersionScreenshot");
                PCL.ModBase.Setup.Reset("UiHiddenVersionMod");
                PCL.ModBase.Setup.Reset("UiHiddenVersionResourcePack");
                PCL.ModBase.Setup.Reset("UiHiddenVersionShader");
                PCL.ModBase.Setup.Reset("UiHiddenVersionSchematic");
                PCL.ModBase.Setup.Reset("UiHiddenVersionServer");
                PCL.ModBase.Setup.Reset("UiAutoPauseVideo");

                PCL.ModBase.Log("[Setup] 已初始化个性化设置！");
                PCL.ModMain.Hint("已初始化个性化设置", PCL.ModMain.HintType.Finish, false);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "初始化个性化设置失败", PCL.ModBase.LogLevel.Msgbox);
            }

            Reload();
        }

        // 将控件改变路由到设置改变
        private static void SliderChange(PCL.MySlider sender, object e) // , SliderLauncherHue.Change, SliderLauncherLight.Change, SliderLauncherSat.Change, SliderLauncherDelta.Change
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Value);
        }
        private static void ComboChange(PCL.MyComboBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex);
        }
        private static void CheckBoxChange(PCL.MyCheckBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Checked);
        }
        private static void TextBoxChange(PCL.MyTextBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Text);
        }
        private static void RadioBoxChange(PCL.MyRadioBox sender, object e)
        {
            string[] gotCfg = sender.Tag.ToString().Split("/");
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(gotCfg[0], int.Parse(gotCfg[1]));
        }

        private void ComboFontChange(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
            {
                PCL.ModBase.Setup.Set("UiFont", this.ComboUiFont.SelectedFontTag);
            }
        }

        private void ComboMotdFontChange(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
            {
                PCL.ModBase.Setup.Set("UiMotdFont", this.ComboUiMotdFont.SelectedFontTag);
            }
        }

        // 背景图片
        private void BtnUIBgOpen_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenExplorer(PCL.ModBase.ExePath + @"PCL\Pictures\");
        }
        private void BtnBackgroundRefresh_Click(object sender, EventArgs e)
        {
            BackgroundRefresh(true, true);
        }
        public void BackgroundRefreshUI(bool Show, int Count)
        {
            if (this.PanBackgroundOpacity == null)
                return;
            if (Show)
            {
                this.PanBackgroundOpacity.Visibility = Visibility.Visible;
                this.PanBackgroundBlur.Visibility = Visibility.Visible;
                this.PanBackgroundSuit.Visibility = Visibility.Visible;
                this.BtnBackgroundClear.Visibility = Visibility.Visible;
                this.CheckAutoPauseVideo.Visibility = Visibility.Visible;
                this.CardBackground.Title = "背景图片/视频（" + Count + " 张）";
            }
            else
            {
                this.PanBackgroundOpacity.Visibility = Visibility.Collapsed;
                this.PanBackgroundBlur.Visibility = Visibility.Collapsed;
                this.PanBackgroundSuit.Visibility = Visibility.Collapsed;
                this.BtnBackgroundClear.Visibility = Visibility.Collapsed;
                this.CheckAutoPauseVideo.Visibility = Visibility.Collapsed;
                this.CardBackground.Title = "背景图片/视频";
            }
            this.CardBackground.TriggerForceResize();
        }
        private void BtnBackgroundClear_Click(object sender, EventArgs e)
        {
            if (PCL.ModMain.MyMsgBox("即将删除背景内容文件夹中的所有文件。" + Constants.vbCrLf + "此操作不可撤销，是否确定？", "警告", Button2: "取消", IsWarn: true) == 1)
            {
                PCL.ModBase.DeleteDirectory(PCL.ModBase.ExePath + @"PCL\Pictures");
                BackgroundRefresh(false, true);
                PCL.ModMain.Hint("背景内容已清空！", PCL.ModMain.HintType.Finish);
            }
        }
        /// <summary>
    /// 刷新背景图片及设置页 UI。
    /// </summary>
    /// <param name="IsHint">是否显示刷新提示。</param>
    /// <param name="Refresh">是否刷新图片显示。</param>
        public static void BackgroundRefresh(bool IsHint, bool Refresh)
        {
            try
            {

                // 获取可用的图片文件
                Directory.CreateDirectory(PCL.ModBase.ExePath + @"PCL\Pictures\");
                var Pic = PCL.ModBase.EnumerateFiles(PCL.ModBase.ExePath + @"PCL\Pictures\").Where(@file => !(@file.Extension.Equals(".ini", StringComparison.OrdinalIgnoreCase) || @file.Extension.Equals(".db", StringComparison.OrdinalIgnoreCase))).Select(@file => @file.FullName).ToList();

                // 视频加载异常处理

                Action<object, ExceptionRoutedEventArgs> videoHandler = (sender, e) =>
{
    var videoEx = e.ErrorException;
    string videoAddress = PCL.ModMain.FrmMain.VideoBack.Source.ToString();
    if (PCL.ModMain.FrmMain.VideoBack.Source is not null)
    {
        PCL.ModVideoBack.VideoStop();

        if (videoEx.Message.Contains("0xC00D109B"))
        {
            PCL.ModBase.Log("刷新背景内容失败，该视频文件可能并非 H.264（AVC） 格式。" + Constants.vbCrLf + "你可以尝试使用视频转码工具打开视频文件并设定目标格式为 H.264（AVC） ，然后转码该视频。" + Constants.vbCrLf + "文件：" + videoAddress, PCL.ModBase.LogLevel.Msgbox);
        }
        else
        {
            PCL.ModBase.Log(videoEx, "刷新背景内容失败（" + videoAddress + "）", PCL.ModBase.LogLevel.Msgbox);
        }
    }
};
                PCL.ModMain.FrmMain.VideoBack.MediaFailed -= videoHandler;
                PCL.ModVideoBack.GamingStateChanged -= PCL.ModVideoBack.OnGamingStateChanged;
                PCL.ModVideoBack.ForcePlayChanged -= PCL.ModVideoBack.OnForcePlayChanged;
                PCL.ModVideoBack.GamingStateChanged += PCL.ModVideoBack.OnGamingStateChanged;
                PCL.ModVideoBack.ForcePlayChanged += PCL.ModVideoBack.OnForcePlayChanged;
                if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(PCL.ModBase.Setup.Get("UiAutoPauseVideo"), false, false)))
                    PCL.ModVideoBack.ForcePlay = true;
                // 加载
                if (Pic.Count == 0)
                {
                    if (Refresh)
                    {
                        if (PCL.ModMain.FrmMain.ImgBack.Visibility == Visibility.Collapsed)
                        {
                            if (IsHint)
                                PCL.ModMain.Hint("未检测到可用背景内容！", PCL.ModMain.HintType.Critical);
                        }
                        else
                        {
                            PCL.ModMain.FrmMain.ImgBack.Visibility = Visibility.Collapsed;
                            if (IsHint)
                                PCL.ModMain.Hint("背景内容已清除！", PCL.ModMain.HintType.Finish);
                        }
                    }
                    if (!(PCL.ModMain.FrmSetupUI == null))
                        PCL.ModMain.FrmSetupUI.BackgroundRefreshUI(false, 0);
                }
                else
                {
                    if (Refresh)
                    {
                        string Address = RandomUtils.PickRandom(Pic);
                        try
                        {
                            PCL.ModMain.FrmMain.ImgBack.Background = (object)null;
                            PCL.ModVideoBack.VideoStop();
                            PCL.ModBase.Log("[UI] 加载背景内容：" + Address);
                            PCL.ModMain.FrmMain.ImgBack.Background = new PCL.MyBitmap(Address);
                            PCL.ModBase.Setup.Load("UiBackgroundSuit", true);
                            PCL.ModMain.FrmMain.ImgBack.Visibility = Visibility.Visible;
                            if (IsHint)
                                PCL.ModMain.Hint("背景内容已刷新：" + PCL.ModBase.GetFileNameFromPath(Address), PCL.ModMain.HintType.Finish, false);
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                PCL.ModMain.FrmMain.VideoBack.MediaFailed += videoHandler;
                                PCL.ModBase.Log(ex, "[UI] 加载背景图片失败" + Address);
                                PCL.ModMain.Hint("图片加载失败，尝试将文件作为视频播放：" + Address);
                                PCL.ModMain.FrmMain.ImgBack.Visibility = Visibility.Visible;
                                PCL.ModMain.FrmMain.VideoBack.Source = new Uri(Address, UriKind.Absolute);
                                PCL.ModVideoBack.VideoPlay();
                                if (IsHint)
                                    PCL.ModMain.Hint("背景内容已刷新：" + PCL.ModBase.GetFileNameFromPath(Address), PCL.ModMain.HintType.Finish, false);
                            }
                            catch (Exception playEx)
                            {
                                PCL.ModBase.Log(playEx, "播放背景内容时出现未知错误：");
                            }
                        }
                    }
                    if (!(PCL.ModMain.FrmSetupUI == null))
                        PCL.ModMain.FrmSetupUI.BackgroundRefreshUI(true, Pic.Count);
                }
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新背景内容时出现未知错误", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 顶部栏
        private void BtnLogoChange_Click(object sender, EventArgs e)
        {
            string FileName = SystemDialogs.SelectFile("常用图片文件(*.png;*.jpg;*.gif;*.webp)|*.png;*.jpg;*.gif;*.webp", "选择图片");
            if (string.IsNullOrEmpty(FileName))
                return;
            try
            {
                // 拷贝文件
                File.Delete(PCL.ModBase.ExePath + @"PCL\Logo.png");
                PCL.ModBase.CopyFile(FileName, PCL.ModBase.ExePath + @"PCL\Logo.png");
                // 设置当前显示
                PCL.ModMain.FrmMain.ImageTitleLogo.Source = (object)null; // 防止因为 Source 属性前后的值相同而不更新 (#5628)
                PCL.ModMain.FrmMain.ImageTitleLogo.Source = PCL.ModBase.ExePath + @"PCL\Logo.png";
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("参数无效"))
                {
                    PCL.ModBase.Log("改变标题栏图片失败，该图片文件可能并非标准格式。" + Constants.vbCrLf + "你可以尝试使用画图打开该文件并重新保存，这会让图片变为标准格式。", PCL.ModBase.LogLevel.Msgbox);
                }
                else
                {
                    PCL.ModBase.Log(ex, "设置标题栏图片失败", PCL.ModBase.LogLevel.Msgbox);
                }
                PCL.ModMain.FrmMain.ImageTitleLogo.Source = (object)null;
            }
        }
        private void RadioLogoType3_Check(object sender, PCL.ModBase.RouteEventArgs e)
        {
            if (!(PCL.ModAnimation.AniControlEnabled == 0 && e.RaiseByMouse))
                return;
            Refresh:
            ;

            // 已有图片则不再选择
            if (File.Exists(PCL.ModBase.ExePath + @"PCL\Logo.png"))
            {
                try
                {
                    PCL.ModMain.FrmMain.ImageTitleLogo.Source = (object)null; // 防止因为 Source 属性前后的值相同而不更新 (#5628)
                    PCL.ModMain.FrmMain.ImageTitleLogo.Source = PCL.ModBase.ExePath + @"PCL\Logo.png";
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("参数无效"))
                    {
                        PCL.ModBase.Log("调整标题栏图片失败，该图片文件可能并非标准格式。" + Constants.vbCrLf + "你可以尝试使用画图打开该文件并重新保存，这会让图片变为标准格式。", PCL.ModBase.LogLevel.Msgbox);
                    }
                    else
                    {
                        PCL.ModBase.Log(ex, "调整标题栏图片失败", PCL.ModBase.LogLevel.Msgbox);
                    }
                    PCL.ModMain.FrmMain.ImageTitleLogo.Source = (object)null;
                    e.Handled = true;
                    try
                    {
                        File.Delete(PCL.ModBase.ExePath + @"PCL\Logo.png");
                    }
                    catch (Exception exx)
                    {
                        PCL.ModBase.Log(exx, "清理错误的标题栏图片失败", PCL.ModBase.LogLevel.Msgbox);
                    }
                }
                return;
            }
            // 没有图片则要求选择
            string FileName = SystemDialogs.SelectFile("常用图片文件(*.png;*.jpg;*.gif;*.webp)|*.png;*.jpg;*.gif;*.webp", "选择图片");
            if (string.IsNullOrEmpty(FileName))
            {
                PCL.ModMain.FrmMain.ImageTitleLogo.Source = (object)null;
                e.Handled = true;
            }
            else
            {
                try
                {
                    // 拷贝文件
                    File.Delete(PCL.ModBase.ExePath + @"PCL\Logo.png");
                    PCL.ModBase.CopyFile(FileName, PCL.ModBase.ExePath + @"PCL\Logo.png");
                    goto Refresh;
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "复制标题栏图片失败", PCL.ModBase.LogLevel.Msgbox);
                }
            }
        }
        private void BtnLogoDelete_Click(object sender, EventArgs e)
        {
            try
            {
                File.Delete(PCL.ModBase.ExePath + @"PCL\Logo.png");
                this.RadioLogoType1.SetChecked(true, true);
                PCL.ModMain.Hint("标题栏图片已清空！", PCL.ModMain.HintType.Finish);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "清空标题栏图片失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        // 背景音乐
        private void BtnMusicOpen_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenExplorer(PCL.ModBase.ExePath + @"PCL\Musics\");
        }
        private void BtnMusicRefresh_Click(object sender, EventArgs e)
        {
            PCL.ModMusic.MusicRefreshPlay(true);
        }
        public void MusicRefreshUI()
        {
            if (this.PanBackgroundOpacity is null)
                return;
            if (PCL.ModMusic.MusicAllList.Any())
            {
                this.PanMusicVolume.Visibility = Visibility.Visible;
                this.PanMusicDetail.Visibility = Visibility.Visible;
                this.BtnMusicClear.Visibility = Visibility.Visible;
                this.CardMusic.Title = "背景音乐（" + PCL.ModBase.EnumerateFiles(PCL.ModBase.ExePath + @"PCL\Musics\").Count() + " 首）";
            }
            else
            {
                this.PanMusicVolume.Visibility = Visibility.Collapsed;
                this.PanMusicDetail.Visibility = Visibility.Collapsed;
                this.BtnMusicClear.Visibility = Visibility.Collapsed;
                this.CardMusic.Title = "背景音乐";
            }
            this.CardMusic.TriggerForceResize();
        }
        private void BtnMusicClear_Click(object sender, EventArgs e)
        {
            if (PCL.ModMain.MyMsgBox("即将删除背景音乐文件夹中的所有文件。" + Constants.vbCrLf + "此操作不可撤销，是否确定？", "警告", Button2: "取消", IsWarn: true) == 1)
            {
                PCL.ModBase.RunInThread(() =>
        {
            PCL.ModMain.Hint("正在删除背景音乐……");
            // 停止播放音乐
            PCL.ModMusic.MusicNAudio = (object)null;
            PCL.ModMusic.MusicWaitingList = new List<string>();
            PCL.ModMusic.MusicAllList = new List<string>();
            Thread.Sleep(200);
            // 删除文件
            try
            {
                PCL.ModBase.DeleteDirectory(PCL.ModBase.ExePath + @"PCL\Musics");
                // DisableSMTCSupport()
                PCL.ModMain.Hint("背景音乐已删除！", PCL.ModMain.HintType.Finish);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "删除背景音乐失败", PCL.ModBase.LogLevel.Msgbox);
            }
            try
            {
                Directory.CreateDirectory(PCL.ModBase.ExePath + @"PCL\Musics");
                PCL.ModBase.RunInUi(() => PCL.ModMusic.MusicRefreshPlay(false));
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "重建背景音乐文件夹失败", PCL.ModBase.LogLevel.Msgbox);
            }
        });
            }
        }
        private void CheckMusicStart_Change()
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (this.CheckMusicStart.Checked == true)
                this.CheckMusicStop.Checked = false;
        }
        private void CheckMusicStop_Change()
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (this.CheckMusicStop.Checked == true)
                this.CheckMusicStart.Checked = false;
        }

        // 主页
        private void BtnCustomFile_Click(object sender, EventArgs e)
        {
            try
            {
                if (File.Exists(PCL.ModBase.ExePath + @"PCL\Custom.xaml"))
                {
                    if (PCL.ModMain.MyMsgBox("当前已存在布局文件，继续生成教学文件将会覆盖现有布局文件！", "覆盖确认", "继续", "取消", IsWarn: true) == 2)
                        return;
                }
                PCL.ModBase.WriteFile(PCL.ModBase.ExePath + @"PCL\Custom.xaml", PCL.ModBase.GetResourceStream("Resources/Custom.xml"));
                PCL.ModMain.Hint("教学文件已生成！", PCL.ModMain.HintType.Finish);
                PCL.ModBase.OpenExplorer(PCL.ModBase.ExePath + @"PCL\Custom.xaml");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "生成教学文件失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        private void BtnCustomRefresh_Click()
        {
            PCL.ModMain.FrmLaunchRight.ForceRefresh();
            PCL.ModMain.Hint("已刷新主页！", PCL.ModMain.HintType.Finish);
        }
        private void BtnCustomTutorial_Click(object sender, EventArgs e)
        {
            PCL.ModMain.MyMsgBox("1. 点击 生成教学文件 按钮，这会在 PCL 文件夹下生成 Custom.xaml 布局文件。" + Constants.vbCrLf + "2. 使用记事本等工具打开这个文件并进行修改，修改完记得保存。" + Constants.vbCrLf + "3. 点击 刷新主页 按钮，查看主页现在长啥样了。" + Constants.vbCrLf + Constants.vbCrLf + "你可以在生成教学文件后直接刷新主页，对照着进行修改，更有助于理解。" + Constants.vbCrLf + "直接将主页文件拖进 PCL 窗口也可以快捷加载。", "主页自定义教程");
        }

        // 主题
        private void ThemeColor_Change(PCL.MyComboBox sender, EventArgs e)
        {
            PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex);
            PCL.ModSecret.ThemeRefresh();
        }
        private void LabLauncherTheme5Unlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            this.RadioLauncherTheme5Gray.Opacity -= 0.23d;
            this.RadioLauncherTheme5.Opacity += 0.23d;
            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.RadioLauncherTheme5Gray, 1d, (int)Math.Round(1000d * PCL.ModAnimation.AniSpeed)), PCL.ModAnimation.AaOpacity(this.RadioLauncherTheme5, (double)-1, (int)Math.Round(1000d * PCL.ModAnimation.AniSpeed)) }, "ThemeUnlock");
            if (this.RadioLauncherTheme5Gray.Opacity < 0.08d)
            {
                PCL.ModSecret.ThemeUnlock(5, UnlockHint: "隐藏主题 玄素黑 已解锁！");
                PCL.ModAnimation.AniStop("ThemeUnlock");
                this.RadioLauncherTheme5.Checked = true;
            }
        }
        private void LabLauncherTheme11Click_MouseLeftButtonUp()
        {
            if (this.LabLauncherTheme11Click.Visibility == Visibility.Collapsed || (this.LabLauncherTheme11Click.ToolTip ?? "").ToString().Contains("点击"))
            {
                if (PCL.ModMain.MyMsgBox("1. 不爬取或攻击相关服务或网站，不盗取相关账号，没有谜题可以或需要以此来解决。" + Constants.vbCrLf + "2. 不得篡改或损毁相关公开信息，请尽量让它们保持原状。" + Constants.vbCrLf + "3. 在你感到迷茫的时候，看看回声洞可能会给你带来惊喜。" + Constants.vbCrLf + Constants.vbCrLf + "若违规，可能会被从任意相关群中踢出！", "解密游戏的基本规则", "我知道了", "恕我拒绝") == 1)
                {
                    PCL.ModMain.MyMsgBox("你需要用自己的智慧来找到下一步的线索……" + Constants.vbCrLf + @"初始线索：gnp.dorC61\60\20\0202\moc.x1xa.2s\\:sp" + "T".ToLower() + "th", "解密游戏"); // 防止触发病毒检测规则
                }
            }
        }
        private void LabLauncherTheme8Copy_MouseRightButtonUp()
        {
            PCL.ModBase.OpenWebsite("https://afdian.com/a/LTCat");
        }
        private void LabLauncherTheme9Copy_MouseRightButtonUp()
        {
            PageOtherLeft.TryFeedback();
        }

        // 主题自定义
        private void RadioLauncherTheme14_Change(object sender, PCL.ModBase.RouteEventArgs e)
        {
            // If RadioLauncherTheme14.Checked Then
            // If LabLauncherHue.Visibility = Visibility.Visible Then Exit Sub
            // LabLauncherHue.Visibility = Visibility.Visible
            // SliderLauncherHue.Visibility = Visibility.Visible
            // LabLauncherSat.Visibility = Visibility.Visible
            // SliderLauncherSat.Visibility = Visibility.Visible
            // LabLauncherDelta.Visibility = Visibility.Visible
            // SliderLauncherDelta.Visibility = Visibility.Visible
            // LabLauncherLight.Visibility = Visibility.Visible
            // SliderLauncherLight.Visibility = Visibility.Visible
            // Else
            if (this.LabLauncherHue.Visibility == Visibility.Collapsed)
                return;
            this.LabLauncherHue.Visibility = Visibility.Collapsed;
            this.SliderLauncherHue.Visibility = Visibility.Collapsed;
            this.LabLauncherSat.Visibility = Visibility.Collapsed;
            this.SliderLauncherSat.Visibility = Visibility.Collapsed;
            this.LabLauncherDelta.Visibility = Visibility.Collapsed;
            this.SliderLauncherDelta.Visibility = Visibility.Collapsed;
            this.LabLauncherLight.Visibility = Visibility.Collapsed;
            this.SliderLauncherLight.Visibility = Visibility.Collapsed;
            // End If
            this.CardLauncher.TriggerForceResize();
        }
        private void HSL_Change()
        {
            if (PCL.ModAnimation.AniControlEnabled != 0 || this.SliderLauncherSat is null || !this.SliderLauncherSat.IsLoaded)
                return;
            /* TODO ERROR: Skipped IfDirectiveTrivia
            #If DEBUG Then
            */
            if (PCL.ModSecret.EnableCustomTheme)
            {
                PCL.ModSecret.ColorHueTopbarDelta = this.SliderLauncherDelta.Value - 90;
                PCL.ModSecret.ColorLightAdjust = this.SliderLauncherLight.Value - 20;
            }
            /* TODO ERROR: Skipped EndIfDirectiveTrivia
            #End If
            */
            PCL.ModSecret.ThemeRefresh();
        }

        #region 功能隐藏

        private static bool _HiddenForceShow = false;
        /// <summary>
    /// 是否强制显示被禁用的功能。
    /// </summary>
        public static bool HiddenForceShow
        {
            get
            {
                return _HiddenForceShow;
            }
            set
            {
                _HiddenForceShow = value;
                HiddenRefresh();
            }
        }

        /// <summary>
    /// 更新功能隐藏带来的显示变化。
    /// </summary>
        public static void HiddenRefresh()
        {
            if (PCL.ModMain.FrmMain.PanTitleSelect is null || !PCL.ModMain.FrmMain.PanTitleSelect.IsLoaded)
                return;
            try
            {
                // 顶部栏
                if (Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenPageDownload") && PCL.ModBase.Setup.Get("UiHiddenPageLink") && PCL.ModBase.Setup.Get("UiHiddenPageSetup") && PCL.ModBase.Setup.Get("UiHiddenPageOther")))
                {
                    // 顶部栏已被全部隐藏
                    PCL.ModMain.FrmMain.PanTitleSelect.Visibility = Visibility.Collapsed;
                }
                else
                {
                    // 顶部栏未被全部隐藏
                    PCL.ModMain.FrmMain.PanTitleSelect.Visibility = Visibility.Visible;
                    PCL.ModMain.FrmMain.BtnTitleSelect1.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenPageDownload")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmMain.BtnTitleSelect2.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenPageLink")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmMain.BtnTitleSelect3.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenPageSetup")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmMain.BtnTitleSelect4.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenPageOther")) ? Visibility.Collapsed : Visibility.Visible;
                }
                // 功能
                PCL.ModMain.FrmLaunchLeft.RefreshButtonsUI();
                if (PCL.ModMain.FrmSetupUI is not null)
                {
                    PCL.ModMain.FrmSetupUI.CardSwitch.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenFunctionHidden")) ? Visibility.Collapsed : Visibility.Visible;
                }
                // 设置子页面
                if (PCL.ModMain.FrmSetupLeft is not null)
                {
                    PCL.ModMain.FrmSetupLeft.ItemLaunch.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenSetupLaunch")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmSetupLeft.ItemUI.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenSetupUi")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmSetupLeft.ItemSystem.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenSetupSystem")) ? Visibility.Collapsed : Visibility.Visible;
                    // 隐藏左边选择卡
                    int AvaliableCount = 0;
                    if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupLaunch")))
                        AvaliableCount += 1;
                    if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupUi")))
                        AvaliableCount += 1;
                    if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupSystem")))
                        AvaliableCount += 1;
                    PCL.ModMain.FrmSetupLeft.PanItem.Visibility = AvaliableCount < 2 && !HiddenForceShow ? Visibility.Collapsed : Visibility.Visible;
                }
                // 更多子页面
                int OtherAvaliableCount = 0;
                if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherHelp")))
                    OtherAvaliableCount += 1;
                if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherAbout")))
                    OtherAvaliableCount += 1;
                if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherTest")))
                    OtherAvaliableCount += 1;
                if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherFeedback")))
                    OtherAvaliableCount += 1;
                if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherVote")))
                    OtherAvaliableCount += 1;
                if (PCL.ModMain.FrmOtherLeft is not null)
                {
                    PCL.ModMain.FrmOtherLeft.ItemHelp.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenOtherHelp")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmOtherLeft.ItemFeedback.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenOtherFeedback")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmOtherLeft.ItemVote.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenOtherVote")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmOtherLeft.ItemAbout.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenOtherAbout")) ? Visibility.Collapsed : Visibility.Visible;
                    PCL.ModMain.FrmOtherLeft.ItemTest.Visibility = Conversions.ToBoolean(!HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenOtherTest")) ? Visibility.Collapsed : Visibility.Visible;
                    // 隐藏左边选择卡
                    PCL.ModMain.FrmOtherLeft.PanItem.Visibility = OtherAvaliableCount < 2 && !HiddenForceShow ? Visibility.Collapsed : Visibility.Visible;
                }
                if (OtherAvaliableCount == 1 && !HiddenForceShow)
                {
                    if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherHelp")))
                    {
                        PCL.ModMain.FrmMain.BtnTitleSelect4.Text = "帮助";
                    }
                    else if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherAbout")))
                    {
                        PCL.ModMain.FrmMain.BtnTitleSelect4.Text = "关于";
                    }
                    else
                    {
                        PCL.ModMain.FrmMain.BtnTitleSelect4.Text = "百宝箱";
                    }
                }
                else
                {
                    PCL.ModMain.FrmMain.BtnTitleSelect4.Text = "更多";
                }
                // 各个页面的入口
                if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSelect)
                    PCL.ModMain.FrmSelectRight.BtnEmptyDownload_Loaded();
                if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.Launch)
                    PCL.ModMain.FrmLaunchLeft.RefreshButtonsUI();
                if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup && PCL.ModMain.FrmInstanceModDisabled is not null)
                    PCL.ModMain.FrmInstanceModDisabled.BtnDownload_Loaded();
                // 备注
                if (PCL.ModMain.FrmSetupUI is not null)
                    PCL.ModMain.FrmSetupUI.CardSwitch.Title = HiddenForceShow ? "功能隐藏（已暂时关闭，按 F12 以重新启用）" : "功能隐藏";
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新功能隐藏项目失败", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // UI 协同改变
        private void HiddenSetupMain()
        {
            // 设置主页面
            if (this.CheckHiddenPageSetup.Checked == true)
            {
                // 开启
                this.CheckHiddenSetupLaunch.Checked = true;
                this.CheckHiddenSetupSystem.Checked = true;
                this.CheckHiddenSetupUI.Checked = true;
            }
            // 关闭
            else if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenSetupLaunch") && PCL.ModBase.Setup.Get("UiHiddenSetupUi") && PCL.ModBase.Setup.Get("UiHiddenSetupSystem")))
            {
                this.CheckHiddenSetupLaunch.Checked = false;
                this.CheckHiddenSetupSystem.Checked = false;
                this.CheckHiddenSetupUI.Checked = false;
            }
        }
        private void HiddenSetupSub()
        {
            // 设置子页面
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenSetupLaunch") && PCL.ModBase.Setup.Get("UiHiddenSetupUi") && PCL.ModBase.Setup.Get("UiHiddenSetupSystem")))
            {
                // 已被全部隐藏
                this.CheckHiddenPageSetup.Checked = true;
            }
            else
            {
                // 未被全部隐藏
                this.CheckHiddenPageSetup.Checked = false;
            }
        }
        private void HiddenOtherMain()
        {
            // 更多主页面
            if (this.CheckHiddenPageOther.Checked == true)
            {
                // 开启
                this.CheckHiddenOtherAbout.Checked = true;
                this.CheckHiddenOtherTest.Checked = true;
                this.CheckHiddenOtherFeedback.Checked = true;
                this.CheckHiddenOtherVote.Checked = true;
                this.CheckHiddenOtherHelp.Checked = true;
            }
            // 关闭
            else if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenOtherHelp") && PCL.ModBase.Setup.Get("UiHiddenOtherAbout") && PCL.ModBase.Setup.Get("UiHiddenOtherTest") && PCL.ModBase.Setup.Get("UiHiddenOtherVote") && PCL.ModBase.Setup.Get("UiHiddenOtherFeedback")))
            {
                this.CheckHiddenOtherAbout.Checked = false;
                this.CheckHiddenOtherTest.Checked = false;
                this.CheckHiddenOtherFeedback.Checked = false;
                this.CheckHiddenOtherVote.Checked = false;
                this.CheckHiddenOtherHelp.Checked = false;
            }
        }
        private void HiddenOtherSub(object sender, bool user)
        {
            // 更多子页面（有具体内容的）
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenOtherHelp") && PCL.ModBase.Setup.Get("UiHiddenOtherAbout") && PCL.ModBase.Setup.Get("UiHiddenOtherTest")))
            {
                // 已被全部隐藏
                this.CheckHiddenPageOther.Checked = true;
            }
            else
            {
                // 未被全部隐藏
                this.CheckHiddenPageOther.Checked = false;
            }
            // 修改无具体内容的项
            if (!user)
                return;
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenOtherHelp") && PCL.ModBase.Setup.Get("UiHiddenOtherAbout") && PCL.ModBase.Setup.Get("UiHiddenOtherTest")))
            {
                this.CheckHiddenOtherFeedback.Checked = true;
                this.CheckHiddenOtherVote.Checked = true;
            }
        }
        private void HiddenOtherNet(object sender, bool user)
        {
            // 更多子页面（无具体内容的）
            if (!user)
                return;
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenOtherHelp") && PCL.ModBase.Setup.Get("UiHiddenOtherAbout") && PCL.ModBase.Setup.Get("UiHiddenOtherTest") && (!PCL.ModBase.Setup.Get("UiHiddenOtherFeedback") || !PCL.ModBase.Setup.Get("UiHiddenOtherVote"))))
            {
                this.CheckHiddenOtherAbout.Checked = false;
                this.CheckHiddenOtherTest.Checked = false;
                this.CheckHiddenOtherHelp.Checked = false;
            }
        }

        // 警告提示
        private void HiddenHint(object sender, bool user)
        {
            if (Conversions.ToBoolean(PCL.ModAnimation.AniControlEnabled == 0 && ((dynamic)sender).Checked))
                PCL.ModMain.Hint("按 F12 即可暂时关闭功能隐藏设置。千万别忘了，要不然设置就改不回来了……");
        }

        #endregion

        // 赞助
        private void BtnLauncherDonate_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite("https://afdian.com/a/LTCat");
        }

        // 滑动条
        private void SliderLoad()
        {
            this.SliderMusicVolume.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(Math.Ceiling(Operators.MultiplyObject(v, 0.1d)), "%"));
            this.SliderLauncherOpacity.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(Math.Round(Operators.AddObject(40, Operators.MultiplyObject(v, 0.1d))), "%"));
            this.SliderLauncherHue.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(v, "°"));
            this.SliderLauncherSat.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(v, "%"));
            this.SliderLauncherDelta.GetHintText = new Func<int, string>((Value) => { if (Value > 90) { return "+" + (Value - 90); } else if (Value == 90) { return 0.ToString(); } else { return (Value - 90).ToString(); } });
            this.SliderLauncherLight.GetHintText = new Func<int, string>((Value) => { if (Value > 20) { return "+" + (Value - 20); } else if (Value == 20) { return 0.ToString(); } else { return (Value - 20).ToString(); } });
            this.SliderBackgroundOpacity.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(Math.Round(Operators.MultiplyObject(v, 0.1d)), "%"));
            this.SliderBackgroundBlur.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(v, " 像素"));
            this.SliderBlurValue.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(v, " 像素"));
            this.SliderBlurSamplingRate.GetHintText = new Func<object, object>(v => Operators.ConcatenateObject(v, "%"));
        }
        private void BtnHomepageMarket_Click(object sender, EventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.HomePageMarket });
        }
    }
}