using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageSetupLaunch
    {

        private bool IsLoad = false;

        public PageSetupLaunch()
        {
            this.Loaded += PageSetupLaunch_Loaded;
        }

        private void PageSetupLaunch_Loaded(object sender, RoutedEventArgs e)
        {

            // 重复加载部分
            this.PanBack.ScrollToHome();
            RefreshRam(false);
            if (PCL.ModMinecraft.McInstanceCurrent is null)
            {
                this.BtnSwitch.Visibility = Visibility.Collapsed;
            }
            else
            {
                this.BtnSwitch.Visibility = Visibility.Visible;
            }

            // 非重复加载部分
            if (IsLoad)
                return;
            IsLoad = true;

            PCL.ModAnimation.AniControlEnabled += 1;
            Reload();
            PCL.ModAnimation.AniControlEnabled -= 1;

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
                this.TextArgumentTitle.Text = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchArgumentTitle"));
                this.TextArgumentInfo.Text = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchArgumentInfo"));
                this.ComboArgumentIndieV2.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchArgumentIndieV2"));
                this.ComboArgumentVisibie.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchArgumentVisible"));
                this.ComboArgumentPriority.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchArgumentPriority"));
                this.ComboArgumentWindowType.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchArgumentWindowType"));
                this.TextArgumentWindowWidth.Text = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchArgumentWindowWidth"));
                this.TextArgumentWindowHeight.Text = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchArgumentWindowHeight"));
                this.CheckArgumentRam.Checked = (bool?)PCL.ModBase.Setup.Get("LaunchArgumentRam");
                this.ComboMsAuthType.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("LoginMsAuthType"));
                this.ComboPreferredIpStack.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchPreferredIpStack"));
                // CheckArgumentJavaTraversal.Checked = Setup.Get("LaunchArgumentJavaTraversal")

                // 游戏内存
                ((PCL.MyRadioBox)this.FindName(Conversions.ToString(Operators.ConcatenateObject("RadioRamType", PCL.ModBase.Setup.Load("LaunchRamType"))))).Checked = true;
                this.SliderRamCustom.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchRamCustom"));

                // 高级设置
                this.ComboAdvanceRenderer.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchAdvanceRenderer"));
                this.TextAdvanceJvm.Text = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchAdvanceJvm"));
                this.TextAdvanceGame.Text = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchAdvanceGame"));
                this.TextAdvanceRun.Text = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchAdvanceRun"));
                this.CheckAdvanceRunWait.Checked = (bool?)PCL.ModBase.Setup.Get("LaunchAdvanceRunWait");
                this.CheckAdvanceDisableRW.Checked = (bool?)PCL.ModBase.Setup.Get("LaunchAdvanceDisableRW");
                this.CheckAdvanceGraphicCard.Checked = (bool?)PCL.ModBase.Setup.Get("LaunchAdvanceGraphicCard");
                this.CheckAdvanceNoJavaw.Checked = (bool?)PCL.ModBase.Setup.Get("LaunchAdvanceNoJavaw");
                if (PCL.ModBase.IsArm64System)
                {
                    this.CheckAdvanceDisableJLW.Checked = true;
                    this.CheckAdvanceDisableJLW.IsEnabled = false;
                    this.CheckAdvanceDisableJLW.ToolTip = "在启动游戏时不使用 Java Wrapper 进行包装。&#xa;由于系统为 ARM64 架构，Java Wrapper 已被强制禁用。";
                }
                else
                {
                    this.CheckAdvanceDisableJLW.Checked = (bool?)PCL.ModBase.Setup.Get("LaunchAdvanceDisableJLW");
                }
            }

            catch (NullReferenceException ex)
            {
                PCL.ModBase.Log(ex, "启动设置项存在异常，已被自动重置", PCL.ModBase.LogLevel.Msgbox);
                Reset();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "重载启动设置时出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 初始化
        public void Reset()
        {
            try
            {
                PCL.ModBase.Setup.Reset("LaunchArgumentTitle");
                PCL.ModBase.Setup.Reset("LaunchArgumentInfo");
                PCL.ModBase.Setup.Reset("LaunchArgumentIndieV2");
                PCL.ModBase.Setup.Reset("LaunchArgumentVisible");
                PCL.ModBase.Setup.Reset("LaunchArgumentWindowType");
                PCL.ModBase.Setup.Reset("LaunchArgumentWindowWidth");
                PCL.ModBase.Setup.Reset("LaunchArgumentWindowHeight");
                PCL.ModBase.Setup.Reset("LaunchArgumentPriority");
                PCL.ModBase.Setup.Reset("LaunchPreferredIpStack");
                PCL.ModBase.Setup.Reset("LaunchArgumentRam");
                PCL.ModBase.Setup.Reset("LaunchRamType");
                PCL.ModBase.Setup.Reset("LaunchRamCustom");
                PCL.ModBase.Setup.Reset("LaunchAdvanceJvm");
                PCL.ModBase.Setup.Reset("LaunchAdvanceGame");
                PCL.ModBase.Setup.Reset("LaunchAdvanceRun");
                PCL.ModBase.Setup.Reset("LaunchAdvanceRunWait");
                PCL.ModBase.Setup.Reset("LaunchAdvanceDisableJLW");
                PCL.ModBase.Setup.Reset("LaunchAdvanceGraphicCard");
                PCL.ModBase.Setup.Reset("LaunchAdvanceNoJavaw");
                PCL.ModBase.Setup.Reset("LoginMsAuthType");
                PCL.ModBase.Setup.Reset("LaunchArgumentJavaUser");
                PCL.ModBase.Setup.Reset("LaunchArgumentJavaSelect");
                PCL.ModBase.Setup.Reset("LaunchAdvanceRenderer");

                PCL.ModBase.Log("[Setup] 已初始化启动设置");
                PCL.ModMain.Hint("已初始化启动设置！", PCL.ModMain.HintType.Finish, false);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "初始化启动设置失败", PCL.ModBase.LogLevel.Msgbox);
            }

            Reload();
        }

        // 将控件改变路由到设置改变
        private static void RadioBoxChange(PCL.MyRadioBox sender, object e)
        {
            string[] gotCfg = sender.Tag.ToString().Split("/");
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(gotCfg[0], int.Parse(gotCfg[1]));
        }
        private static void TextBoxChange(PCL.MyTextBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Text);
        }
        private static void SliderChange(PCL.MySlider sender, object e)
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
            if (this.LabRamGame is null || this.LabRamUsed is null || PCL.ModMain.FrmMain.PageCurrent != (PCL.FormMain.PageStackData)PCL.FormMain.PageType.Setup || PCL.ModMain.FrmSetupLeft.PageID != PCL.FormMain.PageSubType.SetupLaunch)
                return;
            // 获取内存情况
            double RamGame = Math.Round(PageSetupLaunch.GetRam(PCL.ModMinecraft.McInstanceCurrent, false), 5);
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
            this.LabRamWarn.Visibility = RamGame == 1d && !PCL.ModJava.IsGameSet64BitJava() && !PCL.ModBase.Is32BitSystem && PCL.ModJava.Javas.JavaList.Any ? Visibility.Visible : Visibility.Collapsed;
            this.HintRamTooHigh.Visibility = RamGame / RamTotal > 0.75d ? Visibility.Visible : Visibility.Collapsed;
            if (ShowAnim)
            {
                // 宽度动画
                PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaGridLengthWidth(this.ColumnRamUsed, RamUsed - this.ColumnRamUsed.Width.Value, 800, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Strong)), PCL.ModAnimation.AaGridLengthWidth(this.ColumnRamGame, RamGameActual - this.ColumnRamGame.Width.Value, 800, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Strong)), PCL.ModAnimation.AaGridLengthWidth(this.ColumnRamEmpty, RamEmpty - this.ColumnRamEmpty.Width.Value, 800, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Strong)) }, "SetupLaunch Ram Grid");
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
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.LabRamUsed, -this.LabRamUsed.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamTotal, -this.LabRamTotal.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamUsedTitle, -this.LabRamUsedTitle.Opacity, 100) }, "SetupLaunch Ram TextLeft");
                            break;
                        }
                    case 1:
                        {
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.LabRamUsed, 1d - this.LabRamUsed.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamTotal, -this.LabRamTotal.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamUsedTitle, 0.7d - this.LabRamUsedTitle.Opacity, 100) }, "SetupLaunch Ram TextLeft");
                            break;
                        }
                    case 2:
                        {
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.LabRamUsed, 1d - this.LabRamUsed.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamTotal, 1d - this.LabRamTotal.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabRamUsedTitle, 0.7d - this.LabRamUsedTitle.Opacity, 100) }, "SetupLaunch Ram TextLeft");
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
                if (PCL.ModAnimation.AniControlEnabled == 0 && (RamTextRight != Right || PCL.ModAnimation.AniIsRun("SetupLaunch Ram TextRight")))
                {
                    // 需要动画
                    PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaX(this.LabRamGame, TotalWidth - LabGameWidth - this.LabRamGame.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaX(this.LabRamGameTitle, TotalWidth - LabGameTitleWidth - this.LabRamGameTitle.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)) }, "SetupLaunch Ram TextRight");
                }
                else
                {
                    // 不需要动画
                    PCL.ModAnimation.AniStop("SetupLaunch Ram TextRight");
                    this.LabRamGame.Margin = new Thickness(TotalWidth - LabGameWidth, 3d, 0d, 0d);
                    this.LabRamGameTitle.Margin = new Thickness(TotalWidth - LabGameTitleWidth, 0d, 0d, 5d);
                }
            }
            else if (PCL.ModAnimation.AniControlEnabled == 0 && (RamTextRight != Right || PCL.ModAnimation.AniIsRun("SetupLaunch Ram TextRight")))
            {
                // 需要动画
                PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaX(this.LabRamGame, 2d + RectUsedWidth - this.LabRamGame.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaX(this.LabRamGameTitle, 2d + RectUsedWidth - this.LabRamGameTitle.Margin.Left, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)) }, "SetupLaunch Ram TextRight");
            }
            else
            {
                // 不需要动画
                PCL.ModAnimation.AniStop("SetupLaunch Ram TextRight");
                this.LabRamGame.Margin = new Thickness(2d + RectUsedWidth, 3d, 0d, 0d);
                this.LabRamGameTitle.Margin = new Thickness(2d + RectUsedWidth, 0d, 0d, 5d);
            }
            RamTextRight = Right;
        }

        /// <summary>
    /// 获取当前设置的 RAM 值。单位为 GB。
    /// </summary>
        public static double GetRam(PCL.ModMinecraft.McInstance Version, bool UseVersionJavaSetup, bool? Is32BitJava = default)
        {

            // ------------------------------------------
            // 修改下方代码时需要一并修改 PageInstanceSetup
            // ------------------------------------------

            var RamGive = default(double);
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(PCL.ModBase.Setup.Get("LaunchRamType"), 0, false)))
            {
                // 自动配置
                double RamAvailable = Math.Round(KernelInterop.GetAvailablePhysicalMemoryBytes() / 1024 / 1024 / 1024 * 10) / 10;
                // 确定需求的内存值
                double RamMininum; // 无论如何也需要保证的最低限度内存
                double RamTarget1; // 估计能勉强带动了的内存
                double RamTarget2; // 估计没啥问题了的内存
                double RamTarget3; // 放一百万个材质和 Mod 和光影需要的内存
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
                int Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("LaunchRamCustom"));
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
            if (Is32BitJava ?? !PCL.ModJava.IsGameSet64BitJava(UseVersionJavaSetup ? Version : (PCL.ModMinecraft.McInstance)null))
                RamGive = Math.Min(1d, RamGive);
            return RamGive;
        }

        #endregion

        #region 其他选项

        private void WindowTypeUIRefresh()
        {
            if (this.ComboArgumentWindowType is null)
                return;
            if (this.ComboArgumentWindowType.SelectedIndex == 3 && this.LabArgumentWindowMiddle is not null && this.LabArgumentWindowMiddle.Visibility == Visibility.Collapsed)
            {
                this.LabArgumentWindowMiddle.Visibility = Visibility.Visible;
                this.TextArgumentWindowHeight.Visibility = Visibility.Visible;
                this.TextArgumentWindowWidth.Visibility = Visibility.Visible;
            }
            else if (this.ComboArgumentWindowType.SelectedIndex != 3 && this.LabArgumentWindowMiddle is not null && this.LabArgumentWindowMiddle.Visibility == Visibility.Visible)
            {
                this.LabArgumentWindowMiddle.Visibility = Visibility.Collapsed;
                this.TextArgumentWindowHeight.Visibility = Visibility.Collapsed;
                this.TextArgumentWindowWidth.Visibility = Visibility.Collapsed;
            }
        }

        // 可见性选择直接关闭的警告
        private void ComboArgumentVisibie_SizeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (this.ComboArgumentVisibie.SelectedIndex == 0)
            {
                if (PCL.ModMain.MyMsgBox("若在游戏启动后立即关闭启动器，崩溃检测、更改游戏标题等功能将失效。" + Constants.vbCrLf + "如果想保留这些功能，可以选择让启动器在游戏启动后隐藏，游戏退出后自动关闭。", "提醒", "继续", "取消") == 2)
                {
                    this.ComboArgumentVisibie.SelectedItem = e.RemovedItems[0];
                }
            }
        }

        // 开启自动内存优化的警告
        private void CheckArgumentRam_Change()
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (this.CheckArgumentRam.Checked == false)
                return;
            if (PCL.ModMain.MyMsgBox("内存优化会显著延长启动耗时，建议仅在内存不足时开启。" + Constants.vbCrLf + "如果你在使用机械硬盘，这还可能导致一小段时间的严重卡顿。" + (ProcessInterop.IsAdmin() ? "" : $"{Constants.vbCrLf}{Constants.vbCrLf}每次启动游戏，PCL 都需要申请管理员权限以进行内存优化。{Constants.vbCrLf}若想自动授予权限，可以右键 PCL，打开 属性 → 兼容性 → 以管理员身份运行此程序。"), "提醒", "确定", "取消") == 2)
            {
                this.CheckArgumentRam.Checked = false;
            }
        }

        // 实例隔离提示
        private void ComboArgumentIndie_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            PCL.ModMain.MyMsgBox("默认策略只会对今后新安装的实例生效。" + Constants.vbCrLf + "已有实例的隔离策略需要在它的设置中调整。");
        }

        // Java 管理跳转
        private void BtnJavaManage_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.SetupJava });
        }

        #endregion

        #region 高级设置

        private void TextAdvanceRun_TextChanged(object sender, TextChangedEventArgs e)
        {
            this.CheckAdvanceRunWait.Visibility = string.IsNullOrEmpty(this.TextAdvanceRun.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        // JVM 参数重设
        private void TextAdvanceJvm_TextChanged()
        {
            this.BtnAdvanceJvmReset.Visibility = Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(this.TextAdvanceJvm.Text, PCL.ModBase.Setup.GetDefault("LaunchAdvanceJvm"), false)) ? Visibility.Hidden : Visibility.Visible;
        }
        private void BtnAdvanceJvmReset_Click(object sender, EventArgs e)
        {
            PCL.ModBase.Setup.Reset("LaunchAdvanceJvm");
            Reload();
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
                    PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex);
                    PCL.ModBase.Setup.Set("HintRenderer", true);
                }
            }
            else
            {
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex);
            }
        }

        #endregion

        // 切换到实例独立设置
        private void BtnSwitch_Click(object sender, MouseButtonEventArgs e)
        {
            PCL.ModMinecraft.McInstanceCurrent.Load();
            PageInstanceLeft.Instance = PCL.ModMinecraft.McInstanceCurrent;
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup, PCL.FormMain.PageSubType.VersionSetup);
        }

    }
}