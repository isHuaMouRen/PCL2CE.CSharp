using System;
using System.Threading;
using System.Windows;
using Microsoft.VisualBasic;

namespace PCL
{
    public partial class PageLoginMs
    {
        private void BtnBack_Click(object sender, EventArgs e)
        {
            PCL.ModBase.RunInUi(() => PCL.ModMain.FrmLaunchLeft.RefreshPage(true));
        }
        private void BtnLogin_Click(object sender, EventArgs e)
        {
            this.BtnLogin.IsEnabled = false;
            this.BtnBack.Visibility = Visibility.Collapsed;
            this.BtnLogin.Text = "0%";
            PCL.ModBase.RunInNewThread(() =>
        {
            try
            {
                PCL.ModProfile.SelectedProfile = (PCL.ModProfile.McProfile)null;
                PCL.ModLaunch.McLoginMsLoader.Start(PCL.ModProfile.GetLoginData(PCL.ModLaunch.McLoginType.Ms), IsForceRestart: true);
                while (PCL.ModLaunch.McLoginMsLoader.State == PCL.ModBase.LoadState.Loading)
                {
                    PCL.ModBase.RunInUi(() => this.BtnLogin.Text = Math.Round(PCL.ModLaunch.McLoginMsLoader.Progress * 100d) + "%");
                    Thread.Sleep(50);
                }
                if (PCL.ModLaunch.McLoginMsLoader.State == PCL.ModBase.LoadState.Finished)
                {
                    PCL.ModBase.RunInUi(() => PCL.ModMain.FrmLaunchLeft.RefreshPage(true));
                }
                else if (PCL.ModLaunch.McLoginMsLoader.State == PCL.ModBase.LoadState.Aborted)
                {
                    throw new ThreadInterruptedException();
                }
                else if (PCL.ModLaunch.McLoginMsLoader.Error is null)
                {
                    throw new Exception("未知错误！");
                }
                else
                {
                    throw new Exception(PCL.ModLaunch.McLoginMsLoader.Error.Message, PCL.ModLaunch.McLoginMsLoader.Error);
                }
            }
            catch (ThreadInterruptedException ex)
            {
                PCL.ModMain.Hint("已取消登录！");
            }
            catch (Exception ex)
            {
                if (ex.Message == "$$")
                {
                }
                else if (ex.Message.StartsWith("$"))
                {
                    PCL.ModMain.Hint(ex.Message.TrimStart('$'), PCL.ModMain.HintType.Critical);
                }
                else if (ex is System.Security.Authentication.AuthenticationException && ex.Message.ContainsF("SSL/TLS"))
                {
                    PCL.ModBase.Log(ex, "正版登录验证失败，请考虑在 [设置 → 其他] 中关闭 [在正版登录时验证 SSL 证书]，然后再试。" + Constants.vbCrLf + Constants.vbCrLf + "原始错误信息：", PCL.ModBase.LogLevel.Msgbox);
                }
                else
                {
                    PCL.ModBase.Log(ex, "正版登录尝试失败", PCL.ModBase.LogLevel.Msgbox);
                }
            }
            finally
            {
                PCL.ModBase.RunInUi(() =>
        {
                    this.BtnLogin.IsEnabled = true;
                    this.BtnBack.Visibility = Visibility.Visible;
                    this.BtnLogin.Text = "登录";
                });
            }
        }, "Ms Login");
        }
    }
}