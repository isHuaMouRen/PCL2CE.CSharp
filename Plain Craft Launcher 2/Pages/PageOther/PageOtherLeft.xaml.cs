using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{
    public partial class PageOtherLeft
    {

        private bool IsLoad = false;
        private bool IsPageSwitched = false; // 如果在 Loaded 前切换到其他页面，会导致触发 Loaded 时再次切换一次
        private void PageOtherLeft_Loaded(object sender, RoutedEventArgs e)
        {
            // 是否处于隐藏的子页面
            bool IsHiddenPage = false;
            if (Conversions.ToBoolean(this.ItemHelp.Checked && PCL.ModBase.Setup.Get("UiHiddenOtherHelp")))
                IsHiddenPage = true;
            if (Conversions.ToBoolean(this.ItemAbout.Checked && PCL.ModBase.Setup.Get("UiHiddenOtherAbout")))
                IsHiddenPage = true;
            if (Conversions.ToBoolean(this.ItemTest.Checked && PCL.ModBase.Setup.Get("UiHiddenOtherTest")))
                IsHiddenPage = true;
            if (PageSetupUI.HiddenForceShow)
                IsHiddenPage = false;
            // 若页面错误，或尚未加载，则继续
            if (IsLoad && !IsHiddenPage)
                return;
            IsLoad = true;
            // 刷新子页面隐藏情况
            PageSetupUI.HiddenRefresh();
            // 选择第一个未被禁用的子页面
            if (IsPageSwitched)
                return;
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherHelp")))
            {
                this.ItemHelp.SetChecked(true, false, false);
            }
            else if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherAbout")))
            {
                this.ItemAbout.SetChecked(true, false, false);
            }
            else
            {
                this.ItemTest.SetChecked(true, false, false);
            }
        }
        private void PageOtherLeft_Unloaded(object sender, RoutedEventArgs e)
        {
            IsPageSwitched = false;
        }

        #region 页面切换

        /// <summary>
    /// 当前页面的编号。从 0 开始计算。
    /// </summary>
        public PCL.FormMain.PageSubType PageID;
        public PageOtherLeft()
        {
            this.InitializeComponent();
            // 选择第一个未被禁用的子页面
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherHelp")))
            {
                PageID = PCL.FormMain.PageSubType.OtherHelp;
            }
            else if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenOtherAbout")))
            {
                PageID = PCL.FormMain.PageSubType.OtherAbout;
            }
            else
            {
                PageID = PCL.FormMain.PageSubType.OtherTest;
            }

            this.Loaded += PageOtherLeft_Loaded;
            this.Unloaded += PageOtherLeft_Unloaded;
        }

        /// <summary>
    /// 勾选事件改变页面。
    /// </summary>
        private void PageCheck(PCL.MyListItem sender, PCL.ModBase.RouteEventArgs e)
        {
            // 尚未初始化控件属性时，sender.Tag 为 Nothing，会导致切换到页面 0
            // 若使用 IsLoaded，则会导致模拟点击不被执行（模拟点击切换页面时，控件的 IsLoaded 为 False）
            if (sender.Tag is not null)
                PageChange((PCL.FormMain.PageSubType)PCL.ModBase.Val(sender.Tag));
        }

        public object PageGet(PCL.FormMain.PageSubType ID = -1)
        {
            if ((int)ID == -1)
                ID = PageID;
            switch (ID)
            {
                case PCL.FormMain.PageSubType.OtherHelp:
                    {
                        if (PCL.ModMain.FrmOtherHelp is null)
                            PCL.ModMain.FrmOtherHelp = new PageOtherHelp();
                        return PCL.ModMain.FrmOtherHelp;
                    }
                case PCL.FormMain.PageSubType.OtherAbout:
                    {
                        if (PCL.ModMain.FrmOtherAbout is null)
                            PCL.ModMain.FrmOtherAbout = new PageOtherAbout();
                        return PCL.ModMain.FrmOtherAbout;
                    }
                case PCL.FormMain.PageSubType.OtherTest:
                    {
                        if (PCL.ModMain.FrmOtherTest is null)
                            PCL.ModMain.FrmOtherTest = new PageOtherTest();
                        return PCL.ModMain.FrmOtherTest;
                    }
                case PCL.FormMain.PageSubType.OtherFeedback:
                    {
                        if (PCL.ModMain.FrmOtherFeedback is null)
                            PCL.ModMain.FrmOtherFeedback = new PageOtherFeedback();
                        return PCL.ModMain.FrmOtherFeedback;
                    }
                case PCL.FormMain.PageSubType.OtherVote:
                    {
                        if (PCL.ModMain.FrmOtherVote is null)
                            PCL.ModMain.FrmOtherVote = new PageOtherVote();
                        return PCL.ModMain.FrmOtherVote;
                    }
                case PCL.FormMain.PageSubType.OtherLog:
                    {
                        if (PCL.ModMain.FrmOtherLog is null)
                            PCL.ModMain.FrmOtherLog = new PageOtherLog();
                        return PCL.ModMain.FrmOtherLog;
                    }

                default:
                    {
                        throw new Exception("未知的更多子页面种类：" + ((int)ID).ToString());
                    }
            }
        }

        /// <summary>
    /// 切换现有页面。
    /// </summary>
        public void PageChange(PCL.FormMain.PageSubType ID)
        {
            if (PageID == ID)
                return;
            PCL.ModAnimation.AniControlEnabled += 1;
            IsPageSwitched = true;
            try
            {
                PageChangeRun((PCL.MyPageRight)PageGet(ID));
                PageID = ID;
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "切换分页面失败（ID " + ((int)ID).ToString() + "）", PCL.ModBase.LogLevel.Feedback);
            }
            finally
            {
                PCL.ModAnimation.AniControlEnabled -= 1;
            }
        }
        private static void PageChangeRun(PCL.MyPageRight Target)
        {
            PCL.ModAnimation.AniStop("FrmMain PageChangeRight"); // 停止主页面的右页面切换动画，防止它与本动画一起触发多次 PageOnEnter
            if (Target.Parent is not null)
                Target.SetValue(ContentPresenter.ContentProperty, (object)null);
            PCL.ModMain.FrmMain.PageRight = Target;
            ((PCL.MyPageRight)PCL.ModMain.FrmMain.PanMainRight.Child).PageOnExit();
            AniStart(new[] {
                         PCL.ModAnimation.AaCode(() =>
                {
                                    ((PCL.MyPageRight)PCL.ModMain.FrmMain.PanMainRight.Child).PageOnForceExit();
                                    PCL.ModMain.FrmMain.PanMainRight.Child = PCL.ModMain.FrmMain.PageRight;
                                    PCL.ModMain.FrmMain.PageRight.Opacity = 0d;
                                }, 130),
                         PCL.ModAnimation.AaCode(() =>
                {
                                    // 延迟触发页面通用动画，以使得在 Loaded 事件中加载的控件得以处理
                                    PCL.ModMain.FrmMain.PageRight.Opacity = 1d;
                                    PCL.ModMain.FrmMain.PageRight.PageOnEnter();
                                }, 30, true)
                     }, "PageLeft PageChange");
        }

        #endregion

        // 强制刷新
        public void Refresh(object sender, EventArgs e) // 由边栏按钮匿名调用
        {
            switch (PCL.ModBase.Val(((dynamic)sender).Tag))
            {
                case (double)PCL.FormMain.PageSubType.OtherHelp:
                    {
                        RefreshHelp();
                        this.ItemHelp.Checked = true;
                        break;
                    }
                case (double)PCL.FormMain.PageSubType.OtherFeedback:
                    {
                        if (PCL.ModMain.FrmOtherFeedback is not null)
                        {
                            PCL.ModMain.FrmOtherFeedback.Loader.Start(IsForceRestart: true);
                        }
                        this.ItemFeedback.Checked = true;
                        break;
                    }
                case (double)PCL.FormMain.PageSubType.OtherVote:
                    {
                        if (PCL.ModMain.FrmOtherVote is not null)
                        {
                            PCL.ModMain.FrmOtherVote.Loader.Start(IsForceRestart: true);
                        }
                        this.ItemVote.Checked = true;
                        break;
                    }
                case (double)PCL.FormMain.PageSubType.OtherLog:
                    {
                        if (PCL.ModMain.FrmOtherLog is not null)
                        {
                            PCL.ModMain.FrmOtherLog.LoadList();
                        }
                        this.ItemLog.Checked = true;
                        break;
                    }
            }
            PCL.ModMain.Hint("正在刷新……", Log: false);
        }
        public static void RefreshHelp()
        {
            PCL.ModMain.FrmOtherHelp.PageLoaderRestart();
            PCL.ModMain.FrmOtherHelp.SearchBox.Text = "";
        }

        // 打开网页
        public static void TryFeedback() // Handles ItemFeedback.Click
        {
            PCL.ModBase.RunInNewThread(() =>
                {
                    if (!PCL.ModBase.CanFeedback(true))
                        return;
                    switch (PCL.ModMain.MyMsgBox("在提交新反馈前，建议先搜索反馈列表，以避免重复提交。" + Constants.vbCrLf + "如果无法打开该网页，请尝试使用加速器或 VPN。", "反馈", "提交新反馈", "查看反馈列表", "取消"))
                    {
                        case 1:
                            {
                                PCL.ModBase.Feedback(true, false);
                                break;
                            }
                        case 2:
                            {
                                PCL.ModBase.OpenWebsite("https://github.com/PCL-Community/PCL2-CE/issues/");
                                break;
                            }
                    }
                });

        }
        public static void TryVote() // Handles ItemVote.Click
        {
            if (PCL.ModMain.MyMsgBox("是否要打开新功能投票网页？" + Constants.vbCrLf + "如果无法打开该网页，请尝试使用加速器或 VPN。", "新功能投票", "打开", "取消") == 2)
                return;
            PCL.ModBase.OpenWebsite("https://github.com/Meloong-Git/PCL/discussions/categories/%E5%8A%9F%E8%83%BD%E6%8A%95%E7%A5%A8?discussions_q=category%3A%E5%8A%9F%E8%83%BD%E6%8A%95%E7%A5%A8+sort%3Adate_created");
        }

    }
}