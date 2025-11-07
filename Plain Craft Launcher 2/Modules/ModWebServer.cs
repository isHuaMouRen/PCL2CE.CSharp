using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public static class ModWebServer
    {

        private static Dictionary<string, WebServer> _webServers = new Dictionary<string, WebServer>();

        /// <summary>
    /// 在新的 <see cref="Task"/> 中开始 HTTP 服务端响应。
    /// </summary>
    /// <param name="name">服务端名称</param>
    /// <param name="server">服务端实例</param>
    /// <returns>是否成功开始，若已存在同名实例则返回 <c>false</c></returns>
        public static bool StartWebServer(string name, WebServer server)
        {
            name = name.ToLowerInvariant();
            lock (_webServers)
            {
                if (_webServers.ContainsKey(name))
                    return false;
                _webServers[name] = server;
            }
            Task.Run(() =>
    {
        ModBase.Log($"[WebServer] 服务端 '{name}' 已启动");
        try
        {
            await server.StartResponseAsync();
        }
        catch (Exception ex)
        {
            ModBase.Log(ex, $"[WebServer] 服务端 '{name}' 运行出错");
        }
        server.Dispose();
        ModBase.Log($"[WebServer] 服务端 '{name}' 已停止");
        lock (_webServers)
            _webServers.Remove(name);
    });
            return true;
        }

        /// <summary>
    /// 检查指定名称的 HTTP 服务端是否正在运行
    /// </summary>
    /// <param name="name">服务端名称</param>
    /// <returns>是否正在运行</returns>
        public static bool IsWebServerRunning(string name)
        {
            name = name.ToLowerInvariant();
            return _webServers.ContainsKey(name);
        }

        /// <summary>
    /// 销毁 HTTP 服务端。若服务端正在运行，可能会引发异常。
    /// </summary>
    /// <param name="name">服务端名称</param>
    /// <returns>是否成功销毁，若名称不存在或已经销毁则返回 <c>false</c></returns>
        public static bool DisposeWebServer(string name)
        {
            name = name.ToLowerInvariant();
            lock (_webServers)
            {
                if (!_webServers.ContainsKey(name))
                    return false;
                try
                {
                    _webServers[name].Dispose();
                }
                catch (ObjectDisposedException ex)
                {
                    return false;
                }
                _webServers.Remove(name);
                return true;
            }
        }

        #region 网页登录回调

        private static object ChangeLock = new object();
        private static string PicAddress;
        public static object BackgroundPicChangeCallback(string Pic)
        {
            lock (ChangeLock)
            {
                PicAddress = Pic;
                return true;
            }
        }

        [Serializable]
        public class OAuthCompleteStatus
        {
            public bool success { get; set; } = false;
            public string username { get; set; }
            public string message { get; set; }
            public string stacktrace { get; set; }
            public static OAuthCompleteStatus Complete(string username)
            {
                return new OAuthCompleteStatus() { success = true, username = username };
            }
            public static OAuthCompleteStatus Failed(string message, Exception ex = null)
            {
                OAuthCompleteStatus @init = new OAuthCompleteStatus();
                return (@init.success = false, @init.message = message, @init.stacktrace = ex?.ToString(), @init).@init;
            }
        }

        public delegate OAuthCompleteStatus OAuthComplete(bool success, IDictionary<string, string> parameters, string content);

        public static bool StartOAuthWaitingCallback(string serviceName, string url, OAuthComplete completeCallback)
        {
            if (IsWebServerRunning(serviceName))
                return false;
            ModBase.RunInNewThread(() =>
    {
        ushort port;
        lock (_webServers)
        {
            var server = default;
            // 寻找可用端口号创建服务端实例
            for (port = 29992; port <= 30992; port++)
            {
                if (!Array.Exists(IPGlobalProperties.GetIPGlobalProperties.GetActiveTcpListeners, i => i.Port == (int)port))
                {
                    ModBase.Log($"[OAuth] {serviceName}: 尝试在 {port} 端口初始化 Web 服务端");
                    try
                    {
                        server = new RoutedWebServer($"127.0.0.1:{port}");
                    }
                    catch (HttpListenerException ex)
                    {
                        if ((ex.NativeErrorCode == (unchecked((int)0x80004005))))
                            continue;
                        throw;
                    }
                    ModBase.Log($"[OAuth] {serviceName}: 已开始监听 {port} 端口，正在初始化路由");
                    break;
                }
            }
            if (port > 30992)
            {
                string message = "29992 ~ 30992 范围内没有任何可用端口号";
                completeCallback(false, null, message);
                ModBase.Log($"[OAuth] {serviceName}: {message}");
                return;
                // 状态数据
            }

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
                                '状态数据
                                Dim status As Global.PCL.ModWebServer.OAuthCompleteStatus = Nothing

             */
            ;
            // 设置路由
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
                                                    Dim callbackParameters As Global.System.Collections.Generic.IDictionary(Of String, String) = Nothing

                                 */
            string callbackContent = null;
            ;
            // 解析回调 URL 参数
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
                                                    '设置路由
                                                    Dim redirect = RoutedResponse.Redirect("/complete")

                                 */
            server.Route("/callback", (path, request) =>
                 {
                ;
                ;
                ;
                if (Conversions.ToBoolean(Operators.ConditionalCompareObjectNotEqual(queryIndex, -1, false)) && Conversions.ToBoolean(Operators.ConditionalCompareObjectGreater(query.Length, queryIndex, false)))
                {
                    try
                    {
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
                                                                 Dim sq = query.Substring(queryIndex + 1).Split("&"c)

                              */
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
                                                                                                 Dim splitChar = {"="c}

                                                              */
                        foreach (var iq in (IEnumerable)sq)
                        {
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
                                                                                                             Dim q = iq.Split(splitChar, 2)

                                                                      */
                            parameterMap(Conversions.ToString(q(0))) = Conversions.ToString(q(1));
                        }
                    }
                    catch (Exception ex)
                    {
                        status = OAuthCompleteStatus.Failed("回调参数解析出错", ex);
                        return redirect;
                    }
                }
                callbackParameters = parameterMap;
                     // 读取回调内容
                if (Conversions.ToBoolean(request.HasEntityBody))
                {
                    try
                    {
                        ;
#error Cannot convert UsingBlockSyntax - see comment for details
                             /* Cannot convert UsingBlockSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                             --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                             --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitUsingBlock>d__85.MoveNext()
                             --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                             --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                             Input:
                                                                 Using reader As New Global.System.IO.StreamReader(request.InputStream, request.ContentEncoding)
                                                                     callbackContent = reader.ReadToEnd()
                                                                 End Using

                              */
                    }
                    catch (Exception ex)
                    {
                        status = OAuthCompleteStatus.Failed("读取回调内容出错", ex);
                        return redirect;
                    }
                }
                return redirect;
            });
            server.Route("/status", () =>
{
                if (callbackParameters is null)
                    return RoutedResponse.NotFound;
                server.StopResponse();
                try
                {
                    if (status is null)
                    {
                        status = completeCallback(true, callbackParameters, callbackContent);
                    }
                    else if (!status.success)
                    {
                        ModBase.Log($"[OAuth] {serviceName}: {status.message}{Constants.vbCrLf}{status.stacktrace}");
                        completeCallback(false, (IDictionary<string, string>)null, status.message);
                    }
                }
                catch (Exception ex)
                {
                    status = OAuthCompleteStatus.Failed("处理回调出错", ex);
                }
                return RoutedResponse.Json(status);
            });
            server.Route("/assets/background", () =>
{
                if (string.IsNullOrWhiteSpace(PicAddress))
                    return RoutedResponse.NotFound;
                return RoutedResponse.Input(new FileStream(PicAddress, FileMode.Open, FileAccess.Read, FileShare.None, 16384, true));
            });
            server.Route("/assets/icon", () => RoutedResponse.Input(ModBase.GetResourceStream("Images/icon.ico")));
            server.Route("/complete", () => RoutedResponse.Input(ModBase.GetResourceStream("Resources/oauth-complete.html"), "text/html"));
            // 开始响应请求
            string webServiceName = $"oauth/{serviceName}";
            if (DisposeWebServer(webServiceName))
            {
                ModBase.Log("[OAuth] 已关闭先前认证服务服务端");
            }
            StartWebServer(webServiceName, server);
            ModBase.Log($"[OAuth] {serviceName}: 初始化完成，开始响应 HTTP 请求");
        }
        // 打开 OAuth URL
        ModBase.OpenWebsite(url.Replace("%r", $"http://localhost:{port}/callback"));
    }, $"CallbackWebServerLoading/{serviceName}");
            return true;
        }

        public static void StartNaidAuthorize(Action completeCallback = null)
        {
            StartOAuthWaitingCallback("NatayarkID", $"https://account.naids.com/oauth2/authorize?response_type=code&client_id={ModSecret.NatayarkClientId}&redirect_uri=%r", (success, parameters, content) =>
    {
        if (!success)
        {
            ModMain.MyMsgBox(content, IsWarn: true);
            completeCallback?.Invoke();
            return null;
        }

        ;
        string code = parameters("code");
        ;
        try
        {
            NatayarkProfileManager.GetNaidDataAsync(code).Wait();
        }
        catch (AggregateException ex)
        {
            resultEx = ex.InnerExceptions(0);
        }
        if (resultEx is null)
        {
            status = OAuthCompleteStatus.Complete(NatayarkProfileManager.NaidProfile.Username);
        }
        else
        {
            status = OAuthCompleteStatus.Failed("获取用户信息失败，请尝试重新登录", resultEx);
        }
        completeCallback?.Invoke();
        return status;
    });
        }

        #endregion

        #region 旧的 HTTP 服务端实现
        /* TODO ERROR: Skipped IfDirectiveTrivia
        #If False
        *//* TODO ERROR: Skipped DisabledTextTrivia
            Private Server As HttpListener
            Public Class HttpServer
                Public Sub New()
                    Server = New HttpListener()
                    Server.Prefixes.Add("http://127.0.0.1:29992/")
                    Server.Start()
                    Task.Run(
                        Async Function()
                            While True
                                Try
                                    Dim Context As HttpListenerContext = Await Server.GetContextAsync()
                                    ApiRoute(Context)
                                Catch ex As Exception
                                    Log(ex, "[Server] 处理响应时发生错误")
                                End Try
                            End While
                        End Function)
                End Sub

                Private CurrentStatus As New OAuthCompleteStatus()

                Public Sub ApiRoute(Context As HttpListenerContext)


                    Dim RequestUrl As String = Context.Request.Url.AbsolutePath
                    Dim OAuthCode As String = Nothing

                    ' 多斜杠处理
                    While RequestUrl.Contains("//")
                        RequestUrl = RequestUrl.Replace("//", "/")
                    End While

                    Select Case RequestUrl
                        Case "/api/naid/oauth20/callback"

                            Dim Query = Context.Request.Url.Query
                            If Query.StartsWith("?") Then Query = Query.Substring(1)

                            '在 URL 参数中寻找授权码
                            For Each Param As String In Query.Split("&"c)
                                If Param.StartsWithF("code=") Then
                                    OAuthCode = Param.Substring(5)
                                End If
                            Next

                            '设置状态信息
                            If OAuthCode IsNot Nothing Then
                                Dim result = NatayarkProfileManager.GetNaidDataSync(OAuthCode)
                                If result Then
                                    CurrentStatus.success = True
                                    CurrentStatus.username = NatayarkProfileManager.NaidProfile.Username
                                Else
                                    CurrentStatus.success = False
                                    CurrentStatus.message = $"获取用户信息失败，请尝试重新登录"
                                    CurrentStatus.stacktrace = NatayarkProfileManager.Exception.ToString()
                                End If
                            Else
                                CurrentStatus.success = False
                                CurrentStatus.message = $"回调参数无效: {Query}"
                            End If

                            '重定向至结束页
                            Context.Response.StatusCode = HttpStatusCode.Redirect
                            Context.Response.AddHeader("location", "/complete")
                            Context.Response.Close()
                        Case "/complete"
                            Try
                                Dim Data = GetResourceStream("Resources/oauth-complete.html")
                                If Data Is Nothing Then GoTo NotFound
                                Context.Response.StatusCode = HttpStatusCode.OK
                                Context.Response.AddHeader("Content-Type", "text/html, charset=utf-8")
                                Data.CopyTo(Context.Response.OutputStream)
                                Context.Response.OutputStream.Dispose()
                                Context.Response.Close()
                            Catch ex As Exception
                                GoTo NotFound
                            End Try
                        Case "/assets/background"
                            SyncLock ChangeLock
                                If PicAddress Is Nothing OrElse String.IsNullOrWhiteSpace(PicAddress) Then GoTo NotFound
                                Using FileReadStream As New FileStream(PicAddress, FileMode.Open, FileAccess.Read, FileShare.None, 16384, True)
                                    Context.Response.StatusCode = HttpStatusCode.OK
                                    Context.Response.AddHeader("Content-Type", "application/octet-stream")
                                    FileReadStream.CopyTo(Context.Response.OutputStream)
                                    Context.Response.OutputStream.Dispose()
                                    Context.Response.Close()
                                End Using
                            End SyncLock
                        Case "/assets/icon.ico"
                            Try
                                Dim Data = GetResourceStream("Images/icon.ico")
                                If Data Is Nothing Then GoTo NotFound
                                Context.Response.StatusCode = HttpStatusCode.OK
                                Context.Response.AddHeader("Content-Type", "application/octet-stream")
                                Data.CopyTo(Context.Response.OutputStream)
                                Context.Response.OutputStream.Dispose()
                                Context.Response.Close()
                            Catch ex As Exception
                                GoTo NotFound
                            End Try
                        Case "/api/naid/oauth20/status"
                            Try
                                Dim status = JsonConvert.SerializeObject(CurrentStatus)
                                Dim buffer = Encoding.UTF8.GetBytes(status)
                                Context.Response.StatusCode = HttpStatusCode.OK
                                Context.Response.AddHeader("Content-Type", "application/json, charset=utf-8")
                                Context.Response.OutputStream.Write(buffer, 0, buffer.Length)
                                Context.Response.OutputStream.Dispose()
                                Context.Response.Close()
                            Catch ex As Exception
                                GoTo NotFound
                            End Try
                        Case Else
        NotFound:
                            Context.Response.StatusCode = HttpStatusCode.NotFound
                            Context.Response.Close()
                    End Select
                End Sub
            End Class
        *//* TODO ERROR: Skipped EndIfDirectiveTrivia
        #End If
        */
        #endregion

    }
}