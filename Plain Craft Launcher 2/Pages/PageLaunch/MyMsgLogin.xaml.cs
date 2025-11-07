using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public class MyMsgLogin
    {
        private JObject Data;
        private string UserCode; // 需要用户在网页上输入的设备代码
        private string DeviceCode; // 用于轮询的设备代码
        private string Website; // 验证网页的网址
        private string OAuthUrl = ""; // OAuth 轮询验证地址


        #region 弹窗

        private readonly PCL.ModMain.MyMsgBoxConverter MyConverter;
        private readonly int Uuid = PCL.ModBase.GetUuid();

        public MyMsgLogin(PCL.ModMain.MyMsgBoxConverter Converter)
        {
            try
            {
                InitializeComponent();
                Btn1.Name = Btn1.Name + PCL.ModBase.GetUuid();
                Btn2.Name = Btn2.Name + PCL.ModBase.GetUuid();
                Btn3.Name = Btn3.Name + PCL.ModBase.GetUuid();
                MyConverter = Converter;
                ShapeLine.StrokeThickness = PCL.ModBase.GetWPFSize(1d);
                Data = (JObject)Converter.Content;
                OAuthUrl = Conversions.ToString(Converter.AuthUrl);
                Init();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "正版验证弹窗初始化失败", PCL.ModBase.LogLevel.Hint);
            }

            base.Loaded += Load;
        }

        private void Load(object sender, EventArgs e)
        {
            try
            {
                // 动画
                Opacity = 0;
                AniStart(AaColor(PCL.ModMain.FrmMain.PanMsgBackground, BlurBorder.BackgroundProperty, (MyConverter.IsWarn ? new PCL.ModBase.MyColor(140d, 80d, 0d, 0d) : new PCL.ModBase.MyColor(90d, 0d, 0d, 0d)) - PCL.ModMain.FrmMain.PanMsgBackground.Background, 200), "PanMsgBackground Background");
                AniStart(new[] { PCL.ModAnimation.AaOpacity(this, 1d, 120, 60), AaDouble(i => TransformPos.Y = (object)(TransformPos.Y + i), -TransformPos.Y, 300, 60, new PCL.ModAnimation.AniEaseOutBack(PCL.ModAnimation.AniEasePower.Weak)), AaDouble(i => TransformRotate.Angle = (object)(TransformRotate.Angle + i), -TransformRotate.Angle, 300, 60, new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak)) }, "MyMsgBox " + Uuid);
                // 记录日志
                PCL.ModBase.Log("[Control] 正版验证弹窗：" + LabTitle.Text + Constants.vbCrLf + LabCaption.Text);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "正版验证弹窗加载失败", PCL.ModBase.LogLevel.Hint);
            }
        }
        private void Close()
        {
            // 动画
            AniStart(new[] { PCL.ModAnimation.AaCode(() => { if (!PCL.ModMain.WaitingMyMsgBox.Any()) { AniStart(AaColor(PCL.ModMain.FrmMain.PanMsgBackground, BlurBorder.BackgroundProperty, new PCL.ModBase.MyColor(0d, 0d, 0d, 0d) - PCL.ModMain.FrmMain.PanMsgBackground.Background, 200, Ease: new PCL.ModAnimation.AniEaseOutFluent(PCL.ModAnimation.AniEasePower.Weak))); } }, 30), PCL.ModAnimation.AaOpacity(this, -Opacity, 80, 20), AaDouble(i => TransformPos.Y = (object)(TransformPos.Y + i), 20 - TransformPos.Y, 150, 0, new PCL.ModAnimation.AniEaseOutFluent()), AaDouble(i => TransformRotate.Angle = (object)(TransformRotate.Angle + i), 6 - TransformRotate.Angle, 150, 0, new PCL.ModAnimation.AniEaseInFluent(PCL.ModAnimation.AniEasePower.Weak)), PCL.ModAnimation.AaCode(() => ((Grid)Parent).Children.Remove(this), After: true) }, "MyMsgBox " + Uuid);
        }

        // 实现回车和 Esc 的接口（#4857）
        public void Btn1_Click()
        {
        }
        public void Btn3_Click()
        {
            Finished(new ThreadInterruptedException());
        }

        private void Drag(object sender, MouseButtonEventArgs e)
        {
            // On Error Resume Next
            if (e.GetPosition(ShapeLine).Y <= 2)
                PCL.ModMain.FrmMain.DragMove();
        }

        #endregion

        private void Finished(object Result)
        {
            if (MyConverter.IsExited)
                return;
            MyConverter.IsExited = true;
            MyConverter.Result = Result;
            PCL.ModBase.RunInUi(this.Close);
            Thread.Sleep(200);
            PCL.ModMain.FrmMain.ShowWindowToTop();
        }

        private void Init()
        {
            UserCode = (string)Data["user_code"];
            DeviceCode = (string)Data["device_code"];
            PCL.ModBase.ClipboardSet(DeviceCode);
            if (Data["verification_uri_complete"] is not null)
            {
                Website = (string)Data["verification_uri_complete"];
                LabCaption.Text = $"登录网页将自动开启，授权码将自动填充。" + Constants.vbCrLf + Constants.vbCrLf + $"如果网络环境不佳，网页可能一直加载不出来，届时请使用 VPN 并重试。" + Constants.vbCrLf + $"如果没有自动填充，请在页面内粘贴此授权码 {UserCode} （将自动复制）" + Constants.vbCrLf + $"你也可以用其他设备打开 {Website} 并输入授权码。";
            }
            else
            {
                Website = (string)Data["verification_uri"];
                LabCaption.Text = $"登录网页将自动开启，请在网页中输入授权码 {UserCode}（将自动复制）。" + Constants.vbCrLf + Constants.vbCrLf + $"如果网络环境不佳，网页可能一直加载不出来，届时请使用 VPN 并重试。" + Constants.vbCrLf + $"你也可以用其他设备打开 {Website} 并输入上述授权码。";
            }
            // 设置 UI
            LabTitle.Text = "登录 Minecraft";
            Btn1.EventData = Website;
            Btn2.EventData = UserCode;
            // 启动工作线程
            PCL.ModBase.RunInNewThread(this.WorkThread, "MyMsgLogin");
        }

        private void WorkThread()
        {
            Thread.Sleep(3000);
            if (MyConverter.IsExited)
                return;
            PCL.ModBase.OpenWebsite(Website);
            PCL.ModBase.ClipboardSet(UserCode);
            Thread.Sleep((Data["interval"].ToObject<int>() - 1) * 1000);
            // 轮询
            int UnknownFailureCount = 0;
            while (!MyConverter.IsExited)
            {
                try
                {
                    string Result = PCL.ModNet.NetRequestOnce("https://login.microsoftonline.com/consumers/oauth2/v2.0/token", "POST", "grant_type=urn:ietf:params:oauth:grant-type:device_code" + "&" + "client_id=" + PCL.ModSecret.OAuthClientId + "&" + "device_code=" + DeviceCode + "&" + "scope=XboxLive.signin%20offline_access", "application/x-www-form-urlencoded", 5000 + UnknownFailureCount * 5000, MakeLog: false);
                    // 获取结果
                    JObject ResultJson = (JObject)PCL.ModBase.GetJson(Result);
                    PCL.ModProfile.ProfileLog($"令牌过期时间：{ResultJson["expires_in"]} 秒");
                    PCL.ModMain.Hint("网页登录成功！", PCL.ModMain.HintType.Finish);
                    Finished(new[] { ResultJson["access_token"].ToString(), ResultJson["refresh_token"].ToString() });
                    return;
                }
                catch (PCL.ModNet.HttpWebException ex)
                {
                    string response = ex.InnerHttpException.WebResponse;
                    if (response.Contains("authorization_declined"))
                    {
                        Finished(new Exception("$你拒绝了 PCL 申请的权限……"));
                        return;
                    }
                    else if (response.Contains("expired_token"))
                    {
                        Finished(new Exception("$登录用时太长啦，重新试试吧！"));
                        return;
                    }
                    else if (response.Contains("Account security interrupt"))
                    {
                        Finished(new Exception("$非常抱歉，该账号由于安全问题无法登陆，请前往 Microsoft 账户页获取更多信息。"));
                        return;
                    }
                    else if (response.Contains("service abuse"))
                    {
                        Finished(new Exception("$非常抱歉，该账号已被微软封禁，无法登录。"));
                        return;
                    }
                    else if (response.Contains("AADSTS70000")) // 可能不能判 “invalid_grant”，见 #269
                    {
                        this.Finished(new PCL.ModBase.RestartException());
                        return;
                    }
                    else if (response.Contains("authorization_pending"))
                    {
                        Thread.Sleep(2000);
                    }
                    else if (UnknownFailureCount <= 2)
                    {
                        UnknownFailureCount += 1;
                        PCL.ModBase.Log(ex, $"正版验证轮询第 {UnknownFailureCount} 次失败");
                        PCL.ModBase.Log("原始返回内容: " + response);
                        Thread.Sleep(2000);
                    }
                    else
                    {
                        Finished(new Exception("正版验证轮询失败", ex));
                        return;
                    }
                }
                catch (Exception ex)
                {
                    if (UnknownFailureCount <= 2)
                    {
                        UnknownFailureCount += 1;
                        PCL.ModBase.Log(ex, $"正版验证轮询第 {UnknownFailureCount} 次失败");
                        PCL.ModBase.Log(ex.Message);
                        Thread.Sleep(2000);
                    }
                    else
                    {
                        Finished(new Exception("正版验证轮询失败", ex));
                        return;
                    }
                }
            }
        }

    }
}