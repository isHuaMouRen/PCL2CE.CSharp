using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageDownloadCompDetail
    {
        private MyCompItem CompItem = null;

        #region 加载器

        private PCL.ModLoader.LoaderTask<int, List<PCL.ModComp.CompFile>> CompFileLoader;

        public PageDownloadCompDetail()
        {
            CompFileLoader = new PCL.ModLoader.LoaderTask<int, List<PCL.ModComp.CompFile>>("Comp File", Task =>
            {
                LoadTargetFromAdditional();
                var Result = PCL.ModComp.CompFilesGet(Project.Id, Project.FromCurseForge);
                if (Task.IsAborted)
                    return;
                Task.Output = Result;
            });
            this.Initialized += PageDownloadCompDetail_Inited;
            this.Loaded += (_, __) => LoadTargetFromAdditional();
            this.PageEnter += Init;
        }

        // 初始化加载器信息
        private void PageDownloadCompDetail_Inited(object sender, EventArgs e)
        {
            LoadTargetFromAdditional();
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanMain, this.CardIntro, CompFileLoader, (_) => Load_OnFinish());
        }
        public void LoadTargetFromAdditional()
        {
            Project = (PCL.ModComp.CompProject)PCL.ModMain.FrmMain.PageCurrent.Additional(0);
            TargetVersion = Conversions.ToString(PCL.ModMain.FrmMain.PageCurrent.Additional(2));
            TargetLoader = (PCL.ModComp.CompLoaderType)Conversions.ToInteger(PCL.ModMain.FrmMain.PageCurrent.Additional(3));
            PageType = (PCL.ModComp.CompType)Conversions.ToInteger(PCL.ModMain.FrmMain.PageCurrent.Additional(4));
        }
        private PCL.ModComp.CompProject Project;
        private string TargetVersion;
        private PCL.ModComp.CompLoaderType TargetLoader;
        /// <summary>
    /// 当前页面应展示的内容类别。可能为 Any。
    /// </summary>
        private PCL.ModComp.CompType PageType;
        // 自动重试
        private void Load_State(object sender, PCL.MyLoading.MyLoadingState state, PCL.MyLoading.MyLoadingState oldState)
        {
            switch (CompFileLoader.State)
            {
                case PCL.ModBase.LoadState.Failed:
                    {
                        string ErrorMessage = "";
                        if (CompFileLoader.Error is not null)
                            ErrorMessage = CompFileLoader.Error.Message;
                        if (ErrorMessage.Contains("不是有效的 Json 文件"))
                        {
                            PCL.ModBase.Log("[Comp] 下载的文件 Json 列表损坏，已自动重试", PCL.ModBase.LogLevel.Debug);
                            this.PageLoaderRestart();
                        }

                        break;
                    }
            }
        }
        // 结果 UI 化
        private class CardSorter : IComparer<string>
        {
            public string Topmost = "";
            public int Compare(string x, string y)
            {
                // 相同
                if ((x ?? "") == (y ?? ""))
                    return 0;
                // 置顶
                if ((x ?? "") == (Topmost ?? ""))
                    return -1;
                if ((y ?? "") == (Topmost ?? ""))
                    return 1;
                // 特殊版本
                bool IsXSpecial = x.EndsWithF("版本");
                bool IsYSpecial = y.EndsWithF("版本");
                if (IsXSpecial && IsYSpecial)
                    return string.Compare(x, y, StringComparison.Ordinal);
                if (IsXSpecial)
                    return 1;
                if (IsYSpecial)
                    return -1;
                // 比较版本号
                int VersionCodeSort = -PCL.ModMinecraft.VersionSortInteger(x.Replace(x.BeforeFirst(" ") + " ", ""), y.Replace(y.BeforeFirst(" ") + " ", ""));
                if (VersionCodeSort != 0)
                    return VersionCodeSort;
                // 比较全部
                return -PCL.ModMinecraft.VersionSortInteger(x, y);
            }
            public CardSorter(string Topmost = "")
            {
                this.Topmost = Topmost ?? "";
            }
        }

        private string VersionFilter;
        private bool IsMajorVersionFilter; // 是否按大版本号筛选（1.21 / 1.20 / 1.19 / ...）而非小版本号（1.21.1 / 1.21 / 1.20.4 / ...）
                                           // 筛选类型相同的结果（Modrinth 会返回 Mod、服务端插件、数据包混合的列表）
        private List<PCL.ModComp.CompFile> GetResults()
        {
            var Results = CompFileLoader.Output;
            if (PageType == PCL.ModComp.CompType.Any)
            {
                Results = Results.Where(r => r.Type != PCL.ModComp.CompType.Plugin).ToList();
            }
            else if (PageType == PCL.ModComp.CompType.Shader || PageType == PCL.ModComp.CompType.ResourcePack)
            {
            }
            // 不筛选光影和资源包，否则原版光影会因为是资源包格式而被过滤（Meloong-Git/#6473）
            else
            {
                Results = Results.Where(r => r.Type == PageType).ToList();
            }
            return Results;
        }
        private void Load_OnFinish()
        {
            var Results = GetResults();

            // 初始化筛选器
            List<string> VersionFilters;

            // 按小版本号筛选？
            IsMajorVersionFilter = false;
            VersionFilters = Results.SelectMany(v => v.GameVersions).Select(v => GetGroupedVersionName(v, IsMajorVersionFilter, true)).Distinct().OrderByDescending(s => s, new PCL.ModMinecraft.VersionComparer()).ToList();
            // 按大版本号筛选？
            if (VersionFilters.Count >= 9)
            {
                IsMajorVersionFilter = true;
                VersionFilters = Results.SelectMany(v => v.GameVersions).Select(v => GetGroupedVersionName(v, IsMajorVersionFilter, true)).Distinct().OrderByDescending(s => s, new PCL.ModMinecraft.VersionComparer()).ToList();
            }

            // UI 化筛选器
            this.PanFilter.Children.Clear();
            if (VersionFilters.Count < 2)
            {
                this.CardFilter.Visibility = Visibility.Collapsed;
                VersionFilter = null;
            }
            else
            {
                this.CardFilter.Visibility = Visibility.Visible;
                VersionFilters.Insert(0, "全部");
                // 转化为按钮
                foreach (string Version in VersionFilters)
                {
                    var NewButton = new PCL.MyRadioButton() { Text = Version, Margin = new Thickness(2d, 0d, 2d, 0d), ColorType = PCL.MyRadioButton.ColorState.Highlight };
                    NewButton.LabText.Margin = new Thickness(-2, 0d, 8d, 0d);
                    NewButton.Check += (global::PCL.MyRadioButton sender, bool raiseByMouse) =>
        {
            VersionFilter = sender.Text == "全部" ? (string)null : sender.Text;
            UpdateFilterResult();
        };
                    this.PanFilter.Children.Add(NewButton);
                }
                // 自动选择
                PCL.MyRadioButton ToCheck = (PCL.MyRadioButton)null;
                if (!string.IsNullOrEmpty(TargetVersion))
                {
                    var TargetFile = Results.FirstOrDefault(v => v.GameVersions.Contains(TargetVersion));
                    if (TargetFile is not null)
                    {
                        string TargetGroup = GetGroupedVersionName(TargetVersion, IsMajorVersionFilter, true);
                        foreach (PCL.MyRadioButton Button in this.PanFilter.Children)
                        {
                            if ((Button.Text ?? "") != (TargetGroup ?? ""))
                                continue;
                            ToCheck = Button;
                            break;
                        }
                    }
                }
                if (ToCheck is null)
                    ToCheck = (PCL.MyRadioButton)this.PanFilter.Children[0];
                ToCheck.Checked = true;
            }

            // 更新筛选结果（文件列表 UI 化）
            UpdateFilterResult();
        }
        private void UpdateFilterResult()
        {
            var Results = GetResults();

            string targetVersionText = TargetLoader != PCL.ModComp.CompLoaderType.Any ? TargetLoader.ToString() + " " : "";
            string TargetCardName = !string.IsNullOrEmpty(TargetVersion) || TargetLoader != PCL.ModComp.CompLoaderType.Any ? $"所选版本：{targetVersionText}{TargetVersion}" : "";
            // 归类到卡片下
            var Dict = new SortedDictionary<string, List<PCL.ModComp.CompFile>>(new CardSorter(TargetCardName));
            Dict.Add("其他版本", new List<PCL.ModComp.CompFile>());
            var SupportedLoaders = new List<int>((IEnumerable<int>)Enum.GetValues(typeof(PCL.ModComp.CompLoaderType)));
            foreach (PCL.ModComp.CompFile Version in Results)
            {
                foreach (var GameVersion in Version.GameVersions)
                {
                    // 检查是否符合版本筛选器
                    if (VersionFilter is not null && (this.GetGroupedVersionName(GameVersion, IsMajorVersionFilter, true) ?? "") != (VersionFilter ?? ""))
                        continue;
                    // 决定添加到哪个卡片
                    string VerName = this.GetGroupedVersionName(GameVersion, false, false);
                    // 遍历加入的加载器列表
                    var Loaders = new List<string>();
                    if (Project.ModLoaders.Count > 1 && Version.Type == PCL.ModComp.CompType.Mod && VerName.StartsWith("1.")) // 工程至少有两个加载器
                                                                                                                              // 是 Mod
                                                                                                                              // 不是 “快照版本” 之类的
                    {
                        foreach (var Loader in Version.ModLoaders)
                        {
                            if (Conversions.ToBoolean(Loader == PCL.ModComp.CompLoaderType.Quilt && PCL.ModBase.Setup.Get("ToolDownloadIgnoreQuilt")))
                                continue;
                            if (SupportedLoaders.Contains((int)Loader))
                                Loaders.Add(Loader.ToString() + " ");
                        }
                    }
                    if (!Loaders.Any())
                        Loaders.Add(""); // 保底加一个空的，确保它在一张卡片里
                                         // 实际添加
                    foreach (var Loader in Loaders)
                    {
                        string TargetCard = Loader + VerName;
                        if (!Dict.ContainsKey(TargetCard))
                            Dict.Add(TargetCard, new List<PCL.ModComp.CompFile>());
                        if (!Dict[TargetCard].Contains(Version))
                            Dict[TargetCard].Add(Version);
                    }
                }
            }
            // 添加筛选的版本的卡片
            if (!string.IsNullOrEmpty(TargetCardName) && (VersionFilter is null || GetGroupedVersionName(TargetVersion, IsMajorVersionFilter, true).StartsWithF(VersionFilter)))
            {
                Dict.Add(TargetCardName, new List<PCL.ModComp.CompFile>());
                foreach (PCL.ModComp.CompFile Version in Results)
                {
                    if (Version.GameVersions.Contains(TargetVersion) && (TargetLoader == PCL.ModComp.CompLoaderType.Any || Version.ModLoaders.Contains(TargetLoader)))
                    {
                        // 检查是否符合版本筛选器
                        if (VersionFilter is not null && !Version.GameVersions.Any(v => (this.GetGroupedVersionName(v, IsMajorVersionFilter, true) ?? "") == (VersionFilter ?? "")))
                            continue;
                        if (!Dict[TargetCardName].Contains(Version))
                            Dict[TargetCardName].Add(Version);
                    }
                }
            }
            // 转化为 UI
            try
            {
                this.PanResults.Children.Clear();
                foreach (KeyValuePair<string, List<PCL.ModComp.CompFile>> Pair in Dict)
                {
                    if (!Pair.Value.Any())
                        continue;
                    // 增加卡片
                    var NewCard = new PCL.MyCard() { Title = Pair.Key, Margin = new Thickness(0d, 0d, 0d, 15d) }; // 9 是安装，8 是另存为
                    var NewStack = new StackPanel() { Margin = new Thickness(20d, (double)PCL.MyCard.SwapedHeight, 18d, 0d), VerticalAlignment = VerticalAlignment.Top, RenderTransform = new TranslateTransform(0d, 0d), Tag = Pair.Value };
                    NewCard.Children.Add(NewStack);
                    NewCard.InstallMethod = new Action<StackPanel>((Stack) =>
                        {
                            Stack.Tag = PCL.ModBase.Sort((IList<PCL.ModComp.CompFile>)(List<PCL.ModComp.CompFile>)Stack.Tag, (a, b) => a.ReleaseDate > b.ReleaseDate);
                            bool BadDisplayName = ((List<PCL.ModComp.CompFile>)Stack.Tag).Distinct((a, b) => (a.DisplayName ?? "") == (b.DisplayName ?? "")).Count != ((List<PCL.ModComp.CompFile>)Stack.Tag).Count;
                            if (Project.Type == PCL.ModComp.CompType.ModPack)
                            {
                                foreach (var item in (IEnumerable)Stack.Tag)
                                    Stack.Children.Add(((PCL.ModComp.CompFile)item).ToListItem((_, __) => PCL.ModMain.FrmDownloadCompDetail.Install_Click(), PCL.ModMain.FrmDownloadCompDetail.Save_Click, BadDisplayName: BadDisplayName));
                            }
                            else if (Project.Type == PCL.ModComp.CompType.World)
                            {
                                foreach (var item in (IEnumerable)Stack.Tag)
                                    Stack.Children.Add(((PCL.ModComp.CompFile)item).ToListItem((_, __) => PCL.ModMain.FrmDownloadCompDetail.InstallWorld_Click(), PCL.ModMain.FrmDownloadCompDetail.Save_Click, BadDisplayName: BadDisplayName));
                            }
                            else
                            {
                                PCL.ModComp.CompFilesCardPreload(Stack, (List<PCL.ModComp.CompFile>)Stack.Tag);

                                foreach (var item in (IEnumerable)Stack.Tag)
                                    Stack.Children.Add(((PCL.ModComp.CompFile)item).ToListItem(PCL.ModMain.FrmDownloadCompDetail.Save_Click, BadDisplayName: BadDisplayName));
                            }
                        });
                    NewCard.SwapControl = NewStack;
                    this.PanResults.Children.Add(NewCard);
                    // 确定卡片是否展开
                    if ((Pair.Key ?? "") == (TargetCardName ?? "") || PCL.ModMain.FrmMain.PageCurrent.Additional is not null && ((List<string>)PCL.ModMain.FrmMain.PageCurrent.Additional(1)).Contains(NewCard.Title)) // #2761
                    {
                        NewCard.StackInstall(); // 9 是安装，8 是另存为
                    }
                    else
                    {
                        NewCard.IsSwapped = true;
                    }
                    // 增加提示
                    if (Pair.Key == "其他版本")
                    {
                        NewStack.Children.Add(new PCL.MyHint() { Text = "由于版本信息更新缓慢，可能无法识别刚更新的 MC 版本。几天后即可正常识别。", Theme = PCL.MyHint.Themes.Yellow, Margin = new Thickness(5d, 0d, 0d, 8d) });
                    }
                }
                // 如果只有一张卡片，展开第一张卡片
                if (this.PanResults.Children.Count == 1)
                {
                    ((PCL.MyCard)this.PanResults.Children[0]).IsSwapped = false;
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "可视化工程下载列表出错", PCL.ModBase.LogLevel.Feedback);
            }
        }
        private string GetGroupedVersionName(string Name, bool MajorOnly, bool FoldOldRelease)
        {
            if (Name is null)
            {
                return "其他版本";
            }
            else if (Name.Contains("w"))
            {
                return "快照版本";
            }
            else if (Name.StartsWith("1.0") || !Name.StartsWith("1.") || FoldOldRelease && PCL.ModBase.Val(Name.Split(".")[1]) < 10d)
            {
                return "远古版本";
            }
            else
            {
                return MajorOnly ? "1." + Name.Split(".")[1].BeforeFirst(" ") : Name;
            }
        }

        #endregion
        private bool IsFirstInit = true;
        private void Init()
        {
            PCL.ModAnimation.AniControlEnabled += 1;
            Project = (PCL.ModComp.CompProject)PCL.ModMain.FrmMain.PageCurrent.Additional(0);
            this.PanBack.ScrollToHome();
            // 重启加载器
            if (IsFirstInit)
            {
                // 在 Me.Initialized 已经初始化了加载器，不再重复初始化
                IsFirstInit = false;
            }
            else
            {
                this.PageLoaderRestart(IsForceRestart: true);
            }
            // 放置当前工程
            if (CompItem is not null)
                this.PanIntro.Children.Remove(CompItem);
            CompItem = Project.ToCompItem(true, true);
            CompItem.CanInteraction = false;
            CompItem.ShowFavoriteBtn = false;
            CompItem.Margin = new Thickness(-7, -7, 0d, 8d);
            this.PanIntro.Children.Insert(0, CompItem);

            // 决定按钮显示
            this.BtnIntroWeb.Text = Project.FromCurseForge ? "CurseForge" : "Modrinth";
            this.BtnIntroWiki.Visibility = Project.WikiId == 0 ? Visibility.Collapsed : Visibility.Visible;

            PCL.ModAnimation.AniControlEnabled -= 1;
        }

        // 整合包安装
        public void Install_Click(PCL.MyListItem sender, EventArgs e)
        {
            try
            {

                // 获取基本信息
                PCL.ModComp.CompFile File = (PCL.ModComp.CompFile)sender.Tag;
                string LoaderName = $"{(Project.FromCurseForge ? "CurseForge" : "Modrinth")} 整合包下载：{Project.TranslatedName} ";

                // 获取实例名
                string PackName = Project.TranslatedName.Replace(".zip", "").Replace(".rar", "").Replace(".mrpack", "").Replace(@"\", "＼").Replace("/", "／").Replace("|", "｜").Replace(":", "：").Replace("<", "＜").Replace(">", "＞").Replace("*", "＊").Replace("?", "？").Replace("\"", "").Replace("： ", "：");
                var Validate = new PCL.ValidateFolderName(PCL.ModMinecraft.PathMcFolder + "versions");
                if (!string.IsNullOrEmpty(Validate.Validate(PackName)))
                    PackName = "";
                string InstanceName = PCL.ModMain.MyMsgBoxInput("输入实例名称", "", PackName, new System.Collections.ObjectModel.Collection<PCL.ValidateType>() { Validate });
                if (string.IsNullOrEmpty(InstanceName))
                    return;

                // 构造步骤加载器
                var Loaders = new List<PCL.ModLoader.LoaderBase>();
                string Target = $@"{PCL.ModMinecraft.PathMcFolder}versions\{InstanceName}\原始整合包.{(Project.FromCurseForge ? "zip" : "mrpack")}";
                string LogoFileAddress = PCL.MyImage.GetTempPath(CompItem.Logo);
                Loaders.Add(new PCL.ModNet.LoaderDownload("下载整合包文件", new List<PCL.ModNet.NetFile>() { File.ToNetFile(Target) }) { ProgressWeight = 10d, Block = true });
                Loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("准备安装整合包", () => PCL.ModModpack.ModpackInstall(Target, InstanceName, System.IO.File.Exists(LogoFileAddress) ? LogoFileAddress : null, File.ProjectId)) { ProgressWeight = 0.1d });

                // 启动
                var Loader = new PCL.ModLoader.LoaderCombo<string>(LoaderName, (IEnumerable<PCL.ModLoader.LoaderBase>)Loaders)
                {
                    OnStateChanged = new Action<PCL.ModLoader.LoaderBase>(MyLoader =>
                            {
                                switch (MyLoader.State)
                                {
                                    case PCL.ModBase.LoadState.Failed:
                                        {
                                            PCL.ModMain.Hint(MyLoader.Name + "失败：" + MyLoader.Error.Message, PCL.ModMain.HintType.Critical);
                                            break;
                                        }
                                    case PCL.ModBase.LoadState.Aborted:
                                        {
                                            PCL.ModMain.Hint(MyLoader.Name + "已取消！", PCL.ModMain.HintType.Info);
                                            break;
                                        }
                                    case PCL.ModBase.LoadState.Loading:
                                        {
                                            return; // 不重新加载版本列表
                                        }
                                }
                                ModDownloadLib.McInstallFailedClearFolder(MyLoader);
                            })
                };
                Loader.Start(PCL.ModMinecraft.PathMcFolder + @"versions\" + InstanceName + @"\");
                PCL.ModLoader.LoaderTaskbarAdd(Loader);
                PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "下载资源整合包失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        // 世界下载
        public void InstallWorld_Click(PCL.MyListItem sender, EventArgs e)
        {
            try
            {

                // 获取基本信息
                PCL.ModComp.CompFile File = (PCL.ModComp.CompFile)sender.Tag;
                string LoaderName = $"{(Project.FromCurseForge ? "CurseForge" : "Modrinth")} 世界下载：{Project.TranslatedName} ";

                // 确认默认保存位置
                string DefaultFolder = null;
                string SubFolder = @"saves\";
                Func<PCL.ModMinecraft.McInstance, bool> IsVersionSuitable = null;
                // 获取资源所需的加载器
                var AllowedLoaders = new List<PCL.ModComp.CompLoaderType>();
                if (File.ModLoaders.Any())
                {
                    AllowedLoaders = File.ModLoaders;
                }
                else if (Project.ModLoaders.Any())
                {
                    AllowedLoaders = Project.ModLoaders;
                }
                PCL.ModBase.Log($"[Comp] 世界要求的加载器种类：" + (AllowedLoaders.Any() ? AllowedLoaders.Join(" / ") : "无要求"));
                // 判断某个版本是否符合资源要求
                IsVersionSuitable = new Func<PCL.ModMinecraft.McInstance, bool>(Version =>
{
    if (Version is null)
        return false;
    if (!Version.IsLoaded)
        Version.Load();
    if (File.GameVersions.Any(v => v.Contains(".")) && !File.GameVersions.Any(v => v.Contains(".") && (v ?? "") == (Version.Version.McName ?? "")))
        return false;
    // 加载器
    if (!AllowedLoaders.Any())
        return true; // 无要求
    return false;
});
                // 获取常规资源默认下载位置
                if (CachedFolder.ContainsKey(File.Type) && !string.IsNullOrEmpty(CachedFolder[File.Type]))
                {
                    DefaultFolder = CachedFolder.GetOrDefault(File.Type, (PCL.ModMinecraft.McInstanceCurrent?.PathIndie) ?? PCL.ModBase.ExePath);
                    PCL.ModBase.Log($"[Comp] 使用上次下载时的文件夹作为默认下载位置：{DefaultFolder}");
                }
                else if (PCL.ModMinecraft.McInstanceCurrent is not null && IsVersionSuitable(PCL.ModMinecraft.McInstanceCurrent))
                {
                    DefaultFolder = $"{PCL.ModMinecraft.McInstanceCurrent.PathIndie}{SubFolder}";
                    Directory.CreateDirectory(DefaultFolder);
                    PCL.ModBase.Log($"[Comp] 使用当前实例作为默认下载位置：{DefaultFolder}");
                }
                else
                {
                    // 查找所有可能的实例
                    bool NeedLoad = PCL.ModMinecraft.McInstanceListLoader.State != PCL.ModBase.LoadState.Finished;
                    if (NeedLoad)
                    {
                        PCL.ModMain.Hint("正在查找适合的游戏实例……");
                        PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\", WaitForExit: true);
                    }
                    var SuitableVersions = PCL.ModMinecraft.McInstanceList.Values.SelectMany(l => l).Where(v => IsVersionSuitable(v)).Select(v => new DirectoryInfo($"{v.PathIndie}{SubFolder}"));
                    if (SuitableVersions.Any())
                    {
                        var SelectedVersion = SuitableVersions.OrderByDescending(Dir => Dir.Exists ? Dir.LastWriteTimeUtc : DateTime.MinValue).ThenByDescending(Dir => Dir.Exists ? Dir.GetFiles().Length : -1).First(); // 先按文件夹更改时间降序
                                                                                                                                                                                                                         // 再按文件夹中的文件数量降序
                        DefaultFolder = SelectedVersion.FullName;
                        Directory.CreateDirectory(DefaultFolder);
                        PCL.ModBase.Log($"[Comp] 使用适合的游戏实例作为默认下载位置：{DefaultFolder}");
                    }
                    else
                    {
                        DefaultFolder = PCL.ModMinecraft.PathMcFolder;
                        if (NeedLoad)
                        {
                            PCL.ModMain.Hint("当前 MC 文件夹中没有找到适合此资源文件的实例！");
                        }
                        else
                        {
                            PCL.ModBase.Log("[Comp] 由于当前实例不兼容，使用当前的 MC 文件夹作为默认下载位置");
                        }
                    }
                }

                string Target = SystemDialogs.SelectSaveFile("选择世界安装位置 (saves 文件夹)", File.FileName, "世界文件|" + "*.zip", DefaultFolder);
                if (string.IsNullOrEmpty(Target))
                    return;

                // 构造步骤加载器
                var Loaders = new List<PCL.ModLoader.LoaderBase>();
                string TargetPath = Target.BeforeLast(@"\");
                string LogoFileAddress = PCL.MyImage.GetTempPath(CompItem.Logo);
                Loaders.Add(new PCL.ModNet.LoaderDownload("下载世界文件", new List<PCL.ModNet.NetFile>() { File.ToNetFile(Target) }) { ProgressWeight = 10d, Block = true });
                Loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("安装世界", () => PCL.ModBase.ExtractFile(Target, TargetPath, Encoding.UTF8)) { ProgressWeight = 0.1d, Block = true });
                Loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("清理缓存", () => System.IO.File.Delete(Target)));

                // 启动
                var Loader = new PCL.ModLoader.LoaderCombo<int>(LoaderName, (IEnumerable<PCL.ModLoader.LoaderBase>)Loaders) { OnStateChanged = ModDownloadLib.LoaderStateChangedHintOnly };
                Loader.Start();
                PCL.ModLoader.LoaderTaskbarAdd(Loader);
                PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "下载世界资源失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        // 资源下载；整合包另存为
        public static Dictionary<PCL.ModComp.CompType, string> CachedFolder = new Dictionary<PCL.ModComp.CompType, string>(); // 仅在本次缓存的下载文件夹
        public void Save_Click(object sender, EventArgs e)
        {
            PCL.ModComp.CompFile File = (PCL.ModComp.CompFile)(sender is PCL.MyListItem ? sender : ((dynamic)sender).Parent).Tag;
            PCL.ModBase.RunInNewThread(() =>
        {
            try
            {
                string Desc = null;
                ;
                // 确认默认保存位置
#error Cannot convert SelectBlockSyntax - see comment for details
                /* Cannot convert SelectBlockSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                       在 ICSharpCode.CodeConverter.CSharp.ExpressionEvaluator.TryCompileTimeEvaluate(IOperation vbOperation, Object& result)
                                       在 ICSharpCode.CodeConverter.CSharp.ExpressionEvaluator.GetConstantOrNull(ExpressionSyntax vbNode, ITypeSymbol type, TypeConversionKind analyzedConversionKind, ExpressionSyntax csNode)
                                       在 ICSharpCode.CodeConverter.CSharp.TypeConversionAnalyzer.AddExplicitConversion(ExpressionSyntax vbNode, ExpressionSyntax csNode, TypeConversionKind conversionKind, Boolean addParenthesisIfNeeded, Boolean requiresConst, ITypeSymbol forceSourceType, ITypeSymbol forceTargetType)
                                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitSelectBlock>d__66.MoveNext()
                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                       在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                       在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                    Input:
                                                    Select Case File.[Type]
                                                        Case Global.PCL.ModComp.CompType.ModPack : Desc = "整合包"
                                                        Case Global.PCL.ModComp.CompType.[Mod] : Desc = "Mod "
                                                        Case Global.PCL.ModComp.CompType.ResourcePack : Desc = "资源包"
                                                        Case Global.PCL.ModComp.CompType.Shader : Desc = "光影包"
                                                        Case Global.PCL.ModComp.CompType.DataPack : Desc = "数据包"
                                                        Case Global.PCL.ModComp.CompType.World : Desc = "世界"
                                                    End Select

                                     */
                string DefaultFolder = null;
                if (File.Type != PCL.ModComp.CompType.ModPack)
                {
                    // 获取资源所需的加载器
                    string SubFolder = null; // 导航到版本根目录
                    ;
#error Cannot convert SelectBlockSyntax - see comment for details
                    /* Cannot convert SelectBlockSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                       在 ICSharpCode.CodeConverter.CSharp.ExpressionEvaluator.TryCompileTimeEvaluate(IOperation vbOperation, Object& result)
                       在 ICSharpCode.CodeConverter.CSharp.ExpressionEvaluator.GetConstantOrNull(ExpressionSyntax vbNode, ITypeSymbol type, TypeConversionKind analyzedConversionKind, ExpressionSyntax csNode)
                       在 ICSharpCode.CodeConverter.CSharp.TypeConversionAnalyzer.AddExplicitConversion(ExpressionSyntax vbNode, ExpressionSyntax csNode, TypeConversionKind conversionKind, Boolean addParenthesisIfNeeded, Boolean requiresConst, ITypeSymbol forceSourceType, ITypeSymbol forceTargetType)
                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitSelectBlock>d__66.MoveNext()
                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                       在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                       在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                    Input:
                                        Select Case File.[Type]
                                            Case Global.PCL.ModComp.CompType.[Mod] : SubFolder = "mods\"
                                            Case Global.PCL.ModComp.CompType.ResourcePack : SubFolder = "resourcepacks\"
                                            Case Global.PCL.ModComp.CompType.Shader : SubFolder = "shaderpacks\"
                                            Case Global.PCL.ModComp.CompType.World : SubFolder = "saves\"
                                            Case Global.PCL.ModComp.CompType.DataPack : SubFolder = "" '导航到版本根目录
                                        End Select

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
                                        Dim IsVersionSuitable As Global.System.Func(Of Global.PCL.ModMinecraft.McInstance, Boolean) = Nothing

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
                                                                '获取资源所需的加载器
                                                                Dim AllowedLoaders As New Global.System.Collections.Generic.List(Of Global.PCL.ModComp.CompLoaderType)

                                             */
                    if (File.ModLoaders.Any)
                    {
                        AllowedLoaders = File.ModLoaders;
                    }
                    else if (Project.ModLoaders.Any)
                    {
                        AllowedLoaders = Project.ModLoaders;
                    }
                    PCL.ModBase.Log($"[Comp] {Desc}要求的加载器种类：" + (AllowedLoaders.Any() ? AllowedLoaders.Join(" / ") : "无要求"));
                    // 判断某个版本是否符合资源要求
                    IsVersionSuitable = new Func<PCL.ModMinecraft.McInstance, bool>(Version =>
        {
                        if (Version is null)
                            return false;
                        if (!Version.IsLoaded)
                            Version.Load();
            // 只对 Mod 和数据包进行版本检测
                        if (File.Type == PCL.ModComp.CompType.Mod || File.Type == PCL.ModComp.CompType.DataPack)
                        {
                            if (File.GameVersions.Any(v => v.Contains(".")) && !File.GameVersions.Any(v => v.Contains(".") && (v ?? "") == (Version.Version.McName ?? "")))
                                return false;
                        }
            // 加载器
                        if (!AllowedLoaders.Any())
                            return true; // 无要求
                        if (AllowedLoaders.Contains(PCL.ModComp.CompLoaderType.Forge) && Version.Version.HasForge)
                            return true;
                        if (AllowedLoaders.Contains(PCL.ModComp.CompLoaderType.Fabric) && Version.Version.HasFabric || Version.Version.HasLegacyFabric)
                            return true;
                        if (AllowedLoaders.Contains(PCL.ModComp.CompLoaderType.NeoForge) && Version.Version.HasNeoForge)
                            return true;
                        if (AllowedLoaders.Contains(PCL.ModComp.CompLoaderType.LiteLoader) && Version.Version.HasLiteLoader)
                            return true;
                        return false;
                    });
                    // 获取常规资源默认下载位置
                    if (CachedFolder.ContainsKey(File.Type) && !string.IsNullOrEmpty(PageDownloadCompDetail.CachedFolder(File.Type)))
                    {
                        DefaultFolder = CachedFolder.GetOrDefault(File.Type, (PCL.ModMinecraft.McInstanceCurrent?.PathIndie) ?? PCL.ModBase.ExePath);
                        PCL.ModBase.Log($"[Comp] 使用上次下载时的文件夹作为默认下载位置：{DefaultFolder}");
                    }
                    else if (PCL.ModMinecraft.McInstanceCurrent is not null && IsVersionSuitable(PCL.ModMinecraft.McInstanceCurrent))
                    {
                        DefaultFolder = $"{PCL.ModMinecraft.McInstanceCurrent.PathIndie}{SubFolder}";
                        Directory.CreateDirectory(DefaultFolder);
                        PCL.ModBase.Log($"[Comp] 使用当前实例作为默认下载位置：{DefaultFolder}");
                    }
                    else
                    {
                        // 查找所有可能的实例
                        bool NeedLoad = PCL.ModMinecraft.McInstanceListLoader.State != PCL.ModBase.LoadState.Finished;
                        if (NeedLoad)
                        {
                            PCL.ModMain.Hint("正在查找适合的游戏实例……");
                            PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\", WaitForExit: true);
                        }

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
                                                                            Dim SuitableVersions = McInstanceList.Values.SelectMany(Function(l) l).Where(Function(v) IsVersionSuitable(v)).
                                                                                Select(Function(v) New Global.System.IO.DirectoryInfo($"{v.PathIndie}{SubFolder}"))

                                                     */
                        if (SuitableVersions.Any) // 先按文件夹更改时间降序
                                                  // 再按文件夹中的文件数量降序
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
                                                                                        Dim SelectedVersion = SuitableVersions.
                                                                                            OrderByDescending(Function(Dir) If(Dir.Exists, Dir.LastWriteTimeUtc, Date.MinValue)). '先按文件夹更改时间降序
                                                                                            ThenByDescending(Function(Dir) If(Dir.Exists, Dir.GetFiles().Length, -1)). '再按文件夹中的文件数量降序
                                                                                            First()

                                                             */
                            DefaultFolder = SelectedVersion.FullName;
                            Directory.CreateDirectory(DefaultFolder);
                            PCL.ModBase.Log($"[Comp] 使用适合的游戏实例作为默认下载位置：{DefaultFolder}");
                        }
                        else
                        {
                            DefaultFolder = PCL.ModMinecraft.PathMcFolder;
                            if (NeedLoad)
                            {
                                PCL.ModMain.Hint("当前 MC 文件夹中没有找到适合此资源文件的实例！");
                            }
                            else
                            {
                                PCL.ModBase.Log("[Comp] 由于当前实例不兼容，使用当前的 MC 文件夹作为默认下载位置");
                            }
                        }
                    }
                }
                // 获取基本信息
                string FileName;
                if ((Project.TranslatedName ?? "") == (Project.RawName ?? ""))
                {
                    FileName = File.FileName;
                }
                else
                {
                    string ChineseName = PCL.ModBase.BeforeFirst(Project.TranslatedName, " (").BeforeFirst(" - ").Replace(@"\", "＼").Replace("/", "／").Replace("|", "｜").Replace(":", "：").Replace("<", "＜").Replace(">", "＞").Replace("*", "＊").Replace("?", "？").Replace("\"", "").Replace("： ", "：");
                    ;
#error Cannot convert SelectBlockSyntax - see comment for details
                    /* Cannot convert SelectBlockSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                               在 ICSharpCode.CodeConverter.CSharp.ExpressionEvaluator.TryCompileTimeEvaluate(IOperation vbOperation, Object& result)
                                               在 ICSharpCode.CodeConverter.CSharp.ExpressionEvaluator.GetConstantOrNull(ExpressionSyntax vbNode, ITypeSymbol type, TypeConversionKind analyzedConversionKind, ExpressionSyntax csNode)
                                               在 ICSharpCode.CodeConverter.CSharp.TypeConversionAnalyzer.AddExplicitConversion(ExpressionSyntax vbNode, ExpressionSyntax csNode, TypeConversionKind conversionKind, Boolean addParenthesisIfNeeded, Boolean requiresConst, ITypeSymbol forceSourceType, ITypeSymbol forceTargetType)
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitSelectBlock>d__66.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                            Input:
                                                                Select Case Global.PCL.ModBase.Setup.[Get]("ToolDownloadTranslateV2")
                                                                    Case 0
                                                                        FileName = $"【{ChineseName}】{File.FileName}"
                                                                    Case 1
                                                                        FileName = $"[{ChineseName}] {File.FileName}"
                                                                    Case 2
                                                                        FileName = $"{ChineseName}-{File.FileName}"
                                                                    Case 3
                                                                        FileName = $"{File.FileName}-{ChineseName}"
                                                                    Case Else
                                                                        FileName = File.FileName
                                                                End Select

                                             */
                }
                PCL.ModBase.RunInUi(() =>
        {
            // 弹窗要求选择保存位置
                    string Target;
                    Target = SystemDialogs.SelectSaveFile("选择保存位置", FileName, Desc + "文件|" + (File.Type == PCL.ModComp.CompType.Mod ? File.FileName.EndsWith(".litemod") ? "*.litemod" : "*.jar" : File.FileName.EndsWith(".mrpack") ? "*.mrpack" : "*.zip"), DefaultFolder);
                    if (!Target.Contains(@"\"))
                        return;
            // 构造步骤加载器
                    string LoaderName = Desc + "下载：" + PCL.ModBase.GetFileNameWithoutExtentionFromPath(Target) + " ";
                    if ((Target ?? "") != (DefaultFolder ?? ""))
                    {
                        if (CachedFolder.ContainsKey(File.Type))
                        {
                            PageDownloadCompDetail.CachedFolder(File.Type) = PCL.ModBase.GetPathFromFullPath(Target);
                        }
                        else
                        {
                            CachedFolder.Add(File.Type, PCL.ModBase.GetPathFromFullPath(Target));
                        }
                    }

            ;
            // 启动
                    Loaders.Add(new PCL.ModNet.LoaderDownload("下载文件", new List<PCL.ModNet.NetFile>() { File.ToNetFile(Target) }) { ProgressWeight = 6d, Block = true });
                    ;
                    Loader.Start(1);
                    PCL.ModLoader.LoaderTaskbarAdd(Loader);
                    PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                    PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
                });
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "保存资源文件失败", PCL.ModBase.LogLevel.Feedback);
            }
        }, "Download CompDetail Save");
        }

        private void BtnIntroWeb_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite(Project.Website);
        }
        private void BtnIntroWiki_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite("https://www.mcmod.cn/class/" + Project.WikiId + ".html");
        }
        private void BtnIntroCopy_Click(object sender, EventArgs e)
        {
            PCL.ModBase.ClipboardSet(CompItem.LabTitle.Text + CompItem.LabTitleRaw.Text);
        }
        private void BtnFavorites_Click(object sender, EventArgs e)
        {
            PCL.ModComp.CompFavorites.ShowMenu(Project, (UIElement)sender);
        }
        private void BtnIntroLinkCopy_Click(object sender, EventArgs e)
        {
            PCL.ModComp.CompClipboard.CurrentText = Project.Website;
            PCL.ModBase.ClipboardSet(Project.Website);
        }
        // 翻译简介
        private async void BtnTranslate_Click(object sender, EventArgs e)
        {
            PCL.ModMain.Hint($"正在获取 {Project.TranslatedName} 的简介译文……");
            string ChineseDescription = await Project.ChineseDescription;
            if (ChineseDescription is null)
                return;
            PCL.ModMain.MyMsgBox($"原文：{Project.Description}{Environment.NewLine}译文：{ChineseDescription}");
        }

        /// <summary>
    /// 刷新收藏按钮的显示状态
    /// </summary>
        public void RefreshFavoriteButton()
        {
            try
            {
                if (Project is not null)
                {
                    // 刷新顶部的项目卡片收藏状态
                    if (CompItem is not null)
                    {
                        CompItem.RefreshFavoriteStatus();
                    }
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新收藏按钮状态时出错");
            }
        }

    }
}