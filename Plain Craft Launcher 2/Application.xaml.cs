using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public class Application
    {

        /* TODO ERROR: Skipped IfDirectiveTrivia
        #If DEBUGRESERVED Then
        *//* TODO ERROR: Skipped DisabledTextTrivia
            ''' <summary>
            ''' 用于开始程序时的一些测试。
            ''' </summary>
            Private Sub Test()
                Try
                    ModDevelop.Start()
                Catch ex As Exception
                    Log(ex, "开发者模式测试出错", LogLevel.Msgbox)
                End Try
            End Sub
        *//* TODO ERROR: Skipped EndIfDirectiveTrivia
        #End If
        */
        public Application()
        {
            Basics.VersionName = PCL.ModBase.VersionBaseName;
            Basics.VersionNumber = PCL.ModBase.VersionCode;
            // 注册生命周期事件
            Lifecycle.When(LifecycleState.Loaded, Application_Startup);
            this.SessionEnding += Application_SessionEnding;
        }

        // 开始
        private void Application_Startup() // (sender As Object, e As StartupEventArgs) Handles Me.Startup
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                // 创建自定义跟踪监听器，用于检测是否存在 Binding 失败
                PresentationTraceSources.DataBindingSource.Listeners.Add(new BindingErrorTraceListener());
                PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
                PCL.ModSecret.SecretOnApplicationStart();
                // 检查参数调用
                string[] args = Environment.GetCommandLineArgs().Skip(1).ToArray();
                if (args.Length > 0)
                {
                    if (args[0] == "--update")
                    {
                        // 自动更新
                        PCL.ModSecret.UpdateReplace(Conversions.ToInteger(args[1]), args[2].Trim('"'), args[3].Trim('"'), Conversions.ToBoolean(args[4]));
                        Environment.Exit((int)PCL.ModBase.ProcessReturnValues.TaskDone);
                    }
                    else if (args[0] == "--gpu")
                    {
                        // 调整显卡设置
                        try
                        {
                            PCL.ModMain.SetGPUPreference(args[1].Trim('"'));
                            Environment.Exit((int)PCL.ModBase.ProcessReturnValues.TaskDone);
                        }
                        catch (Exception ex)
                        {
                            Environment.Exit((int)PCL.ModBase.ProcessReturnValues.Fail);
                        }
                    }
                    else if (args[0].StartsWithF("--memory"))
                    {
                        // 内存优化
                        var Ram = KernelInterop.GetAvailablePhysicalMemoryBytes();
                        try
                        {
                            PCL.PageOtherTest.MemoryOptimizeInternal(false);
                        }
                        catch (Exception ex)
                        {
                            Interaction.MsgBox(ex.Message, MsgBoxStyle.Critical, "内存优化失败");
                            Environment.Exit(-1);
                        }
                        if (KernelInterop.GetAvailablePhysicalMemoryBytes() < Ram) // 避免 ULong 相减出现负数
                        {
                            Environment.Exit(0);
                        }
                        else
                        {
                            Environment.Exit((KernelInterop.GetAvailablePhysicalMemoryBytes() - Ram) / 1024);
                        } // 返回清理的内存量（K）
                        /* TODO ERROR: Skipped IfDirectiveTrivia
                        #If DEBUGRESERVED Then
                        *//* TODO ERROR: Skipped DisabledTextTrivia
                                            '制作更新包
                                        ElseIf args(0) = "--edit1" Then
                                            ExeEdit(args(1), True)
                                            Environment.Exit(ProcessReturnValues.TaskDone)
                                        ElseIf args(0) = "--edit2" Then
                                            ExeEdit(args(1), False)
                                            Environment.Exit(ProcessReturnValues.TaskDone)
                        *//* TODO ERROR: Skipped EndIfDirectiveTrivia
                        #End If
                        */
                    }
                }
                // 初始化文件结构
                Directory.CreateDirectory(PCL.ModBase.ExePath + @"PCL\Pictures");
                Directory.CreateDirectory(PCL.ModBase.ExePath + @"PCL\Musics");
                try
                {
                    Directory.CreateDirectory(PCL.ModBase.PathTemp);
                    if (!PCL.ModBase.CheckPermission(PCL.ModBase.PathTemp))
                        throw new Exception("PCL 没有对 " + PCL.ModBase.PathTemp + " 的访问权限");
                }
                catch (Exception ex)
                {
                    if ((PCL.ModBase.PathTemp ?? "") == (System.IO.Path.GetTempPath() + @"PCL\" ?? ""))
                    {
                        PCL.ModMain.MyMsgBox("PCL 无法访问缓存文件夹，可能导致程序出错或无法正常使用！" + Constants.vbCrLf + "错误原因：" + ex.ToString(), "缓存文件夹不可用");
                    }
                    else
                    {
                        PCL.ModMain.MyMsgBox("手动设置的缓存文件夹不可用，PCL 将使用默认缓存文件夹。" + Constants.vbCrLf + "错误原因：" + ex.ToString(), "缓存文件夹不可用");
                        PCL.ModBase.Setup.Set("SystemSystemCache", "");
                        PCL.ModBase.PathTemp = System.IO.Path.GetTempPath() + @"PCL\";
                    }
                }
                Directory.CreateDirectory(PCL.ModBase.PathTemp + "Cache");
                Directory.CreateDirectory(PCL.ModBase.PathTemp + "Download");
                Directory.CreateDirectory(PCL.ModBase.PathAppdata);
                /* TODO ERROR: Skipped IfDirectiveTrivia
                #If False Then
                *//* TODO ERROR: Skipped DisabledTextTrivia
                            '检测单例
                            Dim ShouldWaitForExit As Boolean = args.Length > 0 AndAlso args(0) = "--wait" '要求等待已有的 PCL 退出
                            Dim WaitRetryCount As Integer = 0
                WaitRetry:
                            Dim WindowHwnd As IntPtr = FindWindow(Nothing, "Plain Craft Launcher Community Edition ")
                            If WindowHwnd = IntPtr.Zero Then FindWindow(Nothing, "Plain Craft Launcher 2 Community Edition ")
                            If WindowHwnd <> IntPtr.Zero Then
                                If ShouldWaitForExit AndAlso WaitRetryCount < 20 Then '至多等待 10 秒
                                    WaitRetryCount += 1
                                    Thread.Sleep(500)
                                    GoTo WaitRetry
                                End If
                                '将已有的 PCL 窗口拖出来
                                ShowWindowToTop(WindowHwnd)
                                '播放提示音并退出
                                Beep()
                                Environment.[Exit](ProcessReturnValues.Cancel)
                            End If
                *//* TODO ERROR: Skipped EndIfDirectiveTrivia
                #End If
                */            // 设置 ToolTipService 默认值
                ToolTipService.InitialShowDelayProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(300));
                ToolTipService.BetweenShowDelayProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(400));
                ToolTipService.ShowDurationProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(9999999));
                ToolTipService.PlacementProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(System.Windows.Controls.Primitives.PlacementMode.Bottom));
                ToolTipService.HorizontalOffsetProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(8.0d));
                ToolTipService.VerticalOffsetProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(4.0d));
                // 设置初始窗口
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiLauncherLogo")))
                {
                    PCL.ModMain.FrmStart = new SplashScreen(@"Images\icon.ico");
                    PCL.ModMain.FrmStart.Show(false, true);
                }
                // 添加日志
                PCL.ModBase.Log($"[Start] 程序版本：{PCL.ModBase.VersionBaseName} (Channel: {PCL.ModBase.VersionBranchName},Code: {PCL.ModBase.VersionCode}{(string.IsNullOrEmpty(PCL.ModBase.CommitHash) ? "" : $"，#{PCL.ModBase.CommitHash}")})");
                PCL.ModBase.Log($"[Start] 识别码：{PCL.ModBase.UniqueAddress}");
                PCL.ModBase.Log($"[Start] 程序路径：{PCL.ModBase.ExePathWithName}");
                PCL.ModBase.Log($"[Start] 系统版本：{Environment.OSVersion.Version}, 架构：{System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}");
                PCL.ModBase.Log($"[Start] 系统编码：{Encoding.Default.HeaderName} ({Encoding.Default.CodePage}, GBK={PCL.ModBase.IsGBKEncoding})");
                PCL.ModBase.Log($"[Start] 管理员权限：{ProcessInterop.IsAdmin()}");
                // 检测异常环境
                var problemList = new List<string>();
                var currentOSVersion = KernelInterop.GetCurrentOSVersion();
                if (currentOSVersion.Build < 17763)
                    problemList.Add("- Windows 版本不满足推荐要求，推荐至少 Windows 10 1809，建议考虑升级 Windows 系统");
                if (PCL.ModBase.Is32BitSystem)
                    problemList.Add("- 当前系统为 32 位，不受 PCL 和新版 Minecraft 支持，非常建议重装为 64 位系统后再进行游戏");
                if (PCL.ModBase.ExePath.Contains(System.IO.Path.GetTempPath()) || PCL.ModBase.ExePath.Contains(@"AppData\Local\Temp\"))
                    problemList.Add("- PCL 正在临时目录运行，请将 PCL 从压缩包中解压之后再使用，否则可能导致游戏存档或设置丢失");
                if (PCL.ModBase.ExePath.ContainsF("wechat_files", true) || PCL.ModBase.ExePath.ContainsF("WeChat Files", true) || PCL.ModBase.ExePath.ContainsF("Tencent Files", true))
                    problemList.Add("- PCL 正在 QQ、微信、TIM 等社交软件的下载目录运行，请考虑移动到其他位置，否则可能导致游戏存档或设置丢失");
                if (problemList.Count != 0)
                {
                    PCL.ModMain.MyMsgBox("PCL CE 在启动时检测到环境问题：" + Constants.vbCrLf + Constants.vbCrLf + problemList.Join(Constants.vbCrLf) + Constants.vbCrLf + Constants.vbCrLf + "不解决这些问题可能会导致部分功能无法正常工作……", "环境警告", "我知道了", IsWarn: true);
                }
                // 设置初始化
                PCL.ModBase.Setup.Load("SystemDebugMode");
                PCL.ModBase.Setup.Load("SystemDebugAnim");
                PCL.ModBase.Setup.Load("SystemHttpProxy");
                PCL.ModBase.Setup.Load("SystemHttpProxyCustomUsername");
                PCL.ModBase.Setup.Load("SystemHttpProxyType");
                PCL.ModBase.Setup.Load("ToolDownloadThread");
                PCL.ModBase.Setup.Load("ToolDownloadSpeed");
                PCL.ModBase.Setup.Load("UiFont");
                var updateBranchCfg = Config.System.UpdateBranchConfig;
                if (updateBranchCfg.IsDefault())
                {
                    updateBranchCfg.SetValue(PCL.ModBase.VersionBaseName.Contains("beta") ? 1 : 0);
                }
                // 删除旧日志
                for (int i = 1; i <= 5; i++)
                {
                    string oldLogFile = $@"{PCL.ModBase.ExePath}PCL\Log-CE{i}.log";
                    if (File.Exists(oldLogFile))
                        File.Delete(oldLogFile);
                }
                // Pipe RPC 初始化
                PCL.ModNativeInterop.StartEchoPipe();
                // 计时
                PCL.ModBase.Log("[Start] 第一阶段加载用时：" + (TimeUtils.GetTimeTick() - PCL.ModBase.ApplicationStartTick) + " ms");
                PCL.ModBase.ApplicationStartTick = TimeUtils.GetTimeTick();
                // 执行测试
                /* TODO ERROR: Skipped IfDirectiveTrivia
                #If DEBUGRESERVED Then
                *//* TODO ERROR: Skipped DisabledTextTrivia
                            Test()
                *//* TODO ERROR: Skipped EndIfDirectiveTrivia
                #End If
                */
                PCL.ModAnimation.AniControlEnabled += 1;
            }
            catch (Exception ex)
            {
                string FilePath = null;
                try
                {
                    FilePath = PCL.ModBase.ExePathWithName;
                }
                catch
                {
                }
                Interaction.MsgBox(ex.ToString() + Constants.vbCrLf + "PCL 所在路径：" + (string.IsNullOrEmpty(FilePath) ? "获取失败" : FilePath), MsgBoxStyle.Critical, "PCL 初始化错误");
                PCL.FormMain.EndProgramForce(PCL.ModBase.ProcessReturnValues.Exception);
            }
        }

        // 结束
        private void Application_SessionEnding(object sender, SessionEndingCancelEventArgs e)
        {
            PCL.ModMain.FrmMain.EndProgram(false);
        }

        /* TODO ERROR: Skipped IfDirectiveTrivia
        #If False
        *//* TODO ERROR: Skipped DisabledTextTrivia

            '异常
            Private Sub Application_DispatcherUnhandledException(sender As Object, e As DispatcherUnhandledExceptionEventArgs) Handles Me.DispatcherUnhandledException
                On Error Resume Next
                e.Handled = True
                If IsProgramEnded Then Return
                FeedbackInfo()
                Dim Detail As String = e.Exception.ToString()
                If Detail.Contains("System.Windows.Threading.Dispatcher.Invoke") OrElse Detail.Contains("MS.Internal.AppModel.ITaskbarList.HrInit") OrElse Detail.Contains("未能加载文件或程序集") Then ' “自动错误判断” 的结果分析
                    OpenWebsite("https://get.dot.net/8")
                    Log(e.Exception, "你的 .NET 桌面运行时版本过低或损坏，请下载并重新安装 .NET 8！", LogLevel.Critical, "运行环境错误")
                Else
                    Log(e.Exception, "程序出现未知错误", LogLevel.Critical, "锟斤拷烫烫烫")
                End If
            End Sub

            Private Declare Function SetDllDirectory Lib "kernel32" Alias "SetDllDirectoryA" (lpPathName As String) As Boolean

        *//* TODO ERROR: Skipped EndIfDirectiveTrivia
        #End If
        */
        // 切换窗口

        // 控件模板事件
        private void MyIconButton_Click(object sender, EventArgs e)
        {
        }

        public static readonly List<Border> ShowingTooltips = new List<Border>();
        private void TooltipLoaded(object sender, EventArgs e)
        {
            ShowingTooltips.Add((Border)sender);
        }
        private void TooltipUnloaded(object sender, RoutedEventArgs e)
        {
            ShowingTooltips.Remove((Border)sender);
        }

        // 自定义监听器类
        public class BindingErrorTraceListener : TraceListener
        {

            public override void Write(string message)
            {
                PCL.ModBase.Log($"警告，检测到 Binding 失败：{message}");
            }

            public override void WriteLine(string message)
            {
                PCL.ModBase.Log($"警告，检测到 Binding 失败：{message}");
            }
        }

    }
}