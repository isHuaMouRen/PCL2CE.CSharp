using System;
using System.Windows.Controls;
using System.Windows.Input;

namespace PCL
{
    public partial class PageDownloadLeft : PCL.IRefreshable
    {

        #region 页面切换

        /// <summary>
    /// 当前页面的编号。
    /// </summary>
        public PCL.FormMain.PageSubType PageID = PCL.FormMain.PageSubType.DownloadInstall;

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
                case PCL.FormMain.PageSubType.DownloadInstall:
                    {
                        if (PCL.ModMain.FrmDownloadInstall is null)
                            PCL.ModMain.FrmDownloadInstall = new PageDownloadInstall();
                        return PCL.ModMain.FrmDownloadInstall;
                    }
                case PCL.FormMain.PageSubType.DownloadMod:
                    {
                        if (PCL.ModMain.FrmDownloadMod is null)
                            PCL.ModMain.FrmDownloadMod = new PageDownloadMod();
                        return PCL.ModMain.FrmDownloadMod;
                    }
                case PCL.FormMain.PageSubType.DownloadPack:
                    {
                        if (PCL.ModMain.FrmDownloadPack is null)
                            PCL.ModMain.FrmDownloadPack = new PageDownloadPack();
                        return PCL.ModMain.FrmDownloadPack;
                    }
                case PCL.FormMain.PageSubType.DownloadDataPack:
                    {
                        if (PCL.ModMain.FrmDownloadDataPack is null)
                            PCL.ModMain.FrmDownloadDataPack = new PageDownloadDataPack();
                        return PCL.ModMain.FrmDownloadDataPack;
                    }
                case PCL.FormMain.PageSubType.DownloadResourcePack:
                    {
                        if (PCL.ModMain.FrmDownloadResourcePack is null)
                            PCL.ModMain.FrmDownloadResourcePack = new PageDownloadResourcePack();
                        return PCL.ModMain.FrmDownloadResourcePack;
                    }
                case PCL.FormMain.PageSubType.DownloadShader:
                    {
                        if (PCL.ModMain.FrmDownloadShader is null)
                            PCL.ModMain.FrmDownloadShader = new PageDownloadShader();
                        return PCL.ModMain.FrmDownloadShader;
                    }
                case PCL.FormMain.PageSubType.DownloadWorld:
                    {
                        if (PCL.ModMain.FrmDownloadWorld is null)
                            PCL.ModMain.FrmDownloadWorld = new PageDownloadWorld();
                        return PCL.ModMain.FrmDownloadWorld;
                    }
                case PCL.FormMain.PageSubType.DownloadCompFavorites:
                    {
                        if (PCL.ModMain.FrmDownloadCompFavorites is null)
                            PCL.ModMain.FrmDownloadCompFavorites = new PageDownloadCompFavorites();
                        return PCL.ModMain.FrmDownloadCompFavorites;
                    }

                default:
                    {
                        throw new Exception("未知的下载子页面种类：" + ((int)ID).ToString());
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

        // 强制刷新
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
                case PCL.FormMain.PageSubType.DownloadInstall:
                    {
                        PCL.ModDownload.DlClientListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlOptiFineListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlForgeListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlNeoForgeListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlCleanroomListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlLiteLoaderListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlFabricListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlLegacyFabricListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlFabricApiLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlLegacyFabricApiLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlQuiltListLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlQSLLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlOptiFabricLoader.Start(IsForceRestart: true);
                        PCL.ModDownload.DlLabyModListLoader.Start(IsForceRestart: true);
                        this.ItemInstall.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.DownloadMod:
                    {
                        PCL.ModComp.CompProjectCache.Clear();
                        PCL.ModComp.CompFilesCache.Clear();
                        if (PCL.ModMain.FrmDownloadMod is not null)
                        {
                            PCL.ModMain.FrmDownloadMod.Content.Storage = new PCL.ModComp.CompProjectStorage();
                            PCL.ModMain.FrmDownloadMod.Content.Page = 0;
                            PCL.ModMain.FrmDownloadMod.PageLoaderRestart();
                        }
                        this.ItemMod.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.DownloadPack:
                    {
                        PCL.ModComp.CompProjectCache.Clear();
                        PCL.ModComp.CompFilesCache.Clear();
                        if (PCL.ModMain.FrmDownloadPack is not null)
                        {
                            PCL.ModMain.FrmDownloadPack.Content.Storage = new PCL.ModComp.CompProjectStorage();
                            PCL.ModMain.FrmDownloadPack.Content.Page = 0;
                            PCL.ModMain.FrmDownloadPack.PageLoaderRestart();
                        }
                        this.ItemPack.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.DownloadDataPack:
                    {
                        PCL.ModComp.CompProjectCache.Clear();
                        PCL.ModComp.CompFilesCache.Clear();
                        if (PCL.ModMain.FrmDownloadDataPack is not null)
                        {
                            PCL.ModMain.FrmDownloadDataPack.Content.Storage = new PCL.ModComp.CompProjectStorage();
                            PCL.ModMain.FrmDownloadDataPack.Content.Page = 0;
                            PCL.ModMain.FrmDownloadDataPack.PageLoaderRestart();
                        }
                        this.ItemDataPack.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.DownloadResourcePack:
                    {
                        PCL.ModComp.CompProjectCache.Clear();
                        PCL.ModComp.CompFilesCache.Clear();
                        if (PCL.ModMain.FrmDownloadResourcePack is not null)
                        {
                            PCL.ModMain.FrmDownloadResourcePack.Content.Storage = new PCL.ModComp.CompProjectStorage();
                            PCL.ModMain.FrmDownloadResourcePack.Content.Page = 0;
                            PCL.ModMain.FrmDownloadResourcePack.PageLoaderRestart();
                        }
                        this.ItemResourcePack.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.DownloadShader:
                    {
                        PCL.ModComp.CompProjectCache.Clear();
                        PCL.ModComp.CompFilesCache.Clear();
                        if (PCL.ModMain.FrmDownloadShader is not null)
                        {
                            PCL.ModMain.FrmDownloadShader.Content.Storage = new PCL.ModComp.CompProjectStorage();
                            PCL.ModMain.FrmDownloadShader.Content.Page = 0;
                            PCL.ModMain.FrmDownloadShader.PageLoaderRestart();
                        }
                        this.ItemShader.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.DownloadWorld:
                    {
                        PCL.ModComp.CompProjectCache.Clear();
                        PCL.ModComp.CompFilesCache.Clear();
                        if (PCL.ModMain.FrmDownloadWorld is not null)
                        {
                            PCL.ModMain.FrmDownloadWorld.Content.Storage = new PCL.ModComp.CompProjectStorage();
                            PCL.ModMain.FrmDownloadWorld.Content.Page = 0;
                            PCL.ModMain.FrmDownloadWorld.PageLoaderRestart();
                        }
                        this.ItemWorld.Checked = true;
                        break;
                    }
                case PCL.FormMain.PageSubType.DownloadCompFavorites:
                    {
                        if (PCL.ModMain.FrmDownloadCompFavorites is not null)
                            PCL.ModMain.FrmDownloadCompFavorites.PageLoaderRestart();
                        this.ItemFavorites.Checked = true;
                        break;
                    }
            }
            PCL.ModMain.Hint("正在刷新……", Log: false);
        }

        // 点击返回
        private void ItemInstall_Click(object sender, MouseButtonEventArgs e)
        {
            if (!this.ItemInstall.Checked)
                return;
            PCL.ModMain.FrmDownloadInstall.ExitSelectPage();
        }

    }
}