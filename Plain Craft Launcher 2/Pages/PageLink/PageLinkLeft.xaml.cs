using System;
using System.Windows;
using System.Windows.Controls;

namespace PCL
{
    public partial class PageLinkLeft
    {

        private bool IsLoad = false;
        private bool IsPageSwitched = false; // 如果在 Loaded 前切换到其他页面，会导致触发 Loaded 时再次切换一次

        public PageLinkLeft()
        {
            this.Loaded += PageLinkLeft_Loaded;
            this.Unloaded += PageOtherLeft_Unloaded;
        }
        private void PageLinkLeft_Loaded(object sender, RoutedEventArgs e)
        {
            if (IsLoad)
                return;
            IsLoad = true;
            // 切换默认页面
            if (IsPageSwitched)
                return;
            this.ItemLobby.SetChecked(true, false, false);
        }
        private void PageOtherLeft_Unloaded(object sender, RoutedEventArgs e)
        {
            IsPageSwitched = false;
        }

        #region 页面切换

        /// <summary>
    /// 当前页面的编号。
    /// </summary>
        public PCL.FormMain.PageSubType PageID = PCL.FormMain.PageSubType.LinkLobby;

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
                case (PCL.FormMain.PageSubType)0:
                case PCL.FormMain.PageSubType.LinkLobby:
                    {
                        if (PCL.ModMain.FrmLinkLobby is null)
                            PCL.ModMain.FrmLinkLobby = new PageLinkLobby();
                        return PCL.ModMain.FrmLinkLobby;
                    }
                case PCL.FormMain.PageSubType.LinkSetup:
                    {
                        if (PCL.ModMain.FrmSetupLink is null)
                            PCL.ModMain.FrmSetupLink = new PageLinkSetup();
                        return PCL.ModMain.FrmSetupLink;
                    }
                case PCL.FormMain.PageSubType.LinkHelp:
                    {
                        if (PCL.ModMain.FrmLinkHelp is null)
                            PCL.ModMain.FrmLinkHelp = new PageLinkQA();
                        return PCL.ModMain.FrmLinkHelp;
                    }
                case PCL.FormMain.PageSubType.LinkFeedback:
                    {
                        if (PCL.ModMain.FrmLinkFeedback is null)
                            PCL.ModMain.FrmLinkFeedback = new PageLinkFeedback();
                        return PCL.ModMain.FrmLinkFeedback;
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

        public void Refresh(object sender, EventArgs e)
        {
            if (PCL.ModMain.FrmLinkLobby == null)
                PCL.ModMain.FrmLinkLobby = new PageLinkLobby();
            PCL.ModMain.FrmLinkLobby.Reload();
            this.ItemLobby.Checked = true;
        }

        public void Reset(object sender, EventArgs e)
        {
            if (PCL.ModMain.MyMsgBox("是否要初始化联机页的所有设置？该操作不可撤销。", "初始化确认", Button2: "取消", IsWarn: true) == 1)
            {
                if (PCL.ModMain.FrmSetupLink == null)
                    PCL.ModMain.FrmSetupLink = new PageLinkSetup();
                PCL.ModMain.FrmSetupLink.Reset();
                this.ItemSetup.Checked = true;
            }
        }

    }
}