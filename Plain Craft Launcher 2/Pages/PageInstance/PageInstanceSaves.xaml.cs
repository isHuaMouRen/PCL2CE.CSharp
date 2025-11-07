using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageInstanceSaves : PCL.IRefreshable
    {

        private object QuickPlayFeature = false;
        private FileSystemWatcher fileSystemWatcher;
        private System.Windows.Threading.DispatcherTimer fileSystemRefreshTimer;
        private System.Windows.Threading.DispatcherTimer searchTimer;

        public PageInstanceSaves()
        {
            fileSystemRefreshTimer = new System.Windows.Threading.DispatcherTimer() { Interval = TimeSpan.FromMilliseconds(100d) };
            searchTimer = new System.Windows.Threading.DispatcherTimer() { Interval = TimeSpan.FromMilliseconds(100d) };
            this.Loaded += PageSetupLaunch_Loaded;
            this.Unloaded += Page_Unloaded;
            fileSystemRefreshTimer.Tick += FileSystemRefreshTimer_Tick;
            searchTimer.Tick += SearchTimer_Tick;
        }

        private void RefreshSelf()
        {
            Refresh();
            CheckQuickPlay();
        }

        void PCL.IRefreshable.Refresh() => RefreshSelf();
        public static void Refresh()
        {
            if (PCL.ModMain.FrmInstanceSaves is not null)
                PCL.ModMain.FrmInstanceSaves.Reload();
            PCL.ModMain.FrmInstanceLeft.ItemWorld.Checked = true;
            PCL.ModMain.Hint("正在刷新……", Log: false);
        }
        private bool IsLoad = false;
        private void PageSetupLaunch_Loaded(object sender, RoutedEventArgs e)
        {

            // 重复加载部分
            this.PanBack.ScrollToHome();
            WorldPath = PageInstanceLeft.Instance.PathIndie + @"saves\";
            if (!Directory.Exists(WorldPath))
                Directory.CreateDirectory(WorldPath);
            Reload();

            // 非重复加载部分
            if (IsLoad)
                return;
            IsLoad = true;
            CheckQuickPlay();

            // 初始化文件系统监视器和排序按钮
            SetupFileSystemWatcher();
            this.BtnSort.Click += this.BtnSortClick;
        }

        private string GetFolderNameFromPath(string fullPath)
        {
            return string.IsNullOrEmpty(fullPath) ? "" : fullPath.EndsWith(@"\") ? (new DirectoryInfo(fullPath).Parent?.Name) : new DirectoryInfo(fullPath).Name;
        }

        private string GetFileNameFromPath(string fullPath)
        {
            return System.IO.Path.GetFileName(fullPath);
        }

        private void SetupFileSystemWatcher()
        {
            if (fileSystemWatcher is not null)
            {
                fileSystemWatcher.Dispose();
            }

            // 确保目录存在
            if (!Directory.Exists(WorldPath))
                Directory.CreateDirectory(WorldPath);

            fileSystemWatcher = new FileSystemWatcher();
            fileSystemWatcher.Path = WorldPath;
            fileSystemWatcher.IncludeSubdirectories = false;
            fileSystemWatcher.NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.LastWrite;

            fileSystemWatcher.Created += OnFileSystemChanged;
            fileSystemWatcher.Deleted += OnFileSystemChanged;
            fileSystemWatcher.Renamed += OnFileSystemChanged;

            fileSystemWatcher.EnableRaisingEvents = true;
        }

        private void OnFileSystemChanged(object sender, FileSystemEventArgs e)
        {
            fileSystemRefreshTimer.Stop();
            fileSystemRefreshTimer.Start();
        }

        private void FileSystemRefreshTimer_Tick(object sender, EventArgs e)
        {
            fileSystemRefreshTimer.Stop();
            PCL.ModBase.RunInUi(() => Reload(), true);
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            if (fileSystemWatcher is not null)
            {
                fileSystemWatcher.Created -= OnFileSystemChanged;
                fileSystemWatcher.Deleted -= OnFileSystemChanged;
                fileSystemWatcher.Renamed -= OnFileSystemChanged;
                fileSystemWatcher.Dispose();
                fileSystemWatcher = null;
            }
            fileSystemRefreshTimer.Stop();
            searchTimer.Stop();
        }

        private List<string> saveFolders = new List<string>();
        private string WorldPath;

        /// <summary>
    /// 确保当前页面上的信息已正确显示。
    /// </summary>
        public void Reload()
        {
            PCL.ModAnimation.AniControlEnabled += 1;
            this.PanBack.ScrollToHome();
            LoadFileList();
            PCL.ModAnimation.AniControlEnabled -= 1;
        }

        private void RefreshUI()
        {
            try
            {
                if (IsSearching)
                {
                    int resultCount = _searchResult is null ? 0 : _searchResult.Count;
                    this.PanListBack.Title = $"搜索结果 ({resultCount})";
                }
                else
                {
                    this.PanListBack.Title = $"存档列表 ({saveFolders.Count})";
                }

                if (saveFolders.Count == 0)
                {
                    this.PanNoWorld.Visibility = Visibility.Visible;
                    this.PanContent.Visibility = Visibility.Collapsed;
                    this.PanNoWorld.UpdateLayout();
                }
                else
                {
                    this.PanNoWorld.Visibility = Visibility.Collapsed;
                    this.PanContent.Visibility = Visibility.Visible;
                    this.PanContent.UpdateLayout();

                    var showingSaves = (IsSearching ? _searchResult : saveFolders).ToList();

                    if (showingSaves.Any())
                    {
                        var sortMethod = GetSortMethod(_currentSortMethod);
                        showingSaves.Sort((a, b) => sortMethod(a, b));
                    }

                    PCL.ModAnimation.AniControlEnabled += 1;
                    this.PanList.Children.Clear();

                    foreach (var curFolder in showingSaves)
                    {
                        // 检查文件夹是否仍然存在
                        if (!Directory.Exists(curFolder))
                        {
                            continue;
                        }

                        string saveLogo = curFolder + @"\icon.png";
                        string tmpCurFolder = curFolder;
                        if (File.Exists(saveLogo))
                        {
                            string target = $@"{PageInstanceLeft.Instance.Path}PCL\ImgCache\{PCL.ModBase.GetStringMD5(saveLogo)}.png";
                            PCL.ModBase.CopyFile(saveLogo, target);
                            saveLogo = target;
                        }
                        else
                        {
                            saveLogo = PCL.ModBase.PathImage + "Icons/NoIcon.png";
                        }
                        var worldItem = new PCL.MyListItem()
                        {
                            Logo = saveLogo,
                            Title = GetFolderNameFromPath(curFolder),
                            Info = $"创建时间：{Directory.GetCreationTime(curFolder).ToString("yyyy\"/\"MM\"/\"dd")}，最后修改时间：{Directory.GetLastWriteTime(curFolder).ToString("yyyy\"/\"MM\"/\"dd")}",
                            Type = PCL.MyListItem.CheckType.Clickable
                        };
                        worldItem.Click += () => global::PCL.ModMain.FrmMain.PageChange(new global::PCL.FormMain.PageStackData() { Page = global::PCL.FormMain.PageType.VersionSaves, Additional = tmpCurFolder });

                        var BtnOpen = new PCL.MyIconButton()
                        {
                            Logo = PCL.ModBase.Logo.IconButtonOpen,
                            ToolTip = "打开"
                        };
                        BtnOpen.Click += () => global::PCL.ModBase.OpenExplorer(tmpCurFolder);
                        var BtnDelete = new PCL.MyIconButton()
                        {
                            Logo = PCL.ModBase.Logo.IconButtonDelete,
                            ToolTip = "删除"
                        };
                        BtnDelete.Click += () =>
                            {
                                worldItem.IsEnabled = false;
                                worldItem.Info = "删除中……";
                                global::PCL.ModBase.RunInNewThread(() => { try { global::Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(tmpCurFolder, global::Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, global::Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); global::PCL.ModMain.Hint("已将存档移至回收站！"); global::PCL.ModBase.RunInUiWait(() => RemoveItem(worldItem)); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "删除存档失败！", global::PCL.ModBase.LogLevel.Hint); global::PCL.ModBase.RunInUiWait(() => Reload()); } });
                            };
                        var BtnCopy = new PCL.MyIconButton()
                        {
                            Logo = PCL.ModBase.Logo.IconButtonCopy,
                            ToolTip = "复制"
                        };
                        BtnCopy.Click += () => { try { if (global::System.IO.Directory.Exists(tmpCurFolder)) { global::System.Windows.Clipboard.SetFileDropList(new global::System.Collections.Specialized.StringCollection() { tmpCurFolder }); global::PCL.ModMain.Hint("已复制存档文件夹到剪贴板！"); global::PCL.ModMain.Hint("注意！在粘贴之前进行删除操作会导致存档丢失！"); } else { global::PCL.ModMain.Hint("存档文件夹不存在！"); } } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "复制失败……", global::PCL.ModBase.LogLevel.Hint); } };
                        var BtnInfo = new PCL.MyIconButton()
                        {
                            Logo = PCL.ModBase.Logo.IconButtonInfo,
                            ToolTip = "详情"
                        };
                        BtnInfo.Click += () => global::PCL.ModMain.FrmMain.PageChange(new global::PCL.FormMain.PageStackData() { Page = global::PCL.FormMain.PageType.VersionSaves, Additional = tmpCurFolder });

                        var BtnLaunch = new PCL.MyIconButton()
                        {
                            Logo = PCL.ModBase.Logo.IconPlayGame,
                            ToolTip = "快捷启动"
                        };
                        BtnLaunch.Click += () =>
                            {
                                string WorldName = GetFileNameFromPath(tmpCurFolder);
                                var LaunchOptions = new global::PCL.ModLaunch.McLaunchOptions() { WorldName = WorldName };
                                global::PCL.ModLaunch.McLaunchStart(LaunchOptions);
                                global::PCL.ModMain.FrmMain.PageChange(new global::PCL.FormMain.PageStackData() { Page = global::PCL.FormMain.PageType.Launch });
                            };
                        if (Conversions.ToBoolean(QuickPlayFeature))
                        {
                            worldItem.Buttons = new[] { BtnOpen, BtnDelete, BtnCopy, BtnInfo, BtnLaunch };
                        }
                        else
                        {
                            worldItem.Buttons = new[] { BtnOpen, BtnDelete, BtnCopy, BtnInfo };
                        }

                        this.PanList.Children.Add(worldItem);
                    }
                    PCL.ModAnimation.AniControlEnabled -= 1;
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新存档UI失败", PCL.ModBase.LogLevel.Hint);
            }
        }

        private void CheckQuickPlay()
        {
            try
            {
                var cur = new PCL.ModLaunch.LaunchArgument(PageInstanceLeft.Instance);
                QuickPlayFeature = cur.HasArguments("--quickPlaySingleplayer");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "检查存档快捷启动失败", PCL.ModBase.LogLevel.Hint);
            }
        }

        private void LoadFileList()
        {
            try
            {
                PCL.ModBase.Log("[World] 刷新存档文件");
                saveFolders.Clear();
                if (Directory.Exists(WorldPath))
                {
                    saveFolders = Directory.EnumerateDirectories(WorldPath).ToList();
                }
                else
                {
                    saveFolders = new List<string>();
                }

                if (PCL.ModBase.ModeDebug)
                    PCL.ModBase.Log("[World] 共发现 " + saveFolders.Count + " 个存档文件夹", PCL.ModBase.LogLevel.Debug);
                this.PanList.Children.Clear();
                CheckQuickPlay();

                if (PCL.ModBase.ModeDebug)
                {
                    if (Conversions.ToBoolean(QuickPlayFeature))
                    {
                        PCL.ModBase.Log("[World] 该实例支持存档快捷启动", PCL.ModBase.LogLevel.Debug);
                    }
                    else
                    {
                        PCL.ModBase.Log("[World] 该实例不支持存档快捷启动", PCL.ModBase.LogLevel.Debug);
                    }
                }

                RefreshUI(); // 确保UI刷新
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "载入存档列表失败", PCL.ModBase.LogLevel.Hint);
            }
        }

        private void RemoveItem(PCL.MyListItem item)
        {
            if (this.PanList.Children.IndexOf(item) == -1)
                return;
            this.PanList.Children.Remove(item);
            RefreshUI();
        }
        private void BtnOpenFolder_Click(object sender, MouseButtonEventArgs e)
        {
            PCL.ModBase.OpenExplorer(WorldPath);
        }
        private void BtnPaste_Click(object sender, MouseButtonEventArgs e)
        {
            var files = Clipboard.GetFileDropList();
            var loaders = new List<PCL.ModLoader.LoaderBase>();
            loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("Copy saves", () =>
                {
                    int Copied = 0;
                    foreach (string i in files)
                    {
                        try
                        {
                            if (Directory.Exists(i))
                            {
                                if (Directory.Exists(WorldPath + GetFolderNameFromPath(i)))
                                {
                                    PCL.ModMain.Hint("发现同名文件夹，无法粘贴：" + GetFolderNameFromPath(i));
                                }
                                else
                                {
                                    PCL.ModBase.CopyDirectory(i, WorldPath + GetFolderNameFromPath(i));
                                    Copied += 1;
                                }
                            }
                            else
                            {
                                PCL.ModMain.Hint("源文件夹不存在或源目标不是文件夹");
                            }
                        }
                        catch (Exception ex)
                        {
                            PCL.ModBase.Log(ex, "粘贴存档文件夹失败", PCL.ModBase.LogLevel.Hint);
                            continue;
                        }
                    }
                    if (Copied > 0)
                        PCL.ModMain.Hint("已粘贴 " + Copied + " 个文件夹", PCL.ModMain.HintType.Finish);
                    PCL.ModBase.RunInUi(() => Reload());
                }));
            var loader = new PCL.ModLoader.LoaderCombo<int>($"{PageInstanceLeft.Instance.Name} - 复制存档", (IEnumerable<PCL.ModLoader.LoaderBase>)loaders) { OnStateChanged = ModDownloadLib.LoaderStateChangedHintOnly };
            loader.Start(1);
            PCL.ModLoader.LoaderTaskbarAdd(loader);
            PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
            PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
        }

        #region 搜索和排序

        private SortMethod _currentSortMethod = SortMethod.FileName;
        private List<string> _searchResult;

        public bool IsSearching
        {
            get
            {
                return !string.IsNullOrWhiteSpace(this.SearchBox.Text);
            }
        }

        private enum SortMethod
        {
            FileName,
            CreateTime,
            ModifyTime
        }

        private string GetSortName(SortMethod @method)
        {
            switch (@method)
            {
                case SortMethod.FileName:
                    {
                        return "文件名";
                    }
                case SortMethod.CreateTime:
                    {
                        return "创建时间";
                    }
                case SortMethod.ModifyTime:
                    {
                        return "修改时间";
                    }

                default:
                    {
                        return "文件名";
                    }
            }
        }

        private void SetSortMethod(SortMethod target)
        {
            _currentSortMethod = target;
            this.BtnSort.Text = $"排序：{GetSortName(target)}";
            RefreshUI();
        }

        private void BtnSortClick(object sender, EventArgs e)
        {
            var body = new ContextMenu();
            foreach (SortMethod i in Enum.GetValues(typeof(SortMethod)))
            {
                var item = new PCL.MyMenuItem();
                item.Header = GetSortName(i);
                item.Click += () => SetSortMethod(i);
                body.Items.Add(item);
            }
            body.PlacementTarget = (UIElement)sender;
            body.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            body.IsOpen = true;
        }

        private void SearchRun()
        {
            searchTimer.Stop();
            searchTimer.Start();
        }

        private void SearchTimer_Tick(object sender, EventArgs e)
        {
            searchTimer.Stop();
            PerformSearch();
        }

        private void PerformSearch()
        {
            try
            {
                if (IsSearching)
                {
                    var queryList = new List<PCL.ModBase.SearchEntry<string>>();
                    foreach (var saveFolder in saveFolders)
                    {
                        string folderName = GetFolderNameFromPath(saveFolder);
                        var searchSource = new List<KeyValuePair<string, double>>();
                        searchSource.Add(new KeyValuePair<string, double>(folderName, 1d));
                        queryList.Add(new PCL.ModBase.SearchEntry<string>() { Item = saveFolder, SearchSource = searchSource });
                    }
                    _searchResult = PCL.ModBase.Search(queryList, SearchBox.Text, MaxBlurCount: 6, MinBlurSimilarity: 0.35d).Select(r => r.Item).ToList();
                }
                else
                {
                    _searchResult = null;
                }
                RefreshUI();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "搜索过程中发生异常", PCL.ModBase.LogLevel.Debug);
            }
        }

        private Func<string, string, int> GetSortMethod(SortMethod @method)
        {
            switch (@method)
            {
                case SortMethod.FileName:
                    {
                        return new Func<string, string, int>((a, b) => string.Compare(GetFolderNameFromPath(a), GetFolderNameFromPath(b), StringComparison.OrdinalIgnoreCase));
                    }
                case SortMethod.CreateTime:
                    {
                        return new Func<string, string, int>((a, b) => Directory.GetCreationTime(b).CompareTo(Directory.GetCreationTime(a)));
                    }
                case SortMethod.ModifyTime:
                    {
                        return new Func<string, string, int>((a, b) => Directory.GetLastWriteTime(b).CompareTo(Directory.GetLastWriteTime(a)));
                    }

                default:
                    {
                        return new Func<string, string, int>((a, b) => string.Compare(GetFolderNameFromPath(a), GetFolderNameFromPath(b), StringComparison.OrdinalIgnoreCase));
                    }
            }
        }

        #endregion
    }
}