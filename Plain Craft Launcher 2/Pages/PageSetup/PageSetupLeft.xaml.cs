using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{
    public partial class PageSetupLeft
    {

        private bool IsLoad = false;
        private bool IsPageSwitched = false; // 如果在 Loaded 前切换到其他页面，会导致触发 Loaded 时再次切换一次
        private void PageSetupLeft_Loaded(object sender, RoutedEventArgs e)
        {
            // 是否处于隐藏的子页面
            bool IsHiddenPage = false;
            if (Conversions.ToBoolean(this.ItemLaunch.Checked && PCL.ModBase.Setup.Get("UiHiddenSetupLaunch")))
                IsHiddenPage = true;
            if (Conversions.ToBoolean(this.ItemUI.Checked && PCL.ModBase.Setup.Get("UiHiddenSetupUi")))
                IsHiddenPage = true;
            if (Conversions.ToBoolean(this.ItemSystem.Checked && PCL.ModBase.Setup.Get("UiHiddenSetupSystem")))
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
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupLaunch")))
            {
                this.ItemLaunch.SetChecked(true, false, false);
            }
            else if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupUi")))
            {
                this.ItemUI.SetChecked(true, false, false);
            }
            else if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupSystem")))
            {
                this.ItemSystem.SetChecked(true, false, false);
            }
            else
            {
                this.ItemLaunch.SetChecked(true, false, false);
            }
        }
        private void PageOtherLeft_Unloaded(object sender, RoutedEventArgs e)
        {
            IsPageSwitched = false;
        }

        #region 页面切换

        /// <summary>
    /// 当前页面的编号。从左往右从 0 开始计算。
    /// </summary>
        public PCL.FormMain.PageSubType PageID;
        public PageSetupLeft()
        {
            this.InitializeComponent();
            // 选择第一个未被禁用的子页面
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupLaunch")))
            {
                PageID = PCL.FormMain.PageSubType.SetupLaunch;
            }
            else if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupUi")))
            {
                PageID = PCL.FormMain.PageSubType.SetupUI;
            }
            else if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("UiHiddenSetupSystem")))
            {
                PageID = PCL.FormMain.PageSubType.SetupSystem;
            }
            else
            {
                PageID = PCL.FormMain.PageSubType.SetupLaunch;
            }

            this.Loaded += PageSetupLeft_Loaded;
            this.Unloaded += PageOtherLeft_Unloaded;
        }

        /// <summary>
    /// 勾选事件改变页面。
    /// </summary>
        private void PageCheck(PCL.MyListItem sender, EventArgs e)
        {
            // 尚未初始化控件属性时，sender.Tag 为 Nothing，会跳过切换，且由于 PageID 默认为 0 而切换到第一个页面
            // 若使用 IsLoaded，则会导致模拟点击不被执行（模拟点击切换页面时，控件的 IsLoaded 为 False）
            if (sender.Tag is not null)
                PageChange((PCL.FormMain.PageSubType)PCL.ModBase.Val(sender.Tag));
        }

        /// <summary>
    /// 获取当前导航指定的右页面。
    /// </summary>
        public object PageGet(PCL.FormMain.PageSubType ID = -1)
        {
            if ((int)ID == -1)
                ID = PageID;
            switch (ID)
            {
                case PCL.FormMain.PageSubType.SetupLaunch:
                    {
                        if (PCL.ModMain.FrmSetupLaunch is null)
                            PCL.ModMain.FrmSetupLaunch = new PageSetupLaunch();
                        return PCL.ModMain.FrmSetupLaunch;
                    }
                case PCL.FormMain.PageSubType.SetupUI:
                    {
                        if (PCL.ModMain.FrmSetupUI is null)
                            PCL.ModMain.FrmSetupUI = new PageSetupUI();
                        return PCL.ModMain.FrmSetupUI;
                    }
                case PCL.FormMain.PageSubType.SetupSystem:
                    {
                        if (PCL.ModMain.FrmSetupSystem is null)
                            PCL.ModMain.FrmSetupSystem = new PageSetupSystem();
                        return PCL.ModMain.FrmSetupSystem;
                    }

                default:
                    {
                        throw new Exception("未知的设置子页面种类：" + ((int)ID).ToString());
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

                switch (ID)
                {
                    case PCL.FormMain.PageSubType.SetupLaunch:
                        {
                            if (PCL.ModMain.FrmSetupLaunch == null)
                                PCL.ModMain.FrmSetupLaunch = new PageSetupLaunch();
                            PageSetupLeft.PageChangeRun(PCL.ModMain.FrmSetupLaunch);
                            break;
                        }
                    case PCL.FormMain.PageSubType.SetupUI:
                        {
                            if (PCL.ModMain.FrmSetupUI == null)
                                PCL.ModMain.FrmSetupUI = new PageSetupUI();
                            PageSetupLeft.PageChangeRun(PCL.ModMain.FrmSetupUI);
                            break;
                        }
                    case PCL.FormMain.PageSubType.SetupSystem:
                        {
                            if (PCL.ModMain.FrmSetupSystem == null)
                                PCL.ModMain.FrmSetupSystem = new PageSetupSystem();
                            PageSetupLeft.PageChangeRun(PCL.ModMain.FrmSetupSystem);
                            break;
                        }

                    default:
                        {
                            throw new Exception("未知的设置子页面种类：" + ((int)ID).ToString());
                        }
                }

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

        public void Reset(object sender, EventArgs e)
        {
            switch (PCL.ModBase.Val(((dynamic)sender).Tag))
            {
                case (double)PCL.FormMain.PageSubType.SetupLaunch:
                    {
                        if (PCL.ModMain.MyMsgBox("是否要初始化 启动 页面的所有设置？该操作不可撤销。", "初始化确认", Button2: "取消", IsWarn: true) == 1)
                        {
                            if (PCL.ModMain.FrmSetupLaunch == null)
                                PCL.ModMain.FrmSetupLaunch = new PageSetupLaunch();
                            PCL.ModMain.FrmSetupLaunch.Reset();
                            this.ItemLaunch.Checked = true;
                        }

                        break;
                    }
                case (double)PCL.FormMain.PageSubType.SetupUI:
                    {
                        if (PCL.ModMain.MyMsgBox("是否要初始化 个性化 页面的所有设置？该操作不可撤销。" + Constants.vbCrLf + "（背景图片与音乐、主页等外部文件不会被删除）", "初始化确认", Button2: "取消", IsWarn: true) == 1)
                        {
                            if (PCL.ModMain.FrmSetupUI == null)
                                PCL.ModMain.FrmSetupUI = new PageSetupUI();
                            PCL.ModMain.FrmSetupUI.Reset();
                            this.ItemUI.Checked = true;
                        }

                        break;
                    }
                case (double)PCL.FormMain.PageSubType.SetupSystem:
                    {
                        if (PCL.ModMain.MyMsgBox("是否要初始化 其他 页面的所有设置？该操作不可撤销。", "初始化确认", Button2: "取消", IsWarn: true) == 1)
                        {
                            if (PCL.ModMain.FrmSetupSystem == null)
                                PCL.ModMain.FrmSetupSystem = new PageSetupSystem();
                            PCL.ModMain.FrmSetupSystem.Reset();
                            this.ItemSystem.Checked = true;
                        }

                        break;
                    }
            }
        }

    }
}