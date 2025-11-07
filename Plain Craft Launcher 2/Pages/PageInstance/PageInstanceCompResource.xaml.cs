using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Microsoft.VisualBasic.FileIO;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageInstanceCompResource : PCL.IRefreshable
    {

        #region 模组信息缓存
        // 模组信息缓存 - 解决排序时重复创建FileInfo导致的性能问题
        private readonly Dictionary<string, (DateTime CreationTime, long Length)> ModFileInfoCache = new Dictionary<string, (DateTime CreationTime, long Length)>();

        public PageInstanceCompResource()
        {
            this.InitializeComponent();
            this.Unloaded += Page_Unloaded;
            this.Loaded += (_, __) => PageOther_Loaded();
            this.Initialized += (_, __) => LoaderInit();
            this.PageExit += UnselectedAllWithAnimation;
        }

        // 获取模组信息（带缓存）
        private (DateTime CreationTime, long Length) GetModFileInfo(string path)
        {
            (DateTime CreationTime, long Length) cacheItem;
            if (ModFileInfoCache.TryGetValue(path, out cacheItem))
            {
                return cacheItem;
            }

            try
            {
                var fileInfo = new FileInfo(path);
                var newItem = (fileInfo.CreationTime, fileInfo.Length);
                if (!ModFileInfoCache.ContainsKey(path))
                {
                    ModFileInfoCache.Add(path, newItem);
                }
                return newItem;
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "获取模组信息失败: " + path);
                return (DateTime.MinValue, 0L);
            }
        }

        // 页面关闭时清理缓存
        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            ModFileInfoCache.Clear();
        }
        #endregion

        #region 初始化

        private PCL.ModComp.CompType CurrentCompType = PCL.ModComp.CompType.Mod;

        private MyLocalCompItem.SwipeSelect CurrentSwipSelect;

        public PageInstanceCompResource(PCL.ModComp.CompType LoadCompType)
        {
            CurrentCompType = LoadCompType;
            CurrentFolderPath = ""; // 确保文件夹路径被重置为根目录
            CurrentSwipSelect = new MyLocalCompItem.SwipeSelect() { TargetFrm = this };

            // 此调用是设计器所必需的。
            this.InitializeComponent();

            // 在 InitializeComponent() 调用之后添加任何初始化。

            if (new[] { PCL.ModComp.CompType.Shader, PCL.ModComp.CompType.ResourcePack, PCL.ModComp.CompType.Schematic }.Contains(CurrentCompType))
            {
                this.BtnSelectEnable.Visibility = Visibility.Collapsed;
                this.BtnSelectDisable.Visibility = Visibility.Collapsed;
            }

            // 投影文件管理页隐藏下载按钮
            if (CurrentCompType == PCL.ModComp.CompType.Schematic)
            {
                this.BtnManageDownload.Visibility = Visibility.Collapsed;
                this.BtnHintDownload.Visibility = Visibility.Collapsed;
            }

            this.Unloaded += Page_Unloaded;
            this.Loaded += (_, __) => PageOther_Loaded();
            this.Initialized += (_, __) => LoaderInit();
            this.PageExit += UnselectedAllWithAnimation;

        }

        private PCL.ModLocalComp.CompLocalLoaderData GetRequireLoaderData()
        {
            var res = new PCL.ModLocalComp.CompLocalLoaderData();
            res.GameVersion = PageInstanceLeft.Instance;
            res.Frm = this;
            var RequireLoaders = new List<PCL.ModComp.CompLoaderType>();
            switch (CurrentCompType)
            {
                case PCL.ModComp.CompType.Mod:
                    {
                        RequireLoaders = PCL.ModLocalComp.GetCurrentVersionModLoader();
                        break;
                    }
                case PCL.ModComp.CompType.ResourcePack:
                    {
                        RequireLoaders = new[] { PCL.ModComp.CompLoaderType.Minecraft }.ToList();
                        break;
                    }
                case PCL.ModComp.CompType.Shader:
                    {
                        RequireLoaders = new[] { PCL.ModComp.CompLoaderType.OptiFine, PCL.ModComp.CompLoaderType.Iris, PCL.ModComp.CompLoaderType.Vanilla, PCL.ModComp.CompLoaderType.Canvas }.ToList();
                        break;
                    }
                case PCL.ModComp.CompType.Schematic:
                    {
                        RequireLoaders = new[] { PCL.ModComp.CompLoaderType.Minecraft }.ToList();
                        break;
                    }
            }
            res.Loaders = RequireLoaders;
            res.CompPath = PageInstanceLeft.Instance.PathIndie + (PageInstanceLeft.Instance.Version.HasLabyMod ? @"labymod-neo\fabric\" + PageInstanceLeft.Instance.Version.McName + @"\" : "") + PCL.ModLocalComp.GetPathNameByCompType(CurrentCompType) + @"\";
            res.CompType = CurrentCompType;
            return res;
        }

        private bool IsLoad = false;
        public void PageOther_Loaded()
        {

            CurrentFolderPath = string.Empty;

            if (PCL.ModMain.FrmMain.PageLast.Page != PCL.FormMain.PageType.CompDetail)
                this.PanBack.ScrollToHome();
            PCL.ModAnimation.AniControlEnabled += 1;
            SelectedMods.Clear();
            ReloadCompFileList();
            ChangeAllSelected(false);
            PCL.ModAnimation.AniControlEnabled -= 1;

            // 非重复加载部分
            if (IsLoad)
                return;
            IsLoad = true;

            // 检查是否为原理图管理界面且首次打开
            if (Conversions.ToBoolean(CurrentCompType == PCL.ModComp.CompType.Schematic && !PCL.ModBase.Setup.Get("UiSchematicFirstTimeHintShown")))
            {
                // 显示首次打开提示
                PCL.ModBase.RunInUi(() =>
                    {
                        PCL.ModMain.MyMsgBox("现改为双击文件夹进入子文件夹。", "操作提示", "我知道了");
                        PCL.ModBase.Setup.Set("UiSchematicFirstTimeHintShown", true);
                    }, true);
            }

            global::PCL.ModMain.FrmMain.KeyDown += FrmMain_KeyDown;
            // 调整按钮边距（这玩意儿没法从 XAML 改）
            foreach (PCL.MyRadioButton Btn in this.PanFilter.Children)
                Btn.LabText.Margin = new Thickness(-2, 0d, 8d, 0d);

        }
        /// <summary>
    /// 刷新 Mod 列表。
    /// </summary>
        public void ReloadCompFileList(bool ForceReload = false)
        {
            if (this.LoaderRun(ForceReload ? PCL.ModLoader.LoaderFolderRunType.ForceRun : PCL.ModLoader.LoaderFolderRunType.RunOnUpdated))
            {
                PCL.ModBase.Log($"[System] 已刷新 {CurrentCompType} 列表");
                ModFileInfoCache.Clear();

                PCL.ModBase.RunInUi(() =>
                    {
                        Filter = FilterType.All;
                        this.PanBack.ScrollToHome();
                        this.SearchBox.Text = "";
                    });
            }
        }
        // 强制刷新
        private void RefreshSelf()
        {
            Refresh(CurrentCompType);
        }

        void PCL.IRefreshable.Refresh() => RefreshSelf();
        public static void Refresh(PCL.ModComp.CompType WhichPage)
        {
            // 强制刷新
            try
            {
                PCL.ModComp.CompProjectCache.Clear();
                PCL.ModComp.CompFilesCache.Clear();
                File.Delete(PCL.ModBase.PathTemp + @"Cache\LocalComp.json");
                PCL.ModBase.Log("[CompResource] 由于点击刷新按钮，清理本地工程信息缓存");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "强制刷新时清理本地工程信息缓存失败");
            }
            switch (WhichPage)
            {
                case PCL.ModComp.CompType.Mod:
                    {
                        if (PCL.ModMain.FrmInstanceMod is not null)
                            PCL.ModMain.FrmInstanceMod.ReloadCompFileList(true); // 无需 Else，还没加载刷个鬼的新
                        PCL.ModMain.FrmInstanceLeft.ItemMod.Checked = true;
                        break;
                    }
                case PCL.ModComp.CompType.ResourcePack:
                    {
                        if (PCL.ModMain.FrmInstanceResourcePack is not null)
                            PCL.ModMain.FrmInstanceResourcePack.ReloadCompFileList(true);
                        PCL.ModMain.FrmInstanceLeft.ItemResourcePack.Checked = true;
                        break;
                    }
                case PCL.ModComp.CompType.Shader:
                    {
                        if (PCL.ModMain.FrmInstanceShader is not null)
                            PCL.ModMain.FrmInstanceShader.ReloadCompFileList(true);
                        PCL.ModMain.FrmInstanceLeft.ItemShader.Checked = true;
                        break;
                    }
                case PCL.ModComp.CompType.Schematic:
                    {
                        if (PCL.ModMain.FrmInstanceSchematic is not null)
                            PCL.ModMain.FrmInstanceSchematic.ReloadCompFileList(true);
                        PCL.ModMain.FrmInstanceLeft.ItemSchematic.Checked = true;
                        break;
                    }
            }
            PCL.ModMain.Hint("正在刷新……", Log: false);
        }

        private void LoaderInit()
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanAllBack, (FrameworkElement)null, PCL.ModLocalComp.CompResourceListLoader, (_) => LoadUIFromLoaderOutput(), () => CurrentCompType, AutoRun: false);
        }
        private void Load_Click(object sender, MouseButtonEventArgs e)
        {
            if (PCL.ModLocalComp.CompResourceListLoader.State == PCL.ModBase.LoadState.Failed)
            {
                this.LoaderRun(PCL.ModLoader.LoaderFolderRunType.ForceRun);
            }
        }
        public bool LoaderRun(PCL.ModLoader.LoaderFolderRunType Type)
        {
            string LoadPath;
            if (string.IsNullOrEmpty(CurrentFolderPath))
            {
                // 加载根目录
                LoadPath = PageInstanceLeft.Instance.PathIndie + (PageInstanceLeft.Instance.Version.HasLabyMod ? @"labymod-neo\fabric\" + PageInstanceLeft.Instance.Version.McName + @"\" : "") + PCL.ModLocalComp.GetPathNameByCompType(CurrentCompType) + @"\";
            }
            else
            {
                // 加载当前文件夹
                LoadPath = CurrentFolderPath;
            }
            return PCL.ModLoader.LoaderFolderRun(PCL.ModLocalComp.CompResourceListLoader, LoadPath, Type, LoaderInput: GetRequireLoaderData());
        }

        #endregion

        #region 文件夹导航

        /// <summary>
    /// 当前显示的文件夹路径。空字符串表示根目录。
    /// </summary>
        public string CurrentFolderPath { get; set; } = "";

        /// <summary>
    /// 进入指定的文件夹。
    /// </summary>
        private void EnterFolder(string folderPath)
        {
            try
            {
                if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
                {
                    PCL.ModMain.Hint("文件夹不存在或已被删除", PCL.ModMain.HintType.Critical);
                    return;
                }

                CurrentFolderPath = folderPath;
                PCL.ModBase.Log($"[原理图] 进入文件夹：{folderPath}");

                PCL.ModLoader.LoaderFolderRun(PCL.ModLocalComp.CompResourceListLoader, folderPath, PCL.ModLoader.LoaderFolderRunType.ForceRun, LoaderInput: GetRequireLoaderData());
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"进入文件夹失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        /// <summary>
    /// 进入指定文件夹。
    /// </summary>
        private void EnterFolderWithCheck(string folderPath)
        {
            try
            {
                EnterFolder(folderPath);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"进入文件夹失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        /// <summary>
    /// 返回上级文件夹。
    /// </summary>
        private void GoBackToParentFolder()
        {
            if (string.IsNullOrEmpty(CurrentFolderPath))
                return;

            try
            {
                // 获取根路径
                string rootPath = PageInstanceLeft.Instance.PathIndie + (PageInstanceLeft.Instance.Version.HasLabyMod ? @"labymod-neo\fabric\" + PageInstanceLeft.Instance.Version.McName + @"\" : "") + PCL.ModLocalComp.GetPathNameByCompType(CurrentCompType) + @"\";
                rootPath = System.IO.Path.GetFullPath(rootPath.TrimEnd('\\'));

                // 获取父级路径
                string parentPath = Directory.GetParent(CurrentFolderPath)?.FullName;

                // 如果父级路径就是根路径或者父级路径不在根路径范围内，则返回根目录
                if (parentPath is null || parentPath.Equals(rootPath, StringComparison.OrdinalIgnoreCase) || !parentPath.StartsWith(rootPath + @"\", StringComparison.OrdinalIgnoreCase))
                {
                    CurrentFolderPath = "";
                }
                else
                {
                    CurrentFolderPath = parentPath;
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"路径处理失败");
                // 发生错误时直接返回根目录
                CurrentFolderPath = "";
            }

            PCL.ModBase.Log($"[原理图] 返回上级文件夹：{(string.IsNullOrEmpty(CurrentFolderPath) ? "根目录" : CurrentFolderPath)}");

            // 重新加载当前文件夹的内容
            string LoadPath;
            if (string.IsNullOrEmpty(CurrentFolderPath))
            {
                // 返回到根目录
                LoadPath = PageInstanceLeft.Instance.PathIndie + (PageInstanceLeft.Instance.Version.HasLabyMod ? @"labymod-neo\fabric\" + PageInstanceLeft.Instance.Version.McName + @"\" : "") + PCL.ModLocalComp.GetPathNameByCompType(CurrentCompType) + @"\";
            }
            else
            {
                // 加载当前文件夹
                LoadPath = CurrentFolderPath;
            }

            // 强制刷新UI状态
            // 确保按钮状态正确
            PCL.ModBase.RunInUi(() => this.BtnManageBack.Visibility = !string.IsNullOrEmpty(CurrentFolderPath) ? Visibility.Visible : Visibility.Collapsed);

            // 延迟一帧后再加载，确保UI状态已更新
            PCL.ModBase.RunInUi(() => PCL.ModLoader.LoaderFolderRun(PCL.ModLocalComp.CompResourceListLoader, LoadPath, PCL.ModLoader.LoaderFolderRunType.ForceRun, LoaderInput: GetRequireLoaderData()), true);
        }

        #endregion

        #region UI 化

        /// <summary>
    /// 已加载的 Mod UI 缓存，不确保按显示顺序排列。Key 为 Mod 的 RawPath。
    /// </summary>
        public Dictionary<string, MyLocalCompItem> ModItems = new Dictionary<string, MyLocalCompItem>();
        /// <summary>
    /// 将加载器结果的 Mod 列表加载为 UI。
    /// </summary>
        private void LoadUIFromLoaderOutput()
        {
            try
            {
                // 判断应该显示哪一个页面
                if (PCL.ModLocalComp.CompResourceListLoader.Output.Any())
                {
                    this.PanBack.Visibility = Visibility.Visible;
                    this.PanEmpty.Visibility = Visibility.Collapsed;
                    this.PanSchematicEmpty.Visibility = Visibility.Collapsed;
                }
                else
                {
                    // 检查是否为投影文件类型且schematics文件夹不存在
                    if (CurrentCompType == PCL.ModComp.CompType.Schematic)
                    {
                        string schematicsPath = PageInstanceLeft.Instance.PathIndie + @"schematics\";
                        if (!Directory.Exists(schematicsPath))
                        {
                            this.PanSchematicEmpty.Visibility = Visibility.Visible;
                            this.PanEmpty.Visibility = Visibility.Collapsed;
                            this.PanBack.Visibility = Visibility.Collapsed;
                            return;
                        }
                    }

                    // 根据组件类型设置PanEmpty的文本内容
                    if (CurrentCompType == PCL.ModComp.CompType.Schematic)
                    {
                        // 检查是否在子文件夹中
                        if (!string.IsNullOrEmpty(CurrentFolderPath))
                        {
                            // 子文件夹为空的提示
                            this.TxtEmptyTitle.Text = "该文件夹为空";
                            this.TxtEmptyDescription.Text = "你可以从已经下载好的文件安装资源";
                        }
                        else
                        {
                            // 根目录为空的提示
                            this.TxtEmptyTitle.Text = "尚未安装资源";
                            this.TxtEmptyDescription.Text = "你可以从已经下载好的文件安装资源。" + Constants.vbCrLf + "如果你已经安装了资源，可能是版本隔离设置有误，请在设置中调整版本隔离选项。";
                        }
                    }
                    else
                    {
                        this.TxtEmptyTitle.Text = "尚未安装资源";
                        this.TxtEmptyDescription.Text = "你可以下载新的资源，也可以从已经下载好的文件安装资源。" + Constants.vbCrLf + "如果你已经安装了资源，可能是版本隔离设置有误，请在设置中调整版本隔离选项。";
                    }

                    // 如果当前在子文件夹中，显示返回上一级按钮
                    if (!string.IsNullOrEmpty(CurrentFolderPath))
                    {
                        this.BtnHintBack.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        this.BtnHintBack.Visibility = Visibility.Collapsed;
                    }

                    this.PanEmpty.Visibility = Visibility.Visible;
                    this.PanBack.Visibility = Visibility.Collapsed;
                    this.PanSchematicEmpty.Visibility = Visibility.Collapsed;
                    return;
                }
                // 修改缓存
                ModItems.Clear();
                string rootPath = PageInstanceLeft.Instance.PathIndie + (PageInstanceLeft.Instance.Version.HasLabyMod ? @"labymod-neo\fabric\" + PageInstanceLeft.Instance.Version.McName + @"\" : "") + PCL.ModLocalComp.GetPathNameByCompType(CurrentCompType) + @"\";
                rootPath = System.IO.Path.GetFullPath(rootPath.TrimEnd('\\'));

                var itemsToShow = PCL.ModLocalComp.CompResourceListLoader.Output.Where(item =>
                    {
                        string itemPath = item.IsFolder ? item.ActualPath : item.Path;
                        string parentDir = Directory.GetParent(itemPath)?.FullName;
                        if (string.IsNullOrEmpty(CurrentFolderPath))
                        {
                            return parentDir.Equals(rootPath, StringComparison.OrdinalIgnoreCase);
                        }
                        else
                        {
                            return parentDir.Equals(CurrentFolderPath, StringComparison.OrdinalIgnoreCase);
                        }
                    }).ToList();

                foreach (PCL.ModLocalComp.LocalCompFile ModEntity in itemsToShow)
                    ModItems[ModEntity.RawPath] = BuildLocalCompItem(ModEntity);
                // 显示结果
                PCL.ModBase.RunInUi(() =>
                    {
                        Filter = FilterType.All;
                        this.SearchBox.Text = ""; // 这会触发结果刷新，所以需要在 ModItems 更新之后，详见 #3124 的视频
                        RefreshUI();
                        SetSortMethod(SortMethod.CompName);
                    });
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"加载 {CurrentCompType} 列表 UI 失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        private MyLocalCompItem BuildLocalCompItem(PCL.ModLocalComp.LocalCompFile Entry)
        {
            try
            {
                PCL.ModAnimation.AniControlEnabled += 1;
                var NewItem = new MyLocalCompItem()
                {
                    SnapsToDevicePixels = true,
                    Entry = Entry,
                    ButtonHandler = BuildLocalCompItemBtnHandler,
                    Checked = SelectedMods.Contains(Entry.RawPath)
                };
                NewItem.CurrentSwipe = CurrentSwipSelect;
                NewItem.Tags = Entry.Tags;
                Entry.OnCompUpdate += (_) => NewItem.Refresh();
                // AddHandler Entry.OnCompUpdate, Sub() RunInUi(Sub() DoSort())
                NewItem.Refresh();
                PCL.ModAnimation.AniControlEnabled -= 1;
                return NewItem;
            }
            catch (Exception ex)
            {
                PCL.ModAnimation.AniControlEnabled -= 1;
                PCL.ModBase.Log(ex, $"创建 UI 项失败：{Entry.RawPath}", PCL.ModBase.LogLevel.Debug);
                throw;
            }
        }
        private void BuildLocalCompItemBtnHandler(MyLocalCompItem sender, EventArgs e)
        {
            // 点击事件
            sender.Changed += (_, __) => this.CheckChanged();
            if (sender.Entry.IsFolder)
            {
                // 文件夹项的点击事件：双击进入文件夹，单击切换选中状态
                var lastClickTime = DateTime.MinValue;
                sender.Click += (MyLocalCompItem ss, EventArgs ee) =>
                    {
                        var currentTime = DateTime.Now;
                        double timeDiff = (currentTime - lastClickTime).TotalMilliseconds;

                        if (timeDiff <= 300d)
                        {
                            // 300ms内双击，进入文件夹
                            this.EnterFolderWithCheck(ss.Entry.ActualPath);
                        }
                        else
                        {
                            // 单击切换选中状态
                            ss.Checked = !ss.Checked;
                        }

                        lastClickTime = currentTime;
                    };
            }
            else
            {
                // 文件项的点击事件：切换选中状态
                sender.Click += (MyLocalCompItem ss, EventArgs ee) => ss.Checked = !ss.Checked;
            }
            // 图标按钮
            var BtnOpen = new PCL.MyIconButton() { LogoScale = 1.05d, Logo = PCL.ModBase.Logo.IconButtonOpen, Tag = sender };
            BtnOpen.ToolTip = "打开文件位置";
            ToolTipService.SetPlacement(BtnOpen, System.Windows.Controls.Primitives.PlacementMode.Center);
            ToolTipService.SetVerticalOffset(BtnOpen, 30d);
            ToolTipService.SetHorizontalOffset(BtnOpen, 2d);
            BtnOpen.Click += (_, __) => this.Open_Click();
            var BtnCont = new PCL.MyIconButton() { LogoScale = 1d, Logo = PCL.ModBase.Logo.IconButtonInfo, Tag = sender };
            BtnCont.ToolTip = "详情";
            ToolTipService.SetPlacement(BtnCont, System.Windows.Controls.Primitives.PlacementMode.Center);
            ToolTipService.SetVerticalOffset(BtnCont, 30d);
            ToolTipService.SetHorizontalOffset(BtnCont, 2d);
            BtnCont.Click += this.Info_Click;
            sender.MouseRightButtonUp += this.Info_Click;
            var BtnDelete = new PCL.MyIconButton() { LogoScale = 1d, Logo = PCL.ModBase.Logo.IconButtonDelete, Tag = sender };
            BtnDelete.ToolTip = "删除";
            ToolTipService.SetPlacement(BtnDelete, System.Windows.Controls.Primitives.PlacementMode.Center);
            ToolTipService.SetVerticalOffset(BtnDelete, 30d);
            ToolTipService.SetHorizontalOffset(BtnDelete, 2d);
            BtnDelete.Click += (_, __) => this.Delete_Click();
            if (CurrentCompType != PCL.ModComp.CompType.Mod || sender.Entry.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Unavailable)
            {
                sender.Buttons = new[] { BtnCont, BtnOpen, BtnDelete };
            }
            else
            {
                var BtnED = new PCL.MyIconButton() { LogoScale = 1d, Logo = sender.Entry.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Fine ? PCL.ModBase.Logo.IconButtonStop : PCL.ModBase.Logo.IconButtonCheck, Tag = sender };
                BtnED.ToolTip = sender.Entry.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Fine ? "禁用" : "启用";
                ToolTipService.SetPlacement(BtnED, System.Windows.Controls.Primitives.PlacementMode.Center);
                ToolTipService.SetVerticalOffset(BtnED, 30d);
                ToolTipService.SetHorizontalOffset(BtnED, 2d);
                BtnED.Click += (_, __) => this.ED_Click();
                sender.Buttons = new[] { BtnCont, BtnOpen, BtnED, BtnDelete };
            }
        }

        /// <summary>
    /// 刷新整个 UI。
    /// </summary>
        public void RefreshUI()
        {
            if (this.PanList is null)
                return;
            var ShowingMods = (IsSearching ? SearchResult : ModItems.Values.Select(i => i.Entry)).Where(m => CanPassFilter(m)).ToList();

            // 对显示的资源进行排序，确保文件夹置顶
            if (ShowingMods.Any())
            {
                var sortMethod = GetSortMethod(CurrentSortMethod);
                ShowingMods.Sort((a, b) => sortMethod(a, b));
            }

            // 重新列出列表
            PCL.ModAnimation.AniControlEnabled += 1;
            if (ShowingMods.Any())
            {
                this.PanList.Visibility = Visibility.Visible;
                this.PanList.Children.Clear();
                foreach (var TargetMod in ShowingMods)
                {
                    if (!ModItems.ContainsKey(TargetMod.RawPath))
                        continue;
                    var Item = ModItems[TargetMod.RawPath];

                    // 确保元素没有父容器，避免重复添加异常
                    if (Item.Parent is not null)
                    {
                        ((Panel)Item.Parent).Children.Remove(Item);
                    }

                    PCL.ModStyle.MinecraftFormatter.SetColorfulTextLab(Item.LabTitle.Text, Item.LabTitle, ThemeHelper.IsDarkMode());
                    PCL.ModStyle.MinecraftFormatter.SetColorfulTextLab(Item.LabInfo.Text, Item.LabInfo, ThemeHelper.IsDarkMode());
                    Item.Checked = SelectedMods.Contains(TargetMod.RawPath); // 更新选中状态
                    this.PanList.Children.Add(Item);
                }
            }
            else
            {
                this.PanList.Visibility = Visibility.Collapsed;
            }
            PCL.ModAnimation.AniControlEnabled -= 1;
            SelectedMods = new HashSet<string>(SelectedMods.Where(m => ShowingMods.Any(s => (s.RawPath ?? "") == (m ?? ""))));
            RefreshBars();
        }

        /// <summary>
    /// 刷新顶栏和底栏显示。
    /// </summary>
        public void RefreshBars()
        {
            this.Dispatcher.BeginInvoke(new Func<Task>(async () =>
                {
                    // -----------------
                    // 顶部栏
                    // -----------------

                    // 计数
                    int AnyCount = 0;
                    int EnabledCount = 0;
                    int DisabledCount = 0;
                    int UpdateCount = 0;
                    int UnavalialeCount = 0;
                    PCL.ModLocalComp.LocalCompFile[] ItemSource = (IsSearching ? SearchResult : ModItems.Values.Select(i => i.Entry)).ToArray();
                    await Task.Run(() => { foreach (var item in ItemSource) { AnyCount += 1; if (item.CanUpdate) UpdateCount += 1; if (item.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Fine) EnabledCount += 1; if (item.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Disabled) DisabledCount += 1; if (item.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Unavailable) UnavalialeCount += 1; } });
                    // 显示
                    this.BtnFilterAll.Text = (IsSearching ? "搜索结果" : "全部") + $" ({AnyCount})";
                    this.BtnFilterCanUpdate.Text = $"可更新 ({UpdateCount})";
                    this.BtnFilterCanUpdate.Visibility = Filter == FilterType.CanUpdate || UpdateCount > 0 ? Visibility.Visible : Visibility.Collapsed;
                    this.BtnFilterEnabled.Text = $"启用 ({EnabledCount})";
                    this.BtnFilterEnabled.Visibility = Filter == FilterType.Enabled || EnabledCount > 0 && EnabledCount < AnyCount ? Visibility.Visible : Visibility.Collapsed;
                    this.BtnFilterDisabled.Text = $"禁用 ({DisabledCount})";
                    this.BtnFilterDisabled.Visibility = Filter == FilterType.Disabled || DisabledCount > 0 ? Visibility.Visible : Visibility.Collapsed;
                    this.BtnFilterError.Text = $"错误 ({UnavalialeCount})";
                    this.BtnFilterError.Visibility = Filter == FilterType.Unavailable || UnavalialeCount > 0 ? Visibility.Visible : Visibility.Collapsed;
                    // 查找重复项目
                    var DuplicateItems = await Task.Run(() => ItemSource.GroupBy(m => { if (m.Comp is null) { return ":Nothing:"; } else { return m.Comp.Id; } }).Where(g => g.Count() > 1 && g.First().Comp is not null).SelectMany(g => g).ToList());
                    this.BtnFilterDuplicate.Text = $"重复 ({DuplicateItems.Count})";
                    this.BtnFilterDuplicate.Visibility = Filter == FilterType.Duplicate || DuplicateItems.Any() ? Visibility.Visible : Visibility.Collapsed;

                    // 返回按钮显示控制（在子文件夹中时显示）
                    if (!string.IsNullOrEmpty(CurrentFolderPath))
                    {
                        this.BtnManageBack.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        this.BtnManageBack.Visibility = Visibility.Collapsed;
                    }

                    // -----------------
                    // 底部栏
                    // -----------------

                    // 计数
                    int NewCount = SelectedMods.Count;
                    bool Selected = NewCount > 0;
                    if (Selected)
                        this.LabSelect.Text = $"已选择 {NewCount} 个文件"; // 取消所有选择时不更新数字
                                                                     // 按钮可用性
                    if (Selected)
                    {
                        bool HasUpdate = false;
                        bool HasEnabled = false;
                        bool HasDisabled = false;
                        bool CanFavoriteAndShare = true; // 是否可以收藏和分享


                        // 检查是否所有选中的资源都有有效的项目信息（即已完成联网更新）
                        await Task.Run(() => { foreach (var ModEntity in PCL.ModLocalComp.CompResourceListLoader.Output) { if (SelectedMods.Contains(ModEntity.RawPath)) { if (ModEntity.CanUpdate) HasUpdate = true; if (ModEntity.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Fine) { HasEnabled = true; } else if (ModEntity.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Disabled) { HasDisabled = true; } if (ModEntity.Comp is null || string.IsNullOrEmpty(ModEntity.Comp.Id)) { CanFavoriteAndShare = false; } } } });

                        this.BtnSelectDisable.IsEnabled = HasEnabled;
                        this.BtnSelectEnable.IsEnabled = HasDisabled;
                        this.BtnSelectUpdate.IsEnabled = HasUpdate;

                        // 针对投影原理图隐藏分享 更新 收藏按钮
                        if (CurrentCompType == PCL.ModComp.CompType.Schematic)
                        {
                            this.BtnSelectUpdate.Visibility = Visibility.Collapsed;
                            this.BtnSelectFavorites.Visibility = Visibility.Collapsed;
                            this.BtnSelectShare.Visibility = Visibility.Collapsed;
                        }
                        else
                        {
                            this.BtnSelectUpdate.Visibility = Visibility.Visible;
                            this.BtnSelectFavorites.Visibility = Visibility.Visible;
                            this.BtnSelectShare.Visibility = Visibility.Visible;

                            // 根据是否已加载项目信息来启用/禁用收藏和分享按钮
                            this.BtnSelectFavorites.IsEnabled = CanFavoriteAndShare;
                            this.BtnSelectShare.IsEnabled = CanFavoriteAndShare;
                        }
                    }
                    // 更新显示状态
                    if (PCL.ModAnimation.AniControlEnabled == 0)
                    {
                        this.PanListBack.Margin = new Thickness(0d, 0d, 0d, Selected ? 95 : 15);
                        if (Selected)
                        {
                            // 仅在数量增加时播放出现/跳跃动画
                            if (BottomBarShownCount >= NewCount)
                            {
                                BottomBarShownCount = NewCount;
                                return;
                            }
                            else
                            {
                                BottomBarShownCount = NewCount;
                            }
                            // 出现/跳跃动画
                            this.CardSelect.Visibility = Visibility.Visible;
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.CardSelect, 1d - this.CardSelect.Opacity, 60), PCL.ModAnimation.AaTranslateY(this.CardSelect, (double)-27 - this.TransSelect.Y, 120, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaTranslateY(this.CardSelect, 3d, 150, 120, Ease: new PCL.ModAnimation.AniEaseInoutFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaTranslateY(this.CardSelect, (double)-1, 90, 270, Ease: new PCL.ModAnimation.AniEaseInoutFluent(PCL.ModAnimation.AniEasePower.Weak)) }, "Mod Sidebar");
                        }
                        else
                        {
                            // 不重复播放隐藏动画
                            if (BottomBarShownCount == 0)
                                return;
                            BottomBarShownCount = 0;
                            // 隐藏动画
                            PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaOpacity(this.CardSelect, -this.CardSelect.Opacity, 90), PCL.ModAnimation.AaTranslateY(this.CardSelect, (double)-10 - this.TransSelect.Y, 90, Ease: new PCL.ModAnimation.AniEaseInFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaCode(() => this.CardSelect.Visibility = Visibility.Collapsed, After: true) }, "Mod Sidebar");
                        }
                    }
                    else
                    {
                        PCL.ModAnimation.AniStop("Mod Sidebar");
                        BottomBarShownCount = NewCount;
                        if (Selected)
                        {
                            this.CardSelect.Visibility = Visibility.Visible;
                            this.CardSelect.Opacity = 1d;
                            this.TransSelect.Y = (double)-25;
                        }
                        else
                        {
                            this.CardSelect.Visibility = Visibility.Collapsed;
                            this.CardSelect.Opacity = 0d;
                            this.TransSelect.Y = (double)-10;
                        }
                    }
                }));
        }
        private int BottomBarShownCount = 0;

        #endregion

        #region 管理

        /// <summary>
    /// 打开 Mods 文件夹。
    /// </summary>
        private void BtnManageBack_Click(object sender, EventArgs e)
        {
            GoBackToParentFolder();
        }

        private void BtnHintBack_Click(object sender, EventArgs e)
        {
            GoBackToParentFolder();
        }

        private void BtnManageOpen_Click(object sender, EventArgs e)
        {
            try
            {
                string CompFilePath;

                // 如果当前在子文件夹中，则打开当前子文件夹；否则打开根目录
                if (string.IsNullOrEmpty(CurrentFolderPath))
                {
                    // 打开根目录
                    CompFilePath = PageInstanceLeft.Instance.PathIndie + (PageInstanceLeft.Instance.Version.HasLabyMod ? @"labymod-neo\fabric\" + PageInstanceLeft.Instance.Version.McName + @"\" : "") + PCL.ModLocalComp.GetPathNameByCompType(CurrentCompType) + @"\";
                }
                else
                {
                    // 打开当前子文件夹
                    CompFilePath = CurrentFolderPath.EndsWith(@"\") ? CurrentFolderPath : CurrentFolderPath + @"\";
                }
                Directory.CreateDirectory(CompFilePath);
                PCL.ModBase.OpenExplorer(CompFilePath);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "打开 Mods 文件夹失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }



        /// <summary>
    /// 全选。
    /// </summary>
        private void BtnManageSelectAll_Click(object sender, MouseButtonEventArgs e)
        {
            ChangeAllSelected(SelectedMods.Count < this.PanList.Children.Count);
        }

        /// <summary>
    /// 安装 Mod。
    /// </summary>
        private void BtnManageInstall_Click(object sender, MouseButtonEventArgs e)
        {
            string[] FileList = null;
            switch (CurrentCompType)
            {
                case PCL.ModComp.CompType.Mod:
                    {
                        FileList = SystemDialogs.SelectFiles("Mod 文件(*.jar;*.litemod;*.disabled;*.old)|*.jar;*.litemod;*.disabled;*.old", "选择要安装的 Mod");
                        break;
                    }
                case PCL.ModComp.CompType.ResourcePack:
                    {
                        FileList = SystemDialogs.SelectFiles("资源包文件(*.zip)|*.zip", "选择要安装的资源包");
                        break;
                    }
                case PCL.ModComp.CompType.Shader:
                    {
                        FileList = SystemDialogs.SelectFiles("光影包文件(*.zip)|*.zip", "选择要安装的光影包");
                        break;
                    }
                case PCL.ModComp.CompType.Schematic:
                    {
                        FileList = SystemDialogs.SelectFiles("投影原理图文件(*.litematic;*.nbt;*.schematic;*.schem)|*.litematic;*.nbt;*.schematic;*.schem", "选择要安装的投影原理图");
                        break;
                    }
            }
            if (FileList is null || !FileList.Any())
                return;
            InstallCompFiles(FileList, CurrentCompType, CurrentFolderPath);
        }
        /// <summary>
    /// 尝试安装 Mod。
    /// 返回输入的文件是否为一个 Mod 文件，仅用于判断拖拽行为。
    /// </summary>
        public static bool InstallMods(IEnumerable<string> FilePathList)
        {
            string Extension = FilePathList.First().AfterLast(".").ToLower();
            // 检查文件扩展名
            if (!new[] { "jar", "litemod", "disabled", "old" }.Any(t => (t ?? "") == (Extension ?? "")))
                return false;
            PCL.ModBase.Log("[System] 文件为 jar/litemod 格式，尝试作为 Mod 安装");
            // 检查回收站：回收站中的文件有错误的文件名
            if (FilePathList.First().Contains(@":\$RECYCLE.BIN\"))
            {
                PCL.ModMain.Hint("请先将文件从回收站还原，再尝试安装！", PCL.ModMain.HintType.Critical);
                return true;
            }
            // 获取并检查目标实例
            var targetInstance = PCL.ModMinecraft.McInstanceCurrent;
            if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup)
                targetInstance = PageInstanceLeft.Instance;
            if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSelect || targetInstance is null || !targetInstance.Modable)
            {
                // 正在选择实例，或当前实例不能安装 Mod
                PCL.ModMain.Hint("若要安装 Mod，请先选择一个可以安装 Mod 的实例！");
            }
            else if (!(PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup && PCL.ModMain.FrmMain.PageCurrentSub == PCL.FormMain.PageSubType.VersionMod))
            {
                // 未处于 Mod 管理页面
                if (PCL.ModMain.MyMsgBox($"是否要将这{(FilePathList.Count() == 1 ? "个" : "些")}文件作为 Mod 安装到 {targetInstance.Name}？", "Mod 安装确认", "确定", "取消") == 1)
                    goto Install;
            }
            else
            {
            // 处于 Mod 管理页面
            Install:
                ;

                string ModFolder = targetInstance.PathIndie + (targetInstance.Version.HasLabyMod ? @"labymod-neo\fabric\" + targetInstance.Version.McName + @"\" : "") + @"mods\";
                try
                {
                    foreach (var ModFile in FilePathList)
                    {
                        string NewFileName = PCL.ModBase.GetFileNameFromPath(ModFile).Replace(".disabled", "").Replace(".old", "");
                        if (!NewFileName.Contains("."))
                            NewFileName += ".jar"; // #4227
                        PCL.ModBase.CopyFile(ModFile, ModFolder + NewFileName);
                    }
                    if (FilePathList.Count() == 1)
                    {
                        PCL.ModMain.Hint($"已安装 {PCL.ModBase.GetFileNameFromPath(FilePathList.First()).Replace(".disabled", "").Replace(".old", "")}！", PCL.ModMain.HintType.Finish);
                    }
                    else
                    {
                        PCL.ModMain.Hint($"已安装 {FilePathList.Count()} 个 Mod！", PCL.ModMain.HintType.Finish);
                    }
                    // 刷新列表
                    if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup && PCL.ModMain.FrmMain.PageCurrentSub == PCL.FormMain.PageSubType.VersionMod)
                    {
                        PCL.ModLoader.LoaderFolderRun(PCL.ModLocalComp.CompResourceListLoader, ModFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, LoaderInput: PCL.ModMain.FrmInstanceMod?.GetRequireLoaderData());
                    }
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "复制 Mod 文件失败", PCL.ModBase.LogLevel.Msgbox);
                }
            }
            return true;
        }

        /// <summary>
    /// 安装组件文件（Mod、资源包、光影包、投影文件等）。
    /// </summary>
        public static void InstallCompFiles(IEnumerable<string> FilePathList, PCL.ModComp.CompType CompType, string TargetFolderPath = "")
        {
            if (!FilePathList.Any())
                return;

            string Extension = FilePathList.First().AfterLast(".").ToLower();
            string[] ValidExtensions = null;
            string CompTypeName = "";
            string CompFolder = "";

            // 检查回收站：回收站中的文件有错误的文件名
            if (FilePathList.First().Contains(@":\$RECYCLE.BIN\"))
            {
                PCL.ModMain.Hint("请先将文件从回收站还原，再尝试安装！", PCL.ModMain.HintType.Critical);
                return;
            }

            // 获取并检查目标实例
            var targetInstance = PCL.ModMinecraft.McInstanceCurrent;
            if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup)
                targetInstance = PageInstanceLeft.Instance;

            // 根据组件类型设置相关参数
            switch (CompType)
            {
                case PCL.ModComp.CompType.Mod:
                    {
                        ValidExtensions = new[] { "jar", "litemod", "disabled", "old" };
                        CompTypeName = "Mod";
                        if (string.IsNullOrEmpty(TargetFolderPath))
                        {
                            CompFolder = targetInstance.PathIndie + (targetInstance.Version.HasLabyMod ? @"labymod-neo\fabric\" + targetInstance.Version.McName + @"\" : "") + @"mods\";
                        }
                        else
                        {
                            CompFolder = TargetFolderPath + @"\";
                        }

                        break;
                    }
                case PCL.ModComp.CompType.ResourcePack:
                    {
                        ValidExtensions = new[] { "zip" };
                        CompTypeName = "资源包";
                        if (string.IsNullOrEmpty(TargetFolderPath))
                        {
                            CompFolder = targetInstance.PathIndie + @"resourcepacks\";
                        }
                        else
                        {
                            CompFolder = TargetFolderPath + @"\";
                        }

                        break;
                    }
                case PCL.ModComp.CompType.Shader:
                    {
                        ValidExtensions = new[] { "zip" };
                        CompTypeName = "光影包";
                        if (string.IsNullOrEmpty(TargetFolderPath))
                        {
                            CompFolder = targetInstance.PathIndie + @"shaderpacks\";
                        }
                        else
                        {
                            CompFolder = TargetFolderPath + @"\";
                        }

                        break;
                    }
                case PCL.ModComp.CompType.Schematic:
                    {
                        ValidExtensions = new[] { "litematic", "nbt", "schematic", "schem" };
                        CompTypeName = "投影原理图";
                        if (string.IsNullOrEmpty(TargetFolderPath))
                        {
                            CompFolder = targetInstance.PathIndie + @"schematics\";
                        }
                        else
                        {
                            CompFolder = TargetFolderPath + @"\";
                        }

                        break;
                    }
            }

            // 检查文件扩展名
            if (!ValidExtensions.Contains(Extension))
            {
                PCL.ModMain.Hint($"不支持的文件格式：{Extension}，{CompTypeName}支持的格式：{string.Join(", ", ValidExtensions)}", PCL.ModMain.HintType.Critical);
                return;
            }

            PCL.ModBase.Log($"[System] 文件为 {Extension} 格式，尝试作为{CompTypeName}安装");

            // 检查实例兼容性
            if (CompType == PCL.ModComp.CompType.Mod && (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSelect || targetInstance is null || !targetInstance.Modable))
            {
                PCL.ModMain.Hint("若要安装 Mod，请先选择一个可以安装 Mod 的实例！");
                return;
            }

            // 确认安装
            var CurrentPage = PCL.FormMain.PageSubType.VersionMod;
            switch (CompType)
            {
                case PCL.ModComp.CompType.Mod:
                    {
                        CurrentPage = PCL.FormMain.PageSubType.VersionMod;
                        break;
                    }
                case PCL.ModComp.CompType.ResourcePack:
                    {
                        CurrentPage = PCL.FormMain.PageSubType.VersionResourcePack;
                        break;
                    }
                case PCL.ModComp.CompType.Shader:
                    {
                        CurrentPage = PCL.FormMain.PageSubType.VersionShader;
                        break;
                    }
                case PCL.ModComp.CompType.Schematic:
                    {
                        CurrentPage = PCL.FormMain.PageSubType.VersionSchematic;
                        break;
                    }
            }

            if (!(PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup && PCL.ModMain.FrmMain.PageCurrentSub == CurrentPage))
            {
                if (PCL.ModMain.MyMsgBox($"是否要将这{(FilePathList.Count() == 1 ? "个" : "些")}文件作为{CompTypeName}安装到 {targetInstance.Name}？", $"{CompTypeName}安装确认", "确定", "取消") != 1)
                    return;
            }

            // 执行安装
            try
            {
                Directory.CreateDirectory(CompFolder);
                foreach (var FilePath in FilePathList)
                {
                    string NewFileName = PCL.ModBase.GetFileNameFromPath(FilePath);
                    if (CompType == PCL.ModComp.CompType.Mod)
                    {
                        NewFileName = NewFileName.Replace(".disabled", "").Replace(".old", "");
                        if (!NewFileName.Contains("."))
                            NewFileName += ".jar";
                    }

                    string DestFile = CompFolder + NewFileName;
                    if (File.Exists(DestFile))
                    {
                        if (PCL.ModMain.MyMsgBox($"已存在同名文件：{NewFileName}，是否要覆盖？", "文件覆盖确认", "覆盖", "取消") != 1)
                            continue;
                    }

                    PCL.ModBase.CopyFile(FilePath, DestFile);
                }

                if (FilePathList.Count() == 1)
                {
                    PCL.ModMain.Hint($"已安装 {PCL.ModBase.GetFileNameFromPath(FilePathList.First())}！", PCL.ModMain.HintType.Finish);
                }
                else
                {
                    PCL.ModMain.Hint($"已安装 {FilePathList.Count()} 个{CompTypeName}！", PCL.ModMain.HintType.Finish);
                }

                // 刷新列表
                if (PCL.ModMain.FrmMain.PageCurrent == (PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSetup && PCL.ModMain.FrmMain.PageCurrentSub == CurrentPage)
                {
                    switch (CompType)
                    {
                        case PCL.ModComp.CompType.Mod:
                            {
                                if (PCL.ModMain.FrmInstanceMod is not null)
                                {
                                    PCL.ModLoader.LoaderFolderRun(PCL.ModLocalComp.CompResourceListLoader, CompFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, LoaderInput: PCL.ModMain.FrmInstanceMod?.GetRequireLoaderData());
                                }

                                break;
                            }
                        case PCL.ModComp.CompType.ResourcePack:
                        case PCL.ModComp.CompType.Shader:
                        case PCL.ModComp.CompType.Schematic:
                            {
                                var CurrentForm = GetCurrentCompResourceForm();
                                if (CurrentForm is not null)
                                {
                                    PCL.ModBase.RunInUi(() => CurrentForm.ReloadCompFileList(true));
                                }

                                break;
                            }
                    }
                }
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"复制{CompTypeName}文件失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        /// <summary>
    /// 获取当前的组件资源管理窗体。
    /// </summary>
        private static PageInstanceCompResource GetCurrentCompResourceForm()
        {
            switch (PCL.ModMain.FrmMain.PageCurrentSub)
            {
                case PCL.FormMain.PageSubType.VersionMod:
                    {
                        return PCL.ModMain.FrmInstanceMod;
                    }
                case PCL.FormMain.PageSubType.VersionResourcePack:
                    {
                        return PCL.ModMain.FrmInstanceResourcePack;
                    }
                case PCL.FormMain.PageSubType.VersionShader:
                    {
                        return PCL.ModMain.FrmInstanceShader;
                    }
                case PCL.FormMain.PageSubType.VersionSchematic:
                    {
                        return PCL.ModMain.FrmInstanceSchematic;
                    }

                default:
                    {
                        return null;
                    }
            }
        }

        private void BtnManageInfoExport_Click(object sender, MouseButtonEventArgs e)
        {
            int Choice = PCL.ModMain.MyMsgBox("TXT 格式：仅导出当前的资源文件名称信息，通常足够他人获取已安装的资源信息" + Constants.vbCrLf + "CSV 格式：导出详细的资源信息，包括其文件名，工程的 ID，文件内版本信息等详细信息", Title: "选择导出模式", Button1: "TXT 格式", Button2: "CSV 格式", Button3: "取消");
            void ExportText(string Content, string FileName) { try { var savePath = SystemDialogs.SelectSaveFile("选择保存位置", FileName, "文本文件(*.txt)|*.txt|CSV 文件(*.csv)|*.csv"); if (string.IsNullOrWhiteSpace(savePath)) return; File.WriteAllText(savePath, Content, Encoding.UTF8); PCL.ModBase.OpenExplorer(savePath); } catch (Exception ex) { PCL.ModBase.Log(ex, "导出资源信息失败", PCL.ModBase.LogLevel.Msgbox); } };
            switch (Choice)
            {
                case 1: // TXT
                    {
                        var ExportContent = new List<string>();
                        foreach (var ModEntity in PCL.ModLocalComp.CompResourceListLoader.Output)
                            ExportContent.Add(ModEntity.FileName);
                        ExportText(PCL.ModBase.Join(ExportContent, Constants.vbCrLf), PageInstanceLeft.Instance.Name + "已安装的资源信息.txt");
                        break;
                    }

                case 2: // CSV
                    {
                        var ExportContent = new List<string>();
                        ExportContent.Add("文件名,资源名称,资源版本,此版本更新时间,Mod ID,对应平台工程 ID,文件大小（字节）,文件路径");
                        foreach (var ModEntity in PCL.ModLocalComp.CompResourceListLoader.Output)
                            ExportContent.Add($"{ModEntity.FileName},{ModEntity.Comp?.TranslatedName},{ModEntity.Version},{ModEntity.CompFile?.ReleaseDate},{ModEntity.ModId},{ModEntity.Comp?.Id},{this.GetModFileInfo(ModEntity.Path).Length},{ModEntity.Path}");
                        ExportText(PCL.ModBase.Join(ExportContent, Constants.vbCrLf), PageInstanceLeft.Instance.Name + "已安装的资源信息.csv");
                        break;
                    }

            }
        }

        /// <summary>
    /// 下载 Mod。
    /// </summary>
        private void BtnManageDownload_Click(object sender, MouseButtonEventArgs e)
        {
            switch (CurrentCompType)
            {
                case PCL.ModComp.CompType.Mod:
                    {
                        PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadMod);
                        break;
                    }
                case PCL.ModComp.CompType.ResourcePack:
                    {
                        PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadResourcePack);
                        break;
                    }
                case PCL.ModComp.CompType.Shader:
                    {
                        PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadShader);
                        break;
                    }
            }
            PageComp.TargetVersion = PageInstanceLeft.Instance; // 将当前实例设置为筛选器
        }

        /// <summary>
    /// 下载投影Mod按钮点击事件。
    /// </summary>
        private void BtnSchematicDownloadMod_Click(object sender, MouseButtonEventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadMod);
            PageComp.TargetVersion = PageInstanceLeft.Instance; // 将当前实例设置为筛选器
        }

        /// <summary>
    /// 实例选择按钮点击事件。
    /// </summary>
        private void BtnSchematicVersionSelect_Click(object sender, MouseButtonEventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Launch);
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.InstanceSelect);
        }

        #endregion

        #region 选择

        /// <summary>
    /// 选择的 Mod 的路径（不含 .disabled 和 .old）。
    /// </summary>
        public HashSet<string> SelectedMods = new HashSet<string>();

        // 单项切换选择状态
        public void CheckChanged(MyLocalCompItem sender, PCL.ModBase.RouteEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            // 更新选择了的内容
            string SelectedKey = sender.Entry.RawPath;
            if (sender.Checked)
            {
                SelectedMods.Add(SelectedKey);
            }
            else
            {
                SelectedMods.Remove(SelectedKey);
            }
            RefreshBars();
        }

        // 切换所有项的选择状态
        private void ChangeAllSelected(bool Value)
        {
            PCL.ModAnimation.AniControlEnabled += 1;
            SelectedMods.Clear();
            foreach (MyLocalCompItem Item in ModItems.Values)
            {
                // #4992，Mod 从过滤器看可能不应在列表中，但因为刚切换状态所以依然保留在列表中，所以应该从列表 UI 判断，而非从过滤器判断
                bool ShouldSelected = Value && this.PanList.Children.Contains(Item);
                Item.Checked = ShouldSelected;
                if (ShouldSelected)
                    SelectedMods.Add(Item.Entry.RawPath);
            }
            PCL.ModAnimation.AniControlEnabled -= 1;
            RefreshBars();
        }
        private void UnselectedAllWithAnimation()
        {
            int CacheAniControlEnabled = PCL.ModAnimation.AniControlEnabled;
            PCL.ModAnimation.AniControlEnabled = 0;
            ChangeAllSelected(false);
            PCL.ModAnimation.AniControlEnabled += CacheAniControlEnabled;
        }
        private void FrmMain_KeyDown(object sender, KeyEventArgs e) // 若监听自己的事件则在进入页面后需点击右侧控件才可监听到 (#4311)
        {
            if (!object.ReferenceEquals(PCL.ModMain.FrmMain.PageRight, this))
                return;
            if ((Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl)) && e.Key == Key.A)
                ChangeAllSelected(true);
        }
        private void SearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Ctrl + A 会被搜索框捕获，导致无法全选，所以在按下 Ctrl + A 时转移焦点以便捕获
            if (SearchBox.Text.Any())
                return;
            if ((Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl)) && e.Key == Key.A)
                this.PanBack.Focus();
        }

        #endregion

        #region 筛选

        private FilterType _Filter = FilterType.All;
        public FilterType Filter
        {
            get
            {
                return _Filter;
            }
            set
            {
                if (_Filter == value)
                    return;
                _Filter = value;
                switch (value)
                {
                    case FilterType.All:
                        {
                            this.BtnFilterAll.Checked = true;
                            break;
                        }
                    case FilterType.Enabled:
                        {
                            this.BtnFilterEnabled.Checked = true;
                            break;
                        }
                    case FilterType.Disabled:
                        {
                            this.BtnFilterDisabled.Checked = true;
                            break;
                        }
                    case FilterType.CanUpdate:
                        {
                            this.BtnFilterCanUpdate.Checked = true;
                            break;
                        }
                    case FilterType.Duplicate:
                        {
                            this.BtnFilterDuplicate.Checked = true;
                            break;
                        }

                    default:
                        {
                            this.BtnFilterError.Checked = true;
                            break;
                        }
                }
                RefreshUI();
            }
        }
        public enum FilterType : int
        {
            All = 0,
            Enabled = 1,
            Disabled = 2,
            CanUpdate = 3,
            Unavailable = 4,
            Duplicate = 5
        }

        /// <summary>
    /// 检查该 Mod 项是否符合当前筛选的类别。
    /// </summary>
        private bool CanPassFilter(PCL.ModLocalComp.LocalCompFile CheckingMod)
        {
            switch (Filter)
            {
                case FilterType.All:
                    {
                        return true;
                    }
                case FilterType.Enabled:
                    {
                        return CheckingMod.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Fine;
                    }
                case FilterType.Disabled:
                    {
                        return CheckingMod.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Disabled;
                    }
                case FilterType.CanUpdate:
                    {
                        return CheckingMod.CanUpdate;
                    }
                case FilterType.Unavailable:
                    {
                        return CheckingMod.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Unavailable;
                    }
                case FilterType.Duplicate:
                    {
                        var ItemSource = IsSearching ? SearchResult : PCL.ModLocalComp.CompResourceListLoader.Output ?? new List<PCL.ModLocalComp.LocalCompFile>();
                        return ItemSource is not null && ItemSource.Where(m => CheckingMod.Comp is not null && m.Comp is not null && (CheckingMod.Comp.Id ?? "") == (m.Comp.Id ?? "")).Count() > 1;
                    }

                default:
                    {
                        return false;
                    }
            }
        }

        // 点击筛选项触发的改变
        private void ChangeFilter(PCL.MyRadioButton sender, bool raiseByMouse)
        {
            Filter = (FilterType)Conversions.ToInteger(sender.Tag);
            RefreshUI();
            DoSort();
        }

        #endregion

        #region 排序
        private SortMethod CurrentSortMethod = SortMethod.CompName;

        private void SetSortMethod(SortMethod Target)
        {
            CurrentSortMethod = Target;
            this.BtnSort.Text = $"排序：{GetSortName(Target)}";
            // RefreshUI()
            DoSort();
        }

        private enum SortMethod
        {
            FileName,
            CompName,
            TagNums,
            CreateTime,
            ModFileSize
        }

        private string GetSortName(SortMethod Method)
        {
            switch (Method)
            {
                case SortMethod.FileName:
                    {
                        return "文件名";
                    }
                case SortMethod.CompName:
                    {
                        return "资源名称";
                    }
                case SortMethod.TagNums:
                    {
                        return "标签数量";
                    }
                case SortMethod.CreateTime:
                    {
                        return "加入时间";
                    }
                case SortMethod.ModFileSize:
                    {
                        return "文件大小";
                    }

                default:
                    {
                        return "资源名称";
                    }
            }
            return "";
        }

        private void BtnSortClick(object sender, PCL.ModBase.RouteEventArgs e)
        {
            var Body = new ContextMenu();
            foreach (SortMethod i in Enum.GetValues(typeof(SortMethod)))
            {
                var Item = new PCL.MyMenuItem();
                Item.Header = GetSortName(i);
                Item.Click += () => SetSortMethod(i);
                Body.Items.Add(Item);
            }
            Body.PlacementTarget = (UIElement)sender;
            Body.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            Body.IsOpen = true;
        }

        private readonly object SortLock = new object();
        private void DoSort()
        {
            lock (SortLock)
            {
                try
                {
                    if (this.PanList is null || this.PanList.Children.Count < 2)
                        return;

                    // 将子元素转换为可排序的列表
                    var items = PanList.Children.OfType<MyLocalCompItem>().ToList();
                    var Method = GetSortMethod(CurrentSortMethod);

                    // 分离有效和无效项（保持原始相对顺序）
                    var invalid = items.Where(i => i.Entry is null || CurrentSortMethod == SortMethod.TagNums && i.Entry.Comp is null && !i.Entry.IsFolder).ToList();
                    var valid = items.Except((IEnumerable<MyLocalCompItem>)invalid).ToList();
                    // 仅对有效项进行排序
                    valid.Sort((x, y) => Method(x.Entry, y.Entry));
                    // 合并保持无效项的原始顺序
                    items = valid.Concat((IEnumerable<MyLocalCompItem>)invalid).ToList();

                    // 批量更新UI元素
                    this.PanList.Children.Clear();
                    items.ForEach(i => this.PanList.Children.Add(i));
                }

                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "执行排序时出错", PCL.ModBase.LogLevel.Hint);
                }
            }
        }

        private Func<PCL.ModLocalComp.LocalCompFile, PCL.ModLocalComp.LocalCompFile, int> GetSortMethod(SortMethod Method)
        {
            // 通用的文件夹置顶比较函数
            int folderFirstCompare(PCL.ModLocalComp.LocalCompFile a, PCL.ModLocalComp.LocalCompFile b)
            {
                if (a.IsFolder && !b.IsFolder)
                    return -1;
                if (!a.IsFolder && b.IsFolder)
                    return 1;
                return 0; // 相同类型，需要进一步比较
            };

            switch (Method)
            {
                case SortMethod.FileName:
                    {
                        return new Func<PCL.ModLocalComp.LocalCompFile, PCL.ModLocalComp.LocalCompFile, int>((a, b) =>
                                {
                                    // 文件夹始终排在最前面
                                    int folderResult = folderFirstCompare(a, b);
                                    if (folderResult != 0)
                                        return folderResult;
                                    // 如果都是文件夹或都是文件，则按文件名排序
                                    return string.Compare(a.FileName, b.FileName, StringComparison.OrdinalIgnoreCase);
                                });
                    }
                case SortMethod.CompName:
                    {
                        return new Func<PCL.ModLocalComp.LocalCompFile, PCL.ModLocalComp.LocalCompFile, int>((a, b) =>
                                {
                                    // 文件夹始终排在最前面
                                    int folderResult = folderFirstCompare(a, b);
                                    if (folderResult != 0)
                                        return folderResult;
                                    // 如果都是文件夹或都是文件，则按资源名称排序
                                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                });
                    }
                case SortMethod.TagNums:
                    {
                        return new Func<PCL.ModLocalComp.LocalCompFile, PCL.ModLocalComp.LocalCompFile, int>((a, b) =>
                                {
                                    // 文件夹始终排在最前面
                                    int folderResult = folderFirstCompare(a, b);
                                    if (folderResult != 0)
                                        return folderResult;
                                    // 如果都是文件夹，则按名称排序
                                    if (a.IsFolder && b.IsFolder)
                                    {
                                        return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                    }
                                    // 如果都是文件，则按标签数量排序（标签多的在前）
                                    if (!a.IsFolder && !b.IsFolder)
                                    {
                                        // 安全检查，确保Comp不为空
                                        int aTagCount = (a.Comp?.Tags?.Count) ?? 0;
                                        int bTagCount = (b.Comp?.Tags?.Count) ?? 0;
                                        return bTagCount.CompareTo(aTagCount);
                                    }
                                    // 理论上不会到达这里，但为了安全起见
                                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                });
                    }
                case SortMethod.CreateTime:
                    {
                        return new Func<PCL.ModLocalComp.LocalCompFile, PCL.ModLocalComp.LocalCompFile, int>((a, b) =>
                                {
                                    // 文件夹始终排在最前面
                                    int folderResult = folderFirstCompare(a, b);
                                    if (folderResult != 0)
                                        return folderResult;
                                    // 如果都是文件夹或都是文件，则按创建时间排序（新的在前）
                                    string aPath = a.IsFolder ? a.ActualPath : a.Path;
                                    string bPath = b.IsFolder ? b.ActualPath : b.Path;
                                    var aDate = GetModFileInfo(aPath).CreationTime;
                                    var bDate = GetModFileInfo(bPath).CreationTime;
                                    if (aDate == DateTime.MinValue && bDate == DateTime.MinValue)
                                    {
                                        return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                    }
                                    else if (aDate == DateTime.MinValue)
                                    {
                                        return 1; // 出错的文件排在后面
                                    }
                                    else if (bDate == DateTime.MinValue)
                                    {
                                        return -1;
                                    }
                                    return bDate.CompareTo(aDate);
                                });
                    }
                case SortMethod.ModFileSize:
                    {
                        return new Func<PCL.ModLocalComp.LocalCompFile, PCL.ModLocalComp.LocalCompFile, int>((a, b) =>
                                {
                                    // 文件夹始终排在最前面
                                    int folderResult = folderFirstCompare(a, b);
                                    if (folderResult != 0)
                                        return folderResult;
                                    // 如果都是文件夹，则按名称排序
                                    if (a.IsFolder && b.IsFolder)
                                    {
                                        return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                    }
                                    // 如果都是文件，则按文件大小排序（大的在前）
                                    if (!a.IsFolder && !b.IsFolder)
                                    {
                                        long aSize = this.GetModFileInfo(a.ActualPath).Length;
                                        long bSize = this.GetModFileInfo(b.ActualPath).Length;
                                        if (aSize == 0L && bSize == 0L)
                                        {
                                            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                        }
                                        else if (aSize == 0L)
                                        {
                                            return 1;
                                        }
                                        else if (bSize == 0L)
                                        {
                                            return -1;
                                        }
                                        return bSize.CompareTo(aSize);
                                    }
                                    // 理论上不会到达这里，但为了安全起见
                                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                });
                    }

                default:
                    {
                        return new Func<PCL.ModLocalComp.LocalCompFile, PCL.ModLocalComp.LocalCompFile, int>((a, b) =>
                                {
                                    // 文件夹始终排在最前面
                                    int folderResult = folderFirstCompare(a, b);
                                    if (folderResult != 0)
                                        return folderResult;
                                    // 如果都是文件夹或都是文件，则按名称排序
                                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                                });
                    }
            }
        }
        #endregion

        #region 下边栏

        // 启用 / 禁用
        private void BtnSelectED_Click(PCL.MyIconTextButton sender, PCL.ModBase.RouteEventArgs e)
        {
            EDMods((IEnumerable<PCL.ModLocalComp.LocalCompFile>)PCL.ModLocalComp.CompResourceListLoader.Output.Where(m => SelectedMods.Contains(m.RawPath)).ToList(), !sender.Equals(this.BtnSelectDisable));
            ChangeAllSelected(false);
        }
        private void EDMods(IEnumerable<PCL.ModLocalComp.LocalCompFile> ModList, bool IsEnable)
        {
            bool IsSuccessful = true;
            foreach (var ModE in ModList)
            {
                var ModEntity = ModE; // 仅用于去除迭代变量无法修改的限制
                string NewPath = null;
                if (ModEntity.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Fine && !IsEnable)
                {
                    // 禁用
                    NewPath = ModEntity.Path + (File.Exists(ModEntity.Path + ".old") ? ".old" : ".disabled");
                }
                else if (ModEntity.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Disabled && IsEnable)
                {
                    // 启用
                    NewPath = ModEntity.RawPath;
                }
                else
                {
                    continue;
                }
                // 重命名
                try
                {
                    if (File.Exists(NewPath))
                    {
                        if (File.Exists(ModEntity.Path))
                        {
                            // 同时存在两个名称的 Mod
                            if ((PCL.ModBase.GetFileMD5(ModEntity.Path) ?? "") != (PCL.ModBase.GetFileMD5(NewPath) ?? ""))
                            {
                                PCL.ModMain.MyMsgBox($"目前同时存在启用和禁用的两个 Mod 文件：{Constants.vbCrLf} - {NewPath}{Constants.vbCrLf} - {ModEntity.Path}{Constants.vbCrLf}{Constants.vbCrLf}注意，这两个文件的内容并不相同。{Constants.vbCrLf}在手动删除或重命名其中一个文件后，才能继续操作。", "存在文件冲突");
                                continue;
                            }
                        }
                        else
                        {
                            // 已经重命名过了
                            PCL.ModBase.Log("[Mod] Mod 的状态已被切换", PCL.ModBase.LogLevel.Debug);
                            continue;
                        }
                    }
                    File.Delete(NewPath);
                    Microsoft.VisualBasic.FileSystem.Rename(ModEntity.Path, NewPath);
                }
                catch (FileNotFoundException ex)
                {
                    PCL.ModBase.Log(ex, $"未找到需要重命名的 Mod（{ModEntity.Path ?? "null"}）", PCL.ModBase.LogLevel.Feedback);
                    ReloadCompFileList(true);
                    return;
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, $"重命名 Mod 失败（{ModEntity.Path ?? "null"}）");
                    IsSuccessful = false;
                }
                // 更改 Loader 中的列表
                var NewModEntity = new PCL.ModLocalComp.LocalCompFile(NewPath);
                NewModEntity.FromJson(ModEntity.ToJson());
                if (PCL.ModLocalComp.CompResourceListLoader.Output.Contains(ModEntity))
                {
                    int IndexOfLoader = PCL.ModLocalComp.CompResourceListLoader.Output.IndexOf(ModEntity);
                    PCL.ModLocalComp.CompResourceListLoader.Output.RemoveAt(IndexOfLoader);
                    PCL.ModLocalComp.CompResourceListLoader.Output.Insert(IndexOfLoader, NewModEntity);
                }
                if (SearchResult is not null && SearchResult.Contains(ModEntity)) // #4862
                {
                    int IndexOfResult = SearchResult.IndexOf(ModEntity);
                    SearchResult.Remove(ModEntity);
                    SearchResult.Insert(IndexOfResult, NewModEntity);
                }
                // 更改 UI 中的列表
                try
                {
                    var NewItem = BuildLocalCompItem(NewModEntity);
                    ModItems[ModEntity.RawPath] = NewItem;
                    int IndexOfUi = this.PanList.Children.IndexOf(PanList.Children.OfType<MyLocalCompItem>().FirstOrDefault(i => object.ReferenceEquals(i.Entry, ModEntity)));
                    if (IndexOfUi == -1)
                        continue; // 因为未知原因 Mod 的状态已经切换完了
                    this.PanList.Children.RemoveAt(IndexOfUi);
                    this.PanList.Children.Insert(IndexOfUi, NewItem);
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, $"更新 UI 列表项失败：{ModEntity.FileName}", PCL.ModBase.LogLevel.Hint);
                    continue;
                }
            }
            if (IsSuccessful)
            {
                RefreshBars();
            }
            else
            {
                PCL.ModMain.Hint("由于文件被占用，Mod 的状态切换失败，请尝试关闭正在运行的游戏后再试！", PCL.ModMain.HintType.Critical);
                ReloadCompFileList(true);
            }
            this.LoaderRun(PCL.ModLoader.LoaderFolderRunType.UpdateOnly);
        }

        // 更新
        private void BtnSelectUpdate_Click()
        {
            var UpdateList = PCL.ModLocalComp.CompResourceListLoader.Output.Where(m => SelectedMods.Contains(m.RawPath) && m.CanUpdate).ToList();
            if (!UpdateList.Any())
                return;
            UpdateResource((IEnumerable<PCL.ModLocalComp.LocalCompFile>)UpdateList);
            ChangeAllSelected(false);
        }
        /// <summary>
    /// 记录正在进行 Mod 更新的 mods 文件夹路径。
    /// </summary>
        public static List<string> UpdatingVersions = new List<string>();
        public void UpdateResource(IEnumerable<PCL.ModLocalComp.LocalCompFile> ModList)
        {
            // 更新前警告
            if (Conversions.ToBoolean(CurrentCompType == PCL.ModComp.CompType.Mod && (!PCL.ModBase.Setup.Get("HintUpdateMod") || ModList.Count() >= 15)))
            {
                if (PCL.ModMain.MyMsgBox($"新版本 Mod 可能不兼容旧存档或者其他 Mod，这可能导致游戏崩溃，甚至永久损坏存档！{Constants.vbCrLf}如果你在游玩整合包，请千万不要自行更新 Mod！{Constants.vbCrLf}{Constants.vbCrLf}在更新前，请先备份存档，并检查 Mod 的更新日志。{Constants.vbCrLf}如果更新后出现问题，你也可以在回收站找回更新前的 Mod。", "Mod 更新警告", "我已了解风险，继续更新", "取消", IsWarn: true) == 1)
                {
                    PCL.ModBase.Setup.Set("HintUpdateMod", true);
                }
                else
                {
                    return;
                }
            }
            try
            {
                // 构造下载信息
                ModList = ModList.ToList(); // 防止刷新影响迭代器
                var FileList = new List<PCL.ModNet.NetFile>();
                var FileCopyList = new Dictionary<string, string>();
                foreach (PCL.ModLocalComp.LocalCompFile Entry in ModList)
                {
                    var File = Entry.UpdateFile;
                    if (!File.Available)
                        continue;
                    // 确认更新后的文件名
                    string CurrentReplaceName = Entry.CompFile.FileName.Replace(".jar", "").Replace(".old", "").Replace(".disabled", "");
                    string NewestReplaceName = Entry.UpdateFile.FileName.Replace(".jar", "").Replace(".old", "").Replace(".disabled", "");
                    var CurrentSegs = CurrentReplaceName.Split('-').ToList();
                    var NewestSegs = NewestReplaceName.Split('-').ToList();
                    bool Shortened = false;
                    while (true) // 移除前导相同部分（不能移除所有相同项，这会导致例如 1.2-forge-2 和 1.3-forge-3 中间的 forge 被去掉，导致尝试替换 1.2-2）
                    {
                        if (!CurrentSegs.Any() || !NewestSegs.Any())
                            break;
                        if ((CurrentSegs.First() ?? "") != (NewestSegs.First() ?? ""))
                            break;
                        CurrentSegs.RemoveAt(0);
                        NewestSegs.RemoveAt(0);
                        Shortened = true;
                    }
                    while (true) // 移除后导相同部分
                    {
                        if (!CurrentSegs.Any() || !NewestSegs.Any())
                            break;
                        if ((CurrentSegs.Last() ?? "") != (NewestSegs.Last() ?? ""))
                            break;
                        CurrentSegs.RemoveAt(CurrentSegs.Count - 1);
                        NewestSegs.RemoveAt(NewestSegs.Count - 1);
                        Shortened = true;
                    }
                    if (Shortened && CurrentSegs.Any() && NewestSegs.Any())
                    {
                        CurrentReplaceName = PCL.ModBase.Join(CurrentSegs, "-");
                        NewestReplaceName = PCL.ModBase.Join(NewestSegs, "-");
                    }
                    // 添加到下载列表
                    string TempAddress = PCL.ModBase.PathTemp + @"DownloadedComp\" + Entry.FileName.Replace(CurrentReplaceName, NewestReplaceName);
                    string RealAddress = PCL.ModBase.GetPathFromFullPath(Entry.Path) + Entry.FileName.Replace(CurrentReplaceName, NewestReplaceName);
                    FileList.Add(File.ToNetFile(TempAddress));
                    FileCopyList[TempAddress] = RealAddress;
                }
                // 构造加载器
                var InstallLoaders = new List<PCL.ModLoader.LoaderBase>();
                var FinishedFileNames = new List<string>();
                InstallLoaders.Add(new PCL.ModNet.LoaderDownload("下载新版资源文件", FileList) { ProgressWeight = ModList.Count() * 1.5d }); // 每个 Mod 需要 1.5s
                InstallLoaders.Add(new PCL.ModLoader.LoaderTask<int, int>("替换旧版资源文件", () => { try { foreach (PCL.ModLocalComp.LocalCompFile Entry in ModList) { if (File.Exists(Entry.Path)) { Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(Entry.Path, UIOption.AllDialogs, RecycleOption.SendToRecycleBin); } else { PCL.ModBase.Log($"[CompUpdate] 未找到更新前的资源文件，跳过对它的删除：{Entry.Path}", PCL.ModBase.LogLevel.Debug); } } foreach (KeyValuePair<string, string> Entry in FileCopyList) { if (File.Exists(Entry.Value)) { Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(Entry.Value, UIOption.AllDialogs, RecycleOption.SendToRecycleBin); PCL.ModBase.Log($"[Mod] 更新后的资源文件已存在，将会把它放入回收站：{Entry.Value}", PCL.ModBase.LogLevel.Debug); } if (Directory.Exists(PCL.ModBase.GetPathFromFullPath(Entry.Value))) { File.Move(Entry.Key, Entry.Value); FinishedFileNames.Add(PCL.ModBase.GetFileNameFromPath(Entry.Value)); } else { PCL.ModBase.Log($"[Mod] 更新后的目标文件夹已被删除：{Entry.Value}", PCL.ModBase.LogLevel.Debug); } } } catch (OperationCanceledException ex) { PCL.ModBase.Log(ex, "替换旧版资源文件时被主动取消"); } }));
                // 结束处理
                var Loader = new PCL.ModLoader.LoaderCombo<IEnumerable<PCL.ModLocalComp.LocalCompFile>>("资源更新：" + PageInstanceLeft.Instance.Name, (IEnumerable<PCL.ModLoader.LoaderBase>)InstallLoaders);
                string PathMods = PageInstanceLeft.Instance.PathIndie + (PageInstanceLeft.Instance.Version.HasLabyMod ? @"labymod-neo\fabric\" + PageInstanceLeft.Instance.Version.McName + @"\" : "") + PCL.ModLocalComp.GetPathNameByCompType(CurrentCompType) + @"\";
                Loader.OnStateChanged = new Action(() =>
        {
            // 结果提示
            switch (Loader.State)
            {
                case PCL.ModBase.LoadState.Finished:
                    {
                        switch (FinishedFileNames.Count)
                        {
                            case 0: // 一般是由于 Mod 文件被占用，然后玩家主动取消
                                {
                                    PCL.ModBase.Log($"[CompUpdate] 没有资源被成功更新");
                                    break;
                                }
                            case 1:
                                {
                                    PCL.ModMain.Hint($"已成功更新 {FinishedFileNames.Single()}！", PCL.ModMain.HintType.Finish);
                                    break;
                                }

                            default:
                                {
                                    PCL.ModMain.Hint($"已成功更新 {FinishedFileNames.Count} 个资源！", PCL.ModMain.HintType.Finish);
                                    break;
                                }
                        }

                        break;
                    }
                case PCL.ModBase.LoadState.Failed:
                    {
                        PCL.ModMain.Hint("资源更新失败：" + Loader.Error.Message, PCL.ModMain.HintType.Critical);
                        break;
                    }
                case PCL.ModBase.LoadState.Aborted:
                    {
                        PCL.ModMain.Hint("资源更新已中止！", PCL.ModMain.HintType.Info);
                        break;
                    }

                default:
                    {
                        return;
                    }
            }
            PCL.ModBase.Log($"[CompUpdate] 已从正在进行资源更新的文件夹列表移除：{PathMods}");
            UpdatingVersions.Remove(PathMods);
            // 清理缓存
            PCL.ModBase.RunInNewThread(() => { try { foreach (var TempFile in FileCopyList.Keys) { if (File.Exists(TempFile)) File.Delete(TempFile); } } catch (Exception ex) { PCL.ModBase.Log(ex, "清理资源更新缓存失败"); } }, "Clean Comp Update Cache", ThreadPriority.BelowNormal);
        });
                // 启动加载器
                PCL.ModBase.Log($"[CompUpdate] 开始更新 {ModList.Count()} 个资源：{PathMods}");
                UpdatingVersions.Add(PathMods);
                Loader.Start();
                PCL.ModLoader.LoaderTaskbarAdd(Loader);
                PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
                ReloadCompFileList(true);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "初始化资源更新失败");
            }
        }

        // 删除
        private void BtnSelectDelete_Click()
        {
            this.DeleteMods(PCL.ModLocalComp.CompResourceListLoader.Output.Where(m => SelectedMods.Contains(m.RawPath)));
            ChangeAllSelected(false);
        }
        private void DeleteMods(IEnumerable<PCL.ModLocalComp.LocalCompFile> ModList)
        {
            try
            {
                bool IsSuccessful = true;
                bool IsShiftPressed = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
                // 确认需要删除的文件
                // 文件夹只需要删除自身
                ModList = (IEnumerable<PCL.ModLocalComp.LocalCompFile>)ModList.SelectMany((Target) => { if (Target.IsFolder) { return new[] { Target.Path }; } else if (Target.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Fine) { return new[] { Target.Path, Target.Path + (File.Exists(Target.Path + ".old") ? ".old" : ".disabled") }; } else { return new[] { Target.Path, Target.RawPath }; } }).Distinct().Where(m => m.EndsWithF(@"\__FOLDER__", true) ? Directory.Exists(m.Replace(@"\__FOLDER__", "")) : File.Exists(m)).Select(m => new PCL.ModLocalComp.LocalCompFile(m)).ToList();
                // 实际删除文件
                foreach (var ModEntity in ModList)
                {
                    // 删除
                    try
                    {
                        if (ModEntity.IsFolder)
                        {
                            // 删除文件夹
                            if (IsShiftPressed)
                            {
                                Directory.Delete(ModEntity.ActualPath, true);
                            }
                            else
                            {
                                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(ModEntity.ActualPath, UIOption.AllDialogs, RecycleOption.SendToRecycleBin);
                            }
                        }
                        // 删除文件
                        else if (IsShiftPressed)
                        {
                            File.Delete(ModEntity.Path);
                        }
                        else
                        {
                            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(ModEntity.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                        }
                    }
                    catch (OperationCanceledException ex)
                    {
                        PCL.ModBase.Log(ex, "删除资源被主动取消");
                        ReloadCompFileList(true);
                        return;
                    }
                    catch (Exception ex)
                    {
                        PCL.ModBase.Log(ex, $"删除资源失败（{ModEntity.Path}）", PCL.ModBase.LogLevel.Msgbox);
                        IsSuccessful = false;
                    }
                    // 取消选中
                    SelectedMods.Remove(ModEntity.RawPath);
                    // 更改 Loader 和 UI 中的列表
                    PCL.ModLocalComp.CompResourceListLoader.Output.Remove(ModEntity);
                    SearchResult?.Remove(ModEntity);
                    ModItems.Remove(ModEntity.RawPath);
                    int IndexOfUi = this.PanList.Children.IndexOf(PanList.Children.OfType<MyLocalCompItem>().FirstOrDefault(i => i.Entry.Equals(ModEntity)));
                    if (IndexOfUi >= 0)
                        this.PanList.Children.RemoveAt(IndexOfUi);
                }
                RefreshBars();
                if (!IsSuccessful)
                {
                    PCL.ModMain.Hint("由于文件被占用，删除失败，请尝试关闭正在运行的游戏后再试！", PCL.ModMain.HintType.Critical);
                    ReloadCompFileList(true);
                }
                else if (this.PanList.Children.Count == 0)
                {
                    ReloadCompFileList(true); // 删除了全部项目
                }
                else
                {
                    RefreshBars();
                }
                // 显示结果提示
                if (!IsSuccessful)
                    return;
                if (IsShiftPressed)
                {
                    if (ModList.Count() == 1)
                    {
                        PCL.ModMain.Hint($"已彻底删除 {ModList.Single().FileName}！", PCL.ModMain.HintType.Finish);
                    }
                    else
                    {
                        PCL.ModMain.Hint($"已彻底删除 {ModList.Count()} 个项目！", PCL.ModMain.HintType.Finish);
                    }
                }
                else if (ModList.Count() == 1)
                {
                    PCL.ModMain.Hint($"已将 {ModList.Single().FileName} 删除到回收站！", PCL.ModMain.HintType.Finish);
                }
                else
                {
                    PCL.ModMain.Hint($"已将 {ModList.Count()} 个项目删除到回收站！", PCL.ModMain.HintType.Finish);
                }
            }
            catch (OperationCanceledException ex)
            {
                PCL.ModBase.Log(ex, "删除资源被主动取消");
                ReloadCompFileList(true);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "删除资源出现未知错误", PCL.ModBase.LogLevel.Feedback);
                ReloadCompFileList(true);
            }
            this.LoaderRun(PCL.ModLoader.LoaderFolderRunType.UpdateOnly);
        }

        // 取消选择
        private void BtnSelectCancel_Click()
        {
            ChangeAllSelected(false);
        }

        // 收藏
        private void BtnSelectFavorites_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            var Selected = PCL.ModLocalComp.CompResourceListLoader.Output.Where(m => SelectedMods.Contains(m.RawPath) && m.Comp is not null).Select(i => i.Comp).ToList();
            PCL.ModComp.CompFavorites.ShowMenu(Selected, (UIElement)sender);
        }

        // 分享
        private void BtnSelectShare_Click()
        {
            var ShareList = PCL.ModLocalComp.CompResourceListLoader.Output.Where(m => SelectedMods.Contains(m.RawPath) && m.Comp is not null).Select(i => i.Comp.Id).ToHashSet();
            PCL.ModBase.ClipboardSet(PCL.ModComp.CompFavorites.GetShareCode(ShareList));
            ChangeAllSelected(false);
        }

        #endregion

        #region 单个资源项

        // 详情
        public void Info_Click(object sender, EventArgs e)
        {
            try
            {

                var ModEntry = ((MyLocalCompItem)(sender is PCL.MyIconButton ? ((dynamic)sender).Tag : sender)).Entry;
                // 判断该 LabyMod 是否支持安装 Fabric Mod
                bool ModdedLabyMod = PageInstanceLeft.Instance.Version.HasLabyMod && PageInstanceLeft.Instance.Modable;
                // 加载失败信息
                if (ModEntry.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Unavailable)
                {
                    PCL.ModMain.MyMsgBox("无法读取此资源的信息。" + Constants.vbCrLf + Constants.vbCrLf + "详细的错误信息：" + ModEntry.FileUnavailableReason.Message, "资源读取失败");
                    return;
                }
                if (ModEntry.Comp is not null)
                {
                    // 跳转到 Mod 下载页面
                    PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData()
                    {
                        Page = PCL.FormMain.PageType.CompDetail,
                        Additional = new[] { ModEntry.Comp, new List<string>(), PageInstanceLeft.Instance.Version.McName, PageInstanceLeft.Instance.Version.HasForge ? PCL.ModComp.CompLoaderType.Forge : PageInstanceLeft.Instance.Version.HasNeoForge ? PCL.ModComp.CompLoaderType.NeoForge : PageInstanceLeft.Instance.Version.HasFabric || ModdedLabyMod ? PCL.ModComp.CompLoaderType.Fabric : PCL.ModComp.CompLoaderType.Any, CurrentCompType }
                    });
                }
                else
                {
                    // 对于原理图文件，使用异步加载避免UI卡顿
                    if (ModEntry.Path.EndsWithF(".litematic", true) || ModEntry.Path.EndsWithF(".schem", true) || ModEntry.Path.EndsWithF(".schematic", true) || ModEntry.Path.EndsWithF(".nbt", true))
                    {
                        ShowSchematicInfoAsync(ModEntry);
                        return;
                    }
                    // 获取信息
                    var ContentLines = new List<string>();

                    // 检查是否为文件夹
                    if (ModEntry.IsFolder)
                    {
                        // 处理文件夹详情
                        string folderPath = ModEntry.ActualPath;
                        if (Directory.Exists(folderPath))
                        {
                            int fileCount = 0;
                            try
                            {
                                // 根据当前资源类型计算文件数量
                                switch (CurrentCompType)
                                {
                                    case PCL.ModComp.CompType.Schematic:
                                        {
                                            fileCount = new DirectoryInfo(folderPath).EnumerateFiles("*", System.IO.SearchOption.AllDirectories).Where(f => PCL.ModLocalComp.LocalCompFile.IsCompFile(f.FullName, PCL.ModComp.CompType.Schematic)).Count();
                                            break;
                                        }
                                    case PCL.ModComp.CompType.Mod:
                                        {
                                            fileCount = new DirectoryInfo(folderPath).EnumerateFiles("*.jar", System.IO.SearchOption.AllDirectories).Count();
                                            break;
                                        }
                                    case PCL.ModComp.CompType.ResourcePack:
                                        {
                                            fileCount = new DirectoryInfo(folderPath).EnumerateFiles("*.zip", System.IO.SearchOption.AllDirectories).Count();
                                            break;
                                        }
                                    case PCL.ModComp.CompType.Shader:
                                        {
                                            fileCount = new DirectoryInfo(folderPath).EnumerateFiles("*.zip", System.IO.SearchOption.AllDirectories).Count();
                                            break;
                                        }

                                    default:
                                        {
                                            fileCount = new DirectoryInfo(folderPath).EnumerateFiles("*", System.IO.SearchOption.AllDirectories).Count();
                                            break;
                                        }
                                }
                            }
                            catch (Exception ex)
                            {
                                fileCount = 0;
                            }

                            if (fileCount == 0)
                            {
                                ContentLines.Add("空文件夹" + Constants.vbCrLf);
                            }
                            else if (fileCount == 1)
                            {
                                ContentLines.Add("包含 1 个文件" + Constants.vbCrLf);
                            }
                            else
                            {
                                ContentLines.Add($"包含 {fileCount} 个文件" + Constants.vbCrLf);
                            }
                        }
                        else
                        {
                            ContentLines.Add("文件夹不存在" + Constants.vbCrLf);
                        }
                        ContentLines.Add("路径：" + folderPath);
                    }
                    else
                    {
                        // 处理普通文件详情
                        if (ModEntry.Description is not null)
                            ContentLines.Add(ModEntry.Description + Constants.vbCrLf);
                        if (ModEntry.Authors is not null)
                            ContentLines.Add("作者：" + ModEntry.Authors);
                        ContentLines.Add("文件：" + ModEntry.FileName + "（" + PCL.ModBase.GetString(this.GetModFileInfo(ModEntry.Path).Length) + "）");
                        if (ModEntry.Version is not null)
                            ContentLines.Add("版本：" + ModEntry.Version);

                        // 原理图文件的详情信息已通过异步方法处理
                    }

                    // 只有普通文件才显示调试信息
                    if (!ModEntry.IsFolder)
                    {
                        var DebugInfo = new List<string>();
                        if (ModEntry.ModId is not null)
                        {
                            DebugInfo.Add("Mod ID：" + ModEntry.ModId);
                        }
                        if (ModEntry.Dependencies.Any())
                        {
                            DebugInfo.Add("依赖于：");
                            foreach (var Dep in ModEntry.Dependencies)
                                DebugInfo.Add(" - " + Dep.Key + (Dep.Value is null ? "" : "，版本：" + Dep.Value));
                        }
                        if (DebugInfo.Any())
                        {
                            ContentLines.Add("");
                            ContentLines.AddRange(DebugInfo);
                        }
                    }

                    // 显示详情信息
                    if (ModEntry.IsFolder)
                    {
                        // 文件夹只显示基本信息，不提供搜索功能
                        PCL.ModMain.MyMsgBox(PCL.ModBase.Join(ContentLines, Constants.vbCrLf), ModEntry.Name, "返回");
                    }
                    else
                    {
                        // 获取用于搜索的 Mod 名称
                        string ModOriginalName = ModEntry.Name.Replace(" ", "+");
                        string ModSearchName = ModOriginalName.Substring(0, 1);
                        for (int i = 1, loopTo = ModOriginalName.Count() - 1; i <= loopTo; i++)
                        {
                            bool IsLastLower = ModOriginalName[i - 1].ToString().ToLower().Equals(ModOriginalName[i - 1].ToString());
                            bool IsCurrentLower = ModOriginalName[i].ToString().ToLower().Equals(ModOriginalName[i].ToString());
                            if (IsLastLower && !IsCurrentLower)
                            {
                                // 上一个字母为小写，这一个字母为大写
                                ModSearchName += "+";
                            }
                            ModSearchName += Conversions.ToString(ModOriginalName[i]);
                        }
                        ModSearchName = ModSearchName.Replace("++", "+").Replace("pti+Fine", "ptiFine");
                        // 显示
                        if (CurrentCompType == PCL.ModComp.CompType.Schematic)
                        {
                            // 投影原理图文件不显示百科搜索选项
                            if (ModEntry.Url is null)
                            {
                                PCL.ModMain.MyMsgBox(PCL.ModBase.Join(ContentLines, Constants.vbCrLf), ModEntry.Name, "返回");
                            }
                            else if (PCL.ModMain.MyMsgBox(PCL.ModBase.Join(ContentLines, Constants.vbCrLf), ModEntry.Name, "打开官网", "返回") == 1)
                            {
                                PCL.ModBase.OpenWebsite(ModEntry.Url);
                            }
                        }
                        // 其他资源类型保留百科搜索功能
                        else if (ModEntry.Url is null)
                        {
                            if (PCL.ModMain.MyMsgBox(PCL.ModBase.Join(ContentLines, Constants.vbCrLf), ModEntry.Name, "百科搜索", "返回") == 1)
                            {
                                PCL.ModBase.OpenWebsite("https://www.mcmod.cn/s?key=" + ModSearchName + "&site=all&filter=0");
                            }
                        }
                        else
                        {
                            switch (PCL.ModMain.MyMsgBox(PCL.ModBase.Join(ContentLines, Constants.vbCrLf), ModEntry.Name, "打开官网", "百科搜索", "返回"))
                            {
                                case 1:
                                    {
                                        PCL.ModBase.OpenWebsite(ModEntry.Url);
                                        break;
                                    }
                                case 2:
                                    {
                                        PCL.ModBase.OpenWebsite("https://www.mcmod.cn/s?key=" + ModSearchName + "&site=all&filter=0");
                                        break;
                                    }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "获取资源详情失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        // 打开文件所在的位置
        public void Open_Click(PCL.MyIconButton sender, EventArgs e)
        {
            try
            {
                MyLocalCompItem ListItem = (MyLocalCompItem)sender.Tag;
                // 对于文件夹使用实际路径，对于文件使用原路径
                string targetPath = ListItem.Entry.IsFolder ? ListItem.Entry.ActualPath : ListItem.Entry.Path;
                PCL.ModBase.OpenExplorer(targetPath);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "打开资源文件位置失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        // 删除
        public void Delete_Click(PCL.MyIconButton sender, EventArgs e)
        {
            MyLocalCompItem ListItem = (MyLocalCompItem)sender.Tag;
            DeleteMods(new[] { ListItem.Entry });
        }
        // 启用 / 禁用
        public void ED_Click(PCL.MyIconButton sender, EventArgs e)
        {
            MyLocalCompItem ListItem = (MyLocalCompItem)sender.Tag;
            EDMods(new[] { ListItem.Entry }, ListItem.Entry.State == PCL.ModLocalComp.LocalCompFile.LocalFileStatus.Disabled);
        }

        /// <summary>
    /// 异步显示原理图详情信息，避免UI卡顿
    /// </summary>
        private void ShowSchematicInfoAsync(PCL.ModLocalComp.LocalCompFile ModEntry)
        {
            // 显示加载提示
            PCL.ModMain.Hint("正在加载详情....", PCL.ModMain.HintType.Info);

            // 在后台线程中加载NBT数据
            // 确保 NBT 数据已加载

            // 在 UI 线程中显示详情
            // 构建详情信息


            // 根据文件类型显示详细信息

            // 显示调试信息

            // 显示详情对话框


            // 记录错误日志但不显示错误提示，因为通用的文件状态检查已经处理了
            PCL.ModBase.RunInNewThread(() => { try { ModEntry.LoadNbtDataIfNeeded(); PCL.ModBase.RunInUi(() => { try { var ContentLines = new List<string>(); if (ModEntry.Description is not null) ContentLines.Add(ModEntry.Description + Constants.vbCrLf); if (ModEntry.Authors is not null) ContentLines.Add("作者：" + ModEntry.Authors); ContentLines.Add("文件：" + ModEntry.FileName + "（" + PCL.ModBase.GetString(this.GetModFileInfo(ModEntry.Path).Length) + "）"); if (ModEntry.Version is not null) ContentLines.Add("版本：" + ModEntry.Version); if (ModEntry.Path.EndsWithF(".litematic", true)) { ShowLitematicDetails(ContentLines, ModEntry); } else if (ModEntry.Path.EndsWithF(".schem", true)) { ShowSchemDetails(ContentLines, ModEntry); } else if (ModEntry.Path.EndsWithF(".schematic", true)) { ShowSchematicDetails(ContentLines, ModEntry); } else if (ModEntry.Path.EndsWithF(".nbt", true)) { ShowNbtDetails(ContentLines, ModEntry); } ShowDebugInfo(ContentLines, ModEntry); ShowSchematicDialog(ContentLines, ModEntry); } catch (Exception ex) { PCL.ModBase.Log(ex, "显示原理图详情失败", PCL.ModBase.LogLevel.Feedback); } }); } catch (Exception ex) { PCL.ModBase.Log(ex, "加载原理图 NBT 数据失败", PCL.ModBase.LogLevel.Feedback); } });
        }

        #region 原理图文件详细信息显示

        /// <summary>
    /// 显示 Litematic 文件的详细信息
    /// </summary>
        private void ShowLitematicDetails(List<string> ContentLines, PCL.ModLocalComp.LocalCompFile ModEntry)
        {
            ContentLines.Add("");
            ContentLines.Add("详细信息：");

            // 显示原始名称（从 NBT Metadata/Name 读取）
            if (ModEntry.LitematicOriginalName is not null)
            {
                ContentLines.Add("原始名称：" + ModEntry.LitematicOriginalName);
            }

            // 显示版本信息
            if (ModEntry.LitematicVersion.HasValue)
            {
                ContentLines.Add("原理图版本：" + ModEntry.LitematicVersion.Value);
            }

            // 显示尺寸信息
            if (ModEntry.LitematicEnclosingSize is not null)
            {
                ContentLines.Add("包围盒大小：" + ModEntry.LitematicEnclosingSize);
            }

            // 显示方块和体积统计
            if (ModEntry.LitematicTotalBlocks.HasValue)
            {
                ContentLines.Add("总方块数：" + ModEntry.LitematicTotalBlocks.Value.ToString("N0"));
            }

            if (ModEntry.LitematicTotalVolume.HasValue)
            {
                ContentLines.Add("总体积：" + ModEntry.LitematicTotalVolume.Value.ToString("N0"));
            }

            // 显示区域数量
            if (ModEntry.LitematicRegionCount.HasValue)
            {
                ContentLines.Add("区域数量：" + ModEntry.LitematicRegionCount.Value);
            }

            // 显示时间信息
            if (ModEntry.LitematicTimeCreated.HasValue)
            {
                try
                {
                    var createdTime = DateTimeOffset.FromUnixTimeMilliseconds(ModEntry.LitematicTimeCreated.Value).ToLocalTime().DateTime;
                    ContentLines.Add("创建时间：" + createdTime.ToString("yyyy-MM-dd HH:mm:ss"));
                }
                catch
                {
                    ContentLines.Add("创建时间：" + ModEntry.LitematicTimeCreated.Value);
                }
            }

            if (ModEntry.LitematicTimeModified.HasValue)
            {
                try
                {
                    var modifiedTime = DateTimeOffset.FromUnixTimeMilliseconds(ModEntry.LitematicTimeModified.Value).ToLocalTime().DateTime;
                    ContentLines.Add("修改时间：" + modifiedTime.ToString("yyyy-MM-dd HH:mm:ss"));
                }
                catch
                {
                    ContentLines.Add("修改时间：" + ModEntry.LitematicTimeModified.Value);
                }
            }
        }

        /// <summary>
    /// 显示 Schem 文件的详细信息
    /// </summary>
        private void ShowSchemDetails(List<string> ContentLines, PCL.ModLocalComp.LocalCompFile ModEntry)
        {
            ContentLines.Add("");
            ContentLines.Add("详细信息：");

            // 显示原始名称（从 NBT Metadata/Name 读取）
            if (ModEntry.SchemOriginalName is not null)
            {
                ContentLines.Add("原始名称：" + ModEntry.SchemOriginalName);
            }

            // 显示版本信息
            if (ModEntry.StructureGameVersion is not null)
            {
                ContentLines.Add("游戏版本：" + ModEntry.StructureGameVersion);
            }

            if (ModEntry.SpongeVersion.HasValue)
            {
                ContentLines.Add("Sponge 版本：" + ModEntry.SpongeVersion.Value);
            }

            if (ModEntry.StructureDataVersion.HasValue)
            {
                ContentLines.Add("数据版本：" + ModEntry.StructureDataVersion.Value);
            }

            // 显示尺寸信息
            if (ModEntry.LitematicEnclosingSize is not null)
            {
                ContentLines.Add("包围盒尺寸：" + ModEntry.LitematicEnclosingSize);
            }

            // 显示方块和体积统计
            if (ModEntry.LitematicTotalBlocks.HasValue)
            {
                ContentLines.Add("总方块数：" + ModEntry.LitematicTotalBlocks.Value.ToString("N0"));
            }

            if (ModEntry.LitematicTotalVolume.HasValue)
            {
                ContentLines.Add("总体积：" + ModEntry.LitematicTotalVolume.Value.ToString("N0"));
            }

            // 显示区域数量
            if (ModEntry.LitematicRegionCount.HasValue)
            {
                ContentLines.Add("区域数量：" + ModEntry.LitematicRegionCount.Value);
            }

            ContentLines.Add("文件类型：Sponge Schematic");
        }

        /// <summary>
    /// 显示 Schematic 文件的详细信息
    /// </summary>
        private void ShowSchematicDetails(List<string> ContentLines, PCL.ModLocalComp.LocalCompFile ModEntry)
        {
            ContentLines.Add("");
            ContentLines.Add("详细信息：");

            // 显示尺寸信息
            if (ModEntry.LitematicEnclosingSize is not null)
            {
                ContentLines.Add("大小：" + ModEntry.LitematicEnclosingSize);
            }

            // 显示方块和体积统计
            if (ModEntry.LitematicTotalBlocks.HasValue)
            {
                ContentLines.Add("总方块数：" + ModEntry.LitematicTotalBlocks.Value.ToString("N0"));
            }

            if (ModEntry.LitematicTotalVolume.HasValue)
            {
                ContentLines.Add("总体积：" + ModEntry.LitematicTotalVolume.Value.ToString("N0"));
            }

            ContentLines.Add("文件类型：MCEdit/WorldEdit Schematic");
        }

        /// <summary>
    /// 显示 NBT 结构文件的详细信息
    /// </summary>
        private void ShowNbtDetails(List<string> ContentLines, PCL.ModLocalComp.LocalCompFile ModEntry)
        {
            ContentLines.Add("");
            ContentLines.Add("详细信息：");

            // 显示作者信息
            if (ModEntry.StructureAuthor is not null)
            {
                ContentLines.Add("作者：" + ModEntry.StructureAuthor);
            }

            // 显示版本信息
            if (ModEntry.StructureGameVersion is not null)
            {
                ContentLines.Add("游戏版本：" + ModEntry.StructureGameVersion);
            }

            if (ModEntry.StructureDataVersion.HasValue)
            {
                ContentLines.Add("数据版本：" + ModEntry.StructureDataVersion.Value);
            }

            // 显示尺寸信息
            if (ModEntry.LitematicEnclosingSize is not null)
            {
                ContentLines.Add("包围盒尺寸：" + ModEntry.LitematicEnclosingSize);
            }

            // 显示方块和体积统计
            if (ModEntry.LitematicTotalBlocks.HasValue)
            {
                ContentLines.Add("总方块数：" + ModEntry.LitematicTotalBlocks.Value.ToString("N0"));
            }

            if (ModEntry.LitematicTotalVolume.HasValue)
            {
                ContentLines.Add("总体积：" + ModEntry.LitematicTotalVolume.Value.ToString("N0"));
            }

            // 显示区域数量
            if (ModEntry.LitematicRegionCount.HasValue)
            {
                ContentLines.Add("区域数量：" + ModEntry.LitematicRegionCount.Value);
            }

            ContentLines.Add("文件类型：原版结构");
        }

        #endregion

        private void ShowDebugInfo(List<string> ContentLines, PCL.ModLocalComp.LocalCompFile ModEntry)
        {
            var DebugInfo = new List<string>();
            if (ModEntry.ModId is not null)
            {
                DebugInfo.Add("Mod ID：" + ModEntry.ModId);
            }
            if (ModEntry.Dependencies.Any())
            {
                DebugInfo.Add("依赖于：");
                foreach (var Dep in ModEntry.Dependencies)
                    DebugInfo.Add(" - " + Dep.Key + (Dep.Value is null ? "" : "，版本：" + Dep.Value));
            }
            if (DebugInfo.Any())
            {
                ContentLines.Add("");
                ContentLines.AddRange(DebugInfo);
            }
        }

        private void ShowSchematicDialog(List<string> ContentLines, PCL.ModLocalComp.LocalCompFile ModEntry)
        {
            // 投影原理图文件不显示百科搜索选项
            if (ModEntry.Url is null)
            {
                PCL.ModMain.MyMsgBox(PCL.ModBase.Join(ContentLines, Constants.vbCrLf), ModEntry.Name, "返回");
            }
            else if (PCL.ModMain.MyMsgBox(PCL.ModBase.Join(ContentLines, Constants.vbCrLf), ModEntry.Name, "打开官网", "返回") == 1)
            {
                PCL.ModBase.OpenWebsite(ModEntry.Url);
            }
        }

        #endregion

        #region 搜索

        public bool IsSearching
        {
            get
            {
                return !string.IsNullOrWhiteSpace(this.SearchBox.Text);
            }
        }
        private List<PCL.ModLocalComp.LocalCompFile> SearchResult;
        public void SearchRun()
        {
            try
            {
                if (IsSearching)
                {
                    // 构造请求
                    var QueryList = new List<PCL.ModBase.SearchEntry<PCL.ModLocalComp.LocalCompFile>>();
                    foreach (PCL.ModLocalComp.LocalCompFile Entry in PCL.ModLocalComp.CompResourceListLoader.Output)
                    {
                        var SearchSource = new List<KeyValuePair<string, double>>();
                        SearchSource.Add(new KeyValuePair<string, double>(Entry.Name, 1d));
                        SearchSource.Add(new KeyValuePair<string, double>(Entry.FileName, 1d));
                        if (Entry.Version is not null)
                        {
                            SearchSource.Add(new KeyValuePair<string, double>(Entry.Version, 0.2d));
                        }
                        if (Entry.Description is not null && !string.IsNullOrEmpty(Entry.Description))
                        {
                            SearchSource.Add(new KeyValuePair<string, double>(Entry.Description, 0.4d));
                        }
                        if (Entry.Comp is not null)
                        {
                            if ((Entry.Comp.RawName ?? "") != (Entry.Name ?? ""))
                                SearchSource.Add(new KeyValuePair<string, double>(Entry.Comp.RawName, 1d));
                            if ((Entry.Comp.TranslatedName ?? "") != (Entry.Comp.RawName ?? ""))
                                SearchSource.Add(new KeyValuePair<string, double>(Entry.Comp.TranslatedName, 1d));
                            if ((Entry.Comp.Description ?? "") != (Entry.Description ?? ""))
                                SearchSource.Add(new KeyValuePair<string, double>(Entry.Comp.Description, 0.4d));
                            SearchSource.Add(new KeyValuePair<string, double>(string.Join("", Entry.Comp.Tags), 0.2d));
                        }
                        QueryList.Add(new PCL.ModBase.SearchEntry<PCL.ModLocalComp.LocalCompFile>() { Item = Entry, SearchSource = SearchSource });
                    }
                    // 进行搜索
                    SearchResult = PCL.ModBase.Search(QueryList, SearchBox.Text, MaxBlurCount: 6, MinBlurSimilarity: 0.35d).Select(r => r.Item).ToList();
                }
                RefreshUI();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "搜索过程中发生异常", PCL.ModBase.LogLevel.Debug);
            }
        }

        #endregion

    }
}