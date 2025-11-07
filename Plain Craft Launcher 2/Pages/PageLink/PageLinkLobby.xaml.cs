using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageLinkLobby
    {
        static PageLinkLobby()
        {

            #endregion

            #region 加载步骤

            InitLoader = new PCL.ModLoader.LoaderCombo<int>("大厅初始化", new[] { new PCL.ModLoader.LoaderTask<int, int>("初始化", PageLinkLobby.InitTask) { ProgressWeight = 0.5d } });
        }

        public PageLinkLobby()
        {
            this.Initialized += (_, __) => LoaderInit();
            this.Loaded += (_, __) => Reload();
            this.PageEnter += PageLinkLobby_OnPageEnter;
        }

        #region 初始化

        // 加载器初始化
        private void LoaderInit()
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanContent, (FrameworkElement)null, InitLoader, AutoRun: false);
            // 注册自定义的 OnStateChanged
            global::PCL.PageLinkLobby.InitLoader.OnStateChangedUi += this.OnLoadStateChanged;

            LobbyService.OnNeedDownloadEasyTier += PCL.ModLink.DownloadEasyTier;
            LobbyService.OnHint += ShowHintFromService;
            LobbyService.DiscoveredWorlds.CollectionChanged += OnDiscoveredWorldsChanged;
            LobbyService.Players.CollectionChanged += OnPlayersChanged;
            LobbyService.OnUserStopGame += OnUserStopGame;
            LobbyService.OnClientPing += OnClientPingHandler;
            LobbyService.OnServerShutDown += OnServerShuttedDownHandler;
            LobbyService.OnServerStarted += OnServerStartedHandler;
            LobbyService.OnServerException += OnServerExceptionHandler;

            if (LobbyAnnouncementLoader is null)
            {
                var loaders = new List<PCL.ModLoader.LoaderBase>();
                loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("大厅界面初始化", () => PCL.ModBase.RunInUi(() =>
                    {
                        this.HintAnnounce.Visibility = Visibility.Visible;
                        this.HintAnnounce.Theme = PCL.MyHint.Themes.Blue;
                        this.HintAnnounce.Text = "正在连接到大厅服务器...";
                    })));
                loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("大厅公告获取", (_) => GetAnnouncement()) { ProgressWeight = 0.5d });
                LobbyAnnouncementLoader = new PCL.ModLoader.LoaderCombo<int>("Lobby Announcement", (IEnumerable<PCL.ModLoader.LoaderBase>)loaders) { Show = false };
            }
        }

        private async void OnServerExceptionHandler(Exception ex)
        {
            PCL.ModBase.RunInUi(() => PCL.ModMain.Hint(ex.Message, PCL.ModMain.HintType.Critical));

            try
            {
                await LobbyService.LeaveLobbyAsync();

                PCL.ModBase.RunInUi(() =>
                    {
                        this.CardPlayerList.Title = "大厅成员列表（正在获取信息）";
                        this.StackPlayerList.Children.Clear();
                        CurrentSubpage = Subpages.PanSelect;
                    });
            }
            catch (Exception secEx)
            {
                PCL.ModBase.Log(secEx, "Occured an exception when exit server.");
                PCL.ModMain.Hint("在服务器退出时发生了错误！", PCL.ModMain.HintType.Critical);
            }
        }


        public async void Reload()
        {
            this.HintAnnounce.Visibility = Visibility.Visible;
            this.HintAnnounce.Text = "正在连接到大厅服务器...";
            this.HintAnnounce.Theme = PCL.MyHint.Themes.Blue;

            PCL.ModBase.RunInNewThread(() =>
    {
        if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("LinkEula")))
        {
            switch (PCL.ModMain.MyMsgBox($"在使用 PCL CE 大厅之前，请阅读并同意以下条款：{Constants.vbCrLf}{Constants.vbCrLf}我承诺严格遵守中国大陆相关法律法规，不会将大厅功能用于违法违规用途。{Constants.vbCrLf}我已知晓大厅功能使用途中可能需要提供管理员权限以用于必要的操作，并会确保 PCL CE 为从官方发布渠道下载的副本。{Constants.vbCrLf}我承诺使用大厅功能带来的一切风险自行承担。{Constants.vbCrLf}我已知晓并同意 PCL CE 收集经处理的本机识别码、Natayark ID 与其他信息并在必要时提供给执法部门。{Constants.vbCrLf}为保护未成年人个人信息，使用联机大厅前，我确认我已满十四周岁。{Constants.vbCrLf}{Constants.vbCrLf}另外，你还需要同意 PCL CE 大厅相关隐私政策及《Natayark OpenID 服务条款》。", "联机大厅协议授权", "我已阅读并同意", "拒绝并返回", "查看相关隐私协议", Button3Action: () => PCL.ModBase.OpenWebsite("https://www.pclc.cc/privacy/personal-info-brief.html")))
            {
                case 1:
                    {
                        PCL.ModBase.Setup.Set("LinkEula", true);
                        break;
                    }
                case 2:
                    {
                        PCL.ModBase.RunInUi(() =>
    {
                            PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.Launch });
                            PCL.ModMain.FrmLinkLobby = (PageLinkLobby)null;
                        });
                        break;
                    }
            }
        }
    });

            // 加载公告
            LobbyAnnouncementLoader.Start();
            if (_linkAnnounceUpdateCancelSource is not null)
                _linkAnnounceUpdateCancelSource.Cancel();
            _linkAnnounceUpdateCancelSource = new CancellationTokenSource();
            await this.Dispatcher.BeginInvoke(new Action(async () => await _LinkAnnounceUpdate())); // 我实在不理解为啥 BeginInvoke 这个委托要 MustBeInherit

            await LobbyService.InitializeAsync().ConfigureAwait(false);
        }

        private static PCL.ModLoader.LoaderCombo<int> InitLoader;
        private static async void InitTask(PCL.ModLoader.LoaderTask<int, int> task)
        {
            await LobbyService.InitializeAsync();
        }

        #region Subscribser
        private void OnServerStartedHandler()
        {
            PCL.ModBase.Log("Received server started event.");
            PCL.ModBase.RunInUi(() =>
                {
                    this.LabFinishId.Text = LobbyService.CurrentLobbyCode;
                    this.StackPlayerList.Children.Clear();
                    foreach (PlayerProfile player in LobbyService.Players)
                        this.StackPlayerList.Children.Add(PlayerInfoItem(player, PlayerInfoClick));
                });
        }

        private async void OnServerShuttedDownHandler()
        {
            try
            {
                await LobbyService.LeaveLobbyAsync();

                PCL.ModBase.RunInUi(() =>
                    {
                        this.CardPlayerList.Title = "大厅成员列表（正在获取信息）";
                        this.StackPlayerList.Children.Clear();
                        CurrentSubpage = Subpages.PanSelect;
                    });
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "Occured an exception when exit server.");
                PCL.ModMain.Hint("在服务器退出时发生了错误！", PCL.ModMain.HintType.Critical);
            }
        }
        private void OnClientPingHandler(long latency)
        {
            PCL.ModBase.RunInUi(() =>
                {
                    this.LabFinishQuality.Text = "已连接";
                    this.LabFinishPing.Text = latency.ToString() + "ms";
                    this.LabConnectType.Text = "暂不可用";
                });
        }

        private void OnUserStopGame()
        {
            PCL.ModBase.RunInUi(() =>
                {
                    this.CardPlayerList.Title = "大厅成员列表（正在获取信息）";
                    this.StackPlayerList.Children.Clear();
                    CurrentSubpage = Subpages.PanSelect;
                });
            PCL.ModMain.MyMsgBox("由于你关闭了联机中的 MC 实例，大厅已自动解散。", "大厅已解散");
        }


        private void OnPlayersChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            PCL.ModBase.Log("接收到玩家列表改变事件");
            PCL.ModBase.RunInUi(() =>
                {
                    ;

                    this.LabFinishQuality.Text = "已连接";
                    this.CardPlayerList.Title = $"大厅成员列表（共 {LobbyService.Players.Count} 人）";
                });
        }

        private void OnDiscoveredWorldsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            PCL.ModBase.Log("Found new world.");

            PCL.ModBase.RunInUi(() =>
                {
                    if (e.Action == NotifyCollectionChangedAction.Reset)
                    {
                        this.ComboWorldList.Items.Clear();
                        foreach (FoundWorld world in LobbyService.DiscoveredWorlds)
                            this.ComboWorldList.Items.Add(new PCL.MyComboBoxItem()
                            {
                                Tag = world.Port,
                                Content = world.Name
                            });
                    }

                    // 当有新项目添加时
                    if (e.NewItems is not null)
                    {
                        foreach (FoundWorld world in e.NewItems)
                            this.ComboWorldList.Items.Add(new PCL.MyComboBoxItem()
                            {
                                Tag = world.Port,
                                Content = world.Name
                            });
                    }

                    // 当有项目被移除时
                    if (e.OldItems is not null)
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
                                                Dim portsToRemove = e.OldItems.Cast(Of FoundWorld)().Select(Function(w) w.Port).ToHashSet()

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
                                                                    Dim itemsToRemove = ComboWorldList.Items.Cast(Of MyComboBoxItem)().Where(Function(item) portsToRemove.Contains(CType(item.Tag, Integer))).ToList()

                                             */
                        foreach (var item in itemsToRemove)
                            this.ComboWorldList.Items.Remove(item);
                    }

                    // 更新UI状态
                    bool hasItems = this.ComboWorldList.Items.Count > 0;
                    this.ComboWorldList.IsEnabled = hasItems;
                    this.BtnCreate.IsEnabled = hasItems;
                    if (hasItems && this.ComboWorldList.SelectedIndex == -1)
                    {
                        this.ComboWorldList.SelectedIndex = 0;
                    }
                });
        }

        private static void ShowHintFromService(string msg, CoreHintType @type)
        {
            PCL.ModBase.RunInUi(() =>
                {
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
                                                        Select Case [type]
                                                            Case CoreHintType.Info
                                                                Global.PCL.ModMain.Hint(msg, Global.PCL.ModMain.HintType.Info)
                                                            Case CoreHintType.Finish
                                                                Global.PCL.ModMain.Hint(msg, Global.PCL.ModMain.HintType.Finish)
                                                            Case CoreHintType.Critical
                                                                Global.PCL.ModMain.Hint(msg, Global.PCL.ModMain.HintType.Critical)
                                                        End Select

                                     */
                });
        }
        #endregion


        #endregion

        #region 公告
        public static PCL.ModLoader.LoaderCombo<int> LobbyAnnouncementLoader = (PCL.ModLoader.LoaderCombo<int>)null;
        private readonly ObservableCollection<LinkAnnounceInfo> _linkAnnounces = new ObservableCollection<LinkAnnounceInfo>();
        private CancellationTokenSource _linkAnnounceUpdateCancelSource = null;
        // 公告轮播实现
        private async Task _LinkAnnounceUpdate()
        {
            int currentIndex = 0;
            var globalCancelToken = _linkAnnounceUpdateCancelSource.Token;
            CancellationTokenSource waiterCts = null;

            _linkAnnounces.CollectionChanged += (sender, e) => { if (waiterCts is not null) waiterCts.Cancel(); };

            while (!globalCancelToken.IsCancellationRequested)
            {
                waiterCts = CancellationTokenSource.CreateLinkedTokenSource(globalCancelToken);
                var waiterCancelToken = waiterCts.Token;

                if (_linkAnnounces.Count > 0)
                {
                    var info = _linkAnnounces[currentIndex];
                    string prefix;
                    if (info.Type == LinkAnnounceType.Important)
                    {
                        this.HintAnnounce.Theme = PCL.MyHint.Themes.Red;
                        prefix = "重要";
                    }
                    else if (info.Type == LinkAnnounceType.Warning)
                    {
                        this.HintAnnounce.Theme = PCL.MyHint.Themes.Yellow;
                        prefix = "注意";
                    }
                    else
                    {
                        this.HintAnnounce.Theme = PCL.MyHint.Themes.Blue;
                        prefix = "提示";
                    }
                    this.HintAnnounce.Text = "[" + prefix + "] " + info.Content.Replace(Constants.vbLf, Constants.vbCrLf);
                }
                else
                {
                    this.HintAnnounce.Visibility = Visibility.Collapsed;
                }

                try
                {
                    await Task.Delay(10000, waiterCancelToken);
                }
                catch (TaskCanceledException ex)
                {
                    // 忽略取消任务的异常
                }

                if (!waiterCancelToken.IsCancellationRequested)
                    currentIndex += 1;
                if (currentIndex >= _linkAnnounces.Count)
                    currentIndex = 0;
                waiterCts = null;
            }
        }
        // 获取公告信息
        private void GetAnnouncement()
        {
            PCL.ModBase.RunInNewThread(() =>
    {
        try
        {
            int serverNumber = 0;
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
                                                    Dim jObj As Global.Newtonsoft.Json.Linq.JObject = Nothing

                                 */
            int cache;

            while (serverNumber < PCL.ModSecret.LinkServers.Length)
            {
                try
                {
                    cache = int.Parse(PCL.ModNet.NetRequestOnce($"{PCL.ModSecret.LinkServers(serverNumber)}/api/link/v2/cache.ini", "GET", (object)null, "application/json", Timeout: 7000).Trim());

                    if (cache == Config.Link.AnnounceCacheVer)
                    {
                        PCL.ModBase.Log("[Link] 使用缓存的公告数据");
                        jObj = (JObject)PCL.ModBase.GetJson(Config.Link.AnnounceCache);
                    }
                    else
                    {
                        PCL.ModBase.Log("[Link] 尝试拉取公告数据");
                        string received = PCL.ModNet.NetRequestOnce($"{PCL.ModSecret.LinkServers(serverNumber)}/api/link/v2/announce.json", "GET", (object)null, "application/json", Timeout: 7000);
                        jObj = (JObject)PCL.ModBase.GetJson(received);
                        Config.Link.AnnounceCache = received;
                        Config.Link.AnnounceCacheVer = cache;
                    }

                    break;
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, $"[Link] 从服务器 {serverNumber} 获取公告缓存失败");
                    Config.Link.AnnounceCacheConfig.Reset();
                    Config.Link.AnnounceCacheVerConfig.Reset();
                    serverNumber += 1;
                }
            }

            if (jObj is null)
                throw new Exception("获取联机数据失败");
            IsLobbyAvailable = jObj("available");
            AllowCustomName = jObj("allowCustomName");
            RequiresLogin = jObj("requireLogin");
            RequiresRealName = jObj("requireRealname");
            if (!(PCL.ModBase.Val(jObj("version")) <= ProtocolVersion))
            {
                PCL.ModBase.RunInUi(() =>
{
                    this.HintAnnounce.Theme = PCL.MyHint.Themes.Red;
                    this.HintAnnounce.Text = "请更新到最新版本 PCL CE 以使用大厅";
                    IsLobbyAvailable = false;
                });
                return;

                // 公告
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

                                                    '公告
                                                    Dim notices As Global.Newtonsoft.Json.Linq.JArray = jObj("notices")

                                 */
            foreach (JObject notice in notices)
            {
                string announceContent = notice("content").ToString();
                if (!string.IsNullOrWhiteSpace(announceContent))
                {

                    if ((double)PCL.ModBase.VersionCode < PCL.ModBase.Val(notice("minVer")) || (double)PCL.ModBase.VersionCode > PCL.ModBase.Val(notice("maxVer")))
                        continue;

                    LinkAnnounceType @type;

                    if ((string)notice("type") == "important" || (string)notice("type") == "red")
                    {
                        type = LinkAnnounceType.Important;
                    }
                    else if ((string)notice("type") == "warning" || (string)notice("type") == "yellow")
                    {
                        type = LinkAnnounceType.Warning;
                    }
                    else
                    {
                        type = LinkAnnounceType.Notice;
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

                                                                            Dim announces As String() = announceContent.Split(Global.Microsoft.VisualBasic.Constants.vbLf)

                                                 */
                    foreach (string announce in announces)
                        _linkAnnounces.Add(new LinkAnnounceInfo(type, announce));
                }

                // 中继服务器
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

                                                    '中继服务器
                                                    Dim relays As Global.Newtonsoft.Json.Linq.JArray = jObj("relays")

                                 */
            ETRelay.RelayList = new List<ETRelay>();
            foreach (var relay in relays)
                ETRelay.RelayList.Add(new ETRelay()
                {
                    Name = relay("name").ToString(),
                    Url = relay("url").ToString(),
                    Type = (string)relay("type") == "official" ? ETRelayType.Selfhosted : ETRelayType.Community
                });
        }
        catch (Exception ex)
        {
            IsLobbyAvailable = false;
            PCL.ModBase.RunInUi(() =>
            {
                this.HintAnnounce.Theme = PCL.MyHint.Themes.Red;
                this.HintAnnounce.Text = "连接到大厅服务器失败";
            });
            PCL.ModBase.Log(ex, "[Link] 获取大厅公告失败");
        }
    });
        }
        #endregion

        #region 信息获取与展示

        #region UI 元素
        private object PlayerInfoItem(PlayerProfile info, PCL.MyListItem.ClickEventHandler onClick)
        {
            string details = null;
            if (info.Kind == PlayerKind.HOST)
                details += "[主机] ";
            details += info.Vendor;
            // If info.Cost = ETConnectionType.Local Then
            // details += $"[本机] NAT {LobbyTextHandler.GetNatTypeChinese(info.NatType)}"
            // Else
            // details += $"{info.Ping}ms / {LobbyTextHandler.GetConnectTypeChinese(info.Cost)}"
            // End If
            var newItem = new PCL.MyListItem()
            {
                Title = info.Name,
                Info = details,
                Type = PCL.MyListItem.CheckType.Clickable,
                Tag = info
            };
            newItem.Click += onClick;
            return newItem;
        }
        private void PlayerInfoClick(PCL.MyListItem sender, EventArgs e)
        {
            PlayerProfile info = sender.Tag;
            string msg = null;
            msg += $"用户名：{info.Name}";
            msg += Constants.vbCrLf;
            msg += $"联机协议客户端标识：{info.Vendor}";
            // msg += $"{If(info.Cost = ETConnectionType.Local, "本机 ", $"延迟：{info.Ping}ms，丢包率：{info.Loss}%，连接方式：{LobbyTextHandler.GetConnectTypeChinese(info.Cost)}，")}NAT 类型：{LobbyTextHandler.GetNatTypeChinese(info.NatType)}"
            msg += Constants.vbCrLf;
            msg += "此处数据仅供参考，请以实际游玩体验为准。";
            msg += Constants.vbCrLf + Constants.vbCrLf;
            msg += "若想了解 NAT 类型与其如何影响联机体验，请前往界面左侧的常见问题一栏。";
            PCL.ModMain.MyMsgBox(msg, $"玩家 {info.Name} 的详细信息");
        }
        #endregion
        private void PasteLobbyId()
        {
            string lobbyId;
            try
            {
                string clipText = Clipboard.GetText(TextDataFormat.Text);
                lobbyId = clipText;
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "从剪贴板识别大厅编号出错");
                return;
            }
            if (lobbyId is not null)
            {
                this.TextJoinLobbyId.Text = lobbyId;
            }
            else
            {
                PCL.ModMain.Hint("大厅编号不正确，请检查后重新输入");
            }
        }
        private void ClearLobbyId()
        {
            this.TextJoinLobbyId.Text = string.Empty;
        }
        #endregion

        #region PanSelect | 种类选择页面

        // 刷新按钮
        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            var lobby = LobbyService.DiscoverWorldAsync();
        }

        // 创建大厅
        private async void BtnCreate_Click(object sender, EventArgs e)
        {
            if (this.ComboWorldList.SelectedItem is null)
            {
                PCL.ModMain.Hint("请先选择一个要联机的世界！", PCL.ModMain.HintType.Info);
                return;
            }

            this.BtnCreate.IsEnabled = false;

            if (!PCL.ModLink.LobbyPrecheck())
            {
                this.BtnCreate.IsEnabled = true;
                return;
            }

            int port = Conversions.ToInteger(((dynamic)this.ComboWorldList.SelectedItem).Tag);
            PCL.ModBase.Log("[Link] 创建大厅，端口：" + port);


            var username = GetUsername();

            PCL.ModBase.RunInUi(() =>
                {
                    this.BtnFinishPing.Visibility = Visibility.Collapsed;
                    this.LabFinishPing.Text = "-ms";
                    this.BtnConnectType.Visibility = Visibility.Collapsed;
                    this.LabConnectType.Text = "连接中";
                    this.CardPlayerList.Title = "大厅成员列表（正在获取信息）";
                    this.StackPlayerList.Children.Clear();
                    this.LabConnectUserName.Text = username;
                    this.LabConnectUserType.Text = "创建者";
                    this.LabFinishId.Text = LobbyService.CurrentLobbyCode;
                    this.BtnFinishCopyIp.Visibility = Visibility.Collapsed;
                    this.BtnCreate.IsEnabled = true;
                    this.BtnFinishExit.Text = "关闭大厅";
                    CurrentSubpage = Subpages.PanFinish;
                });

            var res = await LobbyService.CreateLobbyAsync(port, username).ConfigureAwait(true);

            if (res == false)
            {
                PCL.ModBase.RunInUi(() =>
                    {
                        this.CardPlayerList.Title = "大厅成员列表（正在获取信息）";
                        this.StackPlayerList.Children.Clear();
                        CurrentSubpage = Subpages.PanSelect;
                    });
            }
            else
            {

            }
        }

        // 加入大厅
        private async void BtnJoin_Click(object sender, EventArgs e)
        {
            if (!PCL.ModLink.LobbyPrecheck())
                return;

            PCL.ModBase.Log("Start to join lobby.");

            string id = this.TextJoinLobbyId.Text;
            var username = GetUsername();

            PCL.ModBase.RunInUi(() =>
                {
                    this.BtnFinishPing.Visibility = Visibility.Visible;
                    this.LabFinishPing.Text = "-ms";
                    this.BtnConnectType.Visibility = Visibility.Visible;
                    this.LabConnectType.Text = "连接中";
                    this.CardPlayerList.Title = "大厅成员列表（正在获取信息）";
                    this.StackPlayerList.Children.Clear();
                    this.LabConnectUserName.Text = username;
                    this.LabConnectUserType.Text = "加入者";
                    this.LabFinishId.Text = id;
                    this.BtnFinishCopyIp.Visibility = Visibility.Visible;
                    CurrentSubpage = Subpages.PanFinish;
                });

            var res = await LobbyService.JoinLobbyAsync(id, username).ConfigureAwait(true);

            if (res == false)
            {
                PCL.ModBase.RunInUi(() =>
                    {
                        this.CardPlayerList.Title = "大厅成员列表（正在获取信息）";
                        this.StackPlayerList.Children.Clear();
                        CurrentSubpage = Subpages.PanSelect;
                    });
            }
        }
        private void TextJoinLobbyId_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                BtnJoin_Click(sender, e);
        }

        #endregion

        #region PanLoad | 加载中页面

        // 承接状态切换的 UI 改变
        private void OnLoadStateChanged(PCL.ModLoader.LoaderBase loader, PCL.ModBase.LoadState newState, PCL.ModBase.LoadState oldState)
        {
        }
        private static string _loadStep = "准备初始化";
        private static void SetLoadDesc(string intro, string step)
        {
            PCL.ModBase.Log("连接步骤：" + intro);
            _loadStep = step;
            PCL.ModBase.RunInUiWait(() =>
                {
                    if (PCL.ModMain.FrmLinkLobby is null || !PCL.ModMain.FrmLinkLobby.LabLoadDesc.IsLoaded)
                        return;
                    PCL.ModMain.FrmLinkLobby.LabLoadDesc.Text = intro;
                    PCL.ModMain.FrmLinkLobby.UpdateProgress();
                });
        }

        // 承接重试
        private void CardLoad_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!(InitLoader.State == PCL.ModBase.LoadState.Failed))
                return;
            InitLoader.Start(IsForceRestart: true);
        }

        // 取消加载
        private void CancelLoad()
        {
            if (InitLoader.State == PCL.ModBase.LoadState.Loading)
            {
                CurrentSubpage = Subpages.PanSelect;
                InitLoader.Abort();
            }
            else
            {
                InitLoader.State = PCL.ModBase.LoadState.Waiting;
            }
        }

        // 进度改变
        private void UpdateProgress(double value = -1)
        {
            if (value == -1)
                value = InitLoader.Progress;
            double displayingProgress = this.ColumnProgressA.Width.Value;
            if (Math.Round(value - displayingProgress, 3) == 0d)
                return;
            if (displayingProgress > value)
            {
                this.ColumnProgressA.Width = new GridLength(value, GridUnitType.Star);
                this.ColumnProgressB.Width = new GridLength(1d - value, GridUnitType.Star);
                PCL.ModAnimation.AniStop("LobbyController Progress");
            }
            else
            {
                double newProgress = value == 1d ? 1d : (value - displayingProgress) * 0.2d + displayingProgress;
                PCL.ModAnimation.AniStart(new[] { PCL.ModAnimation.AaGridLengthWidth(this.ColumnProgressA, newProgress - this.ColumnProgressA.Width.Value, 300, Ease: new PCL.ModAnimation.AniEaseOutFluent()), PCL.ModAnimation.AaGridLengthWidth(this.ColumnProgressB, 1d - newProgress - this.ColumnProgressB.Width.Value, 300, Ease: new PCL.ModAnimation.AniEaseOutFluent()) }, "LobbyController Progress");
            }
        }
        private void CardResized()
        {
            this.RectProgressClip.Rect = new Rect(0d, 0d, this.CardLoad.ActualWidth, 12d);
        }

        #endregion

        #region PanFinish | 加载完成页面
        // 退出
        private async void BtnFinishExit_Click(object sender, EventArgs e)
        {
            string creatorHint = LobbyService.IsHost ? Constants.vbCrLf + "由于你是大厅创建者，退出后此大厅将会自动解散。" : "";
            if (PCL.ModMain.MyMsgBox($"你确定要退出大厅吗？{creatorHint}", "确认退出", "确定", "取消", IsWarn: true) == 1)
            {
                CurrentSubpage = Subpages.PanSelect;
                this.BtnFinishExit.Text = "退出大厅";
                await LobbyService.LeaveLobbyAsync().ConfigureAwait(true);
            }
        }

        // 复制大厅编号
        private void BtnFinishCopy_Click(object sender, EventArgs e)
        {
            PCL.ModBase.ClipboardSet(this.LabFinishId.Text);
        }

        // 复制 IP
        private void BtnFinishCopyIp_Click(object sender, EventArgs e)
        {
            string ip = "127.0.0.1:" + McForward.LocalPort;
            PCL.ModMain.MyMsgBox("大厅创建者的游戏地址：" + ip + Constants.vbCrLf + "注意：仅推荐在 MC 多人游戏列表不显示大厅广播时使用 IP 连接！通过 IP 连接将可能要求使用正版档案。", "复制 IP", Button1: "复制", Button2: "返回", Button1Action: () => PCL.ModBase.ClipboardSet(ip));
        }

        #endregion

        #region 子页面管理

        public enum Subpages
        {
            PanSelect,
            PanFinish
        }
        private Subpages _CurrentSubpage = Subpages.PanSelect;
        public Subpages CurrentSubpage
        {
            get
            {
                return _CurrentSubpage;
            }
            set
            {
                if (_CurrentSubpage == value)
                    return;
                _CurrentSubpage = value;
                PCL.ModBase.Log("[Link] 子页面更改为 " + PCL.ModBase.GetStringFromEnum((Enum)value));
                this.PageOnContentExit();
            }
        }

        private void PageLinkLobby_OnPageEnter()
        {
            PCL.ModMain.FrmLinkLobby.PanSelect.Visibility = CurrentSubpage == Subpages.PanSelect ? Visibility.Visible : Visibility.Collapsed;
            PCL.ModMain.FrmLinkLobby.PanFinish.Visibility = CurrentSubpage == Subpages.PanFinish ? Visibility.Visible : Visibility.Collapsed;
        }

        #endregion

    }
}