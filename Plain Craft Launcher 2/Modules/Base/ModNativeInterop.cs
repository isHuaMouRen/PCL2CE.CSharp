using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json;

namespace PCL
{

    public static class ModNativeInterop
    {

        #region 命名管道通信

        private const string LogPipePrefix = "PCLCE_LOG@";

        private readonly static RPCProperty[] PredefinedProperties = new[] { new RPCProperty("version", () => ModBase.VersionBaseName), new RPCProperty("branch", () => ModBase.VersionBranchName) };

        private static Formatting JsonIndent(bool indent)
        {
            return indent ? Formatting.Indented : Formatting.None;
        }

        // 用于序列化 JSON 并响应客户端 info 请求的类型
        private class RPCLauncherInfo
        {
            public string path = ModBase.ExePathWithName;
            public string config_path = ModBase.PathAppdataConfig;
            public long window = ModBase.FrmHandle.ToInt64();
            public LauncherVersion version = new LauncherVersion();
            public class LauncherVersion
            {
                public string name = ModBase.VersionBaseName;
                public string commit = ModBase.CommitHash;
                public string branch = ModBase.VersionBranchName;
                public string branch_code = ModBase.VersionBranchCode;
                public string upstream = ModBase.UpstreamVersion;
            }
        }

        private static RPCResponse _InfoCallback(string argument, string content, bool indent)
        {
            string json = JsonConvert.SerializeObject(new RPCLauncherInfo(), JsonIndent(indent));
            return RPCResponse.Success(RPCResponseType.JSON, json);
        }

        private readonly static List<string> PendingLauncherLogs = new List<string>();
        private readonly static Dictionary<string, ModWatcher.Watcher> LastUpdatedWatchers = new Dictionary<string, ModWatcher.Watcher>();
        private readonly static HashSet<string> OpenLogPipes = new HashSet<string>();

        public static void PrintLog(string line)
        {
            PendingLauncherLogs.Add(line);
        }

        // 用于反序列化客户端 log 读取请求 JSON 的类型
        private class RPCLogOpenRequest
        {
            public string id; // 请求读取的 log id
            public int client; // 前来连接的客户端的 process id，用于鉴权
            public int timeout = 5; // 期望等待时间 (s)，最大 30
        }

        // 用于序列化服务端 log 信息响应 JSON 的类型
        private class RPCLogInfoResponse
        {
            public LauncherLog launcher = new LauncherLog();
            public class LauncherLog
            {
                public string id = "launcher";
                public int pending = PendingLauncherLogs.Count;
            }
            public MinecraftLog[] minecraft = MinecraftLog.GenerateLogInfo();
            public class MinecraftLog
            {
                public string id;
                public int pending;
                public string name;
                public string version;
                public ModWatcher.Watcher.MinecraftState state;
                public bool realtime;
                public static MinecraftLog[] GenerateLogInfo()
                {
                    LastUpdatedWatchers.Clear();
                    if (!ModWatcher.HasRunningMinecraft)
                        return Array.Empty<MinecraftLog>();
                    var infoList = new List<MinecraftLog>();
                    foreach (var watcher in ModWatcher.McWatcherList)
                    {
                        string id = $"mc@{watcher.GameProcess.Id}";
                        LastUpdatedWatchers[id] = watcher;
                        var state = watcher.State;
                        int pending = watcher.FullLog.Count;
                        bool realtime = watcher.RealTimeLog;
                        var game = watcher.Version;
                        string name = game.Name;
                        string version = game.Version.McInstance.ToString();
                        infoList.Add(new MinecraftLog()
                        {
                            id = id,
                            name = name,
                            pending = pending,
                            realtime = realtime,
                            state = state,
                            version = version
                        });
                    }
                    return infoList.ToArray();
                }
            }
        }

        private static bool LogPipeCallback(StreamReader reader, StreamWriter writer, RPCLogOpenRequest request)
        {
            return false;
        }

        private static RPCResponse _LogCallback(string argument, string content, bool indent)
        {
            if (argument is null)
                return RPCResponse.Err("请求参数过少");
            argument = argument.ToLowerInvariant();

            if (argument == "info")
            {
                string json = JsonConvert.SerializeObject(new RPCLogInfoResponse(), JsonIndent(indent));
                return RPCResponse.Success(RPCResponseType.JSON, json);
            }

            if (argument == "open")
            {
                RPCLogOpenRequest request;
                Process clientProcess;
                try
                {
                    // 解析请求 JSON
                    request = JsonConvert.DeserializeObject<RPCLogOpenRequest>(content);
                    clientProcess = Process.GetProcessById(request.client);
                }
                catch (Exception ex)
                {
                    string r = ex is ArgumentException && !(ex is ArgumentNullException) ? "进程 ID 不存在" : "JSON 解析出错";
                    ModBase.Log(ex, $"[PipeRPC] log: 日志管道请求错误");
                    return RPCResponse.Err(r);
                }
                string id = request.id;
                if (!(id == "launcher") && !LastUpdatedWatchers.ContainsKey(id))
                    return RPCResponse.Err("日志 ID 不存在");
                if (OpenLogPipes.Contains(id))
                    return RPCResponse.Err("日志 ID 正在使用");
                var pipeName = LogPipePrefix + RandomUtils.NextInt(10000, 99999);
                OpenLogPipes.Add(id);
                PipeComm.StartPipeServer($"Log({id})", pipeName, (r, w, c) => LogPipeCallback((StreamReader)r, (StreamWriter)w, request), () => OpenLogPipes.Remove(id), true, new[] { clientProcess.Id });
                return RPCResponse.Success(RPCResponseType.TEXT, pipeName, "pipe_name");
            }

            return RPCResponse.Err("请求参数只能是 info 或 open");
        }

        private static void AddPredefinedFunctions()
        {
            RpcService.AddFunction("info", _InfoCallback);
            RpcService.AddFunction("log", _LogCallback);
        }

        private static void Start()
        {
            ModBase.Log("[RPC] 正在加载预设 RPC 属性");
            foreach (var prop in PredefinedProperties)
                RpcService.AddProperty(prop);
            ModBase.Log("[RPC] 正在加载预设 RPC 函数");
            AddPredefinedFunctions();
        }

        /// <summary>
    /// 初始化并启动 Pipe RPC 服务端，该方法应在启动器初始化时被调用，请勿重复调用
    /// </summary>
        public static void StartEchoPipe()
        {
            ModBase.RunInNewThread(Start, "RPC-Loading");
        }

        #endregion

    }
}