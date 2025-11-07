using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public static class ModLink
    {

        #region 端口查找
        public class PortFinder
        {
            // 定义需要的结构和常量
            [StructLayout(LayoutKind.Sequential)]
            public struct MIB_TCPROW_OWNER_PID
            {
                public int dwState;
                public int dwLocalAddr;
                public int dwLocalPort;
                public int dwRemoteAddr;
                public int dwRemotePort;
                public int dwOwningPid;
            }

            [DllImport("iphlpapi.dll", SetLastError = true)]
            public static extern int GetExtendedTcpTable(nint pTcpTable, ref int dwOutBufLen, bool bOrder, int ulAf, int TableClass, int reserved);

            public static List<int> GetProcessPort(int dwProcessId)
            {
                var ports = new List<int>();
                var tcpTable = nint.Zero;
                int dwSize = 0;
                int dwRetVal;

                if (dwProcessId == 0)
                {
                    return ports;
                }

                dwRetVal = GetExtendedTcpTable(nint.Zero, ref dwSize, true, 2, 3, 0);
                if (dwRetVal != 0 && dwRetVal != 122) // 122 表示缓冲区不足
                {
                    return ports;
                }

                tcpTable = Marshal.AllocHGlobal(dwSize);
                try
                {
                    if (GetExtendedTcpTable(tcpTable, ref dwSize, true, 2, 3, 0) != 0)
                    {
                        return ports;
                    }

                    var tablePtr = tcpTable;
                    int dwNumEntries = Marshal.ReadInt32(tablePtr);
                    tablePtr = nint.Add(tablePtr, 4);

                    for (int i = 0, loopTo = dwNumEntries - 1; i <= loopTo; i++)
                    {
                        var row = Marshal.PtrToStructure<MIB_TCPROW_OWNER_PID>(tablePtr);
                        if (row.dwOwningPid == dwProcessId)
                        {
                            ports.Add(row.dwLocalPort >> 8 | (row.dwLocalPort & 0xFF) << 8); // 转换端口号
                        }
                        tablePtr = nint.Add(tablePtr, Marshal.SizeOf<MIB_TCPROW_OWNER_PID>());
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(tcpTable);
                }

                return ports;
            }
        }
        #endregion

        #region Minecraft 实例探测
        public async static Task<List<Tuple<int, McPingResult, string>>> MCInstanceFinding()
        {
            // Java 进程 PID 查询
            var PIDLookupResult = new List<string>();
            var JavaNames = new List<string>();
            JavaNames.Add("java");
            JavaNames.Add("javaw");

            foreach (var TargetJava in JavaNames)
            {
                Process[] JavaProcesses = Process.GetProcessesByName(TargetJava);
                ModBase.Log($"[MCDetect] 找到 {TargetJava} 进程 {JavaProcesses.Length} 个");

                if (JavaProcesses is null || JavaProcesses.Length == 0)
                {
                    continue;
                }
                else
                {
                    foreach (var p in JavaProcesses)
                    {
                        ModBase.Log("[MCDetect] 检测到 Java 进程，PID: " + p.Id.ToString());
                        PIDLookupResult.Add(p.Id.ToString());
                    }
                }
            }

            var res = new List<Tuple<int, McPingResult, string>>();
            try
            {
                if (!PIDLookupResult.Any())
                    return res;
                var lookupList = new List<Tuple<int, int>>();
                foreach (var pid in PIDLookupResult)
                {
                    var infos = new List<Tuple<int, int>>();
                    var ports = PortFinder.GetProcessPort(int.Parse(pid));
                    foreach (var port in ports)
                        infos.Add(new Tuple<int, int>(port, Conversions.ToInteger(pid)));
                    lookupList.AddRange(infos);
                }
                ModBase.Log($"[MCDetect] 获取到端口数量 {lookupList.Count}");
                // 并行查找本地，超时 3s 自动放弃
                var checkTasks = lookupList.Select(lookup => Task.Run(() =>
                    {
                        ModBase.Log($"[MCDetect] 找到疑似端口，开始验证：{lookup}");
                        ;
                    })).ToArray();
                await Task.WhenAll(checkTasks);
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "[MCDetect] 获取端口信息错误", ModBase.LogLevel.Debug);
            }
            return res;
        }
        public static string GetLauncherBrand(int pid)
        {
            try
            {
                var cmd = ProcessInterop.GetCommandLine(pid);
                if (cmd.Contains("-Dminecraft.launcher.brand="))
                {
                    return cmd.AfterFirst("-Dminecraft.launcher.brand=").BeforeFirst("-").TrimEnd("'", " ");
                }
                else
                {
                    return cmd.AfterFirst("--versionType ").BeforeFirst("-").TrimEnd("'", " ");
                }
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, $"[MCDetect] 检测 PID {pid} 进程的启动参数失败");
                return "";
            }
        }
        #endregion

        #region EasyTier
        public static ModLoader.LoaderCombo<JObject> DlEasyTierLoader = null;
        public static object DownloadEasyTier()
        {
            string dlTargetPath = ModBase.PathTemp + $@"EasyTier\EasyTier-{ETInfoProvider.ETVersion}.zip";
            ModBase.RunInNewThread(() =>
                {
                    // 构造步骤加载器
                    // 下载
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
                                                       '构造步骤加载器
                                                       Dim loaders As New Global.System.Collections.Generic.List(Of Global.PCL.ModLoader.LoaderBase)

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
                                                                           '下载
                                                                           Dim address As New Global.System.Collections.Generic.List(Of String)

                                             */
                        address.Add($"https://staticassets.naids.com/resources/pclce/static/easytier/easytier-windows-{(ModBase.IsArm64System ? "arm64" : "x86_64")}-v{ETInfoProvider.ETVersion}.zip");
                        address.Add($"https://s3.pysio.online/pcl2-ce/static/easytier/easytier-windows-{(ModBase.IsArm64System ? "arm64" : "x86_64")}-v{ETInfoProvider.ETVersion}.zip");

                        loaders.Add(new ModNet.LoaderDownload("下载 EasyTier", new List<ModNet.NetFile>() { new ModNet.NetFile(address.ToArray, dlTargetPath, new ModBase.FileChecker(MinSize: 1024 * 64)) }) { ProgressWeight = 15d });
                        loaders.Add(new ModLoader.LoaderTask<int, int>("解压文件", () => ModBase.ExtractFile(dlTargetPath, System.IO.Path.Combine(FileService.LocalDataPath, "EasyTier", ETInfoProvider.ETVersion))) { Block = true });
                        loaders.Add(new ModLoader.LoaderTask<int, int>("清理缓存与冗余组件", () =>
         {
                            File.Delete(dlTargetPath);
                            CleanupEasyTierCache();
                        }));
                        loaders.Add(new ModLoader.LoaderTask<int, int>("刷新界面", () => ModMain.Hint("联机组件下载完成！", ModMain.HintType.Finish)) { Show = false });
                        // 启动
                        DlEasyTierLoader = new ModLoader.LoaderCombo<JObject>("大厅初始化", (IEnumerable<ModLoader.LoaderBase>)loaders);
                        DlEasyTierLoader.Start();
                        ModLoader.LoaderTaskbarAdd(DlEasyTierLoader);
                        ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                        ModMain.FrmMain.BtnExtraDownload.Ribble();
                    }
                    catch (Exception ex)
                    {
                        ModBase.Log(ex, "[Link] 下载 EasyTier 依赖文件失败", ModBase.LogLevel.Hint);
                        ModMain.Hint("下载 EasyTier 依赖文件失败，请检查网络连接", ModMain.HintType.Critical);
                    }
                });
            return 0;
        }
        private static void CleanupEasyTierCache()
        {
            string[] subDirs = Directory.GetDirectories(System.IO.Path.Combine(FileService.LocalDataPath, "EasyTier"));
            foreach (string folderPath in subDirs)
            {
                string name = System.IO.Path.GetFileName(folderPath);
                if (!name.Equals(ETInfoProvider.ETVersion))
                {
                    try
                    {
                        Directory.Delete(folderPath, true);
                    }
                    catch (Exception ex)
                    {
                        ModBase.Log(ex, "[Link] 清理旧版本 EasyTier 出错");
                    }
                }
            }
        }

        #endregion

        #region 大厅操作
        public static bool LobbyPrecheck()
        {
            if (!LobbyInfoProvider.IsLobbyAvailable)
            {
                ModMain.Hint("大厅功能暂不可用，请稍后再试", ModMain.HintType.Critical);
                return false;
            }
            if (ModProfile.SelectedProfile is not null)
            {
                if (ModProfile.SelectedProfile.Username.Contains("|"))
                {
                    ModMain.Hint("MC 玩家 ID 不可包含分隔符 (|) ！");
                    return false;
                }
            }
            if (LobbyInfoProvider.RequiresLogin)
            {
                if (string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("LinkNaidRefreshToken"))))
                {
                    ModMain.Hint("请先前往联机设置并登录至 Natayark Network 再进行联机！", ModMain.HintType.Critical);
                    return false;
                }
                try
                {
                    GetNaidData(ModBase.Setup.Get("LinkNaidRefreshToken"), true);
                }
                catch (Exception ex)
                {
                    ModBase.Log("[Link] 刷新 Natayark ID 信息失败，需要重新登录");
                    ModMain.Hint("请重新登录 Natayark Network 账号再试！", ModMain.HintType.Critical);
                    return false;
                }
                int waitCount = 0;
                while (string.IsNullOrWhiteSpace(NaidProfile.Username))
                {
                    if (waitCount > 30)
                        break;
                    Thread.Sleep(500);
                    waitCount += 1;
                }
                if (string.IsNullOrWhiteSpace(NaidProfile.Username))
                {
                    ModMain.Hint("尝试获取 Natayark ID 信息失败", ModMain.HintType.Critical);
                    return false;
                }
                if (LobbyInfoProvider.RequiresRealName && !NaidProfile.IsRealNamed)
                {
                    ModMain.Hint("请先前往 Natayark 账户中心进行实名验证再尝试操作！", ModMain.HintType.Critical);
                    return false;
                }
                if (!(NaidProfile.Status == 0))
                {
                    ModMain.Hint("你的 Natayark Network 账号状态异常，可能已被封禁！", ModMain.HintType.Critical);
                    return false;
                }
            }
            if (string.IsNullOrWhiteSpace(Conversions.ToString(ModBase.Setup.Get("LinkUsername"))) && string.IsNullOrWhiteSpace(NaidProfile.Username))
            {
                ModMain.Hint("请先前往设置输入一个用户名，或登录至 Natayark Network 再进行联机！", ModMain.HintType.Critical);
                return false;
            }
            if (ETController.Precheck() == 1)
            {
                ModMain.Hint("正在下载联机依赖组件，请稍后...");
                DownloadEasyTier();
                return false;
            }
            if (DlEasyTierLoader is not null)
            {
                if (DlEasyTierLoader.State == ModBase.LoadState.Loading)
                {
                    ModMain.Hint("EasyTier 尚未下载完成，请等待其下载完成后再试！");
                    return false;
                }
                else if (DlEasyTierLoader.State == ModBase.LoadState.Failed || DlEasyTierLoader.State == ModBase.LoadState.Aborted)
                {
                    ModMain.Hint("正在下载 EasyTier，请稍后...");
                    DownloadEasyTier();
                    return false;
                }
            }
            return true;
        }
        #endregion

    }
}