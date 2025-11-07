using System;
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

    public partial class PageInstanceSetup
    {

        private new bool IsLoaded = false;

        public PageInstanceSetup()
        {
            this.Loaded += PageSetupSystem_Loaded;
        }

        private void PageSetupSystem_Loaded(object sender, RoutedEventArgs e)
        {

            // 重复加载部分
            this.PanBack.ScrollToHome();
            RefreshRam(false);

            // 由于各个实例不同，每次都需要重新加载
            PCL.ModAnimation.AniControlEnabled += 1;
            Reload();
            PCL.ModAnimation.AniControlEnabled -= 1;

            // 非重复加载部分
            if (IsLoaded)
                return;
            IsLoaded = true;

            // 内存自动刷新
            var timer = new System.Windows.Threading.DispatcherTimer() { Interval = new TimeSpan(0, 0, 0, 1) };
            timer.Tick += (_, __) => RefreshRam();
            timer.Start();

        }
        public void Reload()
        {
            try
            {

                // 启动参数
                this.TextArgumentTitle.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionArgumentTitle", instance: PageInstanceLeft.Instance));
                this.CheckArgumentTitleEmpty.Checked = (bool?)PCL.ModBase.Setup.Get("VersionArgumentTitleEmpty", instance: PageInstanceLeft.Instance);
                this.TextArgumentInfo.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionArgumentInfo", instance: PageInstanceLeft.Instance));
                string _unused = PageInstanceLeft.Instance.PathIndie; // 触发自动判定
                this.ComboArgumentIndieV2.SelectedIndex = Conversions.ToBoolean(PCL.ModBase.Setup.Get("VersionArgumentIndieV2", instance: PageInstanceLeft.Instance)) ? 0 : 1;
                this.CheckArgumentTitleEmpty.Visibility = this.TextArgumentTitle.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
                this.TextArgumentTitle.HintText = this.CheckArgumentTitleEmpty.Checked == true ? "默认" : "跟随全局设置";
                RefreshJavaComboBox();

                // 游戏内存
                ((PCL.MyRadioBox)this.FindName(Conversions.ToString(Operators.ConcatenateObject("RadioRamType", PCL.ModBase.Setup.Load("VersionRamType", instance: PageInstanceLeft.Instance))))).Checked = true;
                this.SliderRamCustom.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("VersionRamCustom", instance: PageInstanceLeft.Instance));
                this.ComboRamOptimize.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("VersionRamOptimize", instance: PageInstanceLeft.Instance));

                // 服务器
                this.TextServerEnter.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionServerEnter", instance: PageInstanceLeft.Instance));
                this.ComboServerLoginRequire.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("VersionServerLoginRequire", instance: PageInstanceLeft.Instance));
                ComboServerLoginLast = this.ComboServerLoginRequire.SelectedIndex;
                this.ServerLogin(this.ComboServerLoginRequire.SelectedIndex);
                this.TextServerAuthServer.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionServerAuthServer", instance: PageInstanceLeft.Instance));
                this.TextServerAuthName.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionServerAuthName", instance: PageInstanceLeft.Instance));
                this.TextServerAuthRegister.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionServerAuthRegister", instance: PageInstanceLeft.Instance));

                // 高级设置
                this.ComboAdvanceRenderer.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("VersionAdvanceRenderer", instance: PageInstanceLeft.Instance));
                this.TextAdvanceJvm.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionAdvanceJvm", instance: PageInstanceLeft.Instance));
                this.TextAdvanceGame.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionAdvanceGame", instance: PageInstanceLeft.Instance));
                this.TextAdvanceRun.Text = Conversions.ToString(PCL.ModBase.Setup.Get("VersionAdvanceRun", instance: PageInstanceLeft.Instance));
                this.CheckAdvanceRunWait.Checked = (bool?)PCL.ModBase.Setup.Get("VersionAdvanceRunWait", instance: PageInstanceLeft.Instance);
                if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(PCL.ModBase.Setup.Get("VersionAdvanceAssets", instance: PageInstanceLeft.Instance), 2, false)))
                {
                    PCL.ModBase.Log("[Setup] 已迁移老版本的关闭文件校验设置");
                    PCL.ModBase.Setup.Reset("VersionAdvanceAssets", instance: PageInstanceLeft.Instance);
                    PCL.ModBase.Setup.Set("VersionAdvanceAssetsV2", true, instance: PageInstanceLeft.Instance);
                }
                this.CheckAdvanceAssetsV2.Checked = (bool?)PCL.ModBase.Setup.Get("VersionAdvanceAssetsV2", instance: PageInstanceLeft.Instance);
                this.CheckAdvanceUseProxyV2.Checked = (bool?)PCL.ModBase.Setup.Get("VersionAdvanceUseProxyV2", instance: PageInstanceLeft.Instance);
                this.CheckAdvanceJava.Checked = (bool?)PCL.ModBase.Setup.Get("VersionAdvanceJava", instance: PageInstanceLeft.Instance);
                if (PCL.ModBase.IsArm64System)
                {
                    this.CheckAdvanceDisableJLW.Checked = true;
                    this.CheckAdvanceDisableJLW.IsEnabled = false;
                    this.CheckAdvanceDisableJLW.ToolTip = "在启动游戏时不使用 Java Wrapper 进行包装。&#xa;由于系统为 ARM64 架构，Java Wrapper 已被强制禁用。";
                }
                else
                {
                    this.CheckAdvanceDisableJLW.Checked = (bool?)PCL.ModBase.Setup.Get("VersionAdvanceDisableJLW", instance: PageInstanceLeft.Instance);
                }
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "重载实例独立设置时出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 初始化
        public void Reset()
        {
            try
            {
                if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("VersionServerLoginLock", PageInstanceLeft.Instance)))
                {
                    PCL.ModBase.Setup.Reset("VersionServerLoginRequire", instance: PageInstanceLeft.Instance);
                    PCL.ModBase.Setup.Reset("VersionServerAuthServer", instance: PageInstanceLeft.Instance);
                    PCL.ModBase.Setup.Reset("VersionServerAuthRegister", instance: PageInstanceLeft.Instance);
                    PCL.ModBase.Setup.Reset("VersionServerAuthName", instance: PageInstanceLeft.Instance);
                }
                PCL.ModBase.Setup.Reset("VersionServerEnter", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionArgumentTitle", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionArgumentInfo", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionArgumentIndieV2", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionRamType", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionRamCustom", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionRamOptimize", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceJvm", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceGame", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceAssets", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceAssetsV2", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceJava", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceDisableJlw", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceRun", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceRunWait", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceDisableJLW", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceUseProxyV2", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Setup.Reset("VersionAdvanceRenderer", instance: PageInstanceLeft.Instance);

                PCL.ModBase.Setup.Reset("VersionArgumentJavaSelect", instance: PageInstanceLeft.Instance);

                PCL.ModBase.Log("[Setup] 已初始化实例独立设置");
                PCL.ModMain.Hint("已初始化实例独立设置！", PCL.ModMain.HintType.Finish, false);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "初始化实例独立设置失败", PCL.ModBase.LogLevel.Msgbox);
            }

            Reload();
        }

        // 将控件改变路由到设置改变
        private static void RadioBoxChange(PCL.MyRadioBox sender, object e)
        {
            string[] gotCfg = sender.Tag.ToString().Split("/");
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(gotCfg[0], int.Parse(gotCfg[1]), instance: PageInstanceLeft.Instance);
        }
        private static void TextBoxChange(PCL.MyTextBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
            {
                // #3194，不能删减 /
                // Dim HandledText As String = sender.Text
                // If sender.Tag = "VersionServerAuthServer" OrElse sender.Tag = "VersionServerAuthRegister" Then HandledText = HandledText.TrimEnd("/")
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Text, instance: PageInstanceLeft.Instance);
            }
        }
        private static void SliderChange(PCL.MySlider sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Value, instance: PageInstanceLeft.Instance);
        }
        private static void ComboChange(PCL.MyComboBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex, instance: PageInstanceLeft.Instance);
        }
        private static void CheckBoxLikeComboChange(PCL.MyComboBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex == 0, instance: PageInstanceLeft.Instance);
        }
        private static void CheckBoxChange(PCL.MyCheckBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Checked, instance: PageInstanceLeft.Instance);
        }

        #region 游戏内存

        public void RamType(int Type)
        {
            if (this.SliderRamCustom is null)
                return;
            this.SliderRamCustom.IsEnabled = Type == 1;
        }

        /// <summary>
    /// 刷新 UI 上的 RAM 显示。
    /// </summary>
        public void RefreshRam(bool ShowAnim)
        {
            if (this.LabRamGame is null || this.LabRamUsed is null || PCL.ModMain.FrmMain.PageCurrent != (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup || PCL.ModMain.FrmInstanceLeft.PageID != PCL.FormMain.PageSubType.VersionSetup)
                return;
            // 获取内存情况
            double RamGame = Math.Round(GetRam(PageInstanceLeft.Instance), 5);
            var phyRam = KernelInterop.GetPhysicalMemoryBytes();
            double RamTotal = Math.Round(phyRam.Total / 1024 / 1024 / 1024, 1);
            double RamAvailable = Math.Round(phyRam.Available / 1024 / 1024 / 1024, 1);
            double RamGameActual = Math.Round(Math.Min(RamGame, RamAvailable), 5);
            double RamUsed = Math.Round(RamTotal - RamAvailable, 5);
            double RamEmpty = Math.Round(PCL.ModBase.MathClamp(RamTotal - RamUsed - RamGame, 0d, 1000d), 1);
            // 设置最大可用内存
            if (RamTotal <= 1.5d)
            {
                this.SliderRamCustom.MaxValue = (int)Math.Round(Math.Max(Math.Floor((RamTotal - 0.3d) / 0.1d), 1d));
            }
            else if (RamTotal <= 8d)
            {
                this.SliderRamCustom.MaxValue = (int)Math.Round(Math.Floor((RamTotal - 1.5d) / 0.5d) + 12d);
            }
            else if (RamTotal <= 16d)
            {
                this.SliderRamCustom.MaxValue = (int)Math.Round(Math.Floor((RamTotal - 8d) / 1d) + 25d);
            }
            else
            {
                this.SliderRamCustom.MaxValue = (int)Math.Round(Math.Floor((RamTotal - 16d) / 2d) + 33d);
            }
            // 设置文本
            this.LabRamGame.Text = Conversions.ToString(Operators.ConcatenateObject(Operators.ConcatenateObject(RamGame == Math.Floor(RamGame) ? RamGame + ".0" : RamGame, " GB"), RamGame != RamGameActual ? Operators.ConcatenateObject(Operators.ConcatenateObject(" (可用 ", RamGameActual == Math.Floor(RamGameActual) ? RamGameActual + ".0" : RamGameActual), " GB)") : ""));
            this.LabRamUsed.Text = Conversions.ToString(Operators.ConcatenateObject(RamUsed == Math.Floor(RamUsed) ? RamUsed + ".0" : RamUsed, " GB"));
            this.LabRamTotal.Text = Conversions.ToString(Operators.ConcatenateObject(Operators.ConcatenateObject(" / ", RamTotal == Math.Floor(RamTotal) ? RamTotal + ".0" : RamTotal), " GB"));
            this.LabRamWarn.Visibility = RamGame == 1d && !PCL.ModJava.IsGameSet64BitJava(PageInstanceLeft.Instance) && !PCL.ModBase.Is32BitSystem && PCL.ModJava.Javas.JavaList.Any ? Visibility.Visible : Visibility.Collapsed;
            this.HintRamTooHigh.Visibility = RamGame / RamTotal > 0.75d ? Visibility.Visible : Visibility.Collapsed;
            if (ShowAnim)
            {
                // 宽度动画
                PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaGridLengthWidth(this.ColumnRamUsed, RamUsed - this.ColumnRamUsed.Width.Value, 800, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Strong)), PCL.ModAnimation.AaGridLengthWidth(this.ColumnRamGame, RamGameActual - this.ColumnRamGame.Width.Value, 800, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Strong)), PCL.ModAnimation.AaGridLengthWidth(this.ColumnRamEmpty, RamEmpty - this.ColumnRamEmpty.Width.Value, 800, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Strong)) }, "VersionSetup Ram Grid");
            }
            else
            {
                // 宽度设置
                this.ColumnRamUsed.Width = new GridLength(RamUsed, GridUnitType.Star);
                this.ColumnRamGame.Width = new GridLength(RamGameActual, GridUnitType.Star);
                this.ColumnRamEmpty.Width = new GridLength(RamEmpty, GridUnitType.Star);
            }
        }
        private void RefreshRam()
        {
            RefreshRam(true);
        }

        private int RamTextLeft = 2;
        private int RamTextRight = 1;
        /// <summary>
    /// 刷新 UI 上的文本位置。
    /// </summary>
        private void RefreshRamText()
        {
            // 获取宽度信息
            double RectUsedWidth = this.RectRamUsed.ActualWidth;
            double TotalWidth = this.PanRamDisplay.ActualWidth;
            double LabGameWidth = this.LabRamGame.ActualWidth;
            double LabUsedWidth = this.LabRamUsed.ActualWidth;
            double LabTotalWidth = this.LabRamTotal.ActualWidth;
            double LabGameTitleWidth = this.LabRamGameTitle.ActualWidth;
            double LabUsedTitleWidth = this.LabRamUsedTitle.ActualWidth;
            // 左侧
            int Left;
            if (RectUsedWidth - 30d < LabUsedWidth || RectUsedWidth - 30d < LabUsedTitleWidth)
            {
                // 全写不下了
                Left = 0;
            }
            else if (RectUsedWidth - 25d < LabUsedWidth + LabTotalWidth)
            {
                // 显示不下完整数据
                Left = 1;
            }
            else
            {
                // 正常
                Left = 2;
            }
            if (RamTextLeft != Left)
            {
                RamTextLeft = Left;
                switch (Left)
                {
                    case 0:
                        {
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.LabRamUsed, -this.LabRamUsed.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamTotal, -this.LabRamTotal.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamUsedTitle, -this.LabRamUsedTitle.Opacity, 100) }, "VersionSetup Ram TextLeft");
                            break;
                        }
                    case 1:
                        {
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.LabRamUsed, 1d - this.LabRamUsed.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamTotal, -this.LabRamTotal.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamUsedTitle, 0.7d - this.LabRamUsedTitle.Opacity, 100) }, "VersionSetup Ram TextLeft");
                            break;
                        }
                    case 2:
                        {
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.LabRamUsed, 1d - this.LabRamUsed.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamTotal, 1d - this.LabRamTotal.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamUsedTitle, 0.7d - this.LabRamUsedTitle.Opacity, 100) }, "VersionSetup Ram TextLeft");
                            break;
                        }
                }
            }
            // 右侧
            int Right;
            if (TotalWidth < LabGameWidth + 2d + RectUsedWidth || TotalWidth < LabGameTitleWidth + 2d + RectUsedWidth)
            {
                // 挤到最右边
                Right = 0;
            }
            else
            {
                // 正常情况
                Right = 1;
            }
            if (Right == 0)
            {
                if (PCL.ModAnimation.AniControlEnabled == 0 && (RamTextRight != Right || PCL.ModAnimation.AniIsRun("VersionSetup Ram TextRight")))
                {
                    // 需要动画
                    PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaX(this.LabRamGame, TotalWidth - LabGameWidth - this.LabRamGame.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaX(this.LabRamGameTitle, TotalWidth - LabGameTitleWidth - this.LabRamGameTitle.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)) }, "VersionSetup Ram TextRight");
                }
                else
                {
                    // 不需要动画
                    this.LabRamGame.Margin = new Thickness(TotalWidth - LabGameWidth, 3d, 0d, 0d);
                    this.LabRamGameTitle.Margin = new Thickness(TotalWidth - LabGameTitleWidth, 0d, 0d, 5d);
                }
            }
            else if (PCL.ModAnimation.AniControlEnabled == 0 && (RamTextRight != Right || PCL.ModAnimation.AniIsRun("VersionSetup Ram TextRight")))
            {
                // 需要动画
                PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaX(this.LabRamGame, 2d + RectUsedWidth - this.LabRamGame.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaX(this.LabRamGameTitle, 2d + RectUsedWidth - this.LabRamGameTitle.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)) }, "VersionSetup Ram TextRight");
            }
            else
            {
                // 不需要动画
                this.LabRamGame.Margin = new Thickness(2d + RectUsedWidth, 3d, 0d, 0d);
                this.LabRamGameTitle.Margin = new Thickness(2d + RectUsedWidth, 0d, 0d, 5d);
            }
            RamTextRight = Right;
        }

        /// <summary>
    /// 获取当前设置的 RAM 值。单位为 GB。
    /// </summary>
        public static double GetRam(PCL.ModMinecraft.McInstance Version, bool? Is32BitJava = default)
        {
            // 跟随全局设置
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(PCL.ModBase.Setup.Get("VersionRamType", instance: Version), 2, false)))
            {
                return PageSetupLaunch.GetRam(Version, true, Is32BitJava);
            }

            // ------------------------------------------
            // 修改下方代码时需要一并修改 PageSetupLaunch
            // ------------------------------------------

            // 使用当前实例的设置
            var RamGive = default(double);
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(PCL.ModBase.Setup.Get("VersionRamType", instance: Version), 0, false)))
            {
                // 自动配置
                double RamAvailable = Math.Round(KernelInterop.GetAvailablePhysicalMemoryBytes() / 1024 / 1024 / 1024 * 10) / 10;
                // 确定需求的内存值
                double RamMininum; // 无论如何也需要保证的最低限度内存
                double RamTarget1; // 估计能勉强带动了的内存
                double RamTarget2; // 估计没啥问题了的内存
                double RamTarget3; // 安装过多附加组件需要的内存
                if (Version is not null && !Version.IsLoaded)
                    Version.Load();
                if (Version is not null && Version.Modable)
                {
                    // 可安装 Mod 的实例
                    var ModDir = new DirectoryInfo(Version.PathIndie + @"mods\");
                    int ModCount = ModDir.Exists ? ModDir.GetFiles().Length : 0;
                    RamMininum = 0.5d + ModCount / 150d;
                    RamTarget1 = 1.5d + ModCount / 90d;
                    RamTarget2 = 2.7d + ModCount / 50d;
                    RamTarget3 = 4.5d + ModCount / 25d;
                }
                else if (Version is not null && Version.Version.HasOptiFine)
                {
                    // OptiFine 实例
                    RamMininum = 0.5d;
                    RamTarget1 = 1.5d;
                    RamTarget2 = 3d;
                    RamTarget3 = 5d;
                }
                else
                {
                    // 普通实例
                    RamMininum = 0.5d;
                    RamTarget1 = 1.5d;
                    RamTarget2 = 2.5d;
                    RamTarget3 = 4d;
                }
                double RamDelta;
                // 预分配内存，阶段一，0 ~ T1，100%
                RamDelta = RamTarget1;
                RamGive += Math.Min(RamAvailable, RamDelta);
                RamAvailable -= RamDelta;
                if (RamAvailable < 0.1d)
                    goto PreFin;
                // 预分配内存，阶段二，T1 ~ T2，70%
                RamDelta = RamTarget2 - RamTarget1;
                RamGive += Math.Min(RamAvailable * 0.7d, RamDelta);
                RamAvailable -= RamDelta / 0.7d;
                if (RamAvailable < 0.1d)
                    goto PreFin;
                // 预分配内存，阶段三，T2 ~ T3，40%
                RamDelta = RamTarget3 - RamTarget2;
                RamGive += Math.Min(RamAvailable * 0.4d, RamDelta);
                RamAvailable -= RamDelta / 0.4d;
                if (RamAvailable < 0.1d)
                    goto PreFin;
                // 预分配内存，阶段四，T3 ~ T3 * 2，15%
                RamDelta = RamTarget3;
                RamGive += Math.Min(RamAvailable * 0.15d, RamDelta);
                RamAvailable -= RamDelta / 0.15d;
                if (RamAvailable < 0.1d)
                    goto PreFin;
                PreFin:
                ;

                // 不低于最低值
                RamGive = Math.Round(Math.Max(RamGive, RamMininum), 1);
            }
            else
            {
                // 手动配置
                int Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("VersionRamCustom", instance: Version));
                if (Value <= 12)
                {
                    RamGive = Value * 0.1d + 0.3d;
                }
                else if (Value <= 25)
                {
                    RamGive = (Value - 12) * 0.5d + 1.5d;
                }
                else if (Value <= 33)
                {
                    RamGive = (Value - 25) * 1 + 8;
                }
                else
                {
                    RamGive = (Value - 33) * 2 + 16;
                }
            }
            // 若使用 32 位 Java，则限制为 1G
            if (Is32BitJava ?? !PCL.ModJava.IsGameSet64BitJava(PageInstanceLeft.Instance))
                RamGive = Math.Min(1d, RamGive);
            return RamGive;
        }

        #endregion

        #region 服务器

        // 全局
        private int ComboServerLoginLast;
        private void ComboServerLogin_Changed()
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            this.ServerLogin(this.ComboServerLoginRequire.SelectedIndex);
            // 检查是否输入正确，正确才触发设置改变
            if (this.TextServerAuthServer.IsValidated)
            {
                this.BtnServerAuthLock.IsEnabled = true;
            }
            else
            {
                this.BtnServerAuthLock.IsEnabled = false;
            }
            if ((this.ComboServerLoginRequire.SelectedIndex == 2 || this.ComboServerLoginRequire.SelectedIndex == 3) && !this.TextServerAuthServer.IsValidated)
                return;
            // 检查结果是否发生改变，未改变则不触发设置改变
            if (ComboServerLoginLast == this.ComboServerLoginRequire.SelectedIndex)
                return;
            // 触发
            ComboServerLoginLast = this.ComboServerLoginRequire.SelectedIndex;
            PageInstanceSetup.ComboChange(this.ComboServerLoginRequire, (object)null);
        }
        private void TextServerAuthServer_MouseLeave()
        {
            if (string.IsNullOrWhiteSpace(this.TextServerAuthServer.Text))
                return;
            if (!(this.TextServerAuthServer.Text.EndsWithF("/api/yggdrasil/") || this.TextServerAuthServer.Text.EndsWithF("/api/yggdrasil")))
            {
                if (this.TextServerAuthServer.Text.EndsWithF("/"))
                {
                    this.TextServerAuthServer.Text = this.TextServerAuthServer.Text + "api/yggdrasil";
                    PCL.ModMain.Hint("已自动格式化验证服务器地址！");
                }
                else
                {
                    this.TextServerAuthServer.Text = this.TextServerAuthServer.Text + "/api/yggdrasil";
                    PCL.ModMain.Hint("已自动格式化验证服务器地址！");
                }
            }
            if (this.TextServerAuthServer.Text.EndsWithF("/api/yggdrasil/"))
            {
                this.TextServerAuthServer.Text = this.TextServerAuthServer.Text.BeforeLast("/");
                PCL.ModMain.Hint("已自动格式化验证服务器地址！");
            }
            ComboServerLoginLast = this.ComboServerLoginRequire.SelectedIndex;
            PageInstanceSetup.ComboChange(this.ComboServerLoginRequire, (object)null);
        }
        public void ServerLogin(int Type)
        {
            this.LabServerAuthName.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            this.TextServerAuthName.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            this.LabServerAuthRegister.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            this.TextServerAuthRegister.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            this.LabServerAuthServer.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            this.TextServerAuthServer.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            this.BtnServerAuthLittle.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            this.BtnServerNewProfile.Visibility = Type == 2 || Type == 3 ? Visibility.Visible : Visibility.Collapsed;
            if (Type == 0 || Type == 1)
            {
                this.BtnServerAuthLock.Visibility = Visibility.Collapsed;
            }
            else
            {
                this.BtnServerAuthLock.Visibility = Visibility.Visible;
            }
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("VersionServerLoginLock", PageInstanceLeft.Instance)))
            {
                this.HintServerLoginLock.Visibility = Visibility.Visible;
                this.ComboServerLoginRequire.IsEnabled = false;
                this.TextServerAuthServer.IsEnabled = false;
                this.TextServerAuthName.IsEnabled = false;
                this.TextServerAuthRegister.IsEnabled = false;
                this.BtnServerAuthLittle.IsEnabled = false;
            }
            else
            {
                this.HintServerLoginLock.Visibility = Visibility.Collapsed;
                this.ComboServerLoginRequire.IsEnabled = true;
                this.TextServerAuthServer.IsEnabled = true;
                this.TextServerAuthName.IsEnabled = true;
                this.TextServerAuthRegister.IsEnabled = true;
                this.BtnServerAuthLittle.IsEnabled = true;
            }
            this.CardServer.TriggerForceResize();
            // 避免正版验证和离线验证出现此提示
            if (!(Type == 2 || Type == 3))
            {
                this.LabServerAuthServerSecurity.Visibility = Visibility.Collapsed;
                this.LabServerAuthServerSecurityCL.Visibility = Visibility.Collapsed;
                this.LabServerAuthServerSecurityVerify.Visibility = Visibility.Collapsed;
            }
            // 如果开头为 http:// 给予警告
            else if (this.TextServerAuthServer.Text.StartsWithF("https://"))
            {
                this.LabServerAuthServerSecurity.Visibility = Visibility.Collapsed;
                this.LabServerAuthServerSecurityVerify.Visibility = Visibility.Visible;
                this.LabServerAuthServerSecurityCL.Visibility = Visibility.Visible;
            }
            else if (this.TextServerAuthServer.Text.StartsWithF("http://"))
            {
                this.LabServerAuthServerSecurity.Visibility = Visibility.Visible;
                this.LabServerAuthServerSecurityCL.Visibility = Visibility.Visible;
                this.LabServerAuthServerSecurityVerify.Visibility = Visibility.Collapsed;
            }
            else
            {
                this.LabServerAuthServerSecurity.Visibility = Visibility.Collapsed;
                this.LabServerAuthServerSecurityVerify.Visibility = Visibility.Collapsed;
                this.LabServerAuthServerSecurityCL.Visibility = Visibility.Collapsed;
            }
        }

        // LittleSkin
        private void BtnServerAuthLittle_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(this.TextServerAuthServer.Text) && this.TextServerAuthServer.Text != "https://littleskin.cn/api/yggdrasil" && PCL.ModMain.MyMsgBox("即将把第三方登录设置覆盖为 LittleSkin 登录。" + Constants.vbCrLf + "除非你是服主，或者服主要求你这样做，否则请不要继续。" + Constants.vbCrLf + Constants.vbCrLf + "是否确实需要覆盖当前设置？", "设置覆盖确认", "继续", "取消") == 2)
                return;
            this.TextServerAuthServer.Text = "https://littleskin.cn/api/yggdrasil";
            this.TextServerAuthRegister.Text = "https://littleskin.cn/auth/register";
            this.TextServerAuthName.Text = "LittleSkin 登录";
        }

        // 锁定设置
        private void BtnServerAuthLock_Click()
        {
            if (PCL.ModMain.MyMsgBox($"你正在选择锁定此实例的验证方式。锁定之后，将无法再更改此实例的验证方式要求，启动此实例将必须使用指定的验证方式。{Constants.vbCrLf}此功能可能会帮助一些服主吧。{Constants.vbCrLf}是否继续？", "锁定验证方式确认", "确定", "取消", IsWarn: true) == 1)
            {
                PCL.ModBase.Setup.Set("VersionServerLoginLock", true, instance: PageInstanceLeft.Instance);
                Reload();
            }
        }

        // 跳转新建档案
        private void BtnServerNewProfile_Click()
        {
            PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.Launch });
            PageLoginAuth.DraggedAuthServer = this.TextServerAuthServer.Text;
            PCL.ModBase.RunInNewThread(() =>
                {
                    Thread.Sleep(150);
                    PCL.ModBase.RunInUi(() => PCL.ModMain.FrmLaunchLeft.RefreshPage(true, PCL.ModLaunch.McLoginType.Auth));
                });
        }

        private static void TextServerEnter_Change(PCL.MyTextBox sender, object e)
        {
            sender.Text = sender.Text.Replace("：", ":");
        }
        #endregion

        #region Java 选择

        // 刷新 Java 下拉框显示
        public void RefreshJavaComboBox()
        {
            if (this.ComboArgumentJava is null)
                return;
            // 初始化列表
            this.ComboArgumentJava.Items.Clear();
            this.ComboArgumentJava.Items.Add(new PCL.MyComboBoxItem() { Content = "跟随全局设置", Tag = "使用全局设置" });
            this.ComboArgumentJava.Items.Add(new PCL.MyComboBoxItem() { Content = "自动选择合适的 Java", Tag = "自动选择" });
            // 更新列表
            PCL.MyComboBoxItem SelectedItem = (PCL.MyComboBoxItem)null;
            string SelectedBySetup = Conversions.ToString(PCL.ModBase.Setup.Get("VersionArgumentJavaSelect", instance: PageInstanceLeft.Instance));
            try
            {
                foreach (var CurJava in PCL.ModJava.Javas.JavaList)
                {
                    var ListItem = new PCL.MyComboBoxItem() { Content = CurJava.ToString(), ToolTip = ((dynamic)CurJava).JavaFolder, Tag = CurJava };
                    ToolTipService.SetHorizontalOffset(ListItem, 400d);
                    this.ComboArgumentJava.Items.Add(ListItem);
                    // 判断人为选中
                    if (string.IsNullOrEmpty(SelectedBySetup) || SelectedBySetup == "使用全局设置")
                        continue;
                    if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(SelectedBySetup, ((dynamic)CurJava).JavaExePath, false)))
                        SelectedItem = ListItem;
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Setup.Set("VersionArgumentJavaSelect", "使用全局设置", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Log(ex, "更新实例设置 Java 下拉框失败", PCL.ModBase.LogLevel.Feedback);
            }
            // 更新选择项
            if (SelectedItem is null && PCL.ModJava.Javas.JavaList.Any)
            {
                if (string.IsNullOrEmpty(SelectedBySetup))
                {
                    SelectedItem = (PCL.MyComboBoxItem)this.ComboArgumentJava.Items[1]; // 选中 “自动选择”
                }
                else
                {
                    SelectedItem = (PCL.MyComboBoxItem)this.ComboArgumentJava.Items[0];
                } // 选中 “跟随全局设置”
            }
            this.ComboArgumentJava.SelectedItem = SelectedItem;
            // 结束处理
            if (SelectedItem is null)
            {
                this.ComboArgumentJava.Items.Clear();
                this.ComboArgumentJava.Items.Add(new ComboBoxItem() { Content = "未找到可用的 Java", IsSelected = true });
            }
            RefreshRam(true);
        }
        // 阻止在特定情况下展开下拉框
        private void ComboArgumentJava_DropDownOpened(object sender, EventArgs e)
        {
            if (this.ComboArgumentJava.SelectedItem is null || Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(((dynamic)this.ComboArgumentJava.Items[0]).Content, "未找到可用的 Java", false)) || Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(((dynamic)this.ComboArgumentJava.Items[0]).Content, "加载中……", false)))
            {
                this.ComboArgumentJava.IsDropDownOpen = false;
            }
        }

        // 下拉框选择更改
        private void JavaSelectionUpdate()
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            // Java 不可用时也不清空，会导致刷新时找不到对象
            if (this.ComboArgumentJava.SelectedItem is null || ((dynamic)this.ComboArgumentJava.SelectedItem).Tag is null)
                return;
            // 设置新的 Java
            var SelectedJava = ((dynamic)this.ComboArgumentJava.SelectedItem).Tag;
            if ("使用全局设置".Equals(SelectedJava))
            {
                // 选择 “自动”
                PCL.ModBase.Setup.Set("VersionArgumentJavaSelect", "使用全局设置", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Log("[Java] 修改实例 Java 选择设置：跟随全局设置");
            }
            else if ("自动选择".Equals(SelectedJava))
            {
                // 选择 “自动”
                PCL.ModBase.Setup.Set("VersionArgumentJavaSelect", "", instance: PageInstanceLeft.Instance);
                PCL.ModBase.Log("[Java] 修改实例 Java 选择设置：自动选择");
            }
            else
            {
                // 选择指定项
                PCL.ModBase.Setup.Set("VersionArgumentJavaSelect", ((JavaInfo)SelectedJava).JavaExePath, instance: PageInstanceLeft.Instance);
                PCL.ModBase.Log("[Java] 修改实例 Java 选择设置：" + SelectedJava.ToString());
            }
            RefreshRam(true);
        }

        #endregion

        #region 其他设置

        // 版本隔离警告
        private bool IsReverting = false;
        private void ComboArgumentIndieV2_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (IsReverting)
                return;
            if (PCL.ModMain.MyMsgBox("调整版本隔离后，你可能得把游戏存档、Mod 等文件手动迁移到新的游戏文件夹中。" + Constants.vbCrLf + "如果修改后发现存档消失，把这项设置改回来就能恢复。" + Constants.vbCrLf + "如果你不会迁移存档，不建议修改这项设置！", "警告", "我知道我在做什么", "取消", IsWarn: true) == 2)
            {
                IsReverting = true;
                this.ComboArgumentIndieV2.SelectedItem = e.RemovedItems[0];
                IsReverting = false;
            }
        }

        // 游戏窗口
        private void CheckArgumentTitleEmpty_Change(PCL.MyCheckBox sender, object e)
        {
            this.TextArgumentTitle.HintText = this.CheckArgumentTitleEmpty.Checked == true ? "默认" : "跟随全局设置";
        }
        private void TextArgumentTitle_TextChanged(object sender, TextChangedEventArgs e)
        {
            this.CheckArgumentTitleEmpty.Visibility = this.TextArgumentTitle.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        #endregion

        #region 高级设置

        private void TextAdvanceRun_TextChanged(object sender, TextChangedEventArgs e)
        {
            this.CheckAdvanceRunWait.Visibility = string.IsNullOrEmpty(this.TextAdvanceRun.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void ComboAdvanceRenderer_SelectionChanged(PCL.MyComboBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("HintRenderer") && this.ComboAdvanceRenderer.SelectedIndex != 0))
            {
                if (PCL.ModMain.MyMsgBox("修改此项会严重影响游戏的稳定性与性能。如果你不知道你在做什么，不要修改此选项！" + Constants.vbCrLf + "你确定要继续修改吗？", "警告", "我知道我在做什么", "取消", IsWarn: true) == 2)
                {
                    this.ComboAdvanceRenderer.SelectedItem = ((dynamic)e).RemovedItems(0);
                }
                else
                {
                    PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex, instance: PageInstanceLeft.Instance);
                    PCL.ModBase.Setup.Set("HintRenderer", true);
                }
            }
            else
            {
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex, instance: PageInstanceLeft.Instance);
            }
        }

        #endregion

        // 切换到全局设置
        private void BtnSwitch_Click(object sender, MouseButtonEventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Setup, PCL.FormMain.PageSubType.SetupLaunch);
        }

    }
}