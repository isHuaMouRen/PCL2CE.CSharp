using System;
using System.Linq;
using System.Threading;
using System.Windows;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public partial class PageLinkSetup
    {

        private new bool IsLoaded = false;
        private bool IsFirstLoad = true;

        public PageLinkSetup()
        {
            this.Loaded += PageSetupLink_Loaded;
            this.Loaded += (_, __) => Reload();
        }
        private void PageSetupLink_Loaded(object sender, RoutedEventArgs e)
        {

            // 重复加载部分
            this.PanBack.ScrollToHome();

            // 非重复加载部分
            if (IsLoaded)
                return;
            IsLoaded = true;

            PCL.ModAnimation.AniControlEnabled += 1;
            Reload();
            PCL.ModAnimation.AniControlEnabled -= 1;

        }
        public void Reload()
        {
            this.TextLinkUsername.Text = Config.Link.Username;
            this.TextLinkRelay.Text = Config.Link.RelayServer;
            this.ComboRelayType.SelectedIndex = Config.Link.RelayType;
            this.ComboServerType.SelectedIndex = Config.Link.ServerType;
            this.CheckLatencyFirstMode.Checked = Config.Link.LatencyFirstMode;
            this.ComboPreferProtocol.SelectedIndex = (int)Config.Link.ProtocolPreference;
            this.CheckTryPunchSym.Checked = Config.Link.TryPunchSym;
            this.CheckEnableIPv6.Checked = Config.Link.EnableIPv6;
            this.CheckEnableCliOutput.Checked = Config.Link.EnableCliOutput;
            if (string.IsNullOrWhiteSpace(Config.Link.NaidRefreshToken))
            {
                this.CardLogged.Visibility = Visibility.Collapsed;
                this.CardNotLogged.Visibility = Visibility.Visible;
            }
            else
            {
                this.CardLogged.Visibility = Visibility.Visible;
                this.CardNotLogged.Visibility = Visibility.Collapsed;
                this.TextUsername.Text = "正在从 Natayark Network 获取账号信息...";
                this.TextStatus.Text = "";
                if (IsFirstLoad)
                {
                    ReloadNaidData();
                    IsFirstLoad = false;
                }
                else
                {
                    this.TextUsername.Text = $"已以 {NaidProfile.Username} 的身份登录至 Natayark Network";
                    this.TextStatus.Text = $"账号状态：{(NaidProfile.Status == 0 ? "正常" : "异常")} / {(NaidProfile.IsRealNamed ? "已完成实名验证" : "尚未进行实名验证")}";
                }
            }
            this.TextRelays.Text = "正在获取信息...";
            while (!(PageLinkLobby.LobbyAnnouncementLoader.State == PCL.ModBase.LoadState.Finished || PageLinkLobby.LobbyAnnouncementLoader.State == PCL.ModBase.LoadState.Failed))
                Thread.Sleep(500);
            if (ETRelay.RelayList.Count > 0)
            {
                this.TextRelays.Text = "";
                foreach (var Relay in ETRelay.RelayList)
                {
                    switch (((dynamic)Relay).Type)
                    {
                        case var @case when Operators.ConditionalCompareObjectEqual(@case, ETRelayType.Community, false):
                            {
                                this.TextRelays.Text += "[社区] ";
                                break;
                            }
                        case var case1 when Operators.ConditionalCompareObjectEqual(case1, ETRelayType.Selfhosted, false):
                            {
                                this.TextRelays.Text += "[自有] "; // ETRelayType.Custom
                                break;
                            }

                        default:
                            {
                                this.TextRelays.Text += "[自定义] ";
                                break;
                            }
                    }
                    this.TextRelays.Text = Conversions.ToString(this.TextRelays.Text + Operators.ConcatenateObject(((dynamic)Relay).Name, "，"));
                }
                this.TextRelays.Text = this.TextRelays.Text.BeforeLast("，");
            }
            else
            {
                this.TextRelays.Text = "暂无，你可能需要手动添加中继服务器";
            }
        }
        private void ReloadNaidData()
        {
            PCL.ModBase.RunInNewThread(() =>
                {
                    try
                    {
                        if (Convert.ToDateTime(Config.Link.NaidRefreshExpireTime).CompareTo(DateTime.Now) < 0)
                        {
                            PCL.ModBase.Setup.Set("LinkNaidRefreshToken", "");
                            PCL.ModMain.Hint("Natayark ID 令牌已过期，请重新登录", PCL.ModMain.HintType.Critical);
                            return;
                        }
                        else
                        {
                            GetNaidData(Config.Link.NaidRefreshToken, true);
                        }
                        while (string.IsNullOrWhiteSpace(NaidProfile.Username))
                            Thread.Sleep(1000);
                        PCL.ModBase.RunInUi(() =>
         {
                            this.TextUsername.Text = $"已以 {NaidProfile.Username} 的身份登录至 Natayark Network";
                            this.TextStatus.Text = $"账号状态：{(NaidProfile.Status == 0 ? "正常" : "异常")}{(NaidProfile.IsRealNamed ? " / 已完成实名验证" : RequiresRealName ? " / 未完成实名验证" : null)}";
                            this.CardLogged.Visibility = Visibility.Visible;
                            this.CardNotLogged.Visibility = Visibility.Collapsed;
                        });
                    }
                    catch (Exception ex)
                    {
                        PCL.ModBase.Log("[Link] 刷新 Natayark ID 信息失败，需要重新登录");
                        PCL.ModBase.RunInUi(() =>
         {
                            this.CardLogged.Visibility = Visibility.Collapsed;
                            this.CardNotLogged.Visibility = Visibility.Visible;
                        });
                    }
                });
        }
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (!(PageLinkLobby.LobbyAnnouncementLoader.State == PCL.ModBase.LoadState.Finished || PageLinkLobby.LobbyAnnouncementLoader.State == PCL.ModBase.LoadState.Failed))
            {
                PCL.ModMain.Hint("正在拉取大厅公告，请稍后再试...");
                return;
            }
            if (!IsLobbyAvailable)
            {
                PCL.ModMain.Hint("大厅功能暂不可用，请稍后再试", PCL.ModMain.HintType.Critical);
                return;
            }
            if (PCL.ModMain.MyMsgBox($"PCL 将会打开一个登录页面，请在浏览器中完成登录操作，然后回到启动器继续操作。", "登录至 Natayark Network", "继续", "取消") == 1)
            {
                this.BtnLogin.Visibility = Visibility.Collapsed;
                this.BtnRegister.Visibility = Visibility.Collapsed;
                this.BtnCancel.Visibility = Visibility.Visible;
                this.TextLogin.Text = "请在浏览器中完成登录，然后回到启动器中继续...";
                PCL.ModWebServer.StartNaidAuthorize();
            }
        }
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.BtnLogin.Visibility = Visibility.Visible;
            this.BtnRegister.Visibility = Visibility.Visible;
            this.BtnCancel.Visibility = Visibility.Collapsed;
            this.TextLogin.Text = "登录至 Natayark Network 以使用大厅等在线服务";
            PCL.ModWebServer.DisposeWebServer("oauth/NatayarkID");
            PCL.ModMain.Hint("已取消登录！");
        }
        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (PCL.ModMain.MyMsgBox("你确定要退出登录吗？", "退出登录", "确定", "取消") == 1)
            {
                Config.Link.NaidRefreshTokenConfig.Reset();
                this.BtnLogin.Visibility = Visibility.Visible;
                this.BtnRegister.Visibility = Visibility.Visible;
                this.BtnCancel.Visibility = Visibility.Collapsed;
                this.TextLogin.Text = "登录至 Natayark Network 以使用大厅等在线服务";
                Reload();
                PCL.ModBase.Log("[Link] 已退出登录 Natayark Network");
                PCL.ModMain.Hint("已退出登录！", PCL.ModMain.HintType.Finish, false);
            }
        }
        private void BtnQuit_Click(object sender, RoutedEventArgs e)
        {
            if (PCL.ModMain.MyMsgBox("你确定要撤销联机协议授权吗？", "撤销授权确认", "确定", "取消", IsWarn: true) == 1)
            {
                Config.Link.NaidRefreshTokenConfig.Reset();
                Config.Link.LinkEulaConfig.Reset();
                PCL.ModBase.RunInUi(() =>
                    {
                        PCL.ModMain.FrmLinkLeft.PageChange(PCL.FormMain.PageSubType.LinkLobby);
                        PCL.ModMain.FrmLinkLeft.ItemLobby.SetChecked(true, false, false);
                        PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData() { Page = PCL.FormMain.PageType.Launch });
                        PCL.ModMain.FrmLinkLobby = (PageLinkLobby)null;
                    });
                PCL.ModMain.Hint("联机功能已停用！");
            }
        }
        // 初始化
        public void Reset()
        {
            try
            {
                Config.Link.UsernameConfig.Reset();
                Config.Link.RelayServerConfig.Reset();
                Config.Link.RelayTypeConfig.Reset();
                Config.Link.ServerTypeConfig.Reset();
                Config.Link.LatencyFirstModeConfig.Reset();
                Config.Link.ProtocolPreferenceConfig.Reset();
                Config.Link.TryPunchSymConfig.Reset();
                Config.Link.EnableIPv6Config.Reset();

                PCL.ModBase.Log("[Setup] 已初始化联机页设置");
                PCL.ModMain.Hint("已初始化联机页设置！", PCL.ModMain.HintType.Finish, false);
                Reload();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "初始化联机页设置失败", PCL.ModBase.LogLevel.Msgbox);
            }

            Reload();
        }

        // 将控件改变路由到设置改变
        private static void TextBoxChange(PCL.MyTextBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Text);
        }
        private static void ComboBoxChange(PCL.MyComboBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex);
        }
        private static void CheckBoxChange(PCL.MyCheckBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Checked);
        }
        private static void LinkProtocolPerferenceChange(PCL.MyComboBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
            {
                try
                {
                    LinkProtocolPreference selection = (LinkProtocolPreference)sender.SelectedIndex;
                    Config.Link.ProtocolPreference = selection;
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "改变配置项失败", PCL.ModBase.LogLevel.Hint);
                }
            }
        }

    }
}