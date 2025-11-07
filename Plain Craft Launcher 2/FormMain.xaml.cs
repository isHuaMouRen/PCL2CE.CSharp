using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public class FormMain
    {

        #region 基础

        // 更新日志
        private void ShowUpdateLog()
        {
            PCL.ModBase.RunInNewThread(() =>
    {
        string ChangelogFile = $"{PCL.ModBase.PathTemp}CEUpdateLog.md";
        string Changelog;
        if (File.Exists(ChangelogFile))
        {
            Changelog = PCL.ModBase.ReadFile(ChangelogFile);
        }
        else
        {
            Changelog = "欢迎使用呀~";
        }
        if (PCL.ModMain.MyMsgBoxMarkdown(Changelog, "PCL CE 已更新至 " + PCL.ModBase.VersionBranchName + " " + PCL.ModBase.VersionBaseName, "确定", "完整更新日志") == 2)
        {
            PCL.ModBase.OpenWebsite("https://github.com/PCL-Community/PCL2-CE/releases");
        }
    }, "UpdateLog Output");
        }

        // 窗口加载
        private bool IsWindowLoadFinished = false;
        public FormMain()
        {
            PCL.ModBase.ApplicationStartTick = TimeUtils.GetTimeTick();
            // 刷新主题
            PCL.ModSecret.ThemeCheckAll(false);
            int dark = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiDarkMode"));
            switch (dark)
            {
                case 0:
                    {
                        PCL.ModSecret.IsDarkMode = false;
                        break;
                    }
                case 1:
                    {
                        PCL.ModSecret.IsDarkMode = true;
                        break;
                    }
                case 2:
                    {
                        PCL.ModSecret.IsDarkMode = SystemTheme.IsSystemInDarkMode();
                        break;
                    }
            }
            PCL.ModSecret.ThemeRefreshColor();
            // 窗体参数初始化
            PCL.ModMain.FrmMain = this;
            PCL.ModMain.FrmLaunchLeft = new PCL.PageLaunchLeft();
            PCL.ModMain.FrmLaunchRight = new PCL.PageLaunchRight();
            // 版本号改变
            int LastVersion = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemLastVersionReg"));
            if (LastVersion < PCL.ModBase.VersionCode)
            {
                // 触发升级
                UpgradeSub(LastVersion);
            }
            else if (LastVersion > PCL.ModBase.VersionCode)
            {
                // 触发降级
                DowngradeSub(LastVersion);
            }
            // 版本隔离设置迁移
            if (PCL.ModBase.Setup.IsUnset("LaunchArgumentIndieV2"))
            {
                if (!PCL.ModBase.Setup.IsUnset("LaunchArgumentIndie"))
                {
                    PCL.ModBase.Log("[Start] 从老 PCL 迁移版本隔离");
                    PCL.ModBase.Setup.Set("LaunchArgumentIndieV2", PCL.ModBase.Setup.Get("LaunchArgumentIndie"));
                }
                else if (!PCL.ModBase.Setup.IsUnset("WindowHeight"))
                {
                    PCL.ModBase.Log("[Start] 从老 PCL 升级，但此前未调整版本隔离，使用老的版本隔离默认值");
                    PCL.ModBase.Setup.Set("LaunchArgumentIndieV2", PCL.ModBase.Setup.GetDefault("LaunchArgumentIndie"));
                }
                else
                {
                    PCL.ModBase.Log("[Start] 全新的 PCL，使用新的版本隔离默认值");
                    PCL.ModBase.Setup.Set("LaunchArgumentIndieV2", PCL.ModBase.Setup.GetDefault("LaunchArgumentIndieV2"));
                }
            }
            PCL.ModBase.Setup.Load("UiLauncherTheme");
            // 注册拖拽事件（不能直接加 Handles，否则没用；#6340）
            AddHandler(DragDrop.DragEnterEvent, new DragEventHandler(HandleDrag), handledEventsToo: true);
            AddHandler(DragDrop.DragOverEvent, new DragEventHandler(HandleDrag), handledEventsToo: true);
            // 加载 UI
            InitializeComponent();
            Opacity = 0;
            try
            {
                Height = PCL.ModBase.Setup.Get("WindowHeight");
                Width = PCL.ModBase.Setup.Get("WindowWidth");
            }
            catch (Exception ex) // 修复 #2019
            {
                PCL.ModBase.Log(ex, "读取窗口默认大小失败", PCL.ModBase.LogLevel.Hint);
                Height = MinHeight + 100;
                Width = MinWidth + 100;
            }
            // '开启管理员权限下的文件拖拽，但下列代码也没用（#2531）
            // If IsAdmin() Then
            // Log("[Start] PCL 正以管理员权限运行")
            // ChangeWindowMessageFilter(&H233, 1)
            // ChangeWindowMessageFilter(&H4A, 1)
            // ChangeWindowMessageFilter(&H49, 1)
            // End If
            // 切换到首页
            if (!(PCL.ModMain.FrmLaunchLeft.Parent == null))
                PCL.ModMain.FrmLaunchLeft.SetValue(ContentPresenter.ContentProperty, (object)null);
            if (!(PCL.ModMain.FrmLaunchRight.Parent == null))
                PCL.ModMain.FrmLaunchRight.SetValue(ContentPresenter.ContentProperty, (object)null);
            PanMainLeft.Child = PCL.ModMain.FrmLaunchLeft;
            PageLeft = PCL.ModMain.FrmLaunchLeft;
            PanMainRight.Child = PCL.ModMain.FrmLaunchRight;
            PageRight = PCL.ModMain.FrmLaunchRight;
            PCL.ModMain.FrmLaunchRight.PageState = PCL.MyPageRight.PageStates.ContentStay;
            // 调试模式提醒
            if (PCL.ModBase.ModeDebug)
                PCL.ModMain.Hint("[调试模式] PCL 正以调试模式运行，这可能会导致性能下降，若无必要请不要开启！");
            // 尽早执行的加载池
            PCL.ModMinecraft.McFolderListLoader.Start(0); // 为了让下载已存在文件检测可以正常运行，必须跑一次；为了让启动按钮尽快可用，需要尽早执行；为了与 PageLaunchLeft 联动，需要为 0 而不是 GetUuid

            PCL.ModBase.Log("[Start] 第二阶段加载用时：" + (TimeUtils.GetTimeTick() - PCL.ModBase.ApplicationStartTick) + " ms");
            // 注册生命周期状态事件
            Lifecycle.When(LifecycleState.WindowCreated, FormMain_Loaded);
            this.Closing += FormMain_Closing;
            this.SizeChanged += FormMain_SizeChanged;
            this.KeyDown += FormMain_KeyDown;
            this.MouseDown += FormMain_MouseDown;
            this.Activated += FormMain_Activated;
            this.Drop += FrmMain_Drop;
            this.StateChanged += WindowStateChanged;
            this.MouseMove += FormMain_MouseMove;
        }

        private void FormMain_Loaded() // (sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        {
            PCL.ModBase.ApplicationStartTick = TimeUtils.GetTimeTick();
            PCL.ModBase.FrmHandle = new WindowInteropHelper(this).Handle;
            // 读取设置
            PCL.ModBase.Setup.Load("UiBackgroundOpacity");
            PCL.ModBase.Setup.Load("UiBackgroundBlur");
            PCL.ModBase.Setup.Load("UiLogoType");
            PCL.ModBase.Setup.Load("UiHiddenPageDownload");
            PCL.ModBase.Setup.Load("UiAutoPauseVideo"); // 智能暂停视频背景
            PCL.PageSetupUI.BackgroundRefresh(false, true);
            PCL.ModMusic.MusicRefreshPlay(false, true);
            // 扩展按钮
            BtnExtraDownload.ShowCheck = BtnExtraDownload_ShowCheck;
            BtnExtraBack.ShowCheck = BtnExtraBack_ShowCheck;
            BtnExtraApril.ShowCheck = BtnExtraApril_ShowCheck;
            BtnExtraShutdown.ShowCheck = BtnExtraShutdown_ShowCheck;
            BtnExtraLog.ShowCheck = BtnExtraLog_ShowCheck;
            BtnExtraApril.ShowRefresh();
            // 初始化尺寸改变
            Resizer = new PCL.MyResizer(this);
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiLockWindowSize")))
            {
                AddResizer();
            }
            // PLC 彩蛋
            if (RandomUtils.NextInt(1, 1000) == 233)
            {
                ShapeTitleLogo.Data = new GeometryConverter().ConvertFromString("M26,29 v-25 h6 a7,7 180 0 1 0,14 h-6 M83,6.5 a10,11.5 180 1 0 0,18 M48,2.5 v24.5 h13.5");
            }
            // 加载窗口

            PCL.ModSecret.ThemeRefresh();

            PCL.Application.Current.Resources("BlurSamplingRate") = Operators.MultiplyObject(PCL.ModBase.Setup.Get("UiBlurSamplingRate"), 0.01d);
            PCL.Application.Current.Resources("BlurType") = (KernelType)Conversions.ToInteger(PCL.ModBase.Setup.Get("UiBlurType"));
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiBlur")))
            {
                PCL.Application.Current.Resources("BlurRadius") = Operators.MultiplyObject(PCL.ModBase.Setup.Get("UiBlurValue"), 1.0d);
            }
            else
            {
                PCL.Application.Current.Resources("BlurRadius") = 0.0d;
            }

            // #If DEBUG Then
            // MinHeight = 50
            // MinWidth = 50
            // #End If
            Topmost = false;
            if (PCL.ModMain.FrmStart is not null)
                PCL.ModMain.FrmStart.Close(new TimeSpan(0, 0, 0, 0, (int)Math.Round(400d / PCL.ModAnimation.AniSpeed)));
            // 更改窗口
            // Top = (GetWPFSize(My.Computer.Screen.WorkingArea.Height) - Height) / 2
            // Left = (GetWPFSize(My.Computer.Screen.WorkingArea.Width) - Width) / 2
            IsSizeSaveable = true;
            ShowWindowToTop();
            HwndSource HwndSource = (HwndSource)PresentationSource.FromVisual(this);
            HwndSource.AddHook(new HwndSourceHook(WndProc));
            AniStart(new[] {
            PCL.ModAnimation.AaCode(() => PCL.ModAnimation.AniControlEnabled -= 1, 50),
            PCL.ModAnimation.AaOpacity(this, Conversions.ToDouble(Operators.AddObject(Operators.DivideObject(PCL.ModBase.Setup.Get("UiLauncherTransparent"), 1000), 0.4d)), 250, 100),
            AaDouble(i => TransformPos.Y = (object)(TransformPos.Y + i), -TransformPos.Y, 600, 100, new PCL.ModAnimation.AniEaseOutBack(PCL.ModAnimation.AniEasePower.Weak)),
            AaDouble(i => TransformRotate.Angle = (object)(TransformRotate.Angle + i), -TransformRotate.Angle, 500, 100, new PCL.ModAnimation.AniEaseOutBack(PCL.ModAnimation.AniEasePower.Weak)),
                        PCL.ModAnimation.AaCode(() =>
                {
                PanBack.RenderTransform = (object)null;
                IsWindowLoadFinished = true;
                PCL.ModBase.Log($"[System] DPI：{PCL.ModBase.DPI}，系统版本：{Environment.OSVersion.VersionString}，PCL 位置：{PCL.ModBase.ExePathWithName}");
            }, After: true)
        }, "Form Show");
            // Timer 启动
            PCL.ModAnimation.AniStart();
            PCL.ModMain.TimerMainStart();
            // 加载池
            PCL.ModBase.RunInNewThread(() =>
        {
            // 特殊版本提示
            /* TODO ERROR: Skipped IfDirectiveTrivia
            #If DEBUG Or DEBUGCI Then
            */
            if (Environment.GetEnvironmentVariable("PCL_DISABLE_DEBUG_HINT") is null)
            {
                /* TODO ERROR: Skipped IfDirectiveTrivia
                #If DEBUG Then
                */
                const string hint = "当前运行的 PCL 社区版为 Debug 版本。" + Constants.vbCrLf + "该版本仅适合开发者调试运行，可能会有严重的性能下降以及各种奇怪的网络问题。" + Constants.vbCrLf + Constants.vbCrLf + "非开发者用户使用该版本造成的一切问题均不被社区支持，相关 issue 可能会被直接关闭。" + Constants.vbCrLf + "除非您是开发者，否则请立即删除该版本，并下载最新稳定版使用。";
                /* TODO ERROR: Skipped ElseDirectiveTrivia
                #Else
                *//* TODO ERROR: Skipped DisabledTextTrivia
                                Const hint = "当前运行的 PCL 社区版为 CI 自动构建版本。" & vbCrLf &
                                             "该版本包含最新的漏洞修复、优化和新特性，但性能和稳定性较差，不适合日常使用和制作整合包。" & vbCrLf &
                                             vbCrLf &
                                             "除非社区开发者要求或您自己想要这么做，否则请下载最新稳定版使用。"
                *//* TODO ERROR: Skipped EndIfDirectiveTrivia
                #End If
                */
                PCL.ModMain.MyMsgBox($"{hint}{Constants.vbCrLf}{Constants.vbCrLf}可以添加 PCL_DISABLE_DEBUG_HINT 环境变量 (任意值) 来隐藏这个提示。", "特殊版本提示", "我清楚我在做什么", "打开最新版下载页并退出", IsWarn: true, Button2Action: () =>
{
                    PCL.ModBase.OpenWebsite("https://github.com/PCL-Community/PCL2-CE/releases/latest");
                    EndProgram(false);
                });
            }
            /* TODO ERROR: Skipped EndIfDirectiveTrivia
            #End If
            */            // EULA 提示
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("SystemEula")))
            {
                switch (PCL.ModMain.MyMsgBox("在使用 PCL 前，请同意 PCL 的用户协议与免责声明。", "协议授权", "同意", "拒绝", "查看用户协议与免责声明", Button3Action: () => PCL.ModBase.OpenWebsite("https://shimo.im/docs/rGrd8pY8xWkt6ryW")))
                {
                    case 1:
                        {
                            PCL.ModBase.Setup.Set("SystemEula", true);
                            break;
                        }
                    case 2:
                        {
                            EndProgram(false);
                            break;
                        }
                }
            }
            // 遥测提示
            if (PCL.ModBase.Setup.IsUnset("SystemTelemetry"))
            {
                switch (PCL.ModMain.MyMsgBox("这是一项与 Steam 硬件调查类似的计划，参与调查可以帮助我们更好的进行规划和开发，且我们会不定期发布该调查的统计结果。" + Constants.vbCrLf + "如果选择参与调查，我们将会收集以下信息：" + Constants.vbCrLf + Constants.vbCrLf + "- 启动器版本信息与识别码" + Constants.vbCrLf + "- Windows 系统版本与架构" + Constants.vbCrLf + "- 已安装的物理内存大小" + Constants.vbCrLf + "- NAT 与 IPv6 支持情况" + Constants.vbCrLf + "- 是否使用过官方版 PCL、HMCL 或 BakaXL" + Constants.vbCrLf + Constants.vbCrLf + "这些数据均不与你关联，我们也绝不会向第三方出售数据。" + Constants.vbCrLf + "如果不想参与该调查，可以选择拒绝，不会影响其他功能使用。" + Constants.vbCrLf + "你可以随时在启动器设置中调整这项设置。", "参与 PCL CE 软硬件调查", "同意", "拒绝"))
                {
                    case 1:
                        {
                            PCL.ModBase.Setup.Set("SystemTelemetry", true);
                            break;
                        }
                    case 2:
                        {
                            PCL.ModBase.Setup.Set("SystemTelemetry", false);
                            break;
                        }
                }
            }
            // 启动加载器池
            try
            {
                Thread.Sleep(100);
                PCL.ModDownload.DlClientListMojangLoader.Start(1); // PCL 会同时根据这里的加载结果决定是否使用官方源进行下载
                RunCountSub();
                PCL.ModSecret.ServerLoader.Start(1);
                PCL.ModBase.RunInNewThread(PCL.ModMain.TryClearTaskTemp, "TryClearTaskTemp", ThreadPriority.BelowNormal);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "初始化加载池运行失败", PCL.ModBase.LogLevel.Feedback);
            }
            // 清理自动更新文件
            try
            {
                if (File.Exists(PCL.ModBase.ExePath + @"PCL\Plain Craft Launcher Community Edition.exe"))
                    File.Delete(PCL.ModBase.ExePath + @"PCL\Plain Craft Launcher Community Edition.exe");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "清理自动更新文件失败");
            }
            PCL.ModBase.GetCoR(); // 获取区域限制状态
            PCL.ModSecret.GetSystemInfo();
        }, "Start Loader", ThreadPriority.Lowest);

            PCL.ModBase.Log("[Start] 第三阶段加载用时：" + (TimeUtils.GetTimeTick() - PCL.ModBase.ApplicationStartTick) + " ms");
        }
        // 根据打开次数触发的事件
        private void RunCountSub()
        {
            PCL.ModBase.Setup.Set("SystemCount", Operators.AddObject(PCL.ModBase.Setup.Get("SystemCount"), 1));
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectGreaterEqual(PCL.ModBase.Setup.Get("SystemCount"), 99, false)))
            {
                if (PCL.ModSecret.ThemeUnlock(6, false))
                {
                    PCL.ModMain.MyMsgBox("你已经打开了 99 次 PCL 社区版啦，感谢你长期以来的支持！" + Constants.vbCrLf + "隐藏主题 铁杆粉 未解锁！社区版不包含隐藏主题！", "提示");
                }
            }
        }
        // 升级与降级事件
        private void UpgradeSub(int LastVersionCode)
        {
            PCL.ModBase.Log("[Start] 版本号从 " + LastVersionCode + " 升高到 " + PCL.ModBase.VersionCode);
            PCL.ModBase.Setup.Set("SystemLastVersionReg", PCL.ModBase.VersionCode);
            // 检查有记录的最高版本号
            int LowerVersionCode;
            /* TODO ERROR: Skipped IfDirectiveTrivia
            #If BETA Then
            *//* TODO ERROR: Skipped DisabledTextTrivia
                    LowerVersionCode = Setup.Get("SystemHighestBetaVersionReg")
                    If LowerVersionCode < VersionCode Then
                        Setup.Set("SystemHighestBetaVersionReg", VersionCode)
                        Log("[Start] 最高版本号从 " & LowerVersionCode & " 升高到 " & VersionCode)
                    End If
            *//* TODO ERROR: Skipped ElseDirectiveTrivia
            #Else
            */
            LowerVersionCode = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemHighestAlphaVersionReg"));
            if (LowerVersionCode < PCL.ModBase.VersionCode)
            {
                PCL.ModBase.Setup.Set("SystemHighestAlphaVersionReg", PCL.ModBase.VersionCode);
                PCL.ModBase.Log("[Start] 最高版本号从 " + LowerVersionCode + " 升高到 " + PCL.ModBase.VersionCode);
            }
            /* TODO ERROR: Skipped EndIfDirectiveTrivia
            #End If
            */        // 被移除的窗口设置选项
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(PCL.ModBase.Setup.Get("LaunchArgumentWindowType"), 5, false)))
                PCL.ModBase.Setup.Set("LaunchArgumentWindowType", 1);
            // 修改主题设置项名称
            if (LowerVersionCode <= 207)
            {
                var UnlockedTheme = new List<string>() { "2" };
                UnlockedTheme.AddRange(new List<string>(PCL.ModBase.Setup.Get("UiLauncherThemeHide").ToString().Split("|")));
                UnlockedTheme.AddRange(new List<string>(PCL.ModBase.Setup.Get("UiLauncherThemeHide2").ToString().Split("|")));
                PCL.ModBase.Setup.Set("UiLauncherThemeHide2", PCL.ModBase.Join(UnlockedTheme.Distinct().ToList(), "|"));
            }
            // 重置欧皇彩
            if (LastVersionCode <= 115 && PCL.ModBase.Setup.Get("UiLauncherThemeHide2").ToString().Split("|").Contains("13"))
            {
                var UnlockedTheme = new List<string>(PCL.ModBase.Setup.Get("UiLauncherThemeHide2").ToString().Split("|"));
                UnlockedTheme.Remove("13");
                PCL.ModBase.Setup.Set("UiLauncherThemeHide2", PCL.ModBase.Join(UnlockedTheme, "|"));
                PCL.ModMain.MyMsgBox("由于新版 PCL 修改了欧皇彩的解锁方式，你需要重新解锁欧皇彩。" + Constants.vbCrLf + "多谢各位的理解啦！", "重新解锁提醒");
            }
            // 重置滑稽彩
            if (LastVersionCode <= 152 && PCL.ModBase.Setup.Get("UiLauncherThemeHide2").ToString().Split("|").Contains("12"))
            {
                var UnlockedTheme = new List<string>(PCL.ModBase.Setup.Get("UiLauncherThemeHide2").ToString().Split("|"));
                UnlockedTheme.Remove("12");
                PCL.ModBase.Setup.Set("UiLauncherThemeHide2", PCL.ModBase.Join(UnlockedTheme, "|"));
                PCL.ModMain.MyMsgBox("由于新版 PCL 修改了滑稽彩的解锁方式，你需要重新解锁滑稽彩。" + Constants.vbCrLf + "多谢各位的理解啦！", "重新解锁提醒");
            }
            // 移动自定义皮肤
            if (LastVersionCode <= 161 && File.Exists(PCL.ModBase.ExePath + @"PCL\CustomSkin.png") && !File.Exists(PCL.ModBase.PathAppdata + "CustomSkin.png"))
            {
                PCL.ModBase.CopyFile(PCL.ModBase.ExePath + @"PCL\CustomSkin.png", PCL.ModBase.PathAppdata + "CustomSkin.png");
                PCL.ModBase.Log("[Start] 已移动离线自定义皮肤 (162)");
            }
            if (LastVersionCode <= 263 && File.Exists(PCL.ModBase.PathTemp + "CustomSkin.png") && !File.Exists(PCL.ModBase.PathAppdata + "CustomSkin.png"))
            {
                PCL.ModBase.CopyFile(PCL.ModBase.PathTemp + "CustomSkin.png", PCL.ModBase.PathAppdata + "CustomSkin.png");
                PCL.ModBase.Log("[Start] 已移动离线自定义皮肤 (264)");
            }
            // 解除帮助页面的隐藏
            if (LastVersionCode <= 205)
            {
                PCL.ModBase.Setup.Set("UiHiddenOtherHelp", false);
                PCL.ModBase.Log("[Start] 已解除帮助页面的隐藏");
            }
            // 迁移旧版用户档案
            if (LastVersionCode <= 368)
            {
                PCL.ModBase.RunInNewThread(() => PCL.ModProfile.MigrateOldProfile());
            }
            // Mod 命名设置迁移
            if (!PCL.ModBase.Setup.IsUnset("ToolDownloadTranslate") && PCL.ModBase.Setup.IsUnset("ToolDownloadTranslateV2"))
            {
                PCL.ModBase.Setup.Set("ToolDownloadTranslateV2", Operators.AddObject(PCL.ModBase.Setup.Get("ToolDownloadTranslate"), 1));
                PCL.ModBase.Log("[Start] 已从老版本迁移 Mod 命名设置");
            }
            // 社区版提示
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiLauncherCEHint")))
                PCL.ModSecret.ShowCEAnnounce(true);
            // 输出更新日志
            if (LastVersionCode <= 0)
                return;
            if (LowerVersionCode >= PCL.ModBase.VersionCode)
                return;
            ShowUpdateLog();
        }
        private void DowngradeSub(int LastVersionCode)
        {
            PCL.ModBase.Log("[Start] 版本号从 " + LastVersionCode + " 降低到 " + PCL.ModBase.VersionCode);
            PCL.ModBase.Setup.Set("SystemLastVersionReg", PCL.ModBase.VersionCode);
        }

        #endregion

        #region 自定义窗口

        // 硬件加速
        protected override void OnSourceInitialized(EventArgs e)
        {
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("SystemDisableHardwareAcceleration")))
            {
                HwndSource hwndSource = PresentationSource.FromVisual(this) as HwndSource;
                if (hwndSource is not null)
                {
                    hwndSource.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
                }
            }
            base.OnSourceInitialized(e);
        }

        // 关闭
        private void FormMain_Closing(object sender, CancelEventArgs e)
        {
            EndProgram(true);
            e.Cancel = true;
        }
        /// <summary>
    /// 正常关闭程序。程序将在执行此方法后约 0.3s 退出。
    /// </summary>
    /// <param name="SendWarning">是否在还有下载任务未完成时发出警告。</param>
        public async void EndProgram(bool SendWarning)
        {
            // 发出警告
            if (SendWarning && PCL.ModNet.HasDownloadingTask())
            {
                if (PCL.ModMain.MyMsgBox("还有下载任务尚未完成，是否确定退出？", "提示", "确定", "取消") == 1)
                {
                    // 强行结束下载任务
                    PCL.ModBase.RunInNewThread(() =>
        {
            PCL.ModBase.Log("[System] 正在强行停止任务");
            foreach (PCL.ModLoader.LoaderBase Task in PCL.ModLoader.LoaderTaskbar.ToList())
                Task.Abort();
        }, "强行停止下载任务");
                }
                else
                {
                    return;
                }
            }
            // 关闭联机大厅
            // Await LobbyController.CloseAsync().ConfigureAwait(False)
            // 存储上次使用的档案编号
            PCL.ModProfile.SaveProfile();
            // 关闭
            PCL.ModBase.RunInUiWait(() =>
        {
            // 清理视频背景
            VideoBack.Stop();
            VideoBack.Source = (object)null;
            VideoBack.Close();
            IsHitTestVisible = false;
            if (PanBack.RenderTransform is null)
            {
                ;
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                   在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                   在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                Input:
                                Dim TransformPos As New Global.System.Windows.Media.TranslateTransform(0, 0)

                 */
                ;
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                   在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                   在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                Input:
                                Dim TransformRotate As New Global.System.Windows.Media.RotateTransform(0)

                 */
                ;
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                       在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                       在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                       在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                       在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                    Input:
                                                    Dim TransformScale As New Global.System.Windows.Media.ScaleTransform(1, 1)

                                     */
                PanBack.RenderTransform = new TransformGroup() { Children = new TransformCollection(new[] { TransformRotate, TransformPos, TransformScale }) };
                AniStart(new[] {
                    PCL.ModAnimation.AaOpacity(this, -Opacity, 140, 40, new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)),
                                        PCL.ModAnimation.AaDouble(i =>
                        {
                        TransformScale.ScaleX = Conversions.ToDouble(TransformScale.ScaleX + i);
                        TransformScale.ScaleY = Conversions.ToDouble(TransformScale.ScaleY + i);
                    }, 0.88d - TransformScale.ScaleX, 180),
                    PCL.ModAnimation.AaDouble(i => TransformPos.Y = Conversions.ToDouble(TransformPos.Y + i), 20d - TransformPos.Y, 180, 0, new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)),
                    PCL.ModAnimation.AaDouble(i => TransformRotate.Angle = Conversions.ToDouble(TransformRotate.Angle + i), 0.6d - TransformRotate.Angle, 180, 0, new PCL.ModAnimation.AniEaseInoutFluent(PCL.ModAnimation.AniEasePower.Weak)),
                                        PCL.ModAnimation.AaCode(() =>
                        {
                        IsHitTestVisible = false;
                        Top = -10000;
                        ShowInTaskbar = false;
                    }, 210),
                    PCL.ModAnimation.AaCode(() => EndProgramForce(force: false), 230)
            }, "Form Close");
            }
            else
            {
                EndProgramForce(force: false);
            }
            PCL.ModBase.Log("[System] 收到关闭指令");
        });
        }
        private static bool IsLogShown = false;
        public static async void EndProgramForce(PCL.ModBase.ProcessReturnValues ReturnCode = PCL.ModBase.ProcessReturnValues.Success, bool force = true)
        {
            // On Error Resume Next
            // 关闭联机大厅
            // Await LobbyController.CloseAsync().ConfigureAwait(False)
            PCL.ModBase.IsProgramEnded = true;
            PCL.ModAnimation.AniControlEnabled += 1;
            if (PCL.ModSecret.IsUpdateWaitingRestart)
                PCL.ModSecret.UpdateRestart(false);
            if (ReturnCode == PCL.ModBase.ProcessReturnValues.Exception)
            {
                if (!IsLogShown)
                {
                    PCL.ModBase.FeedbackInfo();
                    PCL.ModBase.Log("请在 https://github.com/PCL-Community/PCL2-CE/issues 提交错误报告，以便于社区解决此问题！（这也有可能是原版 PCL 的问题）");
                    IsLogShown = true;
                    PCL.ModBase.ShellOnly(LogWrapper.CurrentLogger.LogFiles.Last());
                }
                Thread.Sleep(500); // 防止 PCL 在记事本打开前就被掐掉
            }
            PCL.ModBase.Log("[System] 程序已退出，返回值：" + PCL.ModBase.GetStringFromEnum((Enum)ReturnCode));
            // If ReturnCode <> ProcessReturnValues.Success Then Environment.Exit(ReturnCode)
            // Process.GetCurrentProcess.Kill()
            Lifecycle.Shutdown(ReturnCode, force);
        }
        private void BtnTitleClose_Click(object sender, RoutedEventArgs e)
        {
            EndProgram(true);
        }

        // 移动
        private void FormDragMove(object sender, MouseButtonEventArgs e)
        {
            // On Error Resume Next
            if (Conversions.ToBoolean(((dynamic)sender).IsMouseDirectlyOver))
                DragMove();
        }

        // 改变大小
        /// <summary>
    /// 是否可以向注册表储存尺寸改变信息。以此避免初始化时误储存。
    /// </summary>
        public bool IsSizeSaveable = false;
        private void FormMain_SizeChanged()
        {
            if (IsSizeSaveable)
            {
                Config.UI.WindowHeight = Height;
                Config.UI.WindowWidth = Width;
            }
            if (BorderForm is not null)
            {
                RectForm.Rect = new Rect(0, 0, BorderForm.ActualWidth, BorderForm.ActualHeight);

                double formWidth = BorderForm.ActualWidth + 0.001d;
                double formHeight = BorderForm.ActualHeight + 0.001d;

                PanForm.Width = formWidth;
                PanForm.Height = formHeight;
                PanMain.Width = formWidth;

                if (PanTitle is not null)
                {
                    PanMain.Height = Math.Max(0, formHeight - PanTitle.ActualHeight);
                }
                else
                {
                    PanMain.Height = formHeight;
                }

                VideoBack.Width = formWidth;
                VideoBack.Height = formHeight;
            }
            if (WindowState == WindowState.Maximized)
                WindowState = WindowState.Normal; // 修复 #1938
        }

        // 标题栏改变大小
        private void PanTitle_SizeChanged()
        {
            if (PanTitleMain.ColumnDefinitions(0).ActualWidth - 30 <= 0)
            {
                PanTitleLeft.ColumnDefinitions(0).MaxWidth = 0;
            }
            else
            {
                PanTitleLeft.ColumnDefinitions(0).MaxWidth = PanTitleMain.ColumnDefinitions(0).ActualWidth - 30;
            }
        }

        // 最小化
        private void BtnTitleMin_Click()
        {
            WindowState = WindowState.Minimized;
        }
        #endregion

        #region 窗体事件
        private object Resizer;
        public void AddResizer()
        {
            this.ResizeMode = ResizeMode.CanResize;
            ((dynamic)Resizer).addResizerDown(ResizerB);
            ((dynamic)Resizer).addResizerLeft(ResizerL);
            ((dynamic)Resizer).addResizerLeftDown(ResizerLB);
            ((dynamic)Resizer).addResizerLeftUp(ResizerLT);
            ((dynamic)Resizer).addResizerRight(ResizerR);
            ((dynamic)Resizer).addResizerRightDown(ResizerRB);
            ((dynamic)Resizer).addResizerRightUp(ResizerRT);
            ((dynamic)Resizer).addResizerUp(ResizerT);
        }
        public void RemoveResizer()
        {
            this.ResizeMode = ResizeMode.NoResize;
            ((dynamic)Resizer).removeAllResizers();
        }

        // 按键事件
        private void FormMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.IsRepeat)
                return;
            // 调用弹窗：回车选择第一个，Esc 选择最后一个
            if (PanMsg.Children.Count > 0)
            {
                if (e.Key == Key.Enter)
                {
                    ((object)PanMsg.Children(0)).Btn1_Click();
                    return;
                }
                else if (e.Key == Key.Escape)
                {
                    object Msg = PanMsg.Children(0);
                    if (!(Msg is PCL.MyMsgInput) && !(Msg is PCL.MyMsgSelect) && Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(((dynamic)Msg).Btn3.Visibility, Visibility.Visible, false)))
                    {
                        ((dynamic)Msg).Btn3_Click();
                    }
                    else if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(((dynamic)Msg).Btn2.Visibility, Visibility.Visible, false)))
                    {
                        ((dynamic)Msg).Btn2_Click();
                    }
                    else
                    {
                        ((dynamic)Msg).Btn1_Click();
                    }
                    return;
                }
            }
            // 按 ESC 返回上一级
            if (e.Key == Key.Escape)
                TriggerPageBack();
            // 更改隐藏实例可见性
            if (e.Key == Key.F11 && PageCurrent == (PageStackData)PageType.InstanceSelect)
            {
                PCL.ModMain.FrmSelectRight.ShowHidden = !PCL.ModMain.FrmSelectRight.ShowHidden;
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
                return;
            }
            // 更改功能隐藏可见性
            if (e.Key == Key.F12)
            {
                PCL.PageSetupUI.HiddenForceShow = !PCL.PageSetupUI.HiddenForceShow;
                if (PCL.PageSetupUI.HiddenForceShow)
                {
                    PCL.ModMain.Hint("功能隐藏设置已暂时关闭！", PCL.ModMain.HintType.Finish);
                }
                else
                {
                    PCL.ModMain.Hint("功能隐藏设置已重新开启！", PCL.ModMain.HintType.Finish);
                }
                PCL.PageSetupUI.HiddenRefresh();
                return;
            }
            // 按 F5 刷新页面
            if (e.Key == Key.F5)
            {
                if (PageLeft is PCL.IRefreshable)
                    ((PCL.IRefreshable)PageLeft).Refresh();
                if (PageRight is PCL.IRefreshable)
                    ((PCL.IRefreshable)PageRight).Refresh();
                return;
            }
            // 调用启动游戏
            if (e.Key == Key.Enter && PageCurrent == (PageStackData)PageType.Launch)
            {
                if (PCL.ModMain.IsAprilEnabled && !PCL.ModMain.IsAprilGiveup)
                {
                    PCL.ModMain.Hint("木大！");
                }
                else
                {
                    PCL.ModMain.FrmLaunchLeft.LaunchButtonClick();
                }
            }
            // 修复按下 Alt 后误认为弹出系统菜单导致的冻结
            if (e.SystemKey == Key.LeftAlt || e.SystemKey == Key.RightAlt)
                e.Handled = true;
        }
        private void FormMain_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // 鼠标侧键返回上一级
            if (PCL.ModMain.FrmMain.PanMsg.Children.Count > 0 || PCL.ModMain.WaitingMyMsgBox.Any())
                return; // 弹窗中（#5513）
            if (e.ChangedButton == MouseButton.XButton1 || e.ChangedButton == MouseButton.XButton2)
                TriggerPageBack();
        }
        private void TriggerPageBack()
        {
            if (PageCurrent == (PageStackData)PageType.Download && PageCurrentSub == PageSubType.DownloadInstall && PCL.ModMain.FrmDownloadInstall.IsInSelectPage)
            {
                PCL.ModMain.FrmDownloadInstall.ExitSelectPage();
            }
            else if (PageCurrent == (PageStackData)PageType.InstanceSetup && PageCurrentSub == PageSubType.VersionInstall && PCL.ModMain.FrmInstanceInstall.IsInSelectPage)
            {
                PCL.ModMain.FrmInstanceInstall.ExitSelectPage();
            }
            else
            {
                PageBack();
            }
        }

        // 切回窗口
        private void FormMain_Activated()
        {
            try
            {
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("ToolDownloadClipboard")))
                    PCL.ModComp.CompClipboard.GetClipboardResource();
                if (PageCurrent == (PageStackData)PageType.InstanceSetup && PageCurrentSub == PageSubType.VersionMod)
                {
                    // Mod 管理自动刷新
                    PCL.ModMain.FrmInstanceMod.ReloadCompFileList();
                }
                else if (PageCurrent == (PageStackData)PageType.InstanceSetup && PageCurrentSub == PageSubType.VersionResourcePack)
                {
                    // 资源包管理自动刷新
                    if (PCL.ModMain.FrmInstanceResourcePack is not null)
                        PCL.ModMain.FrmInstanceResourcePack.ReloadCompFileList();
                }
                else if (PageCurrent == (PageStackData)PageType.InstanceSetup && PageCurrentSub == PageSubType.VersionShader)
                {
                    // 光影包管理自动刷新
                    if (PCL.ModMain.FrmInstanceShader is not null)
                        PCL.ModMain.FrmInstanceShader.ReloadCompFileList();
                }
                else if (PageCurrent == (PageStackData)PageType.InstanceSetup && PageCurrentSub == PageSubType.VersionSchematic)
                {
                    // 投影原理图管理自动刷新
                    if (PCL.ModMain.FrmInstanceSchematic is not null)
                        PCL.ModMain.FrmInstanceSchematic.ReloadCompFileList();
                }
                else if (PageCurrent == (PageStackData)PageType.InstanceSelect)
                {
                    // 实例选择自动刷新
                    PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.RunOnUpdated, MaxDepth: 1, ExtraPath: @"versions\");
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "切回窗口时出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        private IDataObject _HandleDrag_PrevData = default;
        private DragDropEffects _HandleDrag_PrevEffects = default;

        // 文件拖放
        private void HandleDrag(object sender, DragEventArgs e)
        {
            try
            {
                if (e.Handled && e.Effects != DragDropEffects.None)
                    return;
                // 缓存
                e.Handled = true;
                if (ReferenceEquals(e.Data, _HandleDrag_PrevData))
                {
                    e.Effects = _HandleDrag_PrevEffects;
                    return;
                }
                // 确定拖放效果
                e.Effects = DragDropEffects.None;
                if (e.Data.GetDataPresent(DataFormats.Text))
                {
                    string Str = Conversions.ToString(e.Data.GetData(DataFormats.Text));
                    if (Str.StartsWithF("authlib-injector:yggdrasil-server:"))
                    {
                        e.Effects = DragDropEffects.Copy;
                    }
                    else if (Str.StartsWithF("file:///"))
                    {
                        e.Effects = DragDropEffects.Copy;
                    }
                }
                else if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] Files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (Files is not null && Files.Length > 0)
                    {
                        e.Effects = DragDropEffects.Link;
                    }
                }
                _HandleDrag_PrevData = e.Data;
                _HandleDrag_PrevEffects = e.Effects;
                PCL.ModBase.Log("[System] 设置拖放类型：" + PCL.ModBase.GetStringFromEnum((Enum)e.Effects));
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "处理拖放时出错", PCL.ModBase.LogLevel.Feedback);
            }
        }
        private void FrmMain_Drop(object sender, DragEventArgs e)
        {
            try
            {
                if (e.Data.GetDataPresent(DataFormats.Text))
                {
                    // 获取文本
                    try
                    {
                        string Str = Conversions.ToString(e.Data.GetData(DataFormats.Text));
                        PCL.ModBase.Log("[System] 接受文本拖拽：" + Str);
                        if (Str.StartsWithF("authlib-injector:yggdrasil-server:"))
                        {
                            // Authlib 拖拽
                            e.Handled = true;
                            e.Effects = DragDropEffects.Copy;
                            string AuthlibServer = WebUtility.UrlDecode(Str.Substring("authlib-injector:yggdrasil-server:".Length));
                            PCL.ModBase.Log("[System] Authlib 拖拽：" + AuthlibServer);
                            if (!string.IsNullOrEmpty(new PCL.ValidateHttp().Validate(AuthlibServer)))
                            {
                                PCL.ModMain.Hint($"输入的 Authlib 验证服务器不符合网址格式（{AuthlibServer}）！", PCL.ModMain.HintType.Critical);
                                return;
                            }
                            if (PCL.ModMain.MyMsgBox($"是否要创建新的第三方验证档案？{Constants.vbCrLf}验证服务器地址：{AuthlibServer}", "创建新的第三方验证档案", "确定", "取消") == 2)
                                return;
                            PCL.ModProfile.SelectedProfile = (PCL.ModProfile.McProfile)null;
                            PCL.ModBase.RunInUi(() =>
                                {
                                    PCL.PageLoginAuth.DraggedAuthServer = AuthlibServer;
                                    PCL.ModMain.FrmLaunchLeft.RefreshPage(true, PCL.ModLaunch.McLoginType.Auth);
                                });
                            if (PageCurrent == (PageStackData)PageType.InstanceSetup && PageCurrentSub == PageSubType.VersionSetup)
                            {
                                // 正在服务器选项页，需要刷新设置项显示
                                PCL.ModMain.FrmInstanceSetup.Reload();
                            }
                        }
                        else if (Str.StartsWithF("file:///"))
                        {
                            // 文件拖拽（例如从浏览器下载窗口拖入）
                            string FilePath = WebUtility.UrlDecode(Str).Substring("file:///".Length).Replace("/", @"\");
                            e.Handled = true;
                            e.Effects = DragDropEffects.Copy;
                            FileDrag(new List<string>() { FilePath });
                        }
                    }
                    catch (Exception ex)
                    {
                        PCL.ModBase.Log(ex, "无法接取文本拖拽事件", PCL.ModBase.LogLevel.Developer);
                        return;
                    }
                }
                else if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    // 获取文件并检查
                    var FilePathRaw = e.Data.GetData(DataFormats.FileDrop);
                    if (FilePathRaw is null) // #2690
                    {
                        PCL.ModMain.Hint("请将文件解压后再拖入！", PCL.ModMain.HintType.Critical);
                        return;
                    }
                    e.Handled = true;
                    e.Effects = DragDropEffects.Link;
                    FileDrag((IEnumerable<string>)FilePathRaw);
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "接取拖拽事件失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        private void FileDrag(IEnumerable<string> FilePathList)
        {
            PCL.ModBase.RunInNewThread(() =>
        {
            string FilePath = FilePathList.First();
            PCL.ModBase.Log("[System] 接受文件拖拽：" + FilePath + (FilePathList.Any() ? $" 等 {FilePathList.Count()} 个文件" : ""), PCL.ModBase.LogLevel.Developer);
            // 基础检查
            if (Directory.Exists(FilePathList.First()) && !File.Exists(FilePathList.First()))
            {
                PCL.ModMain.Hint("请拖入一个文件，而非文件夹！", PCL.ModMain.HintType.Critical);
                return;
            }
            else if (!File.Exists(FilePathList.First()))
            {
                PCL.ModMain.Hint("拖入的文件不存在：" + FilePathList.First(), PCL.ModMain.HintType.Critical);
                return;
            }
            // 多文件拖拽
            if (FilePathList.Count() > 1)
            {
                // 检查是否为同类型文件
                string FirstExtension = FilePathList.First().AfterLast(".").ToLower();
                bool AllSameType = FilePathList.All(f => (f.AfterLast(".").ToLower() ?? "") == (FirstExtension ?? ""));

                if (AllSameType && new[] { "jar", "litemod", "disabled", "old", "litematic", "nbt", "schematic", "schem" }.Contains(FirstExtension))
                {
                }
                // 允许同类型的 Mod 文件或投影文件批量拖拽
                else
                {
                    PCL.ModMain.Hint("一次请只拖入相同类型的文件！", PCL.ModMain.HintType.Critical);
                    return;
                }
            }
            // 主页
            string Extension = FilePath.AfterLast(".").ToLower();
            if (Extension == "xaml")
            {
                PCL.ModBase.Log("[System] 文件后缀为 XAML，作为主页加载");
                if (File.Exists(PCL.ModBase.ExePath + @"PCL\Custom.xaml"))
                {
                    if (PCL.ModMain.MyMsgBox("已存在一个主页文件，是否要将它覆盖？", "覆盖确认", "覆盖", "取消") == 2)
                    {
                        return;
                    }
                }
                PCL.ModBase.CopyFile(FilePath, PCL.ModBase.ExePath + @"PCL\Custom.xaml");
                PCL.ModBase.RunInUi(() =>
        {
                    PCL.ModBase.Setup.Set("UiCustomType", 1);
                    PCL.ModMain.FrmLaunchRight.ForceRefresh();
                    PCL.ModMain.Hint("已加载主页自定义文件！", PCL.ModMain.HintType.Finish);
                });
                return;
            }
            // 安装 Mod
            if (PCL.PageInstanceCompResource.InstallMods(FilePathList))
                return;
            // 安装投影文件
            if (new[] { "litematic", "nbt", "schematic", "schem" }.Contains(Extension))
            {
                PCL.ModBase.Log($"[System] 文件为 {Extension} 格式，尝试作为原理图安装");
                // 获取当前文件夹路径（如果在资源管理页面）
                string targetFolderPath = null;
                if (PageCurrent == (PageStackData)PageType.InstanceSetup && PageCurrentSub == PageSubType.VersionSchematic && PCL.ModMain.FrmInstanceSchematic is not null && PCL.ModMain.FrmInstanceSchematic is PCL.PageInstanceCompResource)
                {
                    targetFolderPath = PCL.ModMain.FrmInstanceSchematic.CurrentFolderPath;
                }
                PCL.PageInstanceCompResource.InstallCompFiles(FilePathList, PCL.ModComp.CompType.Schematic, targetFolderPath);
                return;
            }
            // 处理资源安装
            if (PageCurrent == (PageStackData)PageType.InstanceSetup && new[] { "zip" }.Any(i => (i ?? "") == (Extension ?? "")))
            {
                switch (PageCurrentSub)
                {
                    case PageSubType.VersionWorld:
                        {
                            string DestFolder = PCL.PageInstanceLeft.Instance.PathIndie + @"saves\" + PCL.ModBase.GetFileNameWithoutExtentionFromPath(FilePath);
                            if (Directory.Exists(DestFolder))
                            {
                                PCL.ModMain.Hint("发现同名文件夹，无法粘贴：" + DestFolder, PCL.ModMain.HintType.Critical);
                                return;
                            }
                            PCL.ModBase.ExtractFile(FilePath, DestFolder);
                            PCL.ModMain.Hint($"已导入 {PCL.ModBase.GetFileNameWithoutExtentionFromPath(FilePath)}", PCL.ModMain.HintType.Finish);
                            if (PCL.ModMain.FrmInstanceSaves is not null)
                                PCL.ModBase.RunInUi(() => PCL.ModMain.FrmInstanceSaves.Reload());
                            return;
                        }
                    case PageSubType.VersionResourcePack:
                        {
                            string DestFile = PCL.PageInstanceLeft.Instance.PathIndie + @"resourcepacks\" + PCL.ModBase.GetFileNameFromPath(FilePath);
                            if (File.Exists(DestFile))
                            {
                                PCL.ModMain.Hint("已存在同名文件：" + DestFile, PCL.ModMain.HintType.Critical);
                                return;
                            }
                            PCL.ModBase.CopyFile(FilePath, DestFile);
                            PCL.ModMain.Hint($"已导入 {PCL.ModBase.GetFileNameFromPath(FilePath)}", PCL.ModMain.HintType.Finish);
                            if (PCL.ModMain.FrmInstanceResourcePack is not null)
                                PCL.ModBase.RunInUi(() => PCL.ModMain.FrmInstanceResourcePack.ReloadCompFileList());
                            return;
                        }
                    case PageSubType.VersionShader:
                        {
                            string DestFile = PCL.PageInstanceLeft.Instance.PathIndie + @"shaderpacks\" + PCL.ModBase.GetFileNameFromPath(FilePath);
                            if (File.Exists(DestFile))
                            {
                                PCL.ModMain.Hint("已存在同名文件：" + DestFile, PCL.ModMain.HintType.Critical);
                                return;
                            }
                            PCL.ModBase.CopyFile(FilePath, DestFile);
                            PCL.ModMain.Hint($"已导入 {PCL.ModBase.GetFileNameFromPath(FilePath)}", PCL.ModMain.HintType.Finish);
                            if (PCL.ModMain.FrmInstanceShader is not null)
                                PCL.ModBase.RunInUi(() => PCL.ModMain.FrmInstanceShader.ReloadCompFileList());
                            return;
                        }
                }
            }
            // 处理投影文件
            if (PageCurrent == (PageStackData)PageType.InstanceSetup && new[] { "litematic", "nbt", "schematic", "schem" }.Contains(Extension) && PageCurrentSub == PageSubType.VersionSchematic)
            {
                string DestFile = PCL.PageInstanceLeft.Instance.PathIndie + @"schematics\" + PCL.ModBase.GetFileNameFromPath(FilePath);
                if (File.Exists(DestFile))
                {
                    PCL.ModMain.Hint("已存在同名文件：" + DestFile, PCL.ModMain.HintType.Critical);
                    return;
                }
                Directory.CreateDirectory(PCL.PageInstanceLeft.Instance.PathIndie + @"schematics\");
                PCL.ModBase.CopyFile(FilePath, DestFile);
                PCL.ModMain.Hint($"已导入 {PCL.ModBase.GetFileNameFromPath(FilePath)}", PCL.ModMain.HintType.Finish);
                if (PCL.ModMain.FrmInstanceSchematic is not null)
                    PCL.ModBase.RunInUi(() => PCL.ModMain.FrmInstanceSchematic.ReloadCompFileList());
                return;
            }
            // 安装整合包
            if (new[] { "zip", "rar", "mrpack" }.Any(t => (t ?? "") == (Extension ?? ""))) // 部分压缩包是 zip 格式但后缀为 rar，总之试一试
            {
                PCL.ModBase.Log("[System] 文件为压缩包，尝试作为整合包安装");
                try
                {
                    PCL.ModModpack.ModpackInstall(FilePath);
                    return;
                }
                catch (PCL.ModBase.CancelledException ex)
                {
                    return; // 用户主动取消
                }
                catch (Exception ex)
                {
                    // 安装失败，继续往后尝试
                }
            }
            if (new[] { "zip", "rar" }.Any(t => (t ?? "") == (Extension ?? "")))
            {
                PCL.ModBase.Log("[System] 文件为压缩包，尝试作为存档分析");
                try
                {
                    PCL.ModWorld.ReadWorld(FilePath);
                    return;
                }
                catch (PCL.ModBase.CancelledException ex)
                {
                    return; // 是存档，但是损坏了
                }
                catch (Exception ex)
                {
                    // 不是存档（或遇到了其他问题），继续往后尝试
                }
            }
            // 错误报告分析
            do
            {
                try
                {
                    PCL.ModBase.Log("[System] 尝试进行错误报告分析");
                    var Analyzer = new PCL.CrashAnalyzer(PCL.ModBase.GetUuid());
                    Analyzer.Import(FilePath);
                    if (!Analyzer.Prepare())
                        break;
                    Analyzer.Analyze();
                    Analyzer.Output(true, new List<string>());
                    return;
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "自主错误报告分析失败", PCL.ModBase.LogLevel.Feedback);
                }
            }
            while (false);
            // 未知操作
            PCL.ModMain.Hint("PCL 无法确定应当执行的文件拖拽操作……");
        }, "文件拖拽");
        }

        // 接受到 Windows 窗体事件
        public bool IsSystemTimeChanged = false;
        private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
        {
            if (msg == 30)
            {
                var NowDate = DateTime.Now;
                if (NowDate.Date == PCL.ModBase.ApplicationOpenTime.Date)
                {
                    PCL.ModBase.Log("[System] 系统时间微调为：" + NowDate.ToLongDateString() + " " + NowDate.ToLongTimeString());
                    IsSystemTimeChanged = false;
                }
                else
                {
                    PCL.ModBase.Log("[System] 系统时间修改为：" + NowDate.ToLongDateString() + " " + NowDate.ToLongTimeString());
                    IsSystemTimeChanged = true;
                }
            }
            else if (msg == 400 * 16 + 2)
            {
                PCL.ModBase.Log("[System] 收到置顶信息：" + hwnd.ToInt64());
                if (!IsWindowLoadFinished)
                {
                    PCL.ModBase.Log("[System] 窗口尚未加载完成，忽略置顶请求");
                    return nint.Zero;
                }
                ShowWindowToTop();
                handled = true;
            }
            else if (msg == 26) // WM_SETTINGCHANGE
            {
                if (Marshal.PtrToStringAuto(lParam) == "ImmersiveColorSet")
                {
                    PCL.ModBase.Log($"[System] 系统主题更改，深色模式：{SystemTheme.IsSystemInDarkMode()}");
                    if (Operators.ConditionalCompareObjectEqual(PCL.ModBase.Setup.Get("UiDarkMode"), 2, false) & PCL.ModSecret.IsDarkMode != SystemTheme.IsSystemInDarkMode())
                    {
                        PCL.ModSecret.IsDarkMode = SystemTheme.IsSystemInDarkMode();
                        PCL.ModSecret.ThemeRefresh();
                    }
                }
            }

            return nint.Zero;
        }

        // 窗口隐藏与置顶
        private bool _Hidden = false;
        public bool Hidden
        {
            get
            {
                return _Hidden;
            }
            set
            {
                if (_Hidden == value)
                    return;
                _Hidden = value;
                if (value)
                {
                    // 隐藏
                    Strings.Left -= 10000;
                    ShowInTaskbar = false;
                    Visibility = Visibility.Hidden;
                    PCL.ModBase.Log("[System] 窗口已隐藏，位置：(" + Strings.Left + "," + Top + ")");
                }
                else
                {
                    // 取消隐藏
                    if (Strings.Left < (double)-2000)
                        Strings.Left += 10000;
                    ShowWindowToTop();
                }
            }
        }
        // 解决龙猫的非通用实现史山
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (Hidden)
                Hidden = false;
        }
        /// <summary>
    /// 把当前窗口拖到最前面。
    /// </summary>
        public void ShowWindowToTop()
        {
            PCL.ModBase.RunInUi(() =>
        {
            // 这一坨乱七八糟的，别改，改了指不定就炸了，自己电脑还复现不出来
            Visibility = Visibility.Visible;
            ShowInTaskbar = true;
            WindowState = WindowState.Normal;
            Hidden = false;
            Topmost = true; // 偶尔 SetForegroundWindow 失效
            Topmost = false;
            PCL.ModMain.SetForegroundWindow(PCL.ModBase.FrmHandle);
            Focus();
            PCL.ModBase.Log($"[System] 窗口已置顶，位置：({Strings.Left}, {Top}), {Width} x {Height}");
        });
        }
        // 背景视频循环播放
        private void VideoEnded(object sender, RoutedEventArgs e)
        {
            VideoBack.Position = TimeSpan.Zero;
            VideoBack.Play();
        }
        // 最小化时暂停背景视频
        private void WindowStateChanged(object sender, EventArgs e)
        {
            switch (this.WindowState)
            {
                case WindowState.Minimized:
                    {
                        PCL.ModVideoBack.IsMinimized = true;
                        PCL.ModVideoBack.VideoPause();
                        break;
                    }
                case WindowState.Normal:
                    {
                        PCL.ModVideoBack.IsMinimized = false;
                        PCL.ModVideoBack.VideoPlay();
                        break;
                    }
            }
        }

        #endregion

        #region 切换页面

        // 页面种类与属性
        // 注意，这一枚举在 “切换页面” EventType 中调用，应视作公开 API 的一部分
        /// <summary>
    /// 页面种类。
    /// </summary>
        public enum PageType
        {
            /// <summary>
        /// 启动。
        /// </summary>
            Launch = 0,
            /// <summary>
        /// 下载。
        /// </summary>
            Download = 1,
            /// <summary>
        /// 联机。
        /// </summary>
            Link = 2,
            /// <summary>
        /// 设置。
        /// </summary>
            Setup = 3,
            /// <summary>
        /// 更多。
        /// </summary>
            Other = 4,
            /// <summary>
        /// 实例选择。这是一个副页面。
        /// </summary>
            InstanceSelect = 5,
            /// <summary>
        /// 任务管理。这是一个副页面。
        /// </summary>
            TaskManager = 6,
            /// <summary>
        /// 实例设置。这是一个副页面。
        /// </summary>
            InstanceSetup = 7,
            /// <summary>
        /// 资源工程详情。这是一个副页面。
        /// </summary>
            CompDetail = 8,
            /// <summary>
        /// 帮助详情。这是一个副页面。
        /// </summary>
            HelpDetail = 9,
            /// <summary>
        /// 游戏实时日志。这是一个副页面。
        /// </summary>
            GameLog = 10,
            /// <summary>
        /// Java 管理，这是一个副页面。
        /// </summary>
            SetupJava = 11,
            /// <summary>
        /// 存档详细管理，这是一个副页面。
        /// </summary>
            VersionSaves = 12,
            /// <summary>
        /// 主页市场，这是一个副页面。
        /// </summary>
            HomePageMarket = 13
        }
        /// <summary>
    /// 次要页面种类。其数值必须与 StackPanel 中的下标一致。
    /// </summary>
        public enum PageSubType
        {
            Default = 0,
            DownloadInstall = 1,
            DownloadMod = 2,
            DownloadPack = 3,
            DownloadDataPack = 4,
            DownloadResourcePack = 5,
            DownloadShader = 6,
            DownloadWorld = 7,
            DownloadCompFavorites = 8,
            SetupLaunch = 0,
            SetupUI = 1,
            SetupSystem = 2,
            SetupLink = 3,
            LinkLobby = 1,
            LinkSetup = 4,
            LinkHelp = 5,
            LinkFeedback = 6,
            OtherHelp = 0,
            OtherAbout = 1,
            OtherTest = 2,
            OtherFeedback = 3,
            OtherVote = 4,
            OtherLog = 5,
            VersionOverall = 0,
            VersionSetup = 1,
            VersionExport = 2,
            VersionWorld = 3,
            VersionScreenshot = 4,
            VersionMod = 5,
            VersionModDisabled = 6,
            VersionResourcePack = 7,
            VersionShader = 8,
            VersionSchematic = 9,
            VersionInstall = 10,
            VersionServer = 11,
            VersionSavesInfo = 0,
            VersionSavesBackup = 1
        }
        /// <summary>
    /// 获取次级页面的名称。若并非次级页面则返回空字符串，故可以以此判断是否为次级页面。
    /// </summary>
        private string PageNameGet(PageStackData Stack)
        {
            switch (Stack.Page)
            {
                case PageType.InstanceSelect:
                    {
                        return "实例选择";
                    }
                case PageType.TaskManager:
                    {
                        return "任务管理";
                    }
                case PageType.GameLog:
                    {
                        return "实时日志";
                    }
                case PageType.InstanceSetup:
                    {
                        return "实例设置 - " + (PCL.PageInstanceLeft.Instance is null ? "未知实例" : PCL.PageInstanceLeft.Instance.Name);
                    }
                case PageType.CompDetail:
                    {
                        return "资源下载 - " + ((PCL.ModComp.CompProject)Stack.Additional(0)).TranslatedName;
                    }
                case PageType.HelpDetail:
                    {
                        return ((PCL.ModMain.HelpEntry)Stack.Additional(0)).Title;
                    }
                case PageType.SetupJava:
                    {
                        return "Java 管理";
                    }
                case PageType.VersionSaves:
                    {
                        return $"存档管理 - {PCL.ModBase.GetFolderNameFromPath(Conversions.ToString(Stack.Additional))}";
                    }
                case PageType.HomePageMarket:
                    {
                        return "主页市场";
                    }

                default:
                    {
                        return "";
                    }
            }
        }
        /// <summary>
    /// 刷新次级页面的名称。
    /// </summary>
        public void PageNameRefresh(PageStackData Type)
        {
            LabTitleInner.Text = PageNameGet(Type);
        }
        /// <summary>
    /// 刷新次级页面的名称。
    /// </summary>
        public void PageNameRefresh()
        {
            PageNameRefresh(PageCurrent);
        }

        // 页面状态存储
        /// <summary>
    /// 当前的主页面。
    /// </summary>
        public PageStackData PageCurrent = (PageStackData)PageType.Launch;
        /// <summary>
    /// 上一个主页面。
    /// </summary>
        public PageStackData PageLast = (PageStackData)PageType.Launch;
        /// <summary>
    /// 当前的子页面。
    /// </summary>
        public PageSubType PageCurrentSub
        {
            get
            {
                switch (PageCurrent)
                {
                    case 1:
                        {
                            if (PCL.ModMain.FrmDownloadLeft is null)
                                PCL.ModMain.FrmDownloadLeft = new PCL.PageDownloadLeft();
                            return PCL.ModMain.FrmDownloadLeft.PageID;
                        }

                    case 3:
                        {
                            if (PCL.ModMain.FrmSetupLeft is null)
                                PCL.ModMain.FrmSetupLeft = new PCL.PageSetupLeft();
                            return PCL.ModMain.FrmSetupLeft.PageID;
                        }

                    case 4:
                        {
                            if (PCL.ModMain.FrmOtherLeft is null)
                                PCL.ModMain.FrmOtherLeft = new PCL.PageOtherLeft();
                            return PCL.ModMain.FrmOtherLeft.PageID;
                        }

                    case 7:
                        {
                            if (PCL.ModMain.FrmInstanceLeft is null)
                                PCL.ModMain.FrmInstanceLeft = new PCL.PageInstanceLeft();
                            return PCL.ModMain.FrmInstanceLeft.PageID;
                        }

                    default:
                        {
                            return 0; // 没有子页面
                        }
                }
            }
        }
        /// <summary>
    /// 上层页面的编号堆栈，用于返回。
    /// </summary>
        public List<PageStackData> PageStack = new List<PageStackData>();
        public class PageStackData
        {

            public PageType Page;
            public object Additional;

            public override bool Equals(object other)
            {
                if (other is null)
                    return false;
                if (other is PageStackData)
                {
                    PageStackData PageOther = (PageStackData)other;
                    if (Page != PageOther.Page)
                        return false;
                    if (Additional is null)
                    {
                        return PageOther.Additional is null;
                    }
                    else
                    {
                        return PageOther.Additional is not null && Additional.Equals(PageOther.Additional);
                    }
                }
                else if (other is int)
                {
                    if (Conversions.ToBoolean(Operators.ConditionalCompareObjectNotEqual(Page, other, false)))
                        return false;
                    return Additional is null;
                }
                else
                {
                    return false;
                }
            }
            public static bool operator ==(PageStackData left, PageStackData right)
            {
                return EqualityComparer<PageStackData>.Default.Equals(left, right);
            }
            public static bool operator !=(PageStackData left, PageStackData right)
            {
                return !(left == right);
            }
            public static implicit operator PageStackData(PageType Value)
            {
                return new PageStackData() { Page = Value };
            }
            public static implicit operator PageType(PageStackData Value)
            {
                return Value.Page;
            }
        }
        public PCL.MyPageLeft PageLeft;
        public PCL.MyPageRight PageRight;

        // 引发实际页面切换的入口
        private bool IsChangingPage = false;
        /// <summary>
    /// 切换页面，并引起对应选择 UI 的改变。
    /// </summary>
        public void PageChange(PageStackData Stack, PageSubType SubType = PageSubType.Default)
        {
            if (string.IsNullOrEmpty(PageNameGet(Stack)))
            {
                // 切换到主页面
                PageChangeExit();
                IsChangingPage = true; // 防止下面的勾选直接触发了 PageChangeActual
                ((PCL.MyRadioButton)PanTitleSelect.Children(Stack)).SetChecked(true, true, string.IsNullOrEmpty(PageNameGet(PageCurrent)));
                IsChangingPage = false;
                switch (Stack.Page)
                {
                    case PageType.Download:
                        {
                            if (PCL.ModMain.FrmDownloadLeft is null)
                                PCL.ModMain.FrmDownloadLeft = new PCL.PageDownloadLeft();
                            foreach (var item in PCL.ModMain.FrmDownloadLeft.PanItem.Children)
                            {
                                if (object.ReferenceEquals(item.GetType(), typeof(PCL.MyListItem)) && PCL.ModBase.Val(((dynamic)item).tag) == (double)SubType)
                                {
                                    ((PCL.MyListItem)item).SetChecked(true, true, Stack == PageCurrent);
                                    break;
                                }
                            }

                            break;
                        }
                    case PageType.Setup:
                        {
                            if (PCL.ModMain.FrmSetupLeft is null)
                                PCL.ModMain.FrmSetupLeft = new PCL.PageSetupLeft();
                            ((PCL.MyListItem)PCL.ModMain.FrmSetupLeft.PanItem.Children[(int)SubType]).SetChecked(true, true, Stack == PageCurrent);
                            break;
                        }
                    case PageType.Other:
                        {
                            if (PCL.ModMain.FrmOtherLeft is null)
                                PCL.ModMain.FrmOtherLeft = new PCL.PageOtherLeft();
                            ((PCL.MyListItem)PCL.ModMain.FrmOtherLeft.PanItem.Children[(int)SubType]).SetChecked(true, true, Stack == PageCurrent);
                            break;
                        }
                }
                PageChangeActual(Stack, SubType);
            }
            else
            {
                // 切换到次页面
                switch (Stack.Page)
                {
                    case PageType.InstanceSetup:
                        {
                            if (PCL.ModMain.FrmInstanceLeft is null)
                                PCL.ModMain.FrmInstanceLeft = new PCL.PageInstanceLeft();
                            foreach (var item in PCL.ModMain.FrmInstanceLeft.PanItem.Children)
                            {
                                if (object.ReferenceEquals(item.GetType(), typeof(PCL.MyListItem)) && PCL.ModBase.Val(((dynamic)item).tag) == (double)SubType)
                                {
                                    ((PCL.MyListItem)item).SetChecked(true, true, Stack == PageCurrent);
                                    break;
                                }
                            }

                            break;
                        }
                    case PageType.VersionSaves:
                        {
                            if (PCL.ModMain.FrmInstanceSavesLeft is null)
                                PCL.ModMain.FrmInstanceSavesLeft = new PCL.PageInstanceSavesLeft();
                            foreach (var item in PCL.ModMain.FrmInstanceSavesLeft.PanItem.Children)
                            {
                                if (object.ReferenceEquals(item.GetType(), typeof(PCL.MyListItem)) && PCL.ModBase.Val(((dynamic)item).tag) == (double)SubType)
                                {
                                    ((PCL.MyListItem)item).SetChecked(true, true, Stack == PageCurrent);
                                    break;
                                }
                            }

                            break;
                        }
                }
                PageChangeActual(Stack, SubType);
            }
        }
        /// <summary>
    /// 通过点击导航栏改变页面。
    /// </summary>
        private void BtnTitleSelect_Click(PCL.MyRadioButton sender, bool raiseByMouse)
        {
            if (IsChangingPage)
                return;
            PageChangeActual((PageStackData)PCL.ModBase.Val(sender.Tag));
        }
        /// <summary>
    /// 通过点击返回按钮或手动触发返回来改变页面。
    /// </summary>
        public void PageBack()
        {
            if (PageStack.Any())
            {
                PageChangeActual(PageStack[0]);
            }
            else
            {
                PageChange((PageStackData)PageType.Launch);
            }
        }

        // 实际处理页面切换
        /// <summary>
    /// 切换现有页面的实际方法。
    /// </summary>
        private void PageChangeActual(PageStackData Stack, PageSubType SubType = -1)
        {
            if (PageCurrent == Stack && (PageCurrentSub == SubType || (int)SubType == -1))
                return;
            PCL.ModAnimation.AniControlEnabled += 1;
            try
            {

                #region 子页面处理
                string PageName = PageNameGet(Stack);
                if (string.IsNullOrEmpty(PageName))
                {
                    // 即将切换到一个顶级页面
                    PageChangeExit();
                }
                // 即将切换到一个子页面
                else if (PageStack.Any())
                {
                    // 子页面 → 另一个子页面，更新
                    AniStart(new[] { PCL.ModAnimation.AaOpacity(LabTitleInner, -LabTitleInner.Opacity, 130), PCL.ModAnimation.AaCode(() => LabTitleInner.Text = PageName, After: true), PCL.ModAnimation.AaOpacity(LabTitleInner, 1, 150, 30) }, "FrmMain Titlebar SubLayer");
                    if (PageStack.Contains(Stack))
                    {
                        // 返回到更上层的子页面
                        while (PageStack.Contains(Stack))
                            PageStack.RemoveAt(0);
                    }
                    else
                    {
                        // 进入更深层的子页面
                        PageStack.Insert(0, PageCurrent);
                    }
                }
                else
                {
                    // 主页面 → 子页面，进入
                    PanTitleInner.Visibility = Visibility.Visible;
                    PanTitleMain.IsHitTestVisible = false;
                    PanTitleInner.IsHitTestVisible = true;
                    PageNameRefresh(Stack);
                    AniStart(new[] { PCL.ModAnimation.AaOpacity(PanTitleMain, -PanTitleMain.Opacity, 150), PCL.ModAnimation.AaX(PanTitleMain, 12 - PanTitleMain.Margin.Left, 150, Ease: new PCL.ModAnimation.AniEaseInFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaOpacity(PanTitleInner, 1 - PanTitleInner.Opacity, 150, 200), PCL.ModAnimation.AaX(PanTitleInner, -PanTitleInner.Margin.Left, 350, 200, new PCL.ModAnimation.AniEaseOutBack()), PCL.ModAnimation.AaCode(() => PanTitleMain.Visibility = Visibility.Collapsed, After: true) }, "FrmMain Titlebar FirstLayer");
                    PageStack.Insert(0, PageCurrent);
                }
                #endregion

                #region 实际更改页面框架 UI
                PageLast = PageCurrent;
                PageCurrent = Stack;
                switch (Stack.Page)
                {
                    case PageType.Launch: // 启动
                        {
                            this.PageChangeAnim(PCL.ModMain.FrmLaunchLeft, PCL.ModMain.FrmLaunchRight);
                            break;
                        }
                    case PageType.Download: // 下载
                        {
                            if (PCL.ModMain.FrmDownloadLeft is null)
                                PCL.ModMain.FrmDownloadLeft = new PCL.PageDownloadLeft();
                            // PageGet 方法会在未设置 SubType 时指定默认值，并建立相关页面的实例
                            this.PageChangeAnim(PCL.ModMain.FrmDownloadLeft, (FrameworkElement)PCL.ModMain.FrmDownloadLeft.PageGet(SubType));
                            break;
                        }
                    case PageType.Link: // 联机
                        {
                            if (PCL.ModMain.FrmLinkLeft is null)
                                PCL.ModMain.FrmLinkLeft = new PCL.PageLinkLeft();
                            this.PageChangeAnim(PCL.ModMain.FrmLinkLeft, (FrameworkElement)PCL.ModMain.FrmLinkLeft.PageGet(SubType));
                            break;
                        }
                    case PageType.Setup: // 设置
                        {
                            if (PCL.ModMain.FrmSetupLeft is null)
                                PCL.ModMain.FrmSetupLeft = new PCL.PageSetupLeft();
                            this.PageChangeAnim(PCL.ModMain.FrmSetupLeft, (FrameworkElement)PCL.ModMain.FrmSetupLeft.PageGet(SubType));
                            break;
                        }
                    case PageType.SetupJava: // Java 设置
                        {
                            PCL.ModMain.FrmSetupJava = PCL.ModMain.FrmSetupJava ?? new PCL.PageSetupJava();
                            this.PageChangeAnim(new PCL.MyPageLeft(), PCL.ModMain.FrmSetupJava);
                            break;
                        }
                    case PageType.Other: // 更多
                        {
                            if (PCL.ModMain.FrmOtherLeft is null)
                                PCL.ModMain.FrmOtherLeft = new PCL.PageOtherLeft();
                            this.PageChangeAnim(PCL.ModMain.FrmOtherLeft, (FrameworkElement)PCL.ModMain.FrmOtherLeft.PageGet(SubType));
                            break;
                        }
                    case PageType.GameLog: // 实时日志
                        {
                            if (PCL.ModMain.FrmLogLeft is null)
                                PCL.ModMain.FrmLogLeft = new PCL.PageLogLeft();
                            if (PCL.ModMain.FrmLogLeft is null)
                                PCL.ModMain.FrmLogRight = new PCL.PageLogRight();
                            this.PageChangeAnim(PCL.ModMain.FrmLogLeft, PCL.ModMain.FrmLogRight);
                            break;
                        }
                    case PageType.InstanceSelect: // 实例选择
                        {
                            if (PCL.ModMain.FrmSelectLeft is null)
                                PCL.ModMain.FrmSelectLeft = new PCL.PageSelectLeft();
                            if (PCL.ModMain.FrmSelectRight is null)
                                PCL.ModMain.FrmSelectRight = new PCL.PageSelectRight();
                            this.PageChangeAnim(PCL.ModMain.FrmSelectLeft, PCL.ModMain.FrmSelectRight);
                            break;
                        }
                    case PageType.TaskManager: // 任务管理
                        {
                            if (PCL.ModMain.FrmSpeedLeft is null)
                                PCL.ModMain.FrmSpeedLeft = new PCL.PageSpeedLeft();
                            if (PCL.ModMain.FrmSpeedRight is null)
                                PCL.ModMain.FrmSpeedRight = new PCL.PageSpeedRight();
                            this.PageChangeAnim(PCL.ModMain.FrmSpeedLeft, PCL.ModMain.FrmSpeedRight);
                            break;
                        }
                    case PageType.InstanceSetup: // 实例设置
                        {
                            if (PCL.ModMain.FrmInstanceLeft is null)
                                PCL.ModMain.FrmInstanceLeft = new PCL.PageInstanceLeft();
                            this.PageChangeAnim(PCL.ModMain.FrmInstanceLeft, (FrameworkElement)PCL.ModMain.FrmInstanceLeft.PageGet(SubType));
                            break;
                        }
                    case PageType.CompDetail: // Mod 信息
                        {
                            if (PCL.ModMain.FrmDownloadCompDetail is null)
                                PCL.ModMain.FrmDownloadCompDetail = new PCL.PageDownloadCompDetail();
                            this.PageChangeAnim(new PCL.MyPageLeft(), PCL.ModMain.FrmDownloadCompDetail);
                            break;
                        }
                    case PageType.HelpDetail: // 帮助详情
                        {
                            this.PageChangeAnim(new PCL.MyPageLeft(), (FrameworkElement)Stack.Additional(1));
                            break;
                        }
                    case PageType.VersionSaves: // 存档管理
                        {
                            if (PCL.ModMain.FrmInstanceSavesLeft is null)
                                PCL.ModMain.FrmInstanceSavesLeft = new PCL.PageInstanceSavesLeft();
                            PCL.PageInstanceSavesLeft.CurrentSave = Conversions.ToString(Stack.Additional);
                            this.PageChangeAnim(PCL.ModMain.FrmInstanceSavesLeft, (FrameworkElement)PCL.ModMain.FrmInstanceSavesLeft.PageGet(SubType));
                            break;
                        }
                    case PageType.HomePageMarket: // 主页市场
                        {
                            PCL.ModMain.FrmHomePageMarket = PCL.ModMain.FrmHomePageMarket ?? new PCL.PageHomepageMarket();
                            this.PageChangeAnim(new PCL.MyPageLeft(), PCL.ModMain.FrmHomePageMarket);
                            break;
                        }
                }
                #endregion

                #region 设置为最新状态
                BtnExtraDownload.ShowRefresh();
                BtnExtraApril.ShowRefresh();
                #endregion

                PCL.ModBase.Log("[Control] 切换主要页面：" + PCL.ModBase.GetStringFromEnum(Stack) + ", " + ((int)SubType).ToString());
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "切换主要页面失败（ID " + ((int)PageCurrent.Page).ToString() + "）", PCL.ModBase.LogLevel.Feedback);
            }
            finally
            {
                PCL.ModAnimation.AniControlEnabled -= 1;
            }
        }
        private void PageChangeAnim(FrameworkElement TargetLeft, FrameworkElement TargetRight)
        {
            PCL.ModAnimation.AniStop("FrmMain LeftChange");
            PCL.ModAnimation.AniStop("PageLeft PageChange"); // 停止左边栏变更导致的右页面切换动画，防止它与本动画一起触发多次 PageOnEnter
            PCL.ModAnimation.AniControlEnabled += 1;
            // 清除新页面关联性
            if (!(TargetLeft.Parent == null))
                TargetLeft.SetValue(ContentPresenter.ContentProperty, null);
            if (!(TargetRight == null) && !(TargetRight.Parent == null))
                TargetRight.SetValue(ContentPresenter.ContentProperty, null);
            PageLeft = (PCL.MyPageLeft)TargetLeft;
            PageRight = (PCL.MyPageRight)TargetRight;
            // 触发页面通用动画
            ((PCL.MyPageLeft)PanMainLeft.Child).TriggerHideAnimation();
            ((PCL.MyPageRight)PanMainRight.Child).PageOnExit();
            PCL.ModAnimation.AniControlEnabled -= 1;
            // 执行动画
            AniStart(new[] {
                        PCL.ModAnimation.AaCode(() =>
                {
                PCL.ModAnimation.AniControlEnabled += 1;
                // 把新页面添加进容器
                PanMainLeft.Child = PageLeft;
                PageLeft.Opacity = 0d;
                PanMainLeft.Background = (object)null;
                PCL.ModAnimation.AniControlEnabled -= 1;
                PCL.ModBase.RunInUi(() => PanMainLeft_Resize(PanMainLeft.ActualWidth), true);
            }, 110),
                        PCL.ModAnimation.AaCode(() =>
                {
                // 延迟触发页面通用动画，以使得在 Loaded 事件中加载的控件得以处理
                PageLeft.Opacity = 1d;
                PageLeft.TriggerShowAnimation();
            }, 30, true)
        }, "FrmMain PageChangeLeft");
            AniStart(new[] {
                        PCL.ModAnimation.AaCode(() =>
                {
                PCL.ModAnimation.AniControlEnabled += 1;
                ((PCL.MyPageRight)PanMainRight.Child).PageOnForceExit();
                // 把新页面添加进容器
                PanMainRight.Child = PageRight;
                PageRight.Opacity = 0d;
                PanMainRight.Background = (object)null;
                PCL.ModAnimation.AniControlEnabled -= 1;
                PCL.ModBase.RunInUi(() => BtnExtraBack.ShowRefresh(), true);
            }, 110),
                        PCL.ModAnimation.AaCode(() =>
                {
                // 延迟触发页面通用动画，以使得在 Loaded 事件中加载的控件得以处理
                PageRight.Opacity = 1d;
                PageRight.PageOnEnter();
            }, 30, true)
        }, "FrmMain PageChangeRight");
        }
        /// <summary>
    /// 退出子界面。
    /// </summary>
        private void PageChangeExit()
        {
            if (PageStack.Any())
            {
                // 子页面 → 主页面，退出
                PanTitleMain.Visibility = Visibility.Visible;
                PanTitleMain.IsHitTestVisible = true;
                PanTitleInner.IsHitTestVisible = false;
                AniStart(new[] { PCL.ModAnimation.AaOpacity(PanTitleInner, -PanTitleInner.Opacity, 150), PCL.ModAnimation.AaX(PanTitleInner, -18 - PanTitleInner.Margin.Left, 150, Ease: new PCL.ModAnimation.AniEaseInFluent()), PCL.ModAnimation.AaOpacity(PanTitleMain, 1 - PanTitleMain.Opacity, 150, 200), PCL.ModAnimation.AaX(PanTitleMain, -PanTitleMain.Margin.Left, 350, 200, new PCL.ModAnimation.AniEaseOutBack(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaCode(() => PanTitleInner.Visibility = Visibility.Collapsed, After: true) }, "FrmMain Titlebar FirstLayer");
                PageStack.Clear();
            }
            else
            {
                // 主页面 → 主页面，无事发生
            }
        }

        // 左边栏改变
        private void PanMainLeft_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!e.WidthChanged)
                return;
            PanMainLeft_Resize(e.NewSize.Width);
        }
        private void PanMainLeft_Resize(double NewWidth)
        {
            double Delta = NewWidth - RectLeftBackground.Width;
            if (Math.Abs(Delta) > 0.1d && PCL.ModAnimation.AniControlEnabled == 0)
            {
                if (PanMain.Opacity < 0.1d)
                    PanMainLeft.IsHitTestVisible = false; // 避免左边栏指向背景未能完美覆盖左边栏
                if (NewWidth > 0d)
                {
                    // 宽度足够，显示
                    AniStart(new[] { PCL.ModAnimation.AaWidth(RectLeftBackground, NewWidth - RectLeftBackground.Width, 180, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.ExtraStrong)), PCL.ModAnimation.AaOpacity(RectLeftShadow, 1 - RectLeftShadow.Opacity, 180), PCL.ModAnimation.AaCode(() => PanMainLeft.IsHitTestVisible = true, 150) }, "FrmMain LeftChange", true);
                }
                else
                {
                    // 宽度不足，隐藏
                    AniStart(new[] { PCL.ModAnimation.AaWidth(RectLeftBackground, -RectLeftBackground.Width, 180, Ease: new PCL.ModAnimation.AniEaseOutFluent()), PCL.ModAnimation.AaOpacity(RectLeftShadow, -RectLeftShadow.Opacity, 180), PCL.ModAnimation.AaCode(() => PanMainLeft.IsHitTestVisible = true, 150) }, "FrmMain LeftChange", true);
                }
            }
            else
            {
                RectLeftBackground.Width = NewWidth;
                PanMainLeft.IsHitTestVisible = true;
                PCL.ModAnimation.AniStop("FrmMain LeftChange");
            }
        }

        #endregion

        #region 控件拖动

        // 在时钟中调用，使得即使鼠标在窗口外松开，也可以释放控件
        public void DragTick()
        {
            if (PCL.ModMain.DragControl is null)
                return;
            if (!(Mouse.LeftButton == MouseButtonState.Pressed))
            {
                DragStop();
            }
        }
        // 在鼠标移动时调用，以改变 Slider 位置
        public void DragDoing()
        {
            if (PCL.ModMain.DragControl is null)
                return;
            if (Mouse.LeftButton == MouseButtonState.Pressed)
            {
                ((dynamic)PCL.ModMain.DragControl).DragDoing();
            }
            else
            {
                DragStop();
            }
        }
        public void DragStop()
        {
            // 存在其他线程调用的可能性，因此需要确保在 UI 线程运行
            PCL.ModBase.RunInUi(() =>
                {
                    if (PCL.ModMain.DragControl is null)
                        return;
                    var Control = PCL.ModMain.DragControl;
                    PCL.ModMain.DragControl = (object)null;
                    ((dynamic)Control).DragStop(); // 控件会在该事件中判断 DragControl，所以得放在后面
                });
        }

        #endregion

        #region 附加按钮

        // 音乐
        private void BtnExtraMusic_Click(object sender, EventArgs e)
        {
            PCL.ModMusic.MusicControlPause();
        }
        private void BtnExtraMusic_RightClick(object sender, EventArgs e)
        {
            PCL.ModMusic.MusicControlNext();
        }

        // 任务管理
        private void BtnExtraDownload_Click(object sender, EventArgs e)
        {
            PageChange((PageStackData)PageType.TaskManager);
        }
        private bool BtnExtraDownload_ShowCheck()
        {
            return PCL.ModNet.HasDownloadingTask() && !(PageCurrent == (PageStackData)PageType.TaskManager);
        }

        // 投降
        public void AprilGiveup()
        {
            if (PCL.ModMain.IsAprilEnabled && !PCL.ModMain.IsAprilGiveup)
            {
                PCL.ModMain.Hint("=D", PCL.ModMain.HintType.Finish);
                PCL.ModMain.IsAprilGiveup = true;
                PCL.ModMain.FrmLaunchLeft.AprilScaleTrans.ScaleX = 1d;
                PCL.ModMain.FrmLaunchLeft.AprilScaleTrans.ScaleY = 1d;
                BtnExtraApril.ShowRefresh();
            }
        }
        public bool BtnExtraApril_ShowCheck()
        {
            return PCL.ModMain.IsAprilEnabled && !PCL.ModMain.IsAprilGiveup && PageCurrent == (PageStackData)PageType.Launch;
        }

        // 关闭 Minecraft
        public void BtnExtraShutdown_Click()
        {
            try
            {
                if (PCL.ModLaunch.McLaunchLoaderReal is not null)
                    PCL.ModLaunch.McLaunchLoaderReal.Abort();
                foreach (var Watcher in PCL.ModWatcher.McWatcherList)
                    Watcher.Kill();
                PCL.ModMain.Hint("已关闭运行中的 Minecraft！", PCL.ModMain.HintType.Finish);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "强制关闭所有 Minecraft 失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        public bool BtnExtraShutdown_ShowCheck()
        {
            return PCL.ModWatcher.HasRunningMinecraft;
        }

        // 游戏日志
        public void BtnExtraLog_Click()
        {
            PageChange((PageStackData)PageType.GameLog);
        }
        public bool BtnExtraLog_ShowCheck()
        {
            if (PCL.ModMain.FrmLogLeft is null || PCL.ModMain.FrmLogRight is null || PageCurrent == (PageStackData)PageType.GameLog)
                return false;
            return PCL.ModMain.FrmLogLeft.ShownLogs.Count > 0;
        }

        /// <summary>
    /// 返回顶部。
    /// </summary>
        public void BackToTop()
        {
            var RealScroll = BtnExtraBack_GetRealChild();
            if (RealScroll is not null)
            {
                RealScroll.PerformVerticalOffsetDelta(-RealScroll.VerticalOffset);
            }
            else
            {
                PCL.ModBase.Log("[UI] 无法返回顶部，未找到合适的 RealScroll", PCL.ModBase.LogLevel.Hint);
            }
        }
        private bool BtnExtraBack_ShowCheck()
        {
            var RealScroll = BtnExtraBack_GetRealChild();
            return RealScroll is not null && RealScroll.Visibility == Visibility.Visible && RealScroll.VerticalOffset > Height + (BtnExtraBack.Show ? 0 : 700);
        }
        private PCL.MyScrollViewer BtnExtraBack_GetRealChild()
        {
            if (PanMainRight.Child is null || !(PanMainRight.Child is PCL.MyPageRight))
                return (PCL.MyScrollViewer)null;
            return ((PCL.MyPageRight)PanMainRight.Child).PanScroll;
        }

        #endregion

        // 愚人节鼠标位置
        public MouseEventArgs lastMouseArg = null;
        private void FormMain_MouseMove(object sender, MouseEventArgs e)
        {
            lastMouseArg = e;
        }

    }
}