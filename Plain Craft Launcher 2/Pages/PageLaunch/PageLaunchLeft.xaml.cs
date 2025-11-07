using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageLaunchLeft
    {

        // 加载当前实例
        private bool IsLoad = false;
        private bool IsLoadFinished = false;

        public PageLaunchLeft()
        {
            this.Loaded += (_, __) => PageLaunchLeft_Loaded();
        }
        public void PageLaunchLeft_Loaded()
        {
            if (IsLoad)
                RefreshPage(false);

            this.AprilPosTrans.X = 0d;
            this.AprilPosTrans.Y = 0d;

            if (IsLoad)
                return;
            IsLoad = true;
            PCL.ModAnimation.AniControlEnabled += 1;

            // 开始按钮
            global::PCL.ModMinecraft.McInstanceListLoader.LoadingStateChanged += (_, __) => RefreshButtonsUI();
            global::PCL.ModMinecraft.McFolderListLoader.LoadingStateChanged += (_, __) => RefreshButtonsUI();
            RefreshButtonsUI();

            // 初始化档案
            PCL.ModProfile.GetProfile();
            if (!(PCL.ModProfile.ProfileList.Count == 0) && PCL.ModProfile.LastUsedProfile >= 0 && PCL.ModProfile.LastUsedProfile < PCL.ModProfile.ProfileList.Count)
            {
                PCL.ModProfile.SelectedProfile = PCL.ModProfile.ProfileList[PCL.ModProfile.LastUsedProfile];
            }

            // 加载实例
            PCL.ModBase.RunInNewThread(() =>
        {
            // 自动整合包安装：准备
            string PackInstallPath = null;
            if (File.Exists(PCL.ModBase.ExePath + "modpack.zip"))
                PackInstallPath = PCL.ModBase.ExePath + "modpack.zip";
            if (File.Exists(PCL.ModBase.ExePath + "modpack.mrpack"))
                PackInstallPath = PCL.ModBase.ExePath + "modpack.mrpack";
            if (PackInstallPath is not null)
            {
                PCL.ModBase.Log("[Launch] 需自动安装整合包：" + PackInstallPath, PCL.ModBase.LogLevel.Debug);
                PCL.ModBase.Setup.Set("LaunchFolderSelect", @"$.minecraft\");
                if (!Directory.Exists(PCL.ModBase.ExePath + @".minecraft\"))
                {
                    Directory.CreateDirectory(PCL.ModBase.ExePath + @".minecraft\");
                    Directory.CreateDirectory(PCL.ModBase.ExePath + @".minecraft\versions\");
                    PCL.ModMinecraft.McFolderLauncherProfilesJsonCreate(PCL.ModBase.ExePath + @".minecraft\");
                }
                PageSelectLeft.AddFolder(PCL.ModBase.ExePath + @".minecraft\", PCL.ModBase.GetFolderNameFromPath(PCL.ModBase.ExePath), false);
                PCL.ModMinecraft.McFolderListLoader.WaitForExit();
            }
            // 确认 Minecraft 文件夹存在
            PCL.ModMinecraft.PathMcFolder = PCL.ModBase.Setup.Get("LaunchFolderSelect").ToString.Replace("$", PCL.ModBase.ExePath);
            if (string.IsNullOrEmpty(PCL.ModMinecraft.PathMcFolder) || !Directory.Exists(PCL.ModMinecraft.PathMcFolder))
            {
                // 无效的文件夹
                if (string.IsNullOrEmpty(PCL.ModMinecraft.PathMcFolder))
                {
                    PCL.ModBase.Log("[Launch] 没有已储存的 Minecraft 文件夹");
                }
                else
                {
                    PCL.ModBase.Log("[Launch] Minecraft 文件夹无效，该文件夹已不存在：" + PCL.ModMinecraft.PathMcFolder, PCL.ModBase.LogLevel.Debug);
                }
                PCL.ModMinecraft.McFolderListLoader.WaitForExit(IsForceRestart: true);
                PCL.ModBase.Setup.Set("LaunchFolderSelect", PCL.ModMinecraft.McFolderList(0).Path.Replace(PCL.ModBase.ExePath, "$"));
            }
            PCL.ModBase.Log("[Launch] Minecraft 文件夹：" + PCL.ModMinecraft.PathMcFolder);
            if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("SystemDebugDelay")))
                Thread.Sleep(RandomUtils.NextInt(500, 3000));
            // 自动整合包安装
            if (PackInstallPath is not null)
            {
                try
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
                                                                Dim InstallLoader = Global.PCL.ModModpack.ModpackInstall(PackInstallPath)

                                             */
                    PCL.ModBase.Log("[Launch] 自动安装整合包已开始：" + PackInstallPath);
                    InstallLoader.WaitForExit();
                    if (InstallLoader.State == PCL.ModBase.LoadState.Finished)
                    {
                        PCL.ModBase.Log("[Launch] 自动安装整合包成功，清理安装包：" + PackInstallPath);
                        if (File.Exists(PackInstallPath))
                            File.Delete(PackInstallPath);
                    }
                }
                catch (PCL.ModBase.CancelledException ex)
                {
                    PCL.ModBase.Log(ex, "自动安装整合包被用户取消：" + PackInstallPath);
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "自动安装整合包失败：" + PackInstallPath, PCL.ModBase.LogLevel.Msgbox);
                }
            }
            // 确认 Minecraft 版本实例
            string Selection = Conversions.ToString(PCL.ModBase.Setup.Get("LaunchInstanceSelect"));
            ;
            if (Instance is null || !Instance.Path.StartsWithF(PCL.ModMinecraft.PathMcFolder) || !Instance.Check())
            {
                // 无效的实例
                PCL.ModBase.Log("[Launch] 当前选择的 Minecraft 实例无效：" + (Instance is null ? "null" : Instance.Path), Instance == null ? PCL.ModBase.LogLevel.Normal : PCL.ModBase.LogLevel.Debug);
                if (!(PCL.ModMinecraft.McInstanceListLoader.State == PCL.ModBase.LoadState.Finished))
                    PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\", WaitForExit: true);
                if (!PCL.ModMinecraft.McInstanceList.Any() || PCL.ModMinecraft.McInstanceList.First.Value(0).Logo.Contains("RedstoneBlock"))
                {
                    Instance = (PCL.ModMinecraft.McInstance)null;
                    PCL.ModBase.Setup.Set("LaunchInstanceSelect", "");
                    PCL.ModBase.Log("[Launch] 无可用 Minecraft 实例");
                }
                else
                {
                    Instance = PCL.ModMinecraft.McInstanceList.First.Value(0);
                    PCL.ModBase.Setup.Set("LaunchInstanceSelect", Instance.Name);
                    PCL.ModBase.Log("[Launch] 自动选择 Minecraft 实例：" + Instance.Path);
                }
            }
            PCL.ModBase.RunInUi(() =>
        {
                PCL.ModMinecraft.McInstanceCurrent = Instance; // 绕这一圈是为了避免 McInstanceCheck 触发第二次实例改变
                IsLoadFinished = true;
                RefreshButtonsUI();
                RefreshPage(false); // 有可能选择的版本变化了，需要重新刷新
                                    // If IsProfileVaild() = "" Then McLoginLoader.Start() '自动登录
            });
        }, "Instance Check", ThreadPriority.AboveNormal);

            // 改变页面
            RefreshPage(false);

            PCL.ModAnimation.AniControlEnabled -= 1;
        }

        #region 切换大页面

        /// <summary>
    /// 切换至启动中页面。
    /// </summary>
        public void PageChangeToLaunching()
        {
            // 修改验证方式
            switch (PCL.ModProfile.SelectedProfile.Type)
            {
                case PCL.ModLaunch.McLoginType.Legacy:
                    {
                        this.LabLaunchingMethod.Text = "离线验证";
                        break;
                    }
                case PCL.ModLaunch.McLoginType.Ms:
                    {
                        this.LabLaunchingMethod.Text = "正版验证";
                        break;
                    }
                case PCL.ModLaunch.McLoginType.Auth:
                    {
                        this.LabLaunchingMethod.Text = "第三方验证" + (!string.IsNullOrEmpty(PCL.ModProfile.SelectedProfile.ServerName) ? " / " + PCL.ModProfile.SelectedProfile.ServerName : "");
                        break;
                    }
            }
            // 初始化页面
            this.LabLaunchingName.Text = PCL.ModMinecraft.McInstanceCurrent.Name;
            this.LabLaunchingStage.Text = "初始化";
            this.LabLaunchingTitle.Text = PCL.ModLaunch.CurrentLaunchOptions?.SaveBatch is null ? "正在启动游戏" : "正在导出启动脚本";
            this.LabLaunchingProgress.Text = "0.00 %";
            this.LabLaunchingProgress.Opacity = 1d;
            this.LabLaunchingDownload.Visibility = Visibility.Visible;
            this.LabLaunchingProgressLeft.Opacity = 0.6d;
            this.LabLaunchingDownload.Visibility = Visibility.Visible;
            this.LabLaunchingDownload.Text = "0 B/s";
            this.LabLaunchingDownload.Opacity = 0d;
            this.LabLaunchingDownload.Visibility = Visibility.Collapsed;
            this.LabLaunchingDownloadLeft.Opacity = 0d;
            this.LabLaunchingDownloadLeft.Visibility = Visibility.Collapsed;
            this.ProgressLaunchingFinished.Width = new GridLength(0d, GridUnitType.Star);
            this.ProgressLaunchingUnfinished.Width = new GridLength(1d, GridUnitType.Star);
            this.PanLaunchingInfo.Width = double.NaN; // 重置宽度改变动画
            PCL.ModLaunch.McLaunchProcess = (Process)null;
            PCL.ModLaunch.McLaunchWatcher = (PCL.ModWatcher.Watcher)null;
            // 初始化其他页面
            this.PanInput.IsHitTestVisible = false;
            this.PanLaunching.IsHitTestVisible = false;
            this.LoadLaunching.State.LoadingState = PCL.MyLoading.MyLoadingState.Run;
            this.PanLaunching.Visibility = Visibility.Visible;
            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.PanInput, 0d, 50), PCL.ModAnimation.AaOpacity(this.PanInput, -this.PanInput.Opacity, 110, Ease: new PCL.ModAnimation.AniEaseInFluent(), After: true), PCL.ModAnimation.AaScaleTransform(this.PanInput, 1.2d - ((ScaleTransform)this.PanInput.RenderTransform).ScaleX, 160), PCL.ModAnimation.AaOpacity(this.PanLaunching, 1d - this.PanLaunching.Opacity, 150, 100), PCL.ModAnimation.AaScaleTransform(this.PanLaunching, 1d - ((ScaleTransform)this.PanLaunching.RenderTransform).ScaleX, 500, 100, new PCL.ModAnimation.AniEaseOutBack(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaCode(() => this.PanLaunching.IsHitTestVisible = true, 150) }, "Launch State Page"); // 略作延迟，这样如果预检测失败，不会出现奇怪的弹一下的动画
        }
        /// <summary>
    /// 切换至登录页面。
    /// </summary>
        public void PageChangeToLogin()
        {
            ((dynamic)PageGet(PageCurrent)).Reload();
            this.PanInput.IsHitTestVisible = false;
            this.PanLaunching.IsHitTestVisible = false;
            this.LoadLaunching.State.LoadingState = PCL.MyLoading.MyLoadingState.Stop;
            this.PanInput.Visibility = Visibility.Visible;
            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.PanLaunching, -this.PanLaunching.Opacity, 150), PCL.ModAnimation.AaScaleTransform(this.PanLaunching, 0.8d - ((ScaleTransform)this.PanLaunching.RenderTransform).ScaleX, 150, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaOpacity(this.PanInput, 1d - this.PanInput.Opacity, 250, 50), PCL.ModAnimation.AaScaleTransform(this.PanInput, 1d - ((ScaleTransform)this.PanInput.RenderTransform).ScaleX, 300, 50, new PCL.ModAnimation.AniEaseOutBack(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaCode(() => this.PanInput.IsHitTestVisible = true, 200) }, "Launch State Page", true);
        }

        #endregion

        #region 切换登录页面

        private enum PageType
        {
            None,
            Auth,
            Ms,
            Profile,
            ProfileSkin,
            Offline
        }
        /// <summary>
    /// 当前页面的种类。
    /// </summary>
        private PageType PageCurrent = PageType.None;

        private object PageGet(PageType Type)
        {
            switch (Type)
            {
                case PageType.Auth:
                    {
                        if (PCL.ModMain.FrmLoginAuth == null)
                            PCL.ModMain.FrmLoginAuth = new PageLoginAuth();
                        return PCL.ModMain.FrmLoginAuth;
                    }
                case PageType.Ms:
                    {
                        if (PCL.ModMain.FrmLoginMs == null)
                            PCL.ModMain.FrmLoginMs = new PageLoginMs();
                        return PCL.ModMain.FrmLoginMs;
                    }
                case PageType.Profile:
                    {
                        if (PCL.ModMain.FrmLoginProfile == null)
                            PCL.ModMain.FrmLoginProfile = new PageLoginProfile();
                        return PCL.ModMain.FrmLoginProfile;
                    }
                case PageType.ProfileSkin:
                    {
                        if (PCL.ModMain.FrmLoginProfileSkin == null)
                            PCL.ModMain.FrmLoginProfileSkin = new PageLoginProfileSkin();
                        return PCL.ModMain.FrmLoginProfileSkin;
                    }
                case PageType.Offline:
                    {
                        if (PCL.ModMain.FrmLoginOffline == null)
                            PCL.ModMain.FrmLoginOffline = new PageLoginOffline();
                        return PCL.ModMain.FrmLoginOffline;
                    }

                default:
                    {
                        throw new ArgumentOutOfRangeException("Type", "即将切换的登录分页编号越界");
                    }
            }
        }
        /// <summary>
    /// 切换现有登录页面种类，返回新页面的实例。
    /// </summary>
    /// <param name="Type">新页面的种类。</param>
    /// <param name="Anim">是否显示动画。</param>
        private object PageChange(PageType Type, bool Anim)
        {
            object PageNew = PCL.ModMain.FrmLoginMs; // 初始化一个东西，避免在执行时出现异常导致雪崩
            try
            {

                #region 确定更改的页面实例并实例化
                if (PageCurrent == Type)
                    return PageNew;
                PageNew = PageGet(Type);
                #endregion

                #region 切换页面
                PCL.ModAnimation.AniStop("FrmLogin PageChange");
                // 清除页面关联性
                if (!(PageNew == null) && !(((dynamic)PageNew).Parent == null))
                    ((dynamic)PageNew).SetValue(ContentPresenter.ContentProperty, (object)null);
                if (Anim)
                {
                    // 动画
                    // 执行动画
                    this.Dispatcher.Invoke(() => PCL.ModAnimation.AniStart(new[] {
                                                     PCL.ModAnimation.AaOpacity(this.PanLogin, -this.PanLogin.Opacity, 100, Ease: new PCL.ModAnimation.AniEaseOutFluent()),
                                                     PCL.ModAnimation.AaCode(() =>
                        {
                                                                PCL.ModAnimation.AniControlEnabled += 1;
                                                                this.PanLogin.Children.Clear();
                                                                this.PanLogin.Children.Add((UIElement)PageNew);
                                                                PCL.ModAnimation.AniControlEnabled -= 1;
                                                            }, 100),
                                                     PCL.ModAnimation.AaOpacity(this.PanLogin, 1d, 100, 120, new PCL.ModAnimation.AniEaseInFluent())
                                                                                   }, "FrmLogin PageChange"), System.Windows.Threading.DispatcherPriority.Render);
                }
                else
                {
                    // 无动画
                    PCL.ModAnimation.AniControlEnabled += 1;
                    this.PanLogin.Children.Clear();
                    this.PanLogin.Children.Add((UIElement)PageNew);
                    PCL.ModAnimation.AniControlEnabled -= 1;
                }
                #endregion

                PageCurrent = Type;
                return PageNew;
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "切换登录分页失败（" + PCL.ModBase.GetStringFromEnum((Enum)Type) + "）", PCL.ModBase.LogLevel.Feedback);
                return PageNew;
            }
        }

        /// <summary>
    /// 确认当前显示的子页面正确，并刷新该页面。
    /// </summary>
    /// <param name="Anim">是否显示动画</param>
    /// <param name="TargetLoginType">目标验证方式，若正在创建档案需填</param>
        public void RefreshPage(bool Anim, PCL.ModLaunch.McLoginType TargetLoginType = default)
        {
            var Type = default(PageType);
            if (TargetLoginType != default)
            {
                if (TargetLoginType == PCL.ModLaunch.McLoginType.Ms)
                    Type = PageType.Ms;
                if (TargetLoginType == PCL.ModLaunch.McLoginType.Auth)
                    Type = PageType.Auth;
                if (TargetLoginType == PCL.ModLaunch.McLoginType.Legacy)
                    Type = PageType.Offline;
            }
            else if (PCL.ModProfile.SelectedProfile is not null)
            {
                Type = PageType.ProfileSkin;
                this.BtnLaunch.IsEnabled = true;
            }
            else
            {
                Type = PageType.Profile;
                if (!(this.BtnLaunch.Text == "下载游戏"))
                    this.BtnLaunch.IsEnabled = false;
            }
            // 刷新页面
            if (PageCurrent == Type)
                return;
            PageChange(Type, Anim);
        }
        #endregion

        #region 皮肤

        // 正版皮肤
        public static PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> SkinMs = new PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string>("Loader Skin Ms", PageLaunchLeft.SkinMsLoad, PageLaunchLeft.SkinMsInput, ThreadPriority.AboveNormal);
        private static PCL.ModBase.EqualableList<string> SkinMsInput()
        {
            // 获取名称
            return new PCL.ModBase.EqualableList<string>() { PCL.ModProfile.SelectedProfile.Username, PCL.ModProfile.SelectedProfile.Uuid };
        }
        private static void SkinMsLoad(PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> Data)
        {
            // 清空已有皮肤
            // 如果在输入时清空皮肤，若输入内容一样则不会执行 Load 方法，导致皮肤不被加载
            PCL.ModBase.RunInUi(() => { if (PCL.ModMain.FrmLoginProfileSkin is not null && PCL.ModMain.FrmLoginProfileSkin.Skin is not null) PCL.ModMain.FrmLoginProfileSkin.Skin.Clear(); });
            // 获取 Url
            string UserName = Data.Input[0];
            string Uuid = Data.Input[1];
            if (PCL.ModProfile.SelectedProfile is not null)
            {
                UserName = PCL.ModProfile.SelectedProfile.Username;
                Uuid = PCL.ModProfile.SelectedProfile.Uuid;
            }
            if (string.IsNullOrEmpty(UserName))
            {
                Data.Output = PCL.ModBase.PathImage + "Skins/" + PCL.ModMinecraft.McSkinSex(PCL.ModProfile.GetOfflineUuid(UserName)) + ".png";
                PCL.ModBase.Log("[Minecraft] 获取微软正版皮肤失败，ID 为空");
                goto Finish;
            }
            try
            {
                string Result = PCL.ModMinecraft.McSkinGetAddress(Uuid, "Ms");
                if (Data.IsAborted)
                    throw new ThreadInterruptedException("当前任务已取消：" + UserName);
                Result = PCL.ModMinecraft.McSkinDownload(Result);
                if (Data.IsAborted)
                    throw new ThreadInterruptedException("当前任务已取消：" + UserName);
                Data.Output = Result;
            }
            catch (Exception ex)
            {
                if (ex.GetType().Name == "ThreadInterruptedException")
                {
                    Data.Output = "";
                    PCL.ModBase.Log("[Minecraft] 已取消皮肤获取：" + UserName);
                    return;
                }
                else if (ex.ToString().Contains("429"))
                {
                    Data.Output = PCL.ModBase.PathImage + "Skins/" + PCL.ModMinecraft.McSkinSex(PCL.ModProfile.GetOfflineUuid(UserName)) + ".png";
                    PCL.ModBase.Log("[Minecraft] 获取正版皮肤失败（" + UserName + "）：获取皮肤太过频繁，请 5 分钟后再试！", PCL.ModBase.LogLevel.Hint);
                }
                else if (ex.ToString().Contains("未设置自定义皮肤"))
                {
                    Data.Output = PCL.ModBase.PathImage + "Skins/" + PCL.ModMinecraft.McSkinSex(PCL.ModProfile.GetOfflineUuid(UserName)) + ".png";
                    PCL.ModBase.Log("[Minecraft] 用户未设置自定义皮肤，跳过皮肤加载");
                }
                else
                {
                    Data.Output = PCL.ModBase.PathImage + "Skins/" + PCL.ModMinecraft.McSkinSex(PCL.ModProfile.GetOfflineUuid(UserName)) + ".png";
                    PCL.ModBase.Log(ex, "获取微软正版皮肤失败（" + UserName + "）", PCL.ModBase.LogLevel.Hint);
                }
            }

        Finish:
            ;

            // 刷新显示
            if (PCL.ModMain.FrmLoginProfileSkin is not null && object.ReferenceEquals(PCL.ModMain.FrmLoginProfileSkin.Skin.Loader, Data))
            {
                PCL.ModBase.RunInUi(PCL.ModMain.FrmLoginProfileSkin.Skin.Load);
            }
            else if (!Data.IsAborted) // 如果已经中断，Input 也被清空，就不会再次刷新
            {
                Data.Input = (PCL.ModBase.EqualableList<string>)null; // 清空输入，因为皮肤实际上没有被渲染，如果不清空切换到页面的 Start 会由于输入相同而不渲染
            }
        }

        // 离线皮肤
        public static PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> SkinLegacy = new PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string>("Loader Skin Legacy", PageLaunchLeft.SkinLegacyLoad, PageLaunchLeft.SkinLegacyInput, ThreadPriority.AboveNormal);
        private static PCL.ModBase.EqualableList<string> SkinLegacyInput()
        {
            return new PCL.ModBase.EqualableList<string>() { PCL.ModProfile.SelectedProfile.Username, PCL.ModProfile.SelectedProfile.Uuid };
        }
        private static void SkinLegacyLoad(PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> Data)
        {
            // 清空已有皮肤
            PCL.ModBase.RunInUi(() => { if (PCL.ModMain.FrmLoginProfileSkin is not null && PCL.ModMain.FrmLoginProfileSkin.Skin is not null) PCL.ModMain.FrmLoginProfileSkin.Skin.Clear(); });
            Data.Output = PCL.ModBase.PathImage + "Skins/" + PCL.ModMinecraft.McSkinSex(Data.Input[1]) + ".png";
            // 刷新显示
            if (PCL.ModMain.FrmLoginProfileSkin is not null && object.ReferenceEquals(PCL.ModMain.FrmLoginProfileSkin.Skin.Loader, Data))
            {
                PCL.ModBase.RunInUi(() => PCL.ModMain.FrmLoginProfileSkin.Skin.Load());
            }
            else if (!Data.IsAborted) // 如果已经中断，Input 也被清空，就不会再次刷新
            {
                Data.Input = (PCL.ModBase.EqualableList<string>)null; // 清空输入，因为皮肤实际上没有被渲染，如果不清空切换到页面的 Start 会由于输入相同而不渲染
            }
        }

        // Authlib-Injector 皮肤
        public static PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> SkinAuth = new PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string>("Loader Skin Auth", PageLaunchLeft.SkinAuthLoad, PageLaunchLeft.SkinAuthInput, ThreadPriority.AboveNormal);
        private static PCL.ModBase.EqualableList<string> SkinAuthInput()
        {
            // 获取名称
            return new PCL.ModBase.EqualableList<string>() { PCL.ModProfile.SelectedProfile.Username, PCL.ModProfile.SelectedProfile.Uuid };
        }
        private static void SkinAuthLoad(PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string> Data)
        {
            // 清空已有皮肤
            // 如果在输入时清空皮肤，若输入内容一样则不会执行 Load 方法，导致皮肤不被加载
            PCL.ModBase.RunInUi(() => { if (PCL.ModMain.FrmLoginProfileSkin is not null && PCL.ModMain.FrmLoginProfileSkin.Skin is not null) PCL.ModMain.FrmLoginProfileSkin.Skin.Clear(); });
            // 获取 Url
            string UserName = Data.Input[0];
            string Uuid = Data.Input[1];
            if (string.IsNullOrEmpty(UserName))
            {
                Data.Output = PCL.ModBase.PathImage + "Skins/Steve.png";
                PCL.ModBase.Log("[Minecraft] 获取 Authlib-Injector 皮肤失败，ID 为空");
                goto Finish;
            }
            try
            {
                string Result = PCL.ModMinecraft.McSkinGetAddress(Uuid, "Auth");
                if (Data.IsAborted)
                    throw new ThreadInterruptedException("当前任务已取消：" + UserName);
                Result = PCL.ModMinecraft.McSkinDownload(Result);
                if (Data.IsAborted)
                    throw new ThreadInterruptedException("当前任务已取消：" + UserName);
                Data.Output = Result;
            }
            catch (Exception ex)
            {
                if (ex.GetType().Name == "ThreadInterruptedException")
                {
                    Data.Output = "";
                    return;
                }
                else if (ex.ToString().Contains("429"))
                {
                    Data.Output = PCL.ModBase.PathImage + "Skins/Steve.png";
                    PCL.ModBase.Log("[Minecraft] 获取 Authlib-Injector 皮肤失败（" + UserName + "）：获取皮肤太过频繁，请 5 分钟后再试！", PCL.ModBase.LogLevel.Hint);
                }
                else if (ex.ToString().Contains("未设置自定义皮肤"))
                {
                    Data.Output = PCL.ModBase.PathImage + "Skins/Steve.png";
                    PCL.ModBase.Log("[Minecraft] 用户未设置自定义皮肤，跳过皮肤加载");
                }
                else
                {
                    Data.Output = PCL.ModBase.PathImage + "Skins/Steve.png";
                    PCL.ModBase.Log(ex, "获取 Authlib-Injector 皮肤失败（" + UserName + "）", PCL.ModBase.LogLevel.Hint);
                }
            }

        Finish:
            ;

            // 刷新显示
            if (PCL.ModMain.FrmLoginProfileSkin is not null && object.ReferenceEquals(PCL.ModMain.FrmLoginProfileSkin.Skin.Loader, Data))
            {
                PCL.ModBase.RunInUi(PCL.ModMain.FrmLoginProfileSkin.Skin.Load);
            }
            else if (!Data.IsAborted) // 如果已经中断，Input 也被清空，就不会再次刷新
            {
                Data.Input = (PCL.ModBase.EqualableList<string>)null; // 清空输入，因为皮肤实际上没有被渲染，如果不清空切换到页面的 Start 会由于输入相同而不渲染
            }
        }

        // 全部皮肤加载器
        // 需要放在其中元素的后面，否则会因为它提前被加载而莫名其妙变成 Nothing
        public static List<PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string>> SkinLoaders = new List<PCL.ModLoader.LoaderTask<PCL.ModBase.EqualableList<string>, string>>() { SkinMs, SkinLegacy, SkinAuth };

        #endregion

        // 实例选择按钮
        private void BtnInstance_Click(object sender, EventArgs e)
        {
            if (PCL.ModLaunch.McLaunchLoader.State == PCL.ModBase.LoadState.Loading)
                return;
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSelect);
        }
        // 启动按钮
        public void LaunchButtonClick()
        {
            if (PCL.ModLaunch.McLaunchLoader.State == PCL.ModBase.LoadState.Loading || !this.BtnLaunch.IsEnabled || PCL.ModMain.FrmMain.PageRight is not null && PCL.ModMain.FrmMain.PageRight.PageState != PCL.MyPageRight.PageStates.ContentStay && PCL.ModMain.FrmMain.PageRight.PageState != PCL.MyPageRight.PageStates.ContentEnter)
                return;
            // 愚人节处理
            if (PCL.ModMain.IsAprilEnabled && !PCL.ModMain.IsAprilGiveup)
            {
                PCL.ModSecret.ThemeUnlock(12, false, "隐藏主题 滑稽彩 已解锁！");
                PCL.ModMain.IsAprilGiveup = true;
                PCL.ModMain.FrmLaunchLeft.AprilScaleTrans.ScaleX = 1d;
                PCL.ModMain.FrmLaunchLeft.AprilScaleTrans.ScaleY = 1d;
                PCL.ModMain.FrmLaunchLeft.AprilPosTrans.X = 0d;
                PCL.ModMain.FrmLaunchLeft.AprilPosTrans.Y = 0d;
                PCL.ModMain.FrmMain.BtnExtraApril.ShowRefresh();
            }
            // 实际的启动
            if (this.BtnLaunch.Text == "启动游戏")
            {
                if (File.Exists(PCL.ModMinecraft.McInstanceCurrent.Path + ".pclignore"))
                {
                    PCL.ModMain.Hint("当前实例正在安装，无法启动！", PCL.ModMain.HintType.Critical);
                    return;
                }
                PCL.ModLaunch.McLaunchStart();
            }
            else if (this.BtnLaunch.Text == "下载游戏")
            {
                PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadInstall);
            }
        }
        private int BtnLaunchState = 0;
        private PCL.ModMinecraft.McInstance BtnLaunchVersion = (PCL.ModMinecraft.McInstance)null;
        public void RefreshButtonsUI()
        {
            if (!this.BtnLaunch.IsLoaded)
                return;
            // 获取当前状态
            int CurrentState;
            if (!IsLoadFinished || PCL.ModMinecraft.McInstanceListLoader.State == PCL.ModBase.LoadState.Loading || PCL.ModMinecraft.McFolderListLoader.State == PCL.ModBase.LoadState.Loading)
            {
                CurrentState = 0;
            }
            else if (PCL.ModMinecraft.McInstanceCurrent is null)
            {
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenPageDownload") && !PageSetupUI.HiddenForceShow))
                {
                    CurrentState = 1;
                }
                else
                {
                    CurrentState = 2;
                }
            }
            else
            {
                CurrentState = 3;
            }
            // 更新状态
            if (CurrentState == BtnLaunchState && ((PCL.ModMinecraft.McInstanceCurrent is null ? "" : PCL.ModMinecraft.McInstanceCurrent.Path) ?? "") == ((BtnLaunchVersion is null ? "" : BtnLaunchVersion.Path) ?? ""))
                goto ExitRefresh;
            BtnLaunchVersion = PCL.ModMinecraft.McInstanceCurrent;
            BtnLaunchState = CurrentState;
            switch (CurrentState)
            {
                case 0:
                    {
                        PCL.ModBase.Log("[Minecraft] 启动按钮：正在加载 Minecraft 实例");
                        PCL.ModMain.FrmLaunchLeft.BtnLaunch.Text = "正在加载";
                        PCL.ModMain.FrmLaunchLeft.BtnLaunch.IsEnabled = false;
                        PCL.ModMain.FrmLaunchLeft.LabVersion.Text = "正在加载中，请稍候";
                        PCL.ModMain.FrmLaunchLeft.BtnInstance.IsEnabled = false;
                        PCL.ModMain.FrmLaunchLeft.BtnMore.Visibility = Visibility.Collapsed;
                        break;
                    }
                case 1:
                    {
                        PCL.ModBase.Log("[Minecraft] 启动按钮：无 Minecraft 实例，下载已禁用");
                        PCL.ModMain.FrmLaunchLeft.BtnLaunch.Text = "启动游戏";
                        PCL.ModMain.FrmLaunchLeft.BtnLaunch.IsEnabled = false;
                        PCL.ModMain.FrmLaunchLeft.LabVersion.Text = "未找到可用的游戏实例";
                        PCL.ModMain.FrmLaunchLeft.BtnInstance.IsEnabled = true;
                        PCL.ModMain.FrmLaunchLeft.BtnMore.Visibility = Visibility.Collapsed;
                        break;
                    }
                case 2:
                    {
                        PCL.ModBase.Log("[Minecraft] 启动按钮：无 Minecraft 实例，要求下载");
                        PCL.ModMain.FrmLaunchLeft.BtnLaunch.Text = "下载游戏";
                        PCL.ModMain.FrmLaunchLeft.BtnLaunch.IsEnabled = true;
                        PCL.ModMain.FrmLaunchLeft.LabVersion.Text = "未找到可用的游戏实例";
                        PCL.ModMain.FrmLaunchLeft.BtnInstance.IsEnabled = true;
                        PCL.ModMain.FrmLaunchLeft.BtnMore.Visibility = Visibility.Collapsed;
                        break;
                    }
                case 3:
                    {
                        PCL.ModBase.Log("[Minecraft] 启动按钮：Minecraft 实例：" + PCL.ModMinecraft.McInstanceCurrent.Path);
                        PCL.ModMain.FrmLaunchLeft.BtnLaunch.Text = "启动游戏";
                        PCL.ModMain.FrmLaunchLeft.BtnInstance.IsEnabled = true;
                        // FrmLaunchLeft.BtnLaunch.IsEnabled = True '在 RefreshUI 里更改
                        PCL.ModMain.FrmLaunchLeft.LabVersion.Text = PCL.ModMinecraft.McInstanceCurrent.Name;
                        break;
                    }
                    // FrmLaunchLeft.BtnMore.Visibility = Visibility.Visible '由功能隐藏设置修改
            }

        ExitRefresh:
            ;

            // 功能隐藏
            PCL.ModMain.FrmLaunchLeft.BtnInstance.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenFunctionSelect")) ? Visibility.Collapsed : Visibility.Visible;
            if (CurrentState == 3)
            {
                PCL.ModMain.FrmLaunchLeft.BtnMore.Visibility = PCL.ModMain.FrmLaunchLeft.BtnInstance.Visibility;
            }
        }
        // 取消按钮
        private void BtnCancel_Click()
        {
            if (PCL.ModLaunch.McLaunchLoaderReal is not null)
            {
                PCL.ModLaunch.McLaunchLoaderReal.Abort();
                PCL.ModLaunch.McLaunchLog("已取消启动");
                try
                {
                    if (PCL.ModLaunch.McLaunchWatcher is not null)
                    {
                        PCL.ModLaunch.McLaunchWatcher.Kill();
                    }
                    else if (PCL.ModLaunch.McLaunchProcess is not null)
                    {
                        if (!PCL.ModLaunch.McLaunchProcess.HasExited)
                            PCL.ModLaunch.McLaunchProcess.Kill();
                    }
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "取消启动结束进程失败", PCL.ModBase.LogLevel.Hint);
                }
            }
        }
        // 实例设置按钮
        private void BtnMore_Click(object sender, EventArgs e)
        {
            if (PCL.ModLaunch.McLaunchLoader.State == PCL.ModBase.LoadState.Loading)
                return;
            PCL.ModMinecraft.McInstanceCurrent.Load();
            PageInstanceLeft.Instance = PCL.ModMinecraft.McInstanceCurrent;
            if (File.Exists(PCL.ModMinecraft.McInstanceCurrent.Path + ".pclignore"))
            {
                PCL.ModMain.Hint("当前实例正在安装，暂无法进行实例设置！", PCL.ModMain.HintType.Critical);
                return;
            }
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup, (PCL.FormMain.PageSubType)0);
        }
        /// <summary>
    /// 每 0.2s 执行一次，刷新启动的数据 UI 显示。
    /// </summary>
        public void LaunchingRefresh()
        {
            try
            {
                if (PCL.ModLaunch.McLaunchLoaderReal.State == PCL.ModBase.LoadState.Aborted)
                    return;
                // 阶段状态获取
                bool IsLaunched = false; // 是否已经启动游戏，只是在等待窗口
                do
                {
                    try
                    {
                        bool exitTry = false;
                        foreach (var Loader in PCL.ModLaunch.McLaunchLoaderReal.GetLoaderList(false))
                        {
                            if (Loader.State == PCL.ModBase.LoadState.Loading || Loader.State == PCL.ModBase.LoadState.Waiting)
                            {
                                this.LabLaunchingStage.Text = Loader.Name;
                                IsLaunched = Loader.Name == "等待游戏窗口出现" || Loader.Name == "结束处理";
                                exitTry = true;
                                break;
                            }
                        }

                        if (exitTry)
                        {
                            break;
                        }
                        this.LabLaunchingStage.Text = "已完成";
                    }
                    catch (Exception ex)
                    {
                        PCL.ModBase.Log(ex, "获取是否启动完成失败，可能是由于启动状态改变导致集合已修改");
                        return;
                    }
                }
                while (false);
                if (PCL.ModAnimation.AniIsRun("Launch State Page"))
                    IsLaunched = false; // 等待页面切换动画完成
                                        // 计算应显示的进度
                double ActualProgress = PCL.ModLaunch.McLaunchLoaderReal.Progress;
                if (ActualProgress >= ShowProgress)
                    ShowProgress += (ActualProgress - ShowProgress) * 0.2d + 0.005d; // 向实际进度靠一点
                if (ActualProgress <= ShowProgress)
                    ShowProgress = ActualProgress; // 原来或处理后变得比实际进度高，直接回退
                if (IsLaunched)
                    ShowProgress = 1d; // 如果已经完成了，就不卖关子了
                                       // 文本
                this.LabLaunchingTitle.Text = IsLaunched ? "已启动游戏" : PCL.ModLaunch.CurrentLaunchOptions.SaveBatch is null ? "正在启动游戏" : "正在导出启动脚本";
                this.LabLaunchingProgress.Text = PCL.ModBase.StrFillNum(ShowProgress * 100d, 2) + " %";
                bool HasLaunchDownloader = false;
                try
                {
                    foreach (var Loader in PCL.ModNet.NetManager.Tasks)
                    {
                        if (Loader.RealParent is not null && Loader.RealParent.Name == "Minecraft 启动" && Loader.State == PCL.ModBase.LoadState.Loading)
                            HasLaunchDownloader = true;
                    }
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "获取 Minecraft 启动下载器失败，可能是因为启动被取消");
                    HasLaunchDownloader = false;
                }
                this.LabLaunchingDownload.Text = PCL.ModBase.GetString(PCL.ModNet.NetManager.Speed) + "/s";
                // 进度改变动画
                var AnimList = new List<PCL.ModAnimation.AniData>() { PCL.ModAnimation.AaGridLengthWidth(this.ProgressLaunchingFinished, ShowProgress - this.ProgressLaunchingFinished.Width.Value, 260, Ease: new PCL.ModAnimation.AniEaseOutFluent()), PCL.ModAnimation.AaGridLengthWidth(this.ProgressLaunchingUnfinished, 1d - ShowProgress - this.ProgressLaunchingUnfinished.Width.Value, 260, Ease: new PCL.ModAnimation.AniEaseOutFluent()) };
                bool IsDownloadStateChanged = HasLaunchDownloader == (this.LabLaunchingDownload.Visibility == Visibility.Collapsed);
                if (IsDownloadStateChanged)
                {
                    this.LabLaunchingDownload.Visibility = Visibility.Visible;
                    this.LabLaunchingDownloadLeft.Visibility = Visibility.Visible;
                    AnimList.AddRange(new[] { PCL.ModAnimation.AaOpacity(this.LabLaunchingDownload, (double)(HasLaunchDownloader ? 1 : 0) - this.LabLaunchingDownload.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabLaunchingDownloadLeft, (HasLaunchDownloader ? 0.5d : 0d) - this.LabLaunchingDownloadLeft.Opacity, 100), PCL.ModAnimation.AaCode(() => { if (!HasLaunchDownloader) { this.LabLaunchingDownload.Visibility = Visibility.Collapsed; this.LabLaunchingDownloadLeft.Visibility = Visibility.Collapsed; } }, 110) });
                }
                bool IsProgressStateChanged = !IsLaunched == (this.LabLaunchingProgress.Visibility == Visibility.Collapsed);
                if (IsProgressStateChanged)
                {
                    this.LabLaunchingProgress.Visibility = Visibility.Visible;
                    this.LabLaunchingProgressLeft.Visibility = Visibility.Visible;
                    AnimList.AddRange(new[] { PCL.ModAnimation.AaOpacity(this.LabLaunchingProgress, (double)(!IsLaunched ? 1 : 0) - this.LabLaunchingProgress.Opacity, 100), PCL.ModAnimation.AaOpacity(this.LabLaunchingProgressLeft, (!IsLaunched ? 0.5d : 0d) - this.LabLaunchingProgressLeft.Opacity, 100) });
                }
                PCL.ModAnimation.AniStart(AnimList, "Launching Progress");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新启动信息失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        private double ShowProgress = 0d;
        // 尺寸改变动画
        private bool IsWidthAnimating = false;
        private double ActualUsedWidth;
        private void PanLaunchingInfo_SizeChangedW(object sender, SizeChangedEventArgs e)
        {
            double DeltaWidth = e.NewSize.Width - e.PreviousSize.Width;
            if (e.PreviousSize.Width == 0d || IsWidthAnimating || Math.Abs(DeltaWidth) < 1d || this.PanLaunchingInfo.ActualWidth == 0d)
                return;
            PCL.ModAnimation.AniStart(new[] {
            PCL.ModAnimation.AaWidth(this.PanLaunchingInfo, DeltaWidth, 180, Ease: new PCL.ModAnimation.AniEaseOutFluent()),
            PCL.ModAnimation.AaCode(() =>
                {
                       IsWidthAnimating = false;
                       this.PanLaunchingInfo.Width = ActualUsedWidth;
                   }, After: true)
        }, "Launching Info Width");
            IsWidthAnimating = true;
            ActualUsedWidth = this.PanLaunchingInfo.Width;
            this.PanLaunchingInfo.Width = e.PreviousSize.Width;
        }
        private bool IsHeightAnimating = false;
        private double ActualUsedHeight;
        private void PanLaunchingInfo_SizeChangedH(object sender, SizeChangedEventArgs e)
        {
            double DeltaHeight = e.NewSize.Height - e.PreviousSize.Height;
            if (e.PreviousSize.Height == 0d || IsHeightAnimating || Math.Abs(DeltaHeight) < 1d || this.PanLaunchingInfo.ActualHeight == 0d)
                return;
            PCL.ModAnimation.AniStart(new[] {
            PCL.ModAnimation.AaHeight(this.PanLaunchingInfo, DeltaHeight, 180, Ease: new PCL.ModAnimation.AniEaseOutFluent()),
            PCL.ModAnimation.AaCode(() =>
                {
                       IsHeightAnimating = false;
                       this.PanLaunchingInfo.Height = ActualUsedHeight;
                   }, After: true)
        }, "Launching Info Height");
            IsHeightAnimating = true;
            ActualUsedHeight = this.PanLaunchingInfo.Height;
            this.PanLaunchingInfo.Height = e.PreviousSize.Height;
        }

    }
}