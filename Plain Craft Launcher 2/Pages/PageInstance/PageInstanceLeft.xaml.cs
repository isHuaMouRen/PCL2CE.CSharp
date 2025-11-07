using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public partial class PageInstanceLeft : PCL.IRefreshable
    {

        /// <summary>
    /// 当前显示设置的 MC 实例。
    /// </summary>
        public static PCL.ModMinecraft.McInstance Instance = (PCL.ModMinecraft.McInstance)null;

        public PageInstanceLeft()
        {
            this.Loaded += (_, __) => RefreshModDisabled();
        }

        public void RefreshModDisabled()
        {
            if (Instance is not null && Instance.Modable)
            {
                this.ItemMod.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionMod")) ? Visibility.Collapsed : Visibility.Visible;
                this.ItemModDisabled.Visibility = Visibility.Collapsed;
            }
            else
            {
                this.ItemMod.Visibility = Visibility.Collapsed;
                this.ItemModDisabled.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionMod")) ? Visibility.Collapsed : Visibility.Visible;
            }
            // 功能隐藏
            if (!PageSetupUI.HiddenForceShow)
            {
                int DisableCount = 0;
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenVersionSave")))
                    DisableCount += 1;
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenVersionScreenshot")))
                    DisableCount += 1;
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenVersionMod")))
                    DisableCount += 1;
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenVersionResourcePack")))
                    DisableCount += 1;
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenVersionShader")))
                    DisableCount += 1;
                if (Conversions.ToBoolean(PCL.ModBase.Setup.Get("UiHiddenVersionSchematic")))
                    DisableCount += 1;
                if (Config.UI.Hide.InstanceServer)
                    DisableCount += 1;
                if (DisableCount == 6)
                {
                    this.TextResource.Visibility = Visibility.Collapsed;
                }
                else
                {
                    this.TextResource.Visibility = Visibility.Visible;
                }
            }
            else
            {
                this.TextResource.Visibility = Visibility.Visible;
            }
            this.ItemInstall.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionEdit")) ? Visibility.Collapsed : Visibility.Visible;
            this.ItemExport.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionExport")) ? Visibility.Collapsed : Visibility.Visible;
            this.ItemWorld.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionSave")) ? Visibility.Collapsed : Visibility.Visible;
            this.ItemScreenshot.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionScreenshot")) ? Visibility.Collapsed : Visibility.Visible;
            this.ItemResourcePack.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionResourcePack")) ? Visibility.Collapsed : Visibility.Visible;
            this.ItemShader.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionShader")) ? Visibility.Collapsed : Visibility.Visible;
            this.ItemSchematic.Visibility = Conversions.ToBoolean(!PageSetupUI.HiddenForceShow && PCL.ModBase.Setup.Get("UiHiddenVersionSchematic")) ? Visibility.Collapsed : Visibility.Visible;
            this.ItemServer.Visibility = !PageSetupUI.HiddenForceShow && Config.UI.Hide.InstanceServer ? Visibility.Collapsed : Visibility.Visible;
        }

        #region 页面切换

        /// <summary>
    /// 当前页面的编号。从 0 开始计算。
    /// </summary>
        public PCL.FormMain.PageSubType PageID = PCL.FormMain.PageSubType.Default;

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
                case PCL.FormMain.PageSubType.VersionOverall:
                    {
                        if (PCL.ModMain.FrmInstanceOverall is null)
                            PCL.ModMain.FrmInstanceOverall = new PageInstanceOverall();
                        return PCL.ModMain.FrmInstanceOverall;
                    }
                case PCL.FormMain.PageSubType.VersionMod:
                    {
                        if (PCL.ModMain.FrmInstanceMod is null)
                            PCL.ModMain.FrmInstanceMod = new PageInstanceCompResource(PCL.ModComp.CompType.Mod);
                        return PCL.ModMain.FrmInstanceMod;
                    }
                case PCL.FormMain.PageSubType.VersionModDisabled:
                    {
                        if (PCL.ModMain.FrmInstanceModDisabled is null)
                            PCL.ModMain.FrmInstanceModDisabled = new PageInstanceModDisabled();
                        return PCL.ModMain.FrmInstanceModDisabled;
                    }
                case PCL.FormMain.PageSubType.VersionSetup:
                    {
                        if (PCL.ModMain.FrmInstanceSetup == null)
                            PCL.ModMain.FrmInstanceSetup = new PageInstanceSetup();
                        return PCL.ModMain.FrmInstanceSetup;
                    }
                case PCL.FormMain.PageSubType.VersionWorld:
                    {
                        if (PCL.ModMain.FrmInstanceSaves is null)
                            PCL.ModMain.FrmInstanceSaves = new PageInstanceSaves();
                        return PCL.ModMain.FrmInstanceSaves;
                    }
                case PCL.FormMain.PageSubType.VersionScreenshot:
                    {
                        if (PCL.ModMain.FrmInstanceScreenshot is null)
                            PCL.ModMain.FrmInstanceScreenshot = new PageInstanceScreenshot();
                        return PCL.ModMain.FrmInstanceScreenshot;
                    }
                case PCL.FormMain.PageSubType.VersionResourcePack:
                    {
                        if (PCL.ModMain.FrmInstanceResourcePack is null)
                            PCL.ModMain.FrmInstanceResourcePack = new PageInstanceCompResource(PCL.ModComp.CompType.ResourcePack);
                        return PCL.ModMain.FrmInstanceResourcePack;
                    }
                case PCL.FormMain.PageSubType.VersionShader:
                    {
                        if (PCL.ModMain.FrmInstanceShader is null)
                            PCL.ModMain.FrmInstanceShader = new PageInstanceCompResource(PCL.ModComp.CompType.Shader);
                        return PCL.ModMain.FrmInstanceShader;
                    }
                case PCL.FormMain.PageSubType.VersionSchematic:
                    {
                        if (PCL.ModMain.FrmInstanceSchematic is null)
                            PCL.ModMain.FrmInstanceSchematic = new PageInstanceCompResource(PCL.ModComp.CompType.Schematic);
                        return PCL.ModMain.FrmInstanceSchematic;
                    }
                case PCL.FormMain.PageSubType.VersionInstall:
                    {
                        if (PCL.ModMain.FrmInstanceInstall is null)
                            PCL.ModMain.FrmInstanceInstall = new PageInstanceInstall();
                        return PCL.ModMain.FrmInstanceInstall;
                    }
                case PCL.FormMain.PageSubType.VersionExport:
                    {
                        if (PCL.ModMain.FrmInstanceExport is null)
                            PCL.ModMain.FrmInstanceExport = new PageInstanceExport();
                        return PCL.ModMain.FrmInstanceExport;
                    }
                case PCL.FormMain.PageSubType.VersionServer:
                    {
                        if (PCL.ModMain.FrmInstanceServer is null)
                            PCL.ModMain.FrmInstanceServer = new PageInstanceServer();
                        return PCL.ModMain.FrmInstanceServer;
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

        #endregion

        private void RefreshButton_Click(object sender, EventArgs e) // 由边栏按钮匿名调用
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
                case PCL.FormMain.PageSubType.VersionMod:
                    {
                        PageInstanceCompResource.Refresh(PCL.ModComp.CompType.Mod);
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionScreenshot:
                    {
                        PageInstanceScreenshot.Refresh();
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionWorld:
                    {
                        PageInstanceSaves.Refresh();
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionResourcePack:
                    {
                        PageInstanceCompResource.Refresh(PCL.ModComp.CompType.ResourcePack);
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionShader:
                    {
                        PageInstanceCompResource.Refresh(PCL.ModComp.CompType.Shader);
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionSchematic:
                    {
                        PageInstanceCompResource.Refresh(PCL.ModComp.CompType.Schematic);
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionInstall:
                    {
                        PCL.ModDownload.DlClientListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlOptiFineListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlForgeListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlNeoForgeListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlLiteLoaderListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlFabricListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlFabricApiLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlQuiltListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlQSLLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlOptiFabricLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlLabyModListLoader.Start(IsForceRestart: true);
                        this.ItemInstall.Checked = true;
                        PCL.ModMain.FrmInstanceInstall.GetCurrentInfo();
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionExport:
                    {
                        if (PCL.ModMain.FrmInstanceExport is not null)
                            PCL.ModMain.FrmInstanceExport.RefreshAll();
                        this.ItemExport.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.VersionServer:
                    {
                        if (PCL.ModMain.FrmInstanceServer is not null)
                            PCL.ModMain.FrmInstanceServer.RefreshServers();
                        this.ItemServer.Checked = true;
                        break;
                    }
            }
        }

        public void Reset(object sender, EventArgs e)
        {
            if (PCL.ModMain.MyMsgBox("是否要初始化该实例的实例独立设置？该操作不可撤销。", "初始化确认", Button2: "取消", IsWarn: true) == 1)
            {
                if (PCL.ModMain.FrmInstanceSetup == null)
                    PCL.ModMain.FrmInstanceSetup = new PageInstanceSetup();
                PCL.ModMain.FrmInstanceSetup.Reset();
                this.ItemSetup.Checked = true;
            }
        }

    }
}