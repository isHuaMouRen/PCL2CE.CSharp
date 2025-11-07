using System;
using System.Windows;
using Microsoft.VisualBasic;

namespace PCL
{
    public partial class PageLoginOffline
    {
        private void BtnBack_Click(object sender, EventArgs e)
        {
            PCL.ModBase.RunInUi(() => PCL.ModMain.FrmLaunchLeft.RefreshPage(true));
        }
        private void RadioCustomUuid_Checked()
        {
            if (this.RadioUuidCustom.Checked)
            {
                this.TextUuidTitle.Visibility = Visibility.Visible;
                this.TextUuid.Visibility = Visibility.Visible;
            }
            else
            {
                this.TextUuidTitle.Visibility = Visibility.Collapsed;
                this.TextUuid.Visibility = Visibility.Collapsed;
            }
        }
        private void BtnLogin_Click(object sender, EventArgs e)
        {
            // 玩家 ID 输入检查
            string Username = this.TextName.Text;
            string UsernameValidateResult = new PCL.ValidateRegex("^[A-z0-9_]{3,16}$").Validate(Username);
            if (!string.IsNullOrEmpty(UsernameValidateResult))
            {
                if (PCL.ModMain.MyMsgBox($"你输入的玩家 ID 不符合标准（3 - 16 位，只可以包含英文字母、数字与下划线），可能导致部分版本的游戏无法启动或发生错误。{Constants.vbCrLf}强烈建议使用规范的玩家 ID！{Constants.vbCrLf}如果你坚持，仍然可以继续创建档案。", "玩家 ID 不符合规范", "继续", "取消", IsWarn: true, ForceWait: true) == 2)
                    return;
            }
            // UUID
            string UserUuid = null;
            if (this.RadioUuidCustom.Checked)
            {
                // 自定义输入检查
                string UuidInput = this.TextUuid.Text.Replace("-", "");
                string UuidValidateResult = new PCL.ValidateRegex("^[a-fA-F0-9]{32}$").Validate(UuidInput);
                if (this.RadioUuidCustom.Checked && !string.IsNullOrEmpty(UuidValidateResult))
                {
                    PCL.ModMain.Hint("UUID 不符合要求：" + UuidValidateResult, PCL.ModMain.HintType.Critical);
                    return;
                }
                UserUuid = UuidInput;
            }
            else if (this.RadioUuidLegacy.Checked)
            {
                UserUuid = PCL.ModProfile.GetOfflineUuid(Username, isLegacy: true);
            }
            else
            {
                UserUuid = PCL.ModProfile.GetOfflineUuid(Username);
            }
            // 创建档案
            var NewProfile = new PCL.ModProfile.McProfile()
            {
                Type = PCL.ModLaunch.McLoginType.Legacy,
                Uuid = UserUuid,
                Username = Username,
                Desc = ""
            };
            PCL.ModProfile.ProfileList.Add(NewProfile);
            PCL.ModProfile.SaveProfile();
            PCL.ModProfile.SelectedProfile = NewProfile;
            PCL.ModProfile.IsCreatingProfile = false;
            PCL.ModMain.Hint("档案新建成功！", PCL.ModMain.HintType.Finish);
            PCL.ModBase.RunInUi(() => PCL.ModMain.FrmLaunchLeft.RefreshPage(true));
        }
    }
}