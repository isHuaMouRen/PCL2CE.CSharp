using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageLaunchRight : PCL.IRefreshable
    {
        public PageLaunchRight()
        {
            OnlineLoader = new PCL.ModLoader.LoaderTask<string, int>("下载主页", this.OnlineLoaderSub) { ReloadTimeout = 10 * 60 * 1000 };
            this.Loaded += (_, __) => Init();
            this.Loaded += (_, __) => Refresh();
        }

        private void Init()
        {
            this.PanBack.ScrollToHome();
            this.PanScroll = this.PanBack; // 不知道为啥不能在 XAML 设置
            this.PanLog.Visibility = PCL.ModBase.ModeDebug ? Visibility.Visible : Visibility.Collapsed;
            // 社区版提示
            this.PanHint.Visibility = Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiLauncherCEHint")) ? Visibility.Visible : Visibility.Collapsed;
            this.LabHint1.Text = "社区版包含未在官方主线版本发布的功能，仅用于尝鲜。请不要向官方仓库反馈社区版的问题哦！";
            this.LabHint2.Text = $"若要永久隐藏此提示，请参阅 README。";
        }

        // 暂时关闭快照版提示
        private void BtnHintClose_Click(object sender, EventArgs e)
        {
            PCL.ModAnimation.AniDispose(this.PanHint, true);
        }

        #region 主页

        /// <summary>
    /// 刷新主页。
    /// </summary>
        private void Refresh()
        {
            PCL.ModBase.RunInNewThread(() => { try { lock (RefreshLock) RefreshReal(); } catch (Exception ex) { PCL.ModBase.Log(ex, "加载 PCL 主页自定义信息失败", PCL.ModBase.ModeDebug ? PCL.ModBase.LogLevel.Msgbox : PCL.ModBase.LogLevel.Hint); } }, $"刷新主页 #{PCL.ModBase.GetUuid()}");
        }
        private void RefreshReal()
        {
            string Content = "";
            string Url;
            switch (PCL.ModBase.Setup.Get("UiCustomType"))
            {
                case var @case when Operators.ConditionalCompareObjectEqual(@case, 1, false):
                    {
                        // 加载本地文件
                        PCL.ModBase.Log("[Page] 主页自定义数据来源：本地文件");
                        Content = PCL.ModBase.ReadFile(PCL.ModBase.ExePath + @"PCL\Custom.xaml"); // ReadFile 会进行存在检测
                        break;
                    }
                case var case1 when Operators.ConditionalCompareObjectEqual(case1, 2, false):
                    {
                        Url = Conversions.ToString(PCL.ModBase.Setup.Get("UiCustomNet"));
                    Download:
                        ;

                        // 加载联网文件
                        if (string.IsNullOrWhiteSpace(Url))
                            break;
                        if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(Url, PCL.ModBase.Setup.Get("CacheSavedPageUrl"), false)) && File.Exists(PCL.ModBase.PathTemp + @"Cache\Custom.xaml"))
                        {
                            // 缓存可用
                            PCL.ModBase.Log("[Page] 主页自定义数据来源：联网缓存文件");
                            Content = PCL.ModBase.ReadFile(PCL.ModBase.PathTemp + @"Cache\Custom.xaml");
                            // 后台更新缓存
                            OnlineLoader.Start(Url);
                        }
                        else
                        {
                            // 缓存不可用
                            PCL.ModBase.Log("[Page] 主页自定义数据来源：联网全新下载");
                            PCL.ModMain.Hint("正在加载主页……");
                            PCL.ModBase.RunInUiWait(() => LoadContent("")); // 在加载结束前清空页面
                            PCL.ModBase.Setup.Set("CacheSavedPageVersion", "");
                            OnlineLoader.Start(Url); // 下载完成后将会再次触发更新
                            return;
                        }

                        break;
                    }
                case var case2 when Operators.ConditionalCompareObjectEqual(case2, 3, false):
                    {
                        switch (PCL.ModBase.Setup.Get("UiCustomPreset"))
                        {
                            case var case3 when Operators.ConditionalCompareObjectEqual(case3, 0, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：你知道吗");
                                    Content = @"
                            <local:MyCard Title=""你知道吗？"" Margin=""0,0,0,15"">
                                <TextBlock Margin=""25,38,23,15"" FontSize=""13.5"" IsHitTestVisible=""False"" Text=""{hint}"" TextWrapping=""Wrap"" Foreground=""{DynamicResource ColorBrush1}"" />
                                <local:MyIconButton Height=""22"" Width=""22"" Margin=""9"" VerticalAlignment=""Top"" HorizontalAlignment=""Right"" 
                                    EventType=""刷新主页"" EventData=""/""
                                    Logo=""M875.52 148.48C783.36 56.32 655.36 0 512 0 291.84 0 107.52 138.24 30.72 332.8l122.88 46.08C204.8 230.4 348.16 128 512 128c107.52 0 199.68 40.96 271.36 112.64L640 384h384V0L875.52 148.48zM512 896c-107.52 0-199.68-40.96-271.36-112.64L384 640H0v384l148.48-148.48C240.64 967.68 368.64 1024 512 1024c220.16 0 404.48-138.24 481.28-332.8L870.4 645.12C819.2 793.6 675.84 896 512 896z"" />
                            </local:MyCard>";
                                    break;
                                }
                            case var case4 when Operators.ConditionalCompareObjectEqual(case4, 1, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：回声洞");
                                    Content = @"
                            <local:MyCard Title=""回声洞"" Margin=""0,0,0,15"">
                                <TextBlock Margin=""25,38,23,15"" FontSize=""13.5"" IsHitTestVisible=""False"" Text=""{cave}"" TextWrapping=""Wrap"" Foreground=""{DynamicResource ColorBrush1}"" />
                                <local:MyIconButton Height=""22"" Width=""22"" Margin=""9"" VerticalAlignment=""Top"" HorizontalAlignment=""Right"" 
                                    EventType=""刷新主页"" EventData=""/""
                                    Logo=""M875.52 148.48C783.36 56.32 655.36 0 512 0 291.84 0 107.52 138.24 30.72 332.8l122.88 46.08C204.8 230.4 348.16 128 512 128c107.52 0 199.68 40.96 271.36 112.64L640 384h384V0L875.52 148.48zM512 896c-107.52 0-199.68-40.96-271.36-112.64L384 640H0v384l148.48-148.48C240.64 967.68 368.64 1024 512 1024c220.16 0 404.48-138.24 481.28-332.8L870.4 645.12C819.2 793.6 675.84 896 512 896z"" />
                            </local:MyCard>";
                                    break;
                                }
                            case var case5 when Operators.ConditionalCompareObjectEqual(case5, 2, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：Minecraft 新闻");
                                    Url = "https://pcl.mcnews.thestack.top";
                                    goto Download;
                                    break;
                                }
                            case var case6 when Operators.ConditionalCompareObjectEqual(case6, 3, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：简单主页");
                                    Url = "https://pclhomeplazaoss.lingyunawa.top:26994/d/Homepages/MFn233/Custom.xaml";
                                    goto Download;
                                    break;
                                }
                            case var case7 when Operators.ConditionalCompareObjectEqual(case7, 4, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：每日整合包推荐");
                                    Url = "https://pclsub.sodamc.com/";
                                    goto Download;
                                    break;
                                }
                            case var case8 when Operators.ConditionalCompareObjectEqual(case8, 5, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：Minecraft 皮肤推荐");
                                    Url = "https://forgepixel.com/pcl_sub_file";
                                    goto Download;
                                    break;
                                }
                            case var case9 when Operators.ConditionalCompareObjectEqual(case9, 6, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：OpenBMCLAPI 仪表盘 Lite");
                                    Url = "https://pcl-bmcl.milu.ink/";
                                    goto Download;
                                    break;
                                }
                            case var case10 when Operators.ConditionalCompareObjectEqual(case10, 7, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：主页市场");
                                    Url = "https://pclhomeplazaoss.lingyunawa.top:26994/d/Homepages/JingHai-Lingyun/Custom.xaml";
                                    goto Download;
                                    break;
                                }
                            case var case11 when Operators.ConditionalCompareObjectEqual(case11, 8, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：更新日志");
                                    Url = "https://pclhomeplazaoss.lingyunawa.top:26994/d/Homepages/Joker2184/UpdateHomepage.xaml";
                                    goto Download;
                                    break;
                                }
                            case var case12 when Operators.ConditionalCompareObjectEqual(case12, 9, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：PCL 新功能说明书");
                                    Url = "https://raw.gitcode.com/WForst-Breeze/WhatsNewPCL/raw/main/Custom.xaml";
                                    goto Download;
                                    break;
                                }
                            case var case13 when Operators.ConditionalCompareObjectEqual(case13, 10, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：OpenMCIM Dashboard");
                                    Url = "https://files.mcimirror.top/PCL";
                                    goto Download;
                                    break;
                                }
                            case var case14 when Operators.ConditionalCompareObjectEqual(case14, 11, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：杂志主页");
                                    Url = "https://pclhomeplazaoss.lingyunawa.top:26994/d/Homepages/Ext1nguisher/Custom.xaml";
                                    goto Download;
                                    break;
                                }
                            case var case15 when Operators.ConditionalCompareObjectEqual(case15, 12, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：PCL GitHub 仪表盘");
                                    Url = "https://ddf.pcl-community.org/Custom.xaml";
                                    goto Download;
                                    break;
                                }
                            case var case16 when Operators.ConditionalCompareObjectEqual(case16, 13, false):
                                {
                                    PCL.ModBase.Log("[Page] 主页预设：PCL CE 公告栏");
                                    Url = "https://s3.pysio.online/pcl2-ce/apiv2/pages/announce.xaml";
                                    goto Download;
                                    break;
                                }
                        }

                        break;
                    }
            }
            PCL.ModBase.RunInUi(() => LoadContent(Content));
        }
        private object RefreshLock = new object();

        // 联网获取主页文件
        private PCL.ModLoader.LoaderTask<string, int> OnlineLoader;
        private void OnlineLoaderSub(PCL.ModLoader.LoaderTask<string, int> Task)
        {
            string Address = Task.Input; // #3721 中连续触发两次导致内容变化
            try
            {
                // 获取版本校验地址
                string VersionAddress;
                if (Address.Contains(".xaml"))
                {
                    VersionAddress = Address.Replace(".xaml", ".xaml.ini");
                }
                else
                {
                    VersionAddress = Address.BeforeFirst("?");
                    if (!VersionAddress.EndsWith("/"))
                        VersionAddress += "/";
                    VersionAddress += "version";
                    if (Address.Contains("?"))
                        VersionAddress += "?" + Address.AfterFirst("?");
                }
                // 校验版本
                string Version = "";
                bool NeedDownload = true;
                try
                {
                    Version = Conversions.ToString(PCL.ModNet.NetGetCodeByRequestOnce(VersionAddress, Timeout: 10000));
                    if (Version.Length > 1000)
                        throw new Exception($"获取的主页版本过长（{Version.Length} 字符）");
                    string CurrentVersion = Conversions.ToString(PCL.ModBase.Setup.Get("CacheSavedPageVersion"));
                    if (!string.IsNullOrEmpty(Version) && !string.IsNullOrEmpty(CurrentVersion) && (Version ?? "") == (CurrentVersion ?? ""))
                    {
                        PCL.ModBase.Log($"[Page] 当前缓存的主页已为最新，当前版本：{Version}，检查源：{VersionAddress}");
                        NeedDownload = false;
                    }
                    else
                    {
                        PCL.ModBase.Log($"[Page] 需要下载联网主页，当前版本：{Version}，检查源：{VersionAddress}");
                    }
                }
                catch (Exception exx)
                {
                    PCL.ModBase.Log(exx, $"联网获取主页版本失败", PCL.ModBase.LogLevel.Developer);
                    PCL.ModBase.Log($"[Page] 无法检查联网主页版本，将直接下载，检查源：{VersionAddress}");
                }
                // 实际下载
                if (NeedDownload)
                {
                    string FileContent = Conversions.ToString(PCL.ModNet.NetGetCodeByRequestRetry(Address));
                    PCL.ModBase.Log($"[Page] 已联网下载主页，内容长度：{FileContent.Length}，来源：{Address}");
                    PCL.ModBase.Setup.Set("CacheSavedPageUrl", Address);
                    PCL.ModBase.Setup.Set("CacheSavedPageVersion", Version);
                    PCL.ModBase.WriteFile(PCL.ModBase.PathTemp + @"Cache\Custom.xaml", FileContent);
                }
                // 要求刷新
                PCL.ModBase.RunInUi(this.Refresh); // 不直接调用 Refresh，以防止死循环（#6245）
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"下载主页失败（{Address}）", PCL.ModBase.ModeDebug ? PCL.ModBase.LogLevel.Msgbox : PCL.ModBase.LogLevel.Hint);
            }
        }

        /// <summary>
    /// 立即强制刷新主页。
    /// 必须在 UI 线程调用。
    /// </summary>
        public void ForceRefresh()
        {
            PCL.ModBase.Log("[Page] 要求强制刷新主页");
            ClearCache();
            // 实际的刷新
            if (PCL.ModMain.FrmMain.PageCurrent.Page == PCL.FormMain.PageType.Launch)
            {
                this.PanBack.ScrollToHome();
                Refresh();
            }
            else
            {
                PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Launch);
            }
        }

        void PCL.IRefreshable.Refresh() => ForceRefresh();

        /// <summary>
    /// 清空主页缓存信息。
    /// </summary>
        private void ClearCache()
        {
            LoadedContentHash = -1;
            OnlineLoader.Input = "";
            PCL.ModBase.Setup.Set("CacheSavedPageUrl", "");
            PCL.ModBase.Setup.Set("CacheSavedPageVersion", "");
            PCL.ModBase.Log("[Page] 已清空主页缓存");
        }

        /// <summary>
    /// 从文本内容中加载主页。
    /// 必须在 UI 线程调用。
    /// </summary>
        private void LoadContent(string Content)
        {
            lock (LoadContentLock)
            {
                // 如果加载目标内容一致则不加载
                int Hash = Content.GetHashCode();
                if (Hash == LoadedContentHash)
                    return;
                LoadedContentHash = Hash;
                // 实际加载内容
                this.PanCustom.Children.Clear();
                if (string.IsNullOrWhiteSpace(Content))
                {
                    PCL.ModBase.Log($"[Page] 实例化：清空主页 UI，来源为空");
                    return;
                }
                var LoadStartTime = DateTime.Now;
                try
                {
                    // 修改时应同时修改 PageOtherHelpDetail.Init
                    Content = PCL.ModMain.HelpArgumentReplace(Content);
                    while (Content.Contains("xmlns"))
                        Content = Content.RegexReplace("xmlns[^\"']*(\"|')[^\"']*(\"|')", "").Replace("xmlns", "");
                    Content = "<StackPanel xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:sys=\"clr-namespace:System;assembly=System.Runtime\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:local=\"clr-namespace:PCL;assembly=Plain Craft Launcher 2\">" + Content + "</StackPanel>";
                    PCL.ModBase.Log($"[Page] 实例化：加载主页 UI 开始，最终内容长度：{Content.Count()}");
                    this.PanCustom.Children.Add((UIElement)PCL.ModBase.GetObjectFromXML(Content));
                }
                catch (Exception ex)
                {
                    if (PCL.ModBase.ModeDebug)
                    {
                        PCL.ModBase.Log(ex, "加载失败的主页内容：" + Constants.vbCrLf + Content);
                        if (PCL.ModMain.MyMsgBox(ex is UnauthorizedAccessException ? ex.Message : $"主页内容编写有误，请根据下列错误信息进行检查：{Constants.vbCrLf}{ex.ToString()}", "加载主页界面失败", "重试", "取消") == 1)
                        {
                            goto Refresh; // 防止 SyncLock 死锁
                        }
                    }
                    else
                    {
                        PCL.ModBase.Log(ex, "加载主页界面失败", PCL.ModBase.LogLevel.Hint);
                    }
                    return;
                }
                int LoadCostTime = (DateTime.Now - LoadStartTime).Milliseconds;
                PCL.ModBase.Log($"[Page] 实例化：加载主页 UI 完成，耗时 {LoadCostTime}ms");
                if (LoadCostTime > 3000)
                    PCL.ModMain.Hint($"主页加载过于缓慢（花费了 {Math.Round(LoadCostTime / 1000d, 1)} 秒），请向主页作者反馈此问题，或暂时停止使用该主页");
            }
            return;
        Refresh:
            ;

            ForceRefresh();
        }
        private int LoadedContentHash = -1;
        private object LoadContentLock = new object();

        #endregion

    }
}