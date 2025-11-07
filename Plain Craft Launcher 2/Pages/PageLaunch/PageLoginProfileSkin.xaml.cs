using System;
using System.Windows;
using System.Windows.Input;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{
    public partial class PageLoginProfileSkin
    {
        public PageLoginProfileSkin()
        {
            this.InitializeComponent();
            this.Loaded += (_, __) => Reload();
        }

        /// <summary>
    /// 刷新页面显示的所有信息。
    /// </summary>
        public void Reload()
        {
            PCL.ModBase.Log("[Profile] 刷新档案界面");
            this.Skin.Clear();
            if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Ms)
            {
                this.BtnEdit.Visibility = Visibility.Visible;
                PCL.ModBase.Log("[Profile] 使用正版皮肤加载器");
                this.Skin.Loader = PageLaunchLeft.SkinMs;
            }
            else if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Auth)
            {
                this.BtnEdit.Visibility = Visibility.Visible;
                PCL.ModBase.Log("[Profile] 使用 Authlib 皮肤加载器");
                this.Skin.Loader = PageLaunchLeft.SkinAuth;
            }
            else
            {
                this.BtnEdit.Visibility = Visibility.Collapsed;
                PCL.ModBase.Log("[Profile] 使用离线皮肤加载器");
                this.Skin.Loader = PageLaunchLeft.SkinLegacy;
            }
            this.Skin.Loader.Start(IsForceRestart: true);
            this.TextName.Text = PCL.ModProfile.SelectedProfile.Username;
            this.TextType.Text = Conversions.ToString(PCL.ModProfile.GetProfileInfo(PCL.ModProfile.SelectedProfile));
        }

        #region 控制与编辑
        // 显示 / 隐藏控制
        private void ShowPanel(object sender, MouseEventArgs e)
        {
            PCL.ModAnimation.AniStart(PCL.ModAnimation.AaOpacity(this.PanButtons, 1d - this.PanButtons.Opacity, 120), "PageLoginProfileSkin Button");
        }
        private void HidePanel()
        {
            if (this.BtnEdit.ContextMenu.IsOpen || this.BtnSkin.ContextMenu.IsOpen || this.PanData.IsMouseOver)
                return;
            PCL.ModAnimation.AniStart(PCL.ModAnimation.AaOpacity(this.PanButtons, -this.PanButtons.Opacity, 120), "PageLoginProfileSkin Button");
        }
        private void MenuAccountOptions_Closed(object sender, RoutedEventArgs e)
        {
            HidePanel();
        }
        // 皮肤与披风子菜单
        private void BtnSkin_Click(object sender, RoutedEventArgs e)
        {
            this.BtnSkin.ContextMenu.IsOpen = true;
        }
        // 账号信息子菜单
        private void BtnEdit_Click(object sender, EventArgs e)
        {
            this.BtnEdit.ContextMenu.IsOpen = true;
        }
        // 修改密码
        private void BtnEditPassword_Click(object sender, RoutedEventArgs e)
        {
            if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Ms)
            {
                PCL.ModBase.OpenWebsite("https://account.live.com/password/Change");
            }
            else if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Auth)
            {
                string Server = PCL.ModProfile.SelectedProfile.Server;
                PCL.ModBase.OpenWebsite(Server.ToString().Replace("/api/yggdrasil/authserver" + (Server.EndsWithF("/") ? "/" : ""), "/user/profile"));
            }
            else
            {
                PCL.ModMain.Hint("当前档案不支持修改密码！");
            }
        }
        // 修改 ID
        private void BtnEditName_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModProfile.EditProfileId();
        }
        // 选择档案
        private void ChangeProfile(object sender, EventArgs e)
        {
            PCL.ModProfile.SelectedProfile = (PCL.ModProfile.McProfile)null;
            PCL.ModBase.RunInUi(() =>
                {
                    PCL.ModMain.FrmLaunchLeft.RefreshPage(true);
                    PCL.ModMain.FrmLaunchLeft.BtnLaunch.IsEnabled = false;
                });
        }
        // 修改皮肤
        private void Skin_Click(object sender, RoutedEventArgs e)
        {
            if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Ms)
            {
                PCL.ModProfile.ChangeSkinMs();
            }
            else if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Auth)
            {
                PCL.ModBase.OpenWebsite(PCL.ModProfile.SelectedProfile.Server.BeforeFirst("api/yggdrasil/authserver") + "user/closet");
            }
            else
            {
                PCL.ModMain.Hint("当前档案不支持修改皮肤！");
            }
        }
        // 保存皮肤
        private void BtnSkinSave_Click(object sender, RoutedEventArgs e)
        {
            this.Skin.BtnSkinSave_Click();
        }
        // 刷新皮肤
        private void BtnSkinRefresh_Click(object sender, RoutedEventArgs e)
        {
            this.Skin.RefreshClick();
        }
        // 修改披风
        private void BtnSkinCape_Click(object sender, RoutedEventArgs e)
        {
            if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Ms)
            {
                this.Skin.BtnSkinCape_Click();
            }
            else if (PCL.ModProfile.SelectedProfile.Type == PCL.ModLaunch.McLoginType.Auth)
            {
                PCL.ModBase.OpenWebsite(PCL.ModProfile.SelectedProfile.Server.BeforeFirst("api/yggdrasil/authserver") + "user/closet");
            }
            else
            {
                PCL.ModMain.Hint("当前档案不支持修改披风！");
            }
        }
        #endregion
    }
}