using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public partial class PageLoginProfile
    {
        public PageLoginProfile()
        {
            this.Loaded += (_, __) => Reload();
        }
        /// <summary>
    /// 刷新页面显示的所有信息。
    /// </summary>
        public void Reload()
        {
            RefreshProfileList();
            PCL.ModMain.FrmLoginProfileSkin = (PageLoginProfileSkin)null;
            // RunInNewThread(Sub()
            // Thread.Sleep(800)
            // RunInUi(Sub() FrmLaunchLeft.RefreshPage(True))
            // End Sub)
        }
        public ObservableCollection<ProfileItem> ProfileCollection { get; set; } = new ObservableCollection<ProfileItem>();
        public class ProfileItem
        {
            public string Info { get; private set; }
            public string Logo { get; private set; }
            public PCL.ModProfile.McProfile Profile { get; private set; }
            public string Username
            {
                get
                {
                    return Profile.Username;
                }
            }
            public ProfileItem(PCL.ModProfile.McProfile profile)
            {
                Profile = profile;
                Info = Conversions.ToString(PCL.ModProfile.GetProfileInfo(profile));
                string LogoPath = PCL.ModBase.PathTemp + $@"Cache\Skin\Head\{profile.SkinHeadId}.png";
                if (!(File.Exists(LogoPath) && !(new FileInfo(LogoPath).Length == 0L)))
                {
                    LogoPath = PCL.ModBase.Logo.IconButtonUser;
                }
                Logo = LogoPath;
            }
        }
        /// <summary>
    /// 刷新档案列表
    /// </summary>
        public void RefreshProfileList()
        {
            PCL.ModBase.Log("[Profile] 刷新档案列表");
            ProfileCollection.Clear();
            PCL.ModProfile.GetProfile();
            try
            {
                foreach (var Profile in PCL.ModProfile.ProfileList)
                    ProfileCollection.Add(new ProfileItem(Profile));
                PCL.ModBase.Log($"[Profile] 档案列表刷新完成");
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "读取档案列表失败", PCL.ModBase.LogLevel.Feedback);
            }
            if (!PCL.ModProfile.ProfileList.Any())
            {
                PCL.ModBase.Setup.Set("HintProfileSelect", true);
                this.HintCreate.Visibility = Visibility.Visible;
            }
            else
            {
                this.HintCreate.Visibility = Visibility.Collapsed;
            }
        }

        #region 控件
        private void SelectProfile(object sender, MouseButtonEventArgs e)
        {
            PCL.ModProfile.SelectedProfile = (PCL.ModProfile.McProfile)((PCL.MyListItem)sender).Tag;
            PCL.ModBase.Log($"[Profile] 选定档案: {((dynamic)sender).Tag.Username}, 以 {((dynamic)sender).Tag.Type} 方式验证");
            PCL.ModProfile.LastUsedProfile = PCL.ModProfile.ProfileList.IndexOf((PCL.ModProfile.McProfile)((dynamic)sender).Tag); // 获取当前档案的序号
            PCL.ModProfile.SaveProfile(); // 保存档案配置，确保切换后的档案被正确保存

            // 清除登录验证缓存，确保使用新档案的验证信息
            PCL.ModLaunch.McLoginMsLoader.State = PCL.ModBase.LoadState.Waiting;
            PCL.ModLaunch.McLoginAuthLoader.State = PCL.ModBase.LoadState.Waiting;
            PCL.ModLaunch.McLoginLegacyLoader.State = PCL.ModBase.LoadState.Waiting;

            PCL.ModBase.RunInUi(() =>
                {
                    PCL.ModMain.FrmLaunchLeft.RefreshPage(true);
                    PCL.ModMain.FrmLaunchLeft.BtnLaunch.IsEnabled = true;
                });
        }
        private void ProfileContMenuBuild(PCL.MyListItem sender, EventArgs e)
        {
            var BtnUUID = new PCL.MyIconButton() { Logo = PCL.ModBase.Logo.IconButtonInfo, ToolTip = "更改 UUID", Tag = sender.Tag };
            ToolTipService.SetPlacement(BtnUUID, System.Windows.Controls.Primitives.PlacementMode.Center);
            ToolTipService.SetVerticalOffset(BtnUUID, 30d);
            ToolTipService.SetHorizontalOffset(BtnUUID, 2d);
            BtnUUID.Click += this.EditProfileUuid;
            var BtnServerName = new PCL.MyIconButton() { Logo = PCL.ModBase.Logo.IconButtonInfo, ToolTip = "更改验证服务器名称", Tag = sender.Tag };
            ToolTipService.SetPlacement(BtnServerName, System.Windows.Controls.Primitives.PlacementMode.Center);
            ToolTipService.SetVerticalOffset(BtnServerName, 30d);
            ToolTipService.SetHorizontalOffset(BtnServerName, 2d);
            BtnServerName.Click += this.EditProfileServer;
            var BtnDelete = new PCL.MyIconButton() { Logo = PCL.ModBase.Logo.IconButtonDelete, ToolTip = "删除档案", Tag = sender.Tag };
            ToolTipService.SetPlacement(BtnDelete, System.Windows.Controls.Primitives.PlacementMode.Center);
            ToolTipService.SetVerticalOffset(BtnDelete, 30d);
            ToolTipService.SetHorizontalOffset(BtnDelete, 2d);
            BtnDelete.Click += this.DeleteProfile;
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(((dynamic)sender.Tag).Type, 0, false)))
            {
                sender.Buttons = new[] { BtnUUID, BtnDelete };
            }
            else if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(((dynamic)sender.Tag).Type, 3, false)))
            {
                sender.Buttons = new[] { BtnDelete };
            }
            else
            {
                sender.Buttons = new[] { BtnDelete };
            }
        }
        // 创建档案
        private void BtnNew_Click(object sender, EventArgs e)
        {
            PCL.ModBase.RunInNewThread(() =>
                {
                    PCL.ModProfile.CreateProfile();
                    PCL.ModBase.RunInUi(() => RefreshProfileList());
                });
        }
        // 编辑 UUID
        private void EditProfileUuid(object sender, EventArgs e)
        {
            PCL.ModProfile.EditOfflineUuid((PCL.ModProfile.McProfile)((dynamic)sender).Tag);
        }
        // 编辑验证服务器名称
        private void EditProfileServer(object sender, EventArgs e)
        {
            string Name = PCL.ModMain.MyMsgBoxInput("修改验证服务器名称", $"请输入新的验证服务器名称", Conversions.ToString(((dynamic)sender).Tag.ServerName));
            if (Name is not null)
            {
                PCL.ModProfile.EditAuthServerName((PCL.ModProfile.McProfile)((dynamic)sender).Tag, Name);
            }
        }
        // 删除档案
        private void DeleteProfile(object sender, EventArgs e)
        {
            if (PCL.ModMain.MyMsgBox($"你正在选择删除此档案，该操作无法撤销。{Constants.vbCrLf}确定继续？", "删除档案确认", "继续", "取消", IsWarn: true, ForceWait: true) == 2)
                return;
            PCL.ModProfile.RemoveProfile((PCL.ModProfile.McProfile)((dynamic)sender).Tag);
            PCL.ModBase.RunInUi(() => RefreshProfileList());
        }
        // 导入 / 导出档案
        private void BtnPort_Click()
        {
            PCL.ModProfile.MigrateProfile();
            PCL.ModBase.RunInUi(() => RefreshProfileList());
        }
        #endregion

    }
}