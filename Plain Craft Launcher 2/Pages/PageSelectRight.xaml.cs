using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageSelectRight
    {

        private DateTime LastInputTime = DateTime.MinValue;
        private DispatcherTimer ReloadTimer;
        private const int NormalDelay = 75;  // 正常输入延迟0.075秒
        private const int QuickDelay = 50;   // 清空搜索框延迟0.05秒
        private bool IsRefreshing = false;

        public PageSelectRight()
        {
            this.Loaded += PageSelectRight_Loaded;
            this.Unloaded += PageSelectRight_Unloaded;
            this.Initialized += (_, __) => LoaderInit();
        }

        // 窗口基础
        private void PageSelectRight_Loaded(object sender, RoutedEventArgs e)
        {
            PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.RunOnUpdated, MaxDepth: 1, ExtraPath: @"versions\");
            this.PanBack.ScrollToHome();
            this.PanVerSearchBox.TextChanged += (_, __) => this.PanVerSearchBox_TextChanged();

            ReloadTimer = new DispatcherTimer() { Interval = TimeSpan.FromMilliseconds(NormalDelay) };
            ReloadTimer.Tick += ReloadTimer_Tick;
        }

        private void PanVerSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // 记录最后一次输入时间
            LastInputTime = DateTime.Now;

            IsRefreshing = false;

            // 动态调整延迟时间
            if (string.IsNullOrWhiteSpace(this.PanVerSearchBox.Text))
            {
                if (ReloadTimer.Interval.TotalMilliseconds != QuickDelay)
                {
                    ReloadTimer.Interval = TimeSpan.FromMilliseconds(QuickDelay);
                }
            }
            else if (ReloadTimer.Interval.TotalMilliseconds != NormalDelay)
            {
                ReloadTimer.Interval = TimeSpan.FromMilliseconds(NormalDelay);
            }


            if (!ReloadTimer.IsEnabled)
            {
                ReloadTimer.Start();
            }
        }

        private void ReloadTimer_Tick(object sender, EventArgs e)
        {
            // 检查是否超过当前设定的延迟时间没有新输入
            double elapsed = (DateTime.Now - LastInputTime).TotalMilliseconds;
            double currentDelay = ReloadTimer.Interval.TotalMilliseconds;

            if (elapsed >= currentDelay && PCL.ModMinecraft.McInstanceListLoader.State == PCL.ModBase.LoadState.Finished && !IsRefreshing)
            {
                IsRefreshing = true;

                // 确保在UI线程执行刷新
                this.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        this.McInstanceListUI(PCL.ModMinecraft.McInstanceListLoader);
                        IsRefreshing = false;
                    }));
                ReloadTimer.Stop();
            }
        }

        private void PageSelectRight_Unloaded(object sender, RoutedEventArgs e)
        {
            // 清理计时器
            if (ReloadTimer is not null)
            {
                ReloadTimer.Stop();
                ReloadTimer.Tick -= ReloadTimer_Tick;
                ReloadTimer = null;
            }
        }

        private void LoaderInit()
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanAllBack, (FrameworkElement)null, PCL.ModMinecraft.McInstanceListLoader, (_) => this.McInstanceListUI(), AutoRun: false);
        }

        private void Load_Click(object sender, MouseButtonEventArgs e)
        {
            if (PCL.ModMinecraft.McInstanceListLoader.State == PCL.ModBase.LoadState.Failed)
            {
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
            }
        }

        // 窗口属性
        /// <summary>
    /// 是否显示隐藏的 Minecraft 实例。
    /// </summary>
        public bool ShowHidden = false;

        #region 结果 UI 化

        private void McInstanceListUI(PCL.ModLoader.LoaderTask<string, int> Loader)
        {
            try
            {
                string Path = Loader.Input;
                // 加载 UI
                this.PanMain.Children.Clear();

                bool hasVisibleFolders = false;
                string searchText = this.PanVerSearchBox.Text.Trim().ToLower(); // 获取搜索框文本
                bool hasAnyResults = false;
                bool originalHasInstances = PCL.ModMinecraft.McInstanceList.ToArray().Any(c => c.Value.Count > 0);

                // 搜索无结果时显示 PanEmptySearch
                this.PanEmptySearch.Visibility = Visibility.Collapsed; // 默认隐藏

                foreach (KeyValuePair<PCL.ModMinecraft.McInstanceCardType, List<PCL.ModMinecraft.McInstance>> Card in PCL.ModMinecraft.McInstanceList.ToArray())
                {
                    if (Card.Key == PCL.ModMinecraft.McInstanceCardType.Hidden ^ ShowHidden)
                        continue;
                    var filteredInstances = Card.Value.Where(v =>
                        {
                            if (string.IsNullOrEmpty(searchText))
                                return true;
                            return v.Name.ToLower().Contains(searchText) || v.Info is not null && v.Info.ToLower().Contains(searchText) || v.GetDefaultDescription().Replace(",", "").ToLower().Trim().Contains(searchText);
                        }).ToList();
                    if (filteredInstances.Count == 0)
                        continue;

                    hasVisibleFolders = true;
                    hasAnyResults = true;
                    if (filteredInstances.Count == 0)
                        continue;
                    hasVisibleFolders = true;
                    #region 确认卡片名称
                    string CardName = "";
                    switch (Card.Key)
                    {
                        case PCL.ModMinecraft.McInstanceCardType.OriginalLike:
                            {
                                CardName = "常规实例";
                                break;
                            }
                        case PCL.ModMinecraft.McInstanceCardType.API:
                            {
                                bool IsForgeExists = false;
                                bool IsNeoForgeExists = false;
                                bool IsFabricExists = false;
                                bool IsQuiltExists = false;
                                bool IsLiteExists = false;
                                bool IsCleanroomExists = false;
                                bool IsLabyModExists = false;
                                foreach (PCL.ModMinecraft.McInstance instance in Card.Value)
                                {
                                    if (instance.Version.HasFabric)
                                        IsFabricExists = true;
                                    if (instance.Version.HasQuilt)
                                        IsQuiltExists = true;
                                    if (instance.Version.HasLiteLoader)
                                        IsLiteExists = true;
                                    if (instance.Version.HasForge)
                                        IsForgeExists = true;
                                    if (instance.Version.HasNeoForge)
                                        IsNeoForgeExists = true;
                                    if (instance.Version.HasCleanroom)
                                        IsCleanroomExists = true;
                                    if (instance.Version.HasLabyMod)
                                        IsLabyModExists = true;
                                }
                                if ((IsLiteExists ? 1 : 0) + (IsForgeExists ? 1 : 0) + (IsFabricExists ? 1 : 0) + (IsNeoForgeExists ? 1 : 0) + (IsQuiltExists ? 1 : 0) + (IsCleanroomExists ? 1 : 0) + (IsLabyModExists ? 1 : 0) > 1)
                                {
                                    CardName = "可安装 Mod";
                                }
                                else if (IsForgeExists)
                                {
                                    CardName = "Forge 实例";
                                }
                                else if (IsNeoForgeExists)
                                {
                                    CardName = "NeoForge 实例";
                                }
                                else if (IsCleanroomExists)
                                {
                                    CardName = "Cleanroom 实例";
                                }
                                else if (IsLabyModExists)
                                {
                                    CardName = "LabyMod 实例";
                                }
                                else if (IsLiteExists)
                                {
                                    CardName = "LiteLoader 实例";
                                }
                                else if (IsQuiltExists)
                                {
                                    CardName = "Quilt 实例";
                                }
                                else
                                {
                                    CardName = "Fabric 实例";
                                }

                                break;
                            }
                        case PCL.ModMinecraft.McInstanceCardType.Error:
                            {
                                CardName = "错误的实例";
                                break;
                            }
                        case PCL.ModMinecraft.McInstanceCardType.Hidden:
                            {
                                CardName = "隐藏的实例";
                                break;
                            }
                        case PCL.ModMinecraft.McInstanceCardType.Rubbish:
                            {
                                CardName = "不常用实例";
                                break;
                            }
                        case PCL.ModMinecraft.McInstanceCardType.Star:
                            {
                                CardName = "收藏夹";
                                break;
                            }
                        case PCL.ModMinecraft.McInstanceCardType.Fool:
                            {
                                CardName = "愚人节版本";
                                break;
                            }

                        default:
                            {
                                throw new ArgumentException("未知的卡片种类（" + ((int)Card.Key).ToString() + "）");
                            }
                    }
                    #endregion
                    // 建立控件
                    string CardTitle = CardName + (CardName == "收藏夹" ? "" : " (" + filteredInstances.Count + ")");
                    var NewCard = new PCL.MyCard() { Title = CardTitle, Margin = new Thickness(0d, 0d, 0d, 15d) };
                    var NewStack = new StackPanel() { Margin = new Thickness(20d, (double)PCL.MyCard.SwapedHeight, 18d, 0d), VerticalAlignment = VerticalAlignment.Top, RenderTransform = new TranslateTransform(0d, 0d), Tag = filteredInstances };
                    NewCard.Children.Add(NewStack);
                    NewCard.SwapControl = NewStack;
                    this.PanMain.Children.Add(NewCard);
                    // 确定卡片是否展开
                    void PutMethod(StackPanel Stack) { foreach (var item in (IEnumerable)Stack.Tag) Stack.Children.Add(McVersionListItem((PCL.ModMinecraft.McInstance)item)); };
                    if (Card.Key == PCL.ModMinecraft.McInstanceCardType.Rubbish || Card.Key == PCL.ModMinecraft.McInstanceCardType.Error || Card.Key == PCL.ModMinecraft.McInstanceCardType.Fool)
                    {
                        NewCard.IsSwapped = true;
                        NewCard.InstallMethod = PutMethod;
                    }
                    else
                    {
                        PCL.MyCard.StackInstall(ref NewStack, PutMethod);
                    }
                }

                // 若只有一个卡片，则强制展开
                if (this.PanMain.Children.Count == 1 && ((PCL.MyCard)this.PanMain.Children[0]).IsSwapped)
                {
                    ((PCL.MyCard)this.PanMain.Children[0]).IsSwapped = false;
                }

                this.PanVerSearchBox.Visibility = hasVisibleFolders ? Visibility.Visible : Visibility.Collapsed;

                // 判断应该显示哪一个页面
                if (!hasAnyResults)
                {
                    if (!originalHasInstances)
                    {
                        // 完全没有实例的情况
                        this.PanEmpty.Visibility = Visibility.Visible;
                        this.PanBack.Visibility = Visibility.Collapsed;
                        if (ShowHidden)
                        {
                            this.LabEmptyTitle.Text = "无隐藏实例";
                            this.LabEmptyContent.Text = "没有实例被隐藏，你可以在实例设置的实例分类选项中隐藏实例。" + Constants.vbCrLf + "再次按下 F11 即可退出隐藏实例查看模式。";
                            this.BtnEmptyDownload.Visibility = Visibility.Collapsed;
                        }
                        else
                        {
                            this.LabEmptyTitle.Text = "无可用实例";
                            this.LabEmptyContent.Text = "未找到任何游戏实例，请先下载一个游戏实例。" + Constants.vbCrLf + "若有已存在的实例，请在左边的列表中选择添加文件夹，选择 .minecraft 文件夹将其导入。";
                            this.BtnEmptyDownload.Visibility = Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenPageDownload") && !PageSetupUI.HiddenForceShow) ? Visibility.Collapsed : Visibility.Visible;
                        }
                    }
                    // 有实例但搜索无结果的情况
                    else if (ShowHidden && PCL.ModMinecraft.McInstanceList.ToArray().Any(c => c.Key == PCL.ModMinecraft.McInstanceCardType.Hidden && c.Value.Count > 0))
                    {
                        // 有隐藏实例但搜索无结果 - 显示搜索无结果提示
                        this.PanVerSearchBox.Visibility = Visibility.Visible;
                        this.PanEmpty.Visibility = Visibility.Collapsed;
                        this.PanBack.Visibility = Visibility.Visible;
                        this.PanEmptySearch.Visibility = Visibility.Visible;
                        this.LabEmptySearchTitle.Text = "无匹配的隐藏实例";
                        this.LabEmptySearchContent.Text = string.IsNullOrWhiteSpace(searchText) ? "请输入搜索内容" : $"没有找到与 '{searchText}' 匹配的隐藏实例";
                    }
                    else if (ShowHidden)
                    {
                        // 无隐藏实例 - 显示"无隐藏实例"提示
                        this.PanEmpty.Visibility = Visibility.Visible;
                        this.PanBack.Visibility = Visibility.Collapsed;
                        this.LabEmptyTitle.Text = "无隐藏实例";
                        this.LabEmptyContent.Text = "没有实例被隐藏，你可以在实例设置的实例分类选项中隐藏实例。" + Constants.vbCrLf + "再次按下 F11 即可退出隐藏实例查看模式。";
                        this.BtnEmptyDownload.Visibility = Visibility.Collapsed;
                        this.PanVerSearchBox.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        // 普通模式下的搜索无结果
                        this.PanVerSearchBox.Visibility = Visibility.Visible;
                        this.PanEmpty.Visibility = Visibility.Collapsed;
                        this.PanBack.Visibility = Visibility.Visible;
                        this.PanEmptySearch.Visibility = Visibility.Visible;
                        this.LabEmptySearchTitle.Text = "无匹配的游戏实例";
                        this.LabEmptySearchContent.Text = string.IsNullOrWhiteSpace(searchText) ? "请输入搜索内容" : $"没有找到与 '{searchText}' 匹配的实例";
                    }
                }
                else
                {
                    this.PanBack.Visibility = Visibility.Visible;
                    this.PanEmpty.Visibility = Visibility.Collapsed;
                    this.PanEmptySearch.Visibility = Visibility.Collapsed;
                } // 有结果时隐藏
            }



            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "将实例列表转换显示时失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        public static PCL.MyListItem McVersionListItem(PCL.ModMinecraft.McInstance instance)
        {
            var NewItem = new PCL.MyListItem() { Title = instance.Name, Info = instance.Info, Height = 42d, Tag = instance, SnapsToDevicePixels = true, Type = PCL.MyListItem.CheckType.Clickable };
            var instanceInfo = instance.Version;
            var tags = new List<string>();
            tags.Add(instanceInfo.McName);
            if (instanceInfo.HasForge)
            {
                tags.Add("Forge " + instanceInfo.ForgeVersion);
            }
            else if (instanceInfo.HasNeoForge)
            {
                tags.Add("NeoForge " + instanceInfo.NeoForgeVersion);
            }
            else if (instanceInfo.HasCleanroom)
            {
                tags.Add("Cleanroom " + instanceInfo.CleanroomVersion);
            }
            else if (instanceInfo.HasLabyMod)
            {
                tags.Add("LabyMod " + instanceInfo.LabyModVersion);
            }
            else if (instanceInfo.HasQuilt)
            {
                tags.Add("Quilt " + instanceInfo.QuiltVersion);
            }
            else if (instanceInfo.HasFabric)
            {
                tags.Add("Fabric " + instanceInfo.FabricVersion);
            }
            if (instanceInfo.HasLiteLoader)
                tags.Add("LiteLoader");
            if (instanceInfo.HasOptiFine)
                tags.Add("OptiFine " + instanceInfo.OptiFineVersion);
            NewItem.Tags = tags;
            try
            {
                if (instance.Logo.EndsWith(@"PCL\Logo.png"))
                {
                    NewItem.Logo = instance.Path + @"PCL\Logo.png"; // 修复老版本中，存储的自定义 Logo 使用完整路径，导致移动后无法加载的 Bug
                }
                else
                {
                    NewItem.Logo = instance.Logo;
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "加载实例图标失败", PCL.ModBase.LogLevel.Hint);
                NewItem.Logo = "pack://application:,,,/images/Blocks/RedstoneBlock.png";
            }
            NewItem.ContentHandler = PageSelectRight.McVersionListContent;
            return NewItem;
        }
        private static void McVersionListContent(PCL.MyListItem sender, EventArgs e)
        {
            PCL.ModMinecraft.McInstance Version = (PCL.ModMinecraft.McInstance)sender.Tag;
            // 注册点击事件
            sender.Click += (_, __) => global::PCL.PageSelectRight.Item_Click();
            // 图标按钮
            var BtnStar = new PCL.MyIconButton();
            if (Version.IsStar)
            {
                BtnStar.ToolTip = "取消收藏";
                ToolTipService.SetPlacement(BtnStar, System.Windows.Controls.Primitives.PlacementMode.Center);
                ToolTipService.SetVerticalOffset(BtnStar, 30d);
                ToolTipService.SetHorizontalOffset(BtnStar, 2d);
                BtnStar.LogoScale = 1.1d;
                BtnStar.Logo = PCL.ModBase.Logo.IconButtonLikeFill;
            }
            else
            {
                BtnStar.ToolTip = "收藏";
                ToolTipService.SetPlacement(BtnStar, System.Windows.Controls.Primitives.PlacementMode.Center);
                ToolTipService.SetVerticalOffset(BtnStar, 30d);
                ToolTipService.SetHorizontalOffset(BtnStar, 2d);
                BtnStar.LogoScale = 1.1d;
                BtnStar.Logo = PCL.ModBase.Logo.IconButtonLikeLine;
            }
            BtnStar.Click += () =>
                {
                    Config.Instance.Starred(Version.Path) = !Version.IsStar;
                    global::PCL.ModMinecraft.McInstanceListForceRefresh = true;
                    global::PCL.ModLoader.LoaderFolderRun(global::PCL.ModMinecraft.McInstanceListLoader, global::PCL.ModMinecraft.PathMcFolder, global::PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
                };
            var BtnDel = new PCL.MyIconButton() { LogoScale = 1.1d, Logo = PCL.ModBase.Logo.IconButtonDelete };
            BtnDel.ToolTip = "删除";
            ToolTipService.SetPlacement(BtnDel, System.Windows.Controls.Primitives.PlacementMode.Center);
            ToolTipService.SetVerticalOffset(BtnDel, 30d);
            ToolTipService.SetHorizontalOffset(BtnDel, 2d);
            BtnDel.Click += () => global::PCL.PageSelectRight.DeleteVersion(sender, Version);
            if (Version.State != PCL.ModMinecraft.McInstanceState.Error)
            {
                var BtnCont = new PCL.MyIconButton() { LogoScale = 1.1d, Logo = PCL.ModBase.Logo.IconButtonSetup };
                BtnCont.ToolTip = "设置";
                ToolTipService.SetPlacement(BtnCont, System.Windows.Controls.Primitives.PlacementMode.Center);
                ToolTipService.SetVerticalOffset(BtnCont, 30d);
                ToolTipService.SetHorizontalOffset(BtnCont, 2d);
                BtnCont.Click += () =>
        {
            global::PCL.PageInstanceLeft.Instance = Version;
            global::PCL.ModMain.FrmMain.PageChange((global::PCL.FormMain.PageStackData)global::PCL.FormMain.PageType.InstanceSetup, (global::PCL.FormMain.PageSubType)0);
        };
                sender.MouseRightButtonUp += () =>
        {
            global::PCL.PageInstanceLeft.Instance = Version;
            global::PCL.ModMain.FrmMain.PageChange((global::PCL.FormMain.PageStackData)global::PCL.FormMain.PageType.InstanceSetup, (global::PCL.FormMain.PageSubType)0);
        };
                sender.Buttons = new[] { BtnStar, BtnDel, BtnCont };
            }
            else
            {
                var BtnCont = new PCL.MyIconButton() { LogoScale = 1.15d, Logo = PCL.ModBase.Logo.IconButtonOpen };
                BtnCont.ToolTip = "打开文件夹";
                ToolTipService.SetPlacement(BtnCont, System.Windows.Controls.Primitives.PlacementMode.Center);
                ToolTipService.SetVerticalOffset(BtnCont, 30d);
                ToolTipService.SetHorizontalOffset(BtnCont, 2d);
                BtnCont.Click += () => global::PCL.PageInstanceOverall.OpenVersionFolder(Version);
                sender.MouseRightButtonUp += () => global::PCL.PageInstanceOverall.OpenVersionFolder(Version);
                sender.Buttons = new[] { BtnStar, BtnDel, BtnCont };
            }
        }

        #endregion

        #region 页面事件

        // 点击选项
        public static void Item_Click(PCL.MyListItem sender, EventArgs e)
        {
            PCL.ModMinecraft.McInstance instance = (PCL.ModMinecraft.McInstance)sender.Tag;
            if (new PCL.ModMinecraft.McInstance(instance.Path).Check())
            {
                // 正常实例
                PCL.ModMinecraft.McInstanceCurrent = instance;
                PCL.ModBase.Setup.Set("LaunchInstanceSelect", PCL.ModMinecraft.McInstanceCurrent.Name);
                PCL.ModMain.FrmMain.PageBack();
            }
            else
            {
                // 错误实例
                PageInstanceOverall.OpenVersionFolder(instance);
            }
        }

        private void BtnDownload_Click(object sender, EventArgs e)
        {
            PCL.ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadInstall);
        }

        // 修改此代码时，同时修改 PageInstanceOverall 中的代码
        public static void DeleteVersion(PCL.MyListItem Item, PCL.ModMinecraft.McInstance Version)
        {
            try
            {
                bool IsShiftPressed = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
                bool IsHintIndie = Version.State != PCL.ModMinecraft.McInstanceState.Error && (Version.PathIndie ?? "") != (PCL.ModMinecraft.PathMcFolder ?? "");
                switch (PCL.ModMain.MyMsgBox($"你确定要{(IsShiftPressed ? "永久" : "")}删除实例 {Version.Name} 吗？" + (IsHintIndie ? Constants.vbCrLf + "由于该实例开启了版本隔离，删除时该实例对应的存档、资源包、Mod 等文件也将被一并删除！" : ""), "实例删除确认", Button2: "取消", IsWarn: true))
                {
                    case 1:
                        {
                            PCL.ModBase.IniClearCache(Version.PathIndie + "options.txt");
                            if (IsShiftPressed)
                            {
                                PCL.ModBase.DeleteDirectory(Version.Path);
                                PCL.ModMain.Hint("实例 " + Version.Name + " 已永久删除！", PCL.ModMain.HintType.Finish);
                            }
                            else
                            {
                                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(Version.Path, Microsoft.VisualBasic.FileIO.UIOption.AllDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                                PCL.ModMain.Hint("实例 " + Version.Name + " 已删除到回收站！", PCL.ModMain.HintType.Finish);
                            }

                            break;
                        }
                    case 2:
                        {
                            return;
                        }
                }
                // 从 UI 中移除
                if (Version.DisplayType == PCL.ModMinecraft.McInstanceCardType.Hidden || !Version.IsStar)
                {
                    // 仅出现在当前卡片
                    StackPanel Parent = (StackPanel)Item.Parent;
                    if (Parent.Children.Count > 2) // 当前的项目与一个占位符
                    {
                        // 删除后还有剩
                        PCL.MyCard Card = (PCL.MyCard)Parent.Parent;
                        Card.Title = Card.Title.Replace((Parent.Children.Count - 1).ToString(), (Parent.Children.Count - 2).ToString()); // 有一个占位符
                        Parent.Children.Remove(Item);
                        if (PCL.ModMinecraft.McInstanceCurrent is not null && (Version.Path ?? "") == (PCL.ModMinecraft.McInstanceCurrent.Path ?? ""))
                        {
                            // 删除当前实例就更改选择
                            PCL.ModMinecraft.McInstanceCurrent = (PCL.ModMinecraft.McInstance)((PCL.MyListItem)Parent.Children[0]).Tag;
                        }
                        PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.UpdateOnly, MaxDepth: 1, ExtraPath: @"versions\");
                    }
                    else
                    {
                        // 删除后没剩了
                        PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
                    }
                }
                else
                {
                    // 同时出现在当前卡片与收藏夹
                    PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
                }
            }
            catch (OperationCanceledException ex)
            {
                PCL.ModBase.Log(ex, "删除实例 " + Version.Name + " 被主动取消");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "删除实例 " + Version.Name + " 失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        public void BtnEmptyDownload_Loaded()
        {
            var NewVisibility = Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenPageDownload") && !PageSetupUI.HiddenForceShow || ShowHidden) ? Visibility.Collapsed : Visibility.Visible;
            if (this.BtnEmptyDownload.Visibility != NewVisibility)
            {
                this.BtnEmptyDownload.Visibility = NewVisibility;
                this.PanLoad.TriggerForceResize();
            }
        }

        #endregion

    }
}