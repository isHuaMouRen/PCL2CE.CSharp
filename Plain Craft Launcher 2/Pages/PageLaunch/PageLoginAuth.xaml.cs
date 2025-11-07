using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageLoginAuth
    {
        public static string DraggedAuthServer = null;

        public PageLoginAuth()
        {
            this.Loaded += (_, __) => Reload();
            this.Loaded += (_, __) => ReloadRegisterButton();
        }
        private void Reload()
        {
            var serverItems = this.TextServer.Items;
            serverItems.Clear();
            foreach (var serverName in PredefinedAuthServers.Keys)
                serverItems.Add(new PCL.MyComboBoxItem() { Content = serverName });
            if (DraggedAuthServer is not null)
            {
                this.TextServer.Text = DraggedAuthServer;
                DraggedAuthServer = null;
            }
        }
        private void BtnBack_Click(object sender, EventArgs e)
        {
            this.TextServer.Text = (string)null;
            this.TextName.Text = (string)null;
            this.TextPass.Password = (string)null;
            PCL.ModMain.FrmLaunchLeft.RefreshPage(true);
        }
        private void BtnLogin_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(this.TextServer.Text) || string.IsNullOrWhiteSpace(this.TextName.Text) || string.IsNullOrWhiteSpace(this.TextPass.Password))
            {
                PCL.ModMain.Hint("验证服务器、用户名与密码均不能为空！", PCL.ModMain.HintType.Critical);
                return;
            }
            if (!this.TextServer.Text.IsMatch(RegexPatterns.HttpUri))
            {
                PCL.ModMain.Hint("输入的验证服务器地址无效", PCL.ModMain.HintType.Critical);
                return;
            }
            this.BtnLogin.IsEnabled = false;
            this.BtnBack.IsEnabled = false;
            var LoginData = new PCL.ModLaunch.McLoginServer(PCL.ModLaunch.McLoginType.Auth) { BaseUrl = this.TextServer.Text.EndsWithF("/") ? this.TextServer.Text + "authserver" : this.TextServer.Text + "/authserver", UserName = this.TextName.Text, Password = this.TextPass.Password, Description = "Authlib-Injector", Type = PCL.ModLaunch.McLoginType.Auth };
            this.Dispatcher.BeginInvoke(new Func<Task>(async () => { try { PCL.ModProfile.IsCreatingProfile = true; PCL.ModLaunch.McLoginAuthLoader.Start(LoginData, IsForceRestart: true); while (PCL.ModLaunch.McLoginAuthLoader.State == PCL.ModBase.LoadState.Loading) { this.BtnLogin.Text = Math.Round(PCL.ModLaunch.McLoginAuthLoader.Progress * 100d) + "%"; await Task.Delay(50); } if (PCL.ModLaunch.McLoginAuthLoader.State == PCL.ModBase.LoadState.Finished) { PCL.ModMain.FrmLaunchLeft.RefreshPage(true); } else if (PCL.ModLaunch.McLoginAuthLoader.State == PCL.ModBase.LoadState.Aborted) { PCL.ModMain.Hint("已取消登录！"); } else if (PCL.ModLaunch.McLoginAuthLoader.Error is null) { throw new Exception("未知错误！"); } else { throw new Exception(PCL.ModLaunch.McLoginAuthLoader.Error.Message, PCL.ModLaunch.McLoginAuthLoader.Error); } } catch (Exception ex) { if (ex.Message == "$$") { } else if (ex.Message.StartsWith("$")) { PCL.ModMain.Hint(ex.Message.TrimStart('$'), PCL.ModMain.HintType.Critical); } else { PCL.ModBase.Log(ex, "第三方登录尝试失败", PCL.ModBase.LogLevel.Msgbox); } } finally { PCL.ModProfile.IsCreatingProfile = false; this.BtnLogin.IsEnabled = true; this.BtnBack.IsEnabled = true; this.BtnLogin.Text = "登录"; } }));
        }
        // 获取验证服务器名称
        private void GetServerName()
        {
            string serverUriInput = this.TextServer.Text;
            if (string.IsNullOrWhiteSpace(serverUriInput))
            {
                this.TextServerName.Visibility = Visibility.Hidden;
                return;
            }
            this.Dispatcher.BeginInvoke(() =>
                {
                    string serverUri = null;
                    string serverName = null;
                    try
                    {
                        serverUri = await ApiLocation.TryRequestAsync(serverUriInput);
                        ;
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                        /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                               在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                            --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                               在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                               在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                            Input:
                                                            Dim response = Await HttpRequestBuilder.Create(serverUri, Global.System.Net.Http.HttpMethod.[Get]).SendAsync()

                                             */
                        string responseText = await response.AsStringAsync();
                        serverName = await Task.Run(() => JObject.Parse(responseText)("meta")("serverName").ToString());
                    }
                    catch (Exception ex)
                    {
                        PCL.ModBase.Log(ex, "从服务器获取名称失败", PCL.ModBase.LogLevel.Debug);
                    }
                    if (serverUri is not null)
                        this.TextServer.Text = serverUri;
                    if (serverName is null)
                    {
                        this.TextServerName.Visibility = Visibility.Hidden;
                    }
                    else
                    {
                        this.TextServerName.Text = "验证服务器: " + serverName;
                        this.TextServerName.Visibility = Visibility.Visible;
                    }
                });
        }
        // 链接处理
        private void ComboName_TextChanged()
        {
            this.BtnLink.Content = string.IsNullOrEmpty(this.TextName.Text) ? "注册账号" : "找回密码";
        }
        private void Btn_Click(object sender, EventArgs e)
        {
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(this.BtnLink.Content, "注册账号", false)))
            {
                PCL.ModBase.OpenWebsite(Conversions.ToString(PCL.ModMinecraft.McInstanceCurrent is not null ? PCL.ModBase.Setup.Get("VersionServerAuthRegister", instance: PCL.ModMinecraft.McInstanceCurrent) : ""));
            }
            else
            {
                string Website = Conversions.ToString(PCL.ModMinecraft.McInstanceCurrent is not null ? PCL.ModBase.Setup.Get("VersionServerAuthRegister", instance: PCL.ModMinecraft.McInstanceCurrent) : "");
                PCL.ModBase.OpenWebsite(Website.Replace("/auth/register", "/auth/forgot"));
            }
        }
        // 切换注册按钮可见性
        private void ReloadRegisterButton()
        {
            string Address = Conversions.ToString(PCL.ModMinecraft.McInstanceCurrent is not null ? PCL.ModBase.Setup.Get("VersionServerAuthRegister", instance: PCL.ModMinecraft.McInstanceCurrent) : "");
            this.BtnLink.Visibility = string.IsNullOrEmpty(new PCL.ValidateHttp().Validate(Address)) ? Visibility.Visible : Visibility.Collapsed;
        }
        // 预设服务器
        private static readonly Dictionary<string, string> PredefinedAuthServers = new Dictionary<string, string>() { { "预设 - LittleSkin", "https://littleskin.cn/api/yggdrasil" }, { "自定义", "" } };
        private void TextServer_TextChanged(object sender, TextChangedEventArgs e)
        {
            string server = null;
            PredefinedAuthServers.TryGetValue(this.TextServer.Text, out server);
            if (server is not null)
            {
                this.TextServer.Text = server;
            }
        }
    }
}