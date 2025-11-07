using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageOtherHelp : PCL.IRefreshable
    {
        public PageOtherHelp()
        {
            this.Loaded += PageOther_Loaded;
            this.Initialized += PageOther_Inited;
        }

        #region 初始化

        // 滚动条
        private void PageOther_Loaded(object sender, RoutedEventArgs e)
        {
            this.PanBack.ScrollToHome();
        }
        // 初始化加载器信息
        private void PageOther_Inited(object sender, EventArgs e)
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanBack, (FrameworkElement)null, PCL.ModMain.HelpLoader, (_) => this.HelpListLoad());
        }

        #endregion

        /// <summary>
    /// 将帮助列表对象实例化为主页 UI。
    /// </summary>
        private void HelpListLoad(PCL.ModLoader.LoaderTask<int, List<PCL.ModMain.HelpEntry>> Loader)
        {
            try
            {

                // 初始化
                this.PanList.Children.Clear();
                this.PanBack.ScrollToHome();
                var HelpItems = Loader.Output;
                // 获取全部分类
                var Types = new List<string>();
                foreach (PCL.ModMain.HelpEntry Item in HelpItems)
                {
                    foreach (var Type in Item.Types)
                    {
                        if (!Types.Contains(Type))
                            Types.Add(Type);
                    }
                }
                // 将指南页面置顶
                if (Types.Contains("指南"))
                {
                    Types.Remove("指南");
                    Types.Insert(0, "指南");
                }
                // 转化为 UI
                foreach (string Type in Types)
                {
                    // 确认所属该分类的项目
                    var TypeItems = new List<PCL.ModMain.HelpEntry>();
                    foreach (var Item in HelpItems)
                    {
                        if (Item.Types.Contains(Type))
                            TypeItems.Add(Item);
                    }
                    // 增加卡片
                    var NewCard = new PCL.MyCard() { Title = Type, Margin = new Thickness(0d, 0d, 0d, 15d) };
                    var NewStack = new StackPanel() { Margin = new Thickness(20d, (double)PCL.MyCard.SwapedHeight, 18d, 0d), VerticalAlignment = VerticalAlignment.Top, RenderTransform = new TranslateTransform(0d, 0d), Tag = TypeItems };
                    NewCard.Children.Add(NewStack);
                    NewCard.SwapControl = NewStack;
                    void PutMethod(StackPanel Stack) { foreach (var item in (IEnumerable)Stack.Tag) Stack.Children.Add(((PCL.ModMain.HelpEntry)item).ToListItem()); };
                    NewCard.InstallMethod = PutMethod;
                    if (Type == "指南")
                    {
                        PCL.MyCard.StackInstall(ref NewStack, PutMethod);
                    }
                    else
                    {
                        NewCard.IsSwapped = true;
                    }
                    this.PanList.Children.Add(NewCard);
                }
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "加载帮助列表 UI 失败", PCL.ModBase.LogLevel.Feedback);
            }
        }

        /// <summary>
    /// 帮助项目的点击事件。
    /// </summary>
        public static void OnItemClick(PCL.ModMain.HelpEntry Entry)
        {
            try
            {
                if (Entry.IsEvent)
                {
                    PCL.ModEvent.TryStartEvent(Entry.EventType, Entry.EventData);
                }
                else
                {
                    EnterHelpPage(Entry);
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "处理帮助项目点击时发生意外错误", PCL.ModBase.LogLevel.Feedback);
            }
        }
        public static void EnterHelpPage(string Location)
        {
            PCL.ModBase.RunInThread(() =>
        {
            if (!(PCL.ModMain.HelpLoader.State == PCL.ModBase.LoadState.Finished))
                PCL.ModMain.HelpLoader.WaitForExit(PCL.ModBase.GetUuid());
            var Entry = new PCL.ModMain.HelpEntry(Location);
            PCL.ModBase.RunInUi(() =>
        {
                var FrmHelpDetail = new PageOtherHelpDetail();
                if (FrmHelpDetail.Init(Entry))
                {
                    PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.HelpDetail, Additional = new[] { Entry, FrmHelpDetail } });
                }
                else
                {
                    PCL.ModBase.Log("[Help] 已取消进入帮助项目，这一般是由于 xaml 初始化失败，且用户在弹窗中手动放弃", PCL.ModBase.LogLevel.Debug);
                }
            });
        });
        }
        public static void EnterHelpPage(PCL.ModMain.HelpEntry Entry)
        {
            PCL.ModBase.RunInThread(() =>
        {
            if (!(PCL.ModMain.HelpLoader.State == PCL.ModBase.LoadState.Finished))
                PCL.ModMain.HelpLoader.WaitForExit(PCL.ModBase.GetUuid());
            PCL.ModBase.RunInUi(() =>
        {
                var FrmHelpDetail = new PageOtherHelpDetail();
                if (FrmHelpDetail.Init(Entry))
                {
                    PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.HelpDetail, Additional = new[] { Entry, FrmHelpDetail } });
                }
                else
                {
                    PCL.ModBase.Log("[Help] 已取消进入帮助项目，这一般是由于 xaml 初始化失败，且用户在弹窗中手动放弃", PCL.ModBase.LogLevel.Debug);
                }
            });
        });
        }
        public static PageOtherHelpDetail GetHelpPage(string Location)
        {
            if (!(PCL.ModMain.HelpLoader.State == PCL.ModBase.LoadState.Finished))
                PCL.ModMain.HelpLoader.WaitForExit(PCL.ModBase.GetUuid());
            var FrmHelpDetail = new PageOtherHelpDetail();
            if (FrmHelpDetail.Init(new PCL.ModMain.HelpEntry(Location)))
            {
                return FrmHelpDetail;
            }
            else
            {
                throw new Exception("已取消进入帮助项目，这一般是由于 xaml 初始化失败，且用户在弹窗中手动放弃");
            }
        }

        /// <summary>
    /// 搜索帮助。
    /// </summary>
        public void SearchRun()
        {
            if (string.IsNullOrWhiteSpace(this.SearchBox.Text))
            {
                // 隐藏
                PCL.ModAnimation.AniStart(new[] {
                 PCL.ModAnimation.AaOpacity(this.PanSearch, -this.PanSearch.Opacity, 100),
                                  PCL.ModAnimation.AaCode(() =>
                    {
                     this.PanSearch.Height = 0d;
                     this.PanSearch.Visibility = Visibility.Collapsed;
                     this.PanList.Visibility = Visibility.Visible;
                 }, After: true),
                 PCL.ModAnimation.AaOpacity(this.PanList, 1d - this.PanList.Opacity, 150, 30)
            }, "FrmOtherHelp Search Switch");
            }
            else
            {
                // 构造请求
                var QueryList = new List<PCL.ModBase.SearchEntry<PCL.ModMain.HelpEntry>>();
                foreach (PCL.ModMain.HelpEntry Entry in PCL.ModMain.HelpLoader.Output)
                {
                    if (!Entry.ShowInSearch || PCL.ModBase.Val(PCL.ModBase.VersionBranchCode) == 50d && !Entry.ShowInPublic)
                        continue;
                    if (!Entry.ShowInSearch || PCL.ModBase.Val(PCL.ModBase.VersionBranchCode) != 50d && !Entry.ShowInSnapshot)
                        continue;
                    QueryList.Add(new PCL.ModBase.SearchEntry<PCL.ModMain.HelpEntry>()
                    {
                        Item = Entry,
                        SearchSource = new List<KeyValuePair<string, double>>() { new KeyValuePair<string, double>(Entry.Title, 1d), new KeyValuePair<string, double>(Entry.Desc, 0.5d), new KeyValuePair<string, double>(Entry.Search, 1.5d) }
                    });
                    // New KeyValuePair(Of String, Double)(If(Entry.IsEvent, If(Entry.EventData, ""), Entry.XamlContent), 0.2)
                }
                // 进行搜索，构造列表
                var SearchResult = PCL.ModBase.Search(QueryList, this.SearchBox.Text, MaxBlurCount: 5, MinBlurSimilarity: 0.08d);
                this.PanSearchList.Children.Clear();
                if (!SearchResult.Any())
                {
                    this.PanSearch.Title = "无搜索结果";
                    this.PanSearchList.Visibility = Visibility.Collapsed;
                }
                else
                {
                    this.PanSearch.Title = "搜索结果";
                    foreach (var Result in SearchResult)
                    {
                        var Item = Result.Item.ToListItem();
                        if (PCL.ModBase.ModeDebug)
                            Item.Info = (Result.AbsoluteRight ? "完全匹配，" : "") + "相似度：" + Math.Round(Result.Similarity, 3) + "，" + Item.Info;
                        this.PanSearchList.Children.Add(Item);
                    }
                    this.PanSearchList.Visibility = Visibility.Visible;
                }
                // 显示
                PCL.ModAnimation.AniStart(new[] {
                 PCL.ModAnimation.AaOpacity(this.PanList, -this.PanList.Opacity, 100),
                                  PCL.ModAnimation.AaCode(() =>
                    {
                     this.PanList.Visibility = Visibility.Collapsed;
                     this.PanSearch.Visibility = Visibility.Visible;
                     this.PanSearch.TriggerForceResize();
                 }, After: true),
                 PCL.ModAnimation.AaOpacity(this.PanSearch, 1d - this.PanSearch.Opacity, 150, 30)
            }, "FrmOtherHelp Search Switch");
            }
        }

        public void Refresh()
        {
            PageOtherLeft.RefreshHelp();
        }
    }
}