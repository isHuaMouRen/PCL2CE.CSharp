using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PCL
{


    public partial class PageInstanceSavesLeft : PCL.IRefreshable
    {

        #region 龙猫牌 页面管理

        /// <summary>
    /// 当前页面的编号。从 0 开始计算。
    /// </summary>
        public PCL.FormMain.PageSubType PageID = PCL.FormMain.PageSubType.Default;

        public PageInstanceSavesLeft()
        {
            this.Loaded += Page_Loaded;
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
                case PCL.FormMain.PageSubType.VersionSavesInfo:
                    {
                        if (PCL.ModMain.FrmInstanceSavesInfo is null)
                            PCL.ModMain.FrmInstanceSavesInfo = new PageInstanceSavesInfo();
                        return PCL.ModMain.FrmInstanceSavesInfo;
                    }
                case PCL.FormMain.PageSubType.VersionSavesBackup:
                    {
                        if (PCL.ModMain.FrmInstanceSavesBackup is null)
                            PCL.ModMain.FrmInstanceSavesBackup = new PageInstanceSavesBackup();
                        return PCL.ModMain.FrmInstanceSavesBackup;
                    }

                default:
                    {
                        throw new Exception("未知的实例设置子页面种类：" + ((int)ID).ToString());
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

        public void RefreshButton_Click(object sender, EventArgs e) // 由边栏按钮匿名调用
        {
            Refresh((PCL.FormMain.PageSubType)PCL.ModBase.Val(((dynamic)sender).Tag));
        }
        public void Refresh()
        {
            this.Refresh(PCL.ModMain.FrmMain.PageCurrentSub);
        }
        public void Refresh(PCL.FormMain.PageSubType SubType)
        {
            switch (SubType)
            {
                case PCL.FormMain.PageSubType.VersionSavesBackup:
                    {
                        if (PCL.ModMain.FrmInstanceSavesBackup is null)
                            PCL.ModMain.FrmInstanceSavesBackup = new PageInstanceSavesBackup();
                        if (this.ItemBackup.Checked)
                        {
                            PCL.ModMain.FrmInstanceSavesBackup.Refresh();
                        }
                        else
                        {
                            this.ItemBackup.Checked = true;
                        }

                        break;
                    }
            }
            PCL.ModMain.Hint("刷新中……");
        }

        #endregion

        public static string CurrentSave;

        // 初始化
        private bool IsLoad = false;
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {


            if (IsLoad)
                return;
            IsLoad = true;

        }

        private void BtnOpenFolder_Click(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            PCL.ModBase.OpenExplorer($@"{CurrentSave}\");
        }
    }
}