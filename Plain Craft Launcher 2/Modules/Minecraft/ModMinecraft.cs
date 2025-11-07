using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public static class ModMinecraft
    {

        #region 文件夹

        /// <summary>
    /// 当前的 Minecraft 文件夹路径，以“\”结尾。
    /// </summary>
        public static string PathMcFolder;
        /// <summary>
    /// 当前的 Minecraft 文件夹列表。
    /// </summary>
        public static List<McFolder> McFolderList = new List<McFolder>();

        public class McFolder // 必须是 Class，否则不是引用类型，在 ForEach 中不会得到刷新
        {
            public string Name;
            public string Path;
            public McFolderType Type;
            public override bool Equals(object obj)
            {
                if (!(obj is McFolder))
                    return false;
                McFolder folder = (McFolder)obj;
                return (Name ?? "") == (folder.Name ?? "") && (Path ?? "") == (folder.Path ?? "") && Type == folder.Type;
            }
            public override string ToString()
            {
                return Path;
            }
        }
        public enum McFolderType
        {
            Original,
            RenamedOriginal,
            Custom
        }

        /// <summary>
    /// 加载 Minecraft 文件夹列表。
    /// </summary>
        public static ModLoader.LoaderTask<int, int> McFolderListLoader = new ModLoader.LoaderTask<int, int>("Minecraft Folder List", (_) => McFolderListLoadSub(), Priority: ThreadPriority.AboveNormal);
        private static void McFolderListLoadSub()
        {
            try
            {
                // 初始化
                var cacheMcFolderList = new List<McFolder>();

                #region 读取自定义（Custom）文件夹，可能没有结果

                // 格式：TMZ 12>C://xxx/xx/|Test>D://xxx/xx/|名称>路径
                foreach (string folder in (IEnumerable)((dynamic)ModBase.Setup.Get("LaunchFolders")).Split("|"))
                {
                    if (string.IsNullOrEmpty(folder))
                        continue;
                    if (!folder.Contains(">") || !folder.EndsWithF(@"\"))
                    {
                        ModMain.Hint("无效的 Minecraft 文件夹：" + folder, ModMain.HintType.Critical);
                        continue;
                    }
                    string name = folder.Split(">")[0];
                    string path = folder.Split(">")[1];
                    try
                    {
                        ModBase.CheckPermissionWithException(path);
                        cacheMcFolderList.Add(new McFolder() { Name = name, Path = path, Type = McFolderType.Custom });
                    }
                    catch (Exception ex)
                    {
                        ModMain.MyMsgBox("失效的 Minecraft 文件夹：" + Constants.vbCrLf + path + Constants.vbCrLf + Constants.vbCrLf + ex.Message, "Minecraft 文件夹失效", IsWarn: true);
                        ModBase.Log(ex, $"无法访问 Minecraft 文件夹 {path}");
                    }
                }

                #endregion

                #region 读取默认（Original）文件夹，即当前、官启文件夹，可能没有结果

                var currentMcFolderList = new List<McFolder>();
                var originalMcFolderList = new List<McFolder>();
                // 扫描当前文件夹
                try
                {
                    if (Directory.Exists(ModBase.ExePath + @"versions\"))
                        originalMcFolderList.Add(new McFolder() { Name = "当前文件夹", Path = ModBase.ExePath, Type = McFolderType.Original });
                    foreach (DirectoryInfo folder in new DirectoryInfo(ModBase.ExePath).GetDirectories())
                    {
                        if (Directory.Exists(folder.FullName + @"versions\") || folder.Name == ".minecraft")
                        {
                            var newCurrentFolder = new McFolder() { Name = folder.Name, Path = folder.FullName + @"\", Type = McFolderType.Original };
                            originalMcFolderList.Add(newCurrentFolder);
                            currentMcFolderList.Add(newCurrentFolder);
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModBase.Log(ex, "扫描 PCL 所在文件夹中是否有 MC 文件夹失败");
                }

                // 扫描官启文件夹
                string MojangPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\.minecraft\";
                if ((!currentMcFolderList.Any() || (MojangPath ?? "") != (currentMcFolderList[0].Path ?? "")) && Directory.Exists(MojangPath + @"versions\")) // 当前文件夹不是官启文件夹
                                                                                                                                                              // 具有权限且存在 versions 文件夹
                {
                    originalMcFolderList.Add(new McFolder() { Name = "官方启动器文件夹", Path = MojangPath, Type = McFolderType.Original });
                }

                ModBase.Log(cacheMcFolderList.Count + " 个自定义文件夹，" + originalMcFolderList.Count + " 个原始文件夹");

                bool unAdded = false;
                foreach (McFolder newOriginalFolder in originalMcFolderList)
                {
                    foreach (McFolder cacheFolder in cacheMcFolderList)
                    {
                        if ((cacheFolder.Path ?? "") == (newOriginalFolder.Path ?? ""))
                        {
                            if ((cacheFolder.Name ?? "") != (newOriginalFolder.Name ?? ""))
                            {
                                cacheFolder.Type = McFolderType.RenamedOriginal;
                            }
                            else
                            {
                                cacheFolder.Type = McFolderType.Original;
                            }
                            unAdded = true;
                        }
                    }
                    if (!unAdded)
                        cacheMcFolderList.Add(newOriginalFolder); // 如果没有重命名，则添加当前文件夹
                }

                #endregion

                #region 读取自定义文件夹情况并写入设置

                // 将自定义文件夹情况同步到设置
                var Config = new List<string>();
                foreach (McFolder Folder in cacheMcFolderList)
                    Config.Add(Folder.Name + ">" + Folder.Path);
                if (!Config.Any())
                    Config.Add(""); // 防止 0 元素 Join 返回 Nothing
                ModBase.Setup.Set("LaunchFolders", Config.Join("|"));

                #endregion

                // 若没有可用文件夹，则创建 .minecraft
                if (!cacheMcFolderList.Any())
                {
                    Directory.CreateDirectory(ModBase.ExePath + @".minecraft\versions\");
                    cacheMcFolderList.Add(new McFolder() { Name = "当前文件夹", Path = ModBase.ExePath + @".minecraft\", Type = McFolderType.Original });
                }

                foreach (McFolder Folder in cacheMcFolderList)
                    #region 更新 launcher_profiles.json
                    #endregion
                    McFolderLauncherProfilesJsonCreate(Folder.Path);
                if (Conversions.ToBoolean(ModBase.Setup.Get("SystemDebugDelay")))
                    Thread.Sleep(RandomUtils.NextInt(200, 2000));

                // 回设
                McFolderList = cacheMcFolderList;
            }

            catch (Exception ex)
            {
                ModBase.Log(ex, "加载 Minecraft 文件夹列表失败", ModBase.LogLevel.Feedback);
            }
        }

        /// <summary>
    /// 为 Minecraft 文件夹创建 launcher_profiles.json 文件。
    /// </summary>
        public static void McFolderLauncherProfilesJsonCreate(string Folder)
        {
            try
            {
                if (File.Exists(Folder + "launcher_profiles.json"))
                    return;
                string ResultJson = @"{
    ""profiles"":  {
        ""PCL"": {
            ""icon"": ""Grass"",
            ""name"": ""PCL"",
            ""lastVersionId"": ""latest-release"",
            ""type"": ""latest-release"",
            ""lastUsed"": """ + DateTime.Now.ToString("yyyy'-'MM'-'dd") + "T" + DateTime.Now.ToString("HH':'mm':'ss") + @".0000Z""
        }
    },
    ""selectedProfile"": ""PCL"",
    ""clientToken"": ""23323323323323323323323323323333""
}";
                ModBase.WriteFile(Folder + "launcher_profiles.json", ResultJson, Encoding: Encoding.GetEncoding("GB18030"));
                ModBase.Log("[Minecraft] 已创建 launcher_profiles.json：" + Folder);
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "创建 launcher_profiles.json 失败（" + Folder + "）", ModBase.LogLevel.Feedback);
            }
        }

        #endregion

        #region 实例处理

        public const int McInstanceCacheVersion = 30;

        private static McInstance _McInstanceCurrent;
        private static object _McInstanceLast = 0; // 为 0 以保证与 Nothing 不相同，使得 UI 显示可以正常初始化
                                                   /// <summary>
    /// 当前的 Minecraft 版本。
    /// </summary>
        public static McInstance McInstanceCurrent
        {
            get
            {
                return _McInstanceCurrent;
            }
            set
            {
                if (ReferenceEquals(_McInstanceLast, value))
                    return;
                _McInstanceCurrent = value; // 由于有可能是 Nothing，导致无法初始化，才得这样弄一圈
                _McInstanceLast = value;
                if (value is null)
                    return;
                // 重置缓存的 Mod 文件夹
                PCL.PageDownloadCompDetail.CachedFolder.Clear();
            }
        }

        public class McInstance
        {

            /// <summary>
        /// 该实例的实例文件夹，以“\”结尾。
        /// </summary>
            public string Path { get; private set; }
            /// <summary>
        /// 应用版本隔离后，该实例所对应的 Minecraft 根文件夹，以“\”结尾。
        /// </summary>
            public string PathIndie
            {
                get
                {
                    if (ModBase.Setup.IsUnset("VersionArgumentIndieV2", instance: this))
                    {
                        if (!IsLoaded)
                            Load();
                        // 决定该实例是否应该被隔离
                        bool ShouldBeIndie()
                        {
                            // 从老的实例独立设置中迁移：-1 未决定，0 使用全局设置，1 手动开启，2 手动关闭
                            if (!ModBase.Setup.IsUnset("VersionArgumentIndie", instance: this) && Conversions.ToBoolean(Operators.ConditionalCompareObjectGreater(ModBase.Setup.Get("VersionArgumentIndie", instance: this), 0, false)))
                            {
                                ModBase.Log($"[Minecraft] 版本隔离初始化（{Name}）：从老的实例独立设置中迁移");
                                return Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(ModBase.Setup.Get("VersionArgumentIndie", instance: this), 1, false));
                            }
                            // 若实例文件夹下包含 mods 或 saves 文件夹，则自动开启版本隔离
                            var ModFolder = new DirectoryInfo(Path + @"mods\");
                            var SaveFolder = new DirectoryInfo(Path + @"saves\");
                            if (ModFolder.Exists && ModFolder.EnumerateFiles().Any() || SaveFolder.Exists && SaveFolder.EnumerateDirectories().Any())
                            {
                                ModBase.Log($"[Minecraft] 版本隔离初始化（{Name}）：实例文件夹下存在 mods 或 saves 文件夹，自动开启");
                                return true;
                            }
                            // 根据全局的默认设置决定是否隔离
                            bool IsRelease = State != McInstanceState.Fool && State != McInstanceState.Old && State != McInstanceState.Snapshot;
                            ModBase.Log($"[Minecraft] 版本隔离初始化（{Name}）：从全局默认设置中（{ModBase.Setup.Get("LaunchArgumentIndieV2")}）判断，State {ModBase.GetStringFromEnum(State)}，IsRelease {IsRelease}，Modable {Modable}");
                            switch (ModBase.Setup.Get("LaunchArgumentIndieV2"))
                            {
                                case var @case when Operators.ConditionalCompareObjectEqual(@case, 0, false): // 关闭
                                    {
                                        return false;
                                    }
                                case var case1 when Operators.ConditionalCompareObjectEqual(case1, 1, false): // 仅隔离可安装 Mod 的实例
                                    {
                                        return Version.HasLabyMod || Modable;
                                    }
                                case var case2 when Operators.ConditionalCompareObjectEqual(case2, 2, false): // 仅隔离非正式版
                                    {
                                        return !IsRelease;
                                    }
                                case var case3 when Operators.ConditionalCompareObjectEqual(case3, 3, false): // 隔离非正式版与可安装 Mod 的实例
                                    {
                                        return Version.HasLabyMod || Modable || !IsRelease; // 隔离所有实例
                                    }

                                default:
                                    {
                                        return true;
                                    }
                            }
                        };
                        ModBase.Setup.Set("VersionArgumentIndieV2", ShouldBeIndie(), instance: this);
                    }

                    return Conversions.ToBoolean(ModBase.Setup.Get("VersionArgumentIndieV2", instance: this)) ? Path : PathMcFolder;
                }
            }

            /// <summary>
        /// 该实例的实例文件夹名称。
        /// </summary>
            public string Name
            {
                get
                {
                    if (_Name is null && !string.IsNullOrEmpty(Path))
                        _Name = ModBase.GetFolderNameFromPath(Path);
                    return _Name;
                }
            }
            private string _Name = null;

            /// <summary>
        /// 显示的描述文本。
        /// </summary>
            public string Info = "该实例未被加载，请向作者反馈此问题";
            /// <summary>
        /// 该实例的列表检查原始结果，不受自定义影响。
        /// </summary>
            public McInstanceState State = McInstanceState.Error;
            /// <summary>
        /// 显示的实例图标。
        /// </summary>
            public string Logo;
            /// <summary>
        /// 是否为收藏的实例。
        /// </summary>
            public bool IsStar = false;
            /// <summary>
        /// 强制实例分类，0 为未启用，1 为隐藏，2 及以上为其他普通分类。
        /// </summary>
            public McInstanceCardType DisplayType = McInstanceCardType.Auto;
            /// <summary>
        /// 该实例是否可以安装 Mod。
        /// </summary>
            public bool Modable
            {
                get
                {
                    if (!IsLoaded)
                        Load();
                    return Version.HasFabric || Version.HasLegacyFabric || Version.HasQuilt || Version.HasForge || Version.HasLiteLoader || Version.HasNeoForge || Version.HasCleanroom || DisplayType == McInstanceCardType.API; // #223
                }
            }
            /// <summary>
        /// 实例信息。
        /// </summary>
            public McInstanceInfo Version
            {
                get
                {
                    if (_Version is null)
                    {
                        _Version = new McInstanceInfo();
                        #region 获取游戏版本
                        try
                        {

                            // 获取发布时间并判断是否为老版本
                            try
                            {
                                if (JsonObject["releaseTime"] is null)
                                {
                                    ReleaseTime = new DateTime(1970, 1, 1, 15, 0, 0); // 未知版本也可能显示为 1970 年
                                }
                                else
                                {
                                    ReleaseTime = JsonObject["releaseTime"].ToObject<DateTime>();
                                }
                                if (ReleaseTime.Year > 2000 && ReleaseTime <= new DateTime(2011, 11, 16)) // 2000 年到 2011 年 11 月 16 日之间
                                {
                                    _Version.McName = "Old";
                                    goto VersionSearchFinish;
                                }
                            }
                            catch
                            {
                                ReleaseTime = new DateTime(1970, 1, 1, 15, 0, 0);
                            }
                            // 实验性快照
                            if ((string)(JsonObject["type"] ?? "") == "pending")
                            {
                                _Version.McName = "pending";
                                goto VersionSearchFinish;
                            }
                            // 从 PCL 下载的版本信息中获取版本号
                            if (JsonObject["clientVersion"] is not null)
                            {
                                _Version.McName = (string)JsonObject["clientVersion"];
                                goto VersionSearchFinish;
                            }
                            // 从 HMCL 下载的版本信息中获取版本号
                            if (JsonObject["patches"] is not null)
                            {
                                foreach (JObject Patch in JsonObject["patches"])
                                {
                                    if ((Patch["id"] ?? "").ToString() == "game" && Patch["version"] is not null)
                                    {
                                        _Version.McName = Patch["version"].ToString();
                                        goto VersionSearchFinish;
                                    }
                                }
                            }
                            // 从 Forge / NeoForge / LabyMod Arguments 中获取版本号
                            if (JsonObject["arguments"] is not null)
                            {
                                if (JsonObject["arguments"]["game"] is not null)
                                {
                                    bool Mark = false;
                                    foreach (var Argument in JsonObject["arguments"]["game"])
                                    {
                                        if (Mark)
                                        {
                                            _Version.McName = Argument.ToString();
                                            goto VersionSearchFinish;
                                        }
                                        if (Argument.ToString() == "--fml.mcVersion")
                                            Mark = true;
                                    }
                                }
                                if (JsonObject["arguments"]["jvm"] is not null)
                                {
                                    foreach (var Argument in JsonObject["arguments"]["game"])
                                    {
                                        string RegexArgument = Argument.ToString().RegexSeek("(?<=-Dnet.labymod.running-version=)1.[0-9+.]+");
                                        if (RegexArgument is not null)
                                        {
                                            _Version.McName = RegexArgument;
                                            goto VersionSearchFinish;
                                        }
                                    }
                                }
                            }
                            // 从继承实例中获取版本号
                            if (!string.IsNullOrEmpty(InheritInstance))
                            {
                                _Version.McName = (JsonObject["jar"] ?? "").ToString(); // LiteLoader 优先使用 Jar
                                if (string.IsNullOrEmpty(_Version.McName))
                                    _Version.McName = InheritInstance;
                                goto VersionSearchFinish;
                            }
                            // 从下载地址中获取版本号
                            string Regex = (JsonObject["downloads"] ?? "").ToString().RegexSeek("(?<=launcher.mojang.com/mc/game/)[^/]*");
                            if (Regex is not null)
                            {
                                _Version.McName = Regex;
                                goto VersionSearchFinish;
                            }
                            // 从 Forge 版本中获取版本号
                            string LibrariesString = JsonObject["libraries"].ToString();
                            Regex = LibrariesString.RegexSeek("(?<=net.minecraftforge:forge:)1.[0-9+.]+") ?? LibrariesString.RegexSeek("(?<=net.minecraftforge:fmlloader:)1.[0-9+.]+");
                            if (Regex is not null)
                            {
                                _Version.McName = Regex;
                                goto VersionSearchFinish;
                            }
                            // 从 OptiFine 版本中获取版本号
                            Regex = LibrariesString.RegexSeek("(?<=optifine:OptiFine:)1.[0-9+.]+");
                            if (Regex is not null)
                            {
                                _Version.McName = Regex;
                                goto VersionSearchFinish;
                            }
                            // 从 Fabric / Quilt / Legacy Fabric 版本中获取版本号
                            Regex = LibrariesString.RegexSeek("(?<=((fabricmc)|(quiltmc)|(legacyfabric)):intermediary:)[^\"]*");
                            if (Regex is not null)
                            {
                                _Version.McName = Regex;
                                goto VersionSearchFinish;
                            }
                            // 从 jar 项中获取版本号
                            if (JsonObject["jar"] is not null)
                            {
                                _Version.McName = JsonObject["jar"].ToString();
                                goto VersionSearchFinish;
                            }
                            // 从 jar 文件的 version.json 中获取版本号
                            if (JsonVersion?["name"] is not null)
                            {
                                string JsonVerName = JsonVersion["name"].ToString();
                                if (JsonVerName.Length < 32) // 因为 wiki 说这玩意儿可能是个 hash，虽然我没发现
                                {
                                    _Version.McName = JsonVerName;
                                    ModBase.Log("[Minecraft] 从版本 jar 中的 version.json 获取到版本号：" + JsonVerName);
                                    goto VersionSearchFinish;
                                }
                            }
                            // 非准确的版本判断警告
                            ModBase.Log("[Minecraft] 无法完全确认 MC 版本号的实例：" + Name);
                            // 从文件夹名中获取
                            Regex = Name.RegexSeek(@"([0-9w]{5}[a-z]{1})|(1\.[0-9]+(\.[0-9]+)?(-(pre|rc)[1-9]?| Pre-Release( [1-9]{1})?)?)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                            if (Regex is not null)
                            {
                                _Version.McName = Regex;
                                goto VersionSearchFinish;
                            }
                            // 从 Json 出现的版本号中获取
                            JObject JsonRaw = (JObject)JsonObject.DeepClone();
                            JsonRaw.Remove("libraries");
                            string JsonRawText = JsonRaw.ToString();
                            Regex = JsonRawText.RegexSeek(@"([0-9w]{5}[a-z]{1})|(1\.[0-9]+(\.[0-9]+)?(-(pre|rc)[1-9]?| Pre-Release( [1-9]{1})?)?)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                            if (Regex is not null)
                            {
                                _Version.McName = Regex;
                                goto VersionSearchFinish;
                            }
                            // 无法获取
                            _Version.McName = "Unknown";
                            Info = "PCL 无法识别该实例的 MC 版本号";
                        }
                        catch (Exception ex)
                        {
                            ModBase.Log(ex, "识别 Minecraft 版本时出错");
                            _Version.McName = "Unknown";
                            Info = "无法识别：" + ex.Message;
                        }

                    VersionSearchFinish:
                        ;

                        // 获取版本号
                        if (_Version.McName.StartsWithF("1."))
                        {
                            string[] SplitVersion = _Version.McName.Split(' ', '_', '-', '.');
                            string SplitResult;
                            // 分割获取信息
                            SplitResult = SplitVersion.Count() >= 2 ? SplitVersion[1] : "0";
                            _Version.McCodeMain = Conversions.ToInteger(SplitResult.Length <= 2 ? global::PCL.ModBase.Val(SplitResult) : "0");
                            SplitResult = SplitVersion.Count() >= 3 ? SplitVersion[2] : "0";
                            _Version.McCodeSub = Conversions.ToInteger(SplitResult.Length <= 2 ? global::PCL.ModBase.Val(SplitResult) : "0");
                        }
                        else if (!IsVersionNameLikeRelease(_Version.McName) || _Version.McName == "pending")
                        {
                            _Version.McCodeMain = 99;
                            _Version.McCodeSub = 99;
                        }
                        #endregion
                    }
                    return _Version;
                }
                set
                {
                    _Version = value;
                }
            }
            private McInstanceInfo _Version = null;

            /// <summary>
        /// 实例的发布时间。
        /// </summary>
            public DateTime ReleaseTime = new DateTime(1970, 1, 1, 15, 0, 0);

            /// <summary>
        /// 该实例的 JSON 文本。
        /// </summary>
            public string JsonText
            {
                get
                {
                    // 快速检查 JSON 是否以 { 开头、} 结尾；忽略空白字符
                    bool FastJsonCheck(string Json)
                    {
                        string TrimedJson = Json.Trim();
                        return TrimedJson.StartsWithF("{") && TrimedJson.EndsWithF("}");
                    };
                    if (_JsonText is null)
                    {
                        string JsonPath = Path + Name + ".json";
                        if (!File.Exists(JsonPath))
                        {
                            // 如果文件夹下只有一个 JSON 文件，则将其作为实例 JSON
                            string[] JsonFiles = Directory.GetFiles(Path, "*.json");
                            if (JsonFiles.Count() == 1)
                            {
                                JsonPath = JsonFiles[0];
                                ModBase.Log("[Minecraft] 未找到同名实例 JSON，自动换用 " + JsonPath, ModBase.LogLevel.Debug);
                            }
                            else
                            {
                                throw new Exception($"未找到实例 JSON 文件：{Path}{Name}.json");
                            }
                        }
                        _JsonText = ModBase.ReadFile(JsonPath);
                        // 如果 ReadFile 失败会返回空字符串；这可能是由于文件被临时占用，故延时后重试
                        if (!FastJsonCheck(_JsonText))
                        {
                            if (ModBase.RunInUi())
                            {
                                ModBase.Log("[Minecraft] 实例 JSON 文件为空或有误，由于代码在主线程运行，将不再进行重试", ModBase.LogLevel.Debug);
                                ModBase.GetJson(_JsonText); // 触发异常
                            }
                            else
                            {
                                ModBase.Log($"[Minecraft] 实例 JSON 文件为空或有误，将在 2s 后重试读取（{JsonPath}）", ModBase.LogLevel.Debug);
                                Thread.Sleep(2000);
                                _JsonText = ModBase.ReadFile(JsonPath);
                                if (!FastJsonCheck(_JsonText))
                                    ModBase.GetJson(_JsonText);
                            } // 触发异常
                        }
                    }
                    return _JsonText;
                }
                set
                {
                    _JsonText = value;
                }
            }
            private string _JsonText = null;
            /// <summary>
        /// 该实例的 JSON 对象。
        /// 若 JSON 存在问题，在获取该属性时即会抛出异常。
        /// </summary>
            public JObject JsonObject
            {
                get
                {
                    if (_JsonObject is null)
                    {
                        string Text = JsonText; // 触发 JsonText 的 Get 事件
                        try
                        {
                            _JsonObject = (JObject)ModBase.GetJson(Text);
                            // 转换 HMCL 关键项
                            if (_JsonObject.ContainsKey("patches") && !_JsonObject.ContainsKey("time"))
                            {
                                IsHmclFormatJson = true;
                                // 合并 JSON
                                // Dim HasOptiFine As Boolean = False, HasForge As Boolean = False
                                JObject CurrentObject = null;
                                var SubjsonList = new List<JObject>();
                                foreach (JObject Subjson in _JsonObject["patches"])
                                    SubjsonList.Add(Subjson);
                                SubjsonList.Sort((left, right) => ModBase.Val((left["priority"] ?? "0").ToString()) < ModBase.Val((right["priority"] ?? "0").ToString()));
                                foreach (JObject Subjson in SubjsonList)
                                {
                                    string Id = (string)Subjson["id"];
                                    if (Id is not null)
                                    {
                                        // 合并 JSON
                                        ModBase.Log("[Minecraft] 合并 HMCL 分支项：" + Id);
                                        if (CurrentObject is not null)
                                        {
                                            CurrentObject.Merge(Subjson);
                                        }
                                        else
                                        {
                                            CurrentObject = Subjson;
                                        }
                                    }
                                    else
                                    {
                                        ModBase.Log("[Minecraft] 存在为空的 HMCL 分支项");
                                    }
                                }
                                _JsonObject = CurrentObject;
                                // 修改附加项
                                _JsonObject["id"] = Name;
                                if (_JsonObject.ContainsKey("inheritsFrom"))
                                    _JsonObject.Remove("inheritsFrom");
                            }
                            // 与继承实例合并
                            object InheritInstance = null;
                            do
                            {
                                try
                                {
                                    InheritInstance = _JsonObject["inheritsFrom"] is null ? "" : _JsonObject["inheritsFrom"].ToString();
                                    if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(InheritInstance, Name, false)))
                                    {
                                        ModBase.Log("[Minecraft] 自引用的继承实例：" + Name, ModBase.LogLevel.Debug);
                                        InheritInstance = "";
                                        break;
                                    }

                                Recheck:
                                    ;

                                    if (Conversions.ToBoolean(Operators.ConditionalCompareObjectNotEqual(InheritInstance, "", false)))
                                    {
                                        var Inherit = new McInstance(Conversions.ToString(InheritInstance));
                                        // 继续循环
                                        if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(Inherit.InheritInstance, InheritInstance, false)))
                                            throw new Exception(Conversions.ToString(Operators.ConcatenateObject("版本依赖项出现嵌套：", InheritInstance)));
                                        InheritInstance = Inherit.InheritInstance;
                                        // 合并
                                        Inherit.JsonObject.Merge(_JsonObject);
                                        _JsonObject = Inherit.JsonObject;
                                        goto Recheck;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    ModBase.Log(ex, "合并实例依赖项 JSON 失败（" + (InheritInstance ?? "null").ToString() + "）");
                                }
                            }
                            while (false);
                        }
                        catch (Exception ex)
                        {
                            throw new Exception("初始化实例 JSON 时失败（" + (Name ?? "null") + "）", ex);
                        }
                    }
                    return _JsonObject;
                }
                set
                {
                    _JsonObject = value;
                }
            }
            private JObject _JsonObject = null;
            /// <summary>
        /// 是否为旧版 JSON 格式。
        /// </summary>
            public bool IsOldJson
            {
                get
                {
                    return JsonObject["minecraftArguments"] is not null && (string)JsonObject["minecraftArguments"] != "";
                }
            }
            /// <summary>
        /// JSON 是否为 HMCL 格式。
        /// </summary>
            public bool IsHmclFormatJson { get; set; } = false;

            /// <summary>
        /// 实例 JAR 中的 version.json 文件对象。
        /// 若没有则返回 Nothing。
        /// </summary>
            public JObject JsonVersion
            {
                get
                {
                    if (!JsonVersionInited)
                    {
                        JsonVersionInited = true;
                        if (File.Exists(Path + Name + ".jar"))
                        {
                            try
                            {
                                using (var JarArchive = new ZipArchive(new FileStream(Path + Name + ".jar", FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))
                                {
                                    var VersionJson = JarArchive.GetEntry("version.json");
                                    if (VersionJson is not null)
                                    {
                                        using (var VersionJsonStream = new StreamReader(VersionJson.Open()))
                                        {
                                            _JsonVersion = (JObject)ModBase.GetJson(VersionJsonStream.ReadToEnd());
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                ModBase.Log(ex, "从实例 JAR 中读取 version.json 失败");
                            }
                        }
                    }
                    return _JsonVersion;
                }
            }
            private bool JsonVersionInited = false;
            private JObject _JsonVersion = null;

            /// <summary>
        /// 该实例的依赖实例。若无依赖实例则为空字符串。
        /// </summary>
            public string InheritInstance
            {
                get
                {
                    if (_InheritVersion is null)
                    {
                        _InheritVersion = (JsonObject["inheritsFrom"] ?? "").ToString();
                        // 由于过老的 LiteLoader 中没有 Inherits（例如 1.5.2），需要手动判断以获取真实继承实例
                        // 此外，由于这里的加载早于实例种类判断，所以需要手动判断是否为 LiteLoader
                        // 如果实例提供了不同的 JAR，代表所需的 JAR 可能已被更改，则跳过 Inherit 替换
                        if (JsonText.Contains("liteloader") && (Version.McName ?? "") != (Name ?? "") && !JsonText.Contains("logging"))
                        {
                            if (((JsonObject["jar"] ?? Version.McName).ToString() ?? "") == (Version.McName ?? ""))
                                _InheritVersion = Version.McName;
                        }
                        // HMCL 实例无 JSON
                        if (IsHmclFormatJson)
                            _InheritVersion = "";
                    }
                    return _InheritVersion;
                }
            }
            private string _InheritVersion = null;

            /// <summary></summary>
        /// <param name="Path">实例名，或实例文件夹的完整路径（不规定是否以 \ 结尾）。</param>
            public McInstance(string Path)
            {
                this.Path = (Path.Contains(":") ? "" : PathMcFolder + @"versions\") + Path + (Path.EndsWithF(@"\") ? "" : @"\"); // 补全完整路径
                                                                                                                                 // 补全右划线
            }

            /// <summary>
        /// 检查 Minecraft 版本，若检查通过 State 则为 Original 且返回 True。
        /// </summary>
            public bool Check()
            {

                // 检查文件夹
                if (!Directory.Exists(Path))
                {
                    State = McInstanceState.Error;
                    Info = "未找到实例 " + Name;
                    return false;
                }
                // 检查权限
                try
                {
                    Directory.CreateDirectory(Path + @"PCL\");
                    ModBase.CheckPermissionWithException(Path + @"PCL\");
                }
                catch (Exception ex)
                {
                    State = McInstanceState.Error;
                    Info = "PCL 没有对该文件夹的访问权限，请右键以管理员身份运行 PCL";
                    ModBase.Log(ex, "没有访问实例文件夹的权限");
                    return false;
                }
                // 确认 JSON 可用性
                try
                {
                    var JsonObjCheck = JsonObject;
                }
                catch (Exception ex)
                {
                    ModBase.Log(ex, "实例 JSON 可用性检查失败（" + Path + "）");
                    JsonText = "";
                    JsonObject = null;
                    Info = ex.Message;
                    State = McInstanceState.Error;
                    return false;
                }
                // 检查依赖实例
                try
                {
                    if (!string.IsNullOrEmpty(InheritInstance))
                    {
                        if (!File.Exists(ModBase.GetPathFromFullPath(Path) + InheritInstance + @"\" + InheritInstance + ".json"))
                        {
                            State = McInstanceState.Error;
                            Info = "需要安装 " + InheritInstance + " 作为前置实例";
                            return false;
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModBase.Log(ex, "依赖实例检查出错（" + Name + "）");
                    State = McInstanceState.Error;
                    Info = "未知错误：" + ex.ToString();
                    return false;
                }

                State = McInstanceState.Original;
                return true;
            }
            /// <summary>
        /// 加载 Minecraft 实例的详细信息。不使用其缓存，且会更新缓存。
        /// </summary>
            public McInstance Load()
            {
                try
                {
                    // 检查实例，若出错则跳过数据确定阶段
                    if (!Check())
                        goto ExitDataLoad;
                    #region 确定实例分类
                    switch (Version.McName ?? "") // 在获取 Version.Original 对象时会完成它的加载
                    {
                        case "Unknown":
                            {
                                State = McInstanceState.Error;
                                break;
                            }
                        case "Old":
                            {
                                State = McInstanceState.Old; // 根据 API 进行筛选
                                break;
                            }

                        default:
                            {
                                string RealJson = (JsonObject ?? JsonText).ToString();
                                // 愚人节与快照版本
                                if ((JsonObject["type"] ?? "").ToString() == "fool" || !string.IsNullOrEmpty(GetMcFoolName(Version.McName)))
                                {
                                    State = McInstanceState.Fool;
                                }
                                else if (Version.McName.ContainsF("w", true) || Name.ContainsF("combat", true) || Version.McName.ContainsF("rc", true) || Version.McName.ContainsF("pre", true) || Version.McName.ContainsF("experimental", true) || (JsonObject["type"] ?? "").ToString() == "snapshot" || (JsonObject["type"] ?? "").ToString() == "pending")
                                {
                                    State = McInstanceState.Snapshot;
                                }
                                // OptiFine
                                if (RealJson.Contains("optifine"))
                                {
                                    State = McInstanceState.OptiFine;
                                    Version.HasOptiFine = true;
                                    Version.OptiFineVersion = RealJson.RegexSeek("(?<=HD_U_)[^\":/]+") ?? "未知版本";
                                }
                                // LiteLoader
                                if (RealJson.Contains("liteloader"))
                                {
                                    State = McInstanceState.LiteLoader;
                                    Version.HasLiteLoader = true;
                                }
                                // Fabric、Forge、Quilt、LabyMod、Legacy Fabric
                                if (RealJson.Contains("labymod_data"))
                                {
                                    State = McInstanceState.LabyMod;
                                    Version.HasLabyMod = true;
                                    Version.LabyModVersion = (string)JsonObject["labymod_data"]["version"];
                                }
                                else if (RealJson.Contains("net.legacyfabric:intermediary"))
                                {
                                    State = McInstanceState.LegacyFabric;
                                    Version.HasLegacyFabric = true;
                                    Version.LegacyFabricVersion = (RealJson.RegexSeek(@"(?<=(net.fabricmc:fabric-loader:))[0-9\.]+(\+build.[0-9]+)?") ?? "未知版本").Replace("+build", "");
                                }
                                else if (RealJson.Contains("net.fabricmc:fabric-loader"))
                                {
                                    State = McInstanceState.Fabric;
                                    Version.HasFabric = true;
                                    Version.FabricVersion = (RealJson.RegexSeek(@"(?<=(net.fabricmc:fabric-loader:))[0-9\.]+(\+build.[0-9]+)?") ?? "未知版本").Replace("+build", "");
                                }
                                else if (RealJson.Contains("org.quiltmc:quilt-loader"))
                                {
                                    State = McInstanceState.Quilt;
                                    Version.HasQuilt = true;
                                    Version.QuiltVersion = (RealJson.RegexSeek(@"(?<=(org.quiltmc:quilt-loader:))[0-9\.]+(\+build.[0-9]+)?((-beta.)[0-9]([0-9]?))") ?? "未知版本").Replace("+build", "");
                                }
                                else if (RealJson.Contains("com.cleanroommc:cleanroom:"))
                                {
                                    State = McInstanceState.Cleanroom;
                                    Version.HasCleanroom = true;
                                    Version.CleanroomVersion = (RealJson.RegexSeek(@"(?<=(com.cleanroommc:cleanroom:))[0-9\.]+(\+build.[0-9]+)?(-alpha)?") ?? "未知版本").Replace("+build", "");
                                }
                                else if (RealJson.Contains("minecraftforge") && !RealJson.Contains("net.neoforge"))
                                {
                                    State = McInstanceState.Forge;
                                    Version.HasForge = true;
                                    Version.ForgeVersion = RealJson.RegexSeek(@"(?<=forge:[0-9\.]+(_pre[0-9]*)?\-)[0-9\.]+");
                                    if (Version.ForgeVersion is null)
                                        Version.ForgeVersion = RealJson.RegexSeek(@"(?<=net\.minecraftforge:minecraftforge:)[0-9\.]+");
                                    if (Version.ForgeVersion is null)
                                        Version.ForgeVersion = RealJson.RegexSeek(@"(?<=net\.minecraftforge:fmlloader:[0-9\.]+-)[0-9\.]+") ?? "未知版本";
                                }
                                else if (RealJson.Contains("net.neoforge"))
                                {
                                    // 1.20.1 JSON 范例："--fml.forgeVersion", "47.1.99"
                                    // 1.20.2+ JSON 范例："--fml.neoForgeVersion", "20.6.119-beta"
                                    State = McInstanceState.NeoForge;
                                    Version.HasNeoForge = true;
                                    Version.NeoForgeVersion = RealJson.RegexSeek("(?<=orgeVersion\",[^\"]*?\")[^\"]+(?=\",)") ?? "未知版本";
                                }
                                Version.IsApiLoaded = true;
                                break;
                            }
                    }
                #endregion
                ExitDataLoad:
                    ;

                    // 确定实例图标
                    Logo = Config.Instance.LogoPath(Path);
                    if (string.IsNullOrEmpty(Logo) || !Config.Instance.IsLogoCustom(Path))
                    {
                        switch (State)
                        {
                            case McInstanceState.Original:
                                {
                                    Logo = ModBase.PathImage + "Blocks/Grass.png";
                                    break;
                                }
                            case McInstanceState.Snapshot:
                                {
                                    Logo = ModBase.PathImage + "Blocks/CommandBlock.png";
                                    break;
                                }
                            case McInstanceState.Old:
                                {
                                    Logo = ModBase.PathImage + "Blocks/CobbleStone.png";
                                    break;
                                }
                            case McInstanceState.Forge:
                                {
                                    Logo = ModBase.PathImage + "Blocks/Anvil.png";
                                    break;
                                }
                            case McInstanceState.NeoForge:
                                {
                                    Logo = ModBase.PathImage + "Blocks/NeoForge.png";
                                    break;
                                }
                            case McInstanceState.Cleanroom:
                                {
                                    Logo = ModBase.PathImage + "Blocks/Cleanroom.png";
                                    break;
                                }
                            case McInstanceState.Fabric:
                                {
                                    Logo = ModBase.PathImage + "Blocks/Fabric.png";
                                    break;
                                }
                            case McInstanceState.LegacyFabric:
                                {
                                    Logo = ModBase.PathImage + "Blocks/Fabric.png";
                                    break;
                                }
                            case McInstanceState.Quilt:
                                {
                                    Logo = ModBase.PathImage + "Blocks/Quilt.png";
                                    break;
                                }
                            case McInstanceState.OptiFine:
                                {
                                    Logo = ModBase.PathImage + "Blocks/GrassPath.png";
                                    break;
                                }
                            case McInstanceState.LiteLoader:
                                {
                                    Logo = ModBase.PathImage + "Blocks/Egg.png";
                                    break;
                                }
                            case McInstanceState.Fool:
                                {
                                    Logo = ModBase.PathImage + "Blocks/GoldBlock.png";
                                    break;
                                }
                            case McInstanceState.LabyMod:
                                {
                                    Logo = ModBase.PathImage + "Blocks/LabyMod.png";
                                    break;
                                }

                            default:
                                {
                                    Logo = ModBase.PathImage + "Blocks/RedstoneBlock.png";
                                    break;
                                }
                        }
                    }
                    // 确定实例描述
                    if (State == McInstanceState.Error)
                    {
                        Info = Info;
                    }
                    else
                    {
                        Info = Config.Instance.CustomInfo(Path);
                        if ((Info ?? "") == (GetDefaultDescription() ?? ""))
                            Info = "";
                    }
                    // 确定实例收藏状态
                    IsStar = Config.Instance.Starred(Path);
                    // 确定实例显示种类
                    DisplayType = (McInstanceCardType)Conversions.ToInteger(Config.Instance.CardType(Path));
                    // 写入缓存
                    if (Directory.Exists(Path))
                    {
                        Config.Instance.State(Path) = State;
                        Config.Instance.Info(Path) = Info;
                        Config.Instance.LogoPath(Path) = Logo;
                    }
                    if (State != McInstanceState.Error)
                    {
                        Config.Instance.ReleaseTime(Path) = ReleaseTime.ToString("yyyy'-'MM'-'dd HH':'mm");
                        Config.Instance.FabricVersion(Path) = Version.FabricVersion;
                        Config.Instance.LegacyFabricVersion(Path) = Version.LegacyFabricVersion;
                        Config.Instance.QuiltVersion(Path) = Version.QuiltVersion;
                        Config.Instance.LabyModVersion(Path) = Version.LabyModVersion;
                        Config.Instance.OptiFineVersion(Path) = Version.OptiFineVersion;
                        Config.Instance.HasLiteLoader(Path) = Version.HasLiteLoader;
                        Config.Instance.ForgeVersion(Path) = Version.ForgeVersion;
                        Config.Instance.NeoForgeVersion(Path) = Version.NeoForgeVersion;
                        Config.Instance.CleanroomVersion(Path) = Version.CleanroomVersion;
                        Config.Instance.SortCode(Path) = Version.SortCode;
                        Config.Instance.McVersion(Path) = Version.McName;
                        Config.Instance.VersionMajor(Path) = Version.McCodeMain;
                        Config.Instance.VersionMinor(Path) = Version.McCodeSub;
                    }
                }
                catch (Exception ex)
                {
                    Info = "未知错误：" + ex.ToString();
                    Logo = ModBase.PathImage + "Blocks/RedstoneBlock.png";
                    State = McInstanceState.Error;
                    ModBase.Log(ex, "加载实例失败（" + Name + "）", ModBase.LogLevel.Feedback);
                }
                finally
                {
                    IsLoaded = true;
                }
                return this;
            }
            /// <summary>
        /// 获取实例的默认描述。
        /// </summary>
            public string GetDefaultDescription()
            {
                string Info = "";
                switch (State)
                {
                    case McInstanceState.Snapshot:
                        {
                            if (Version.McName.ContainsF("pre", true))
                            {
                                Info = "预发布版 " + Version.McName;
                            }
                            else if (Version.McName.ContainsF("rc", true))
                            {
                                Info = "发布候选 " + Version.McName;
                            }
                            else if (Version.McName.Contains("experimental") || Version.McName == "pending")
                            {
                                Info = "实验性快照";
                            }
                            else
                            {
                                Info = "快照 " + Version.McName;
                            }

                            break;
                        }
                    case McInstanceState.Old:
                        {
                            Info = "远古版本";
                            break;
                        }
                    case McInstanceState.Original:
                    case McInstanceState.Forge:
                    case McInstanceState.NeoForge:
                    case McInstanceState.Fabric:
                    case McInstanceState.LegacyFabric:
                    case McInstanceState.Quilt:
                    case McInstanceState.LabyMod:
                    case McInstanceState.OptiFine:
                    case McInstanceState.LiteLoader:
                    case McInstanceState.Cleanroom:
                        {
                            Info = Version.ToString();
                            break;
                        }
                    case McInstanceState.Fool:
                        {
                            Info = GetMcFoolName(Version.McName);
                            break;
                        }
                    case McInstanceState.Error:
                        {
                            return this.Info; // 已有错误信息
                        }

                    default:
                        {
                            Info = "发生了未知错误，请向作者反馈此问题";
                            break;
                        }
                }
                return Info;
            }

            public bool IsLoaded = false;

            public override bool Equals(object obj)
            {
                McInstance version = obj as McInstance;
                return version is not null && (Path ?? "") == (version.Path ?? "");
            }
            public static bool operator ==(McInstance a, McInstance b)
            {
                if (a is null && b is null)
                    return true;
                if (a is null || b is null)
                    return false;
                return (a.Path ?? "") == (b.Path ?? "");
            }
            public static bool operator !=(McInstance a, McInstance b)
            {
                return !(a == b);
            }

        }
        public enum McInstanceState
        {
            Error,
            Original,
            Snapshot,
            Fool,
            OptiFine,
            Old,
            Forge,
            NeoForge,
            LiteLoader,
            Fabric,
            LegacyFabric,
            Quilt,
            Cleanroom,
            LabyMod
        }

        /// <summary>
    /// 某个 Minecraft 实例的版本名、附加组件信息。
    /// </summary>
        public class McInstanceInfo
        {

            /// <summary>
        /// 实例的 API 信息是否已加载。
        /// </summary>
            public bool IsApiLoaded = false;

            // 原版

            /// <summary>
        /// 原版版本名。如 1.12.2，16w01a。
        /// </summary>
            public string McName;
            /// <summary>
        /// 原版主版本号，如 12（For 1.12.2），快照则固定为 99。不可用则为 -1。
        /// </summary>
            public int McCodeMain = -1;
            /// <summary>
        /// 原版次版本号，如 2（For 1.12.2），快照则固定为 99。不可用则为 -1。
        /// </summary>
            public int McCodeSub = -1;
            /// <summary>
        /// 是否为非快照版，且读取到了一个有效的原版版本号。
        /// </summary>
            public bool IsStandardVersion
            {
                get
                {
                    return McCodeMain > -1 && McCodeMain < 99 && McCodeSub > -1 && McCodeSub < 99;
                }
            }
            /// <summary>
        /// 标准的原版版本号。
        /// 若为快照版或没有有效版本号，则返回 0。
        /// </summary>
            public Version McInstance
            {
                get
                {
                    if (!IsStandardVersion)
                        return new Version(0, 0, 0);
                    return new Version(1, McCodeMain, McCodeSub);
                }
            }

            // OptiFine

            /// <summary>
        /// 该实例是否通过 JSON 安装了 OptiFine。
        /// </summary>
            public bool HasOptiFine = false;
            /// <summary>
        /// OptiFine 版本号，如 C8、C9_pre10。
        /// </summary>
            public string OptiFineVersion = "";

            // Forge

            /// <summary>
        /// 该实例是否安装了 Forge。
        /// </summary>
            public bool HasForge = false;
            /// <summary>
        /// Forge 版本号，如 31.1.2、14.23.5.2847。
        /// </summary>
            public string ForgeVersion = "";

            // NeoForge

            /// <summary>
        /// 该实例是否安装了 NeoForge。
        /// </summary>
            public bool HasNeoForge = false;
            /// <summary>
        /// NeoForge 版本号，如 21.0.2-beta、47.1.79。
        /// </summary>
            public string NeoForgeVersion = "";

            // Cleanroom

            /// <summary>
        /// 该实例是否安装了 Cleanroom。
        /// </summary>
            public bool HasCleanroom = false;
            /// <summary>
        /// Cleanroom 版本号，如 0.2.4-alpha。
        /// </summary>
            public string CleanroomVersion = "";

            // Fabric

            /// <summary>
        /// 该实例是否安装了 Fabric。
        /// </summary>
            public bool HasFabric = false;
            /// <summary>
        /// Fabric 版本号，如 0.7.2.175。
        /// </summary>
            public string FabricVersion = "";

            // LegacyFabric

            /// <summary>
        /// 该实例是否安装了 Fabric。
        /// </summary>
            public bool HasLegacyFabric = false;
            /// <summary>
        /// Fabric 版本号，如 0.7.2.175。
        /// </summary>
            public string LegacyFabricVersion = "";


            // Quilt

            /// <summary>
        /// 该实例是否安装了 Quilt。
        /// </summary>
            public bool HasQuilt = false;
            /// <summary>
        /// Quilt 版本号，如 0.26.1-beta.1、0.26.0。
        /// </summary>
            public string QuiltVersion = "";

            // LabyMod

            /// <summary>
        /// 该实例是否安装了 LabyMod。
        /// </summary>
            public bool HasLabyMod = false;
            /// <summary>
        /// LabyMod 版本号，如 4.2.59。
        /// </summary>
            public string LabyModVersion = "";

            // LiteLoader

            /// <summary>
        /// 该实例是否安装了 LiteLoader。
        /// </summary>
            public bool HasLiteLoader = false;

            // API

            /// <summary>
        /// 生成对此实例信息的用户友好的描述性字符串。
        /// </summary>
            public override string ToString()
            {
                string ToStringRet = default;
                ToStringRet = "";
                if (HasForge)
                    ToStringRet += ", Forge" + (ForgeVersion == "未知版本" ? "" : " " + ForgeVersion);
                if (HasNeoForge)
                    ToStringRet += ", NeoForge" + (NeoForgeVersion == "未知版本" ? "" : " " + NeoForgeVersion);
                if (HasCleanroom)
                    ToStringRet += ", Cleanroom" + (CleanroomVersion == "未知版本" ? "" : " " + CleanroomVersion);
                if (HasFabric)
                    ToStringRet += ", Fabric" + (FabricVersion == "未知版本" ? "" : " " + FabricVersion);
                if (HasLegacyFabric)
                    ToStringRet += ", LegacyFabric" + (LegacyFabricVersion == "未知版本" ? "" : " " + LegacyFabricVersion);
                if (HasQuilt)
                    ToStringRet += ", Quilt" + (QuiltVersion == "未知版本" ? "" : " " + QuiltVersion);
                if (HasLabyMod)
                    ToStringRet += ", LabyMod" + (LabyModVersion == "未知版本" ? "" : " " + LabyModVersion);
                if (HasOptiFine)
                    ToStringRet += ", OptiFine" + (OptiFineVersion == "未知版本" ? "" : " " + OptiFineVersion);
                if (HasLiteLoader)
                    ToStringRet += ", LiteLoader";
                if (string.IsNullOrEmpty(ToStringRet))
                {
                    return "原版 " + McName;
                }
                else
                {
                    return McName + ToStringRet + (ModBase.ModeDebug ? " (" + SortCode + "#)" : "");
                }
            }

            /// <summary>
        /// 用于排序比较的编号。
        /// </summary>
            public int SortCode
            {
                get
                {
                    if (_SortCode == -2)
                    {
                        // 初始化
                        try
                        {
                            if (HasLegacyFabric)
                            {
                                if (LegacyFabricVersion == "未知版本")
                                    return 0;
                                string[] SubVersions = FabricVersion.Split(".");
                                if (SubVersions.Length >= 3)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 10000d + ModBase.Val(SubVersions[1]) * 100d + ModBase.Val(SubVersions[2]));
                                }
                                else
                                {
                                    throw new Exception("无效的 LegacyFabric 版本：" + LegacyFabricVersion);
                                }
                            }
                            else if (HasFabric)
                            {
                                if (FabricVersion == "未知版本")
                                    return 0;
                                string[] SubVersions = FabricVersion.Split(".");
                                if (SubVersions.Length >= 3)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 10000d + ModBase.Val(SubVersions[1]) * 100d + ModBase.Val(SubVersions[2]));
                                }
                                else
                                {
                                    throw new Exception("无效的 Fabric 版本：" + FabricVersion);
                                }
                            }
                            else if (HasQuilt)
                            {
                                if (QuiltVersion == "未知版本")
                                    return 0;
                                bool IsBeta = QuiltVersion.Contains("-beta");
                                string[] SubVersions = QuiltVersion.Replace("-beta", "").Split(".");
                                if (SubVersions.Length >= 3)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 10000d + ModBase.Val(SubVersions[1]) * 100d + ModBase.Val(SubVersions[2]) + Conversions.ToDouble(IsBeta));
                                }
                                else
                                {
                                    throw new Exception("无效的 Quilt 版本：" + QuiltVersion);
                                }
                            }
                            else if (HasCleanroom)
                            {
                                if (CleanroomVersion == "未知版本")
                                    return 0;
                                bool IsAlpha = CleanroomVersion.Contains("-alpha");
                                string[] SubVersions = CleanroomVersion.Replace("-alpha", "").Split(".");
                                if (SubVersions.Length >= 3)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 10000d + ModBase.Val(SubVersions[1]) * 100d + ModBase.Val(SubVersions[2]) + Conversions.ToDouble(IsAlpha));
                                }
                                else
                                {
                                    throw new Exception("无效的 Cleanroom 版本：" + CleanroomVersion);
                                }
                            }
                            else if (HasForge || HasNeoForge)
                            {
                                if (ForgeVersion == "未知版本" && NeoForgeVersion == "未知版本")
                                    return 0;
                                string[] SubVersions = HasForge ? ForgeVersion.Split(".") : NeoForgeVersion.Split(".");
                                if (SubVersions.Length == 4)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 1000000d + ModBase.Val(SubVersions[1]) * 10000d + ModBase.Val(SubVersions[3]));
                                }
                                else if (SubVersions.Length == 3)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 1000000d + ModBase.Val(SubVersions[1]) * 10000d + ModBase.Val(SubVersions[2]));
                                }
                                else
                                {
                                    throw new Exception("无效的 Neo/Forge 版本：" + ForgeVersion);
                                }
                            }
                            else if (HasLabyMod)
                            {
                                if (LabyModVersion == "未知版本")
                                    return 0;
                                string[] SubVersions = LabyModVersion.Split(".");
                                if (SubVersions.Length == 4)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 1000000d + ModBase.Val(SubVersions[1]) * 10000d + ModBase.Val(SubVersions[3]));
                                }
                                else if (SubVersions.Length == 3)
                                {
                                    _SortCode = (int)Math.Round(ModBase.Val(SubVersions[0]) * 1000000d + ModBase.Val(SubVersions[1]) * 10000d + ModBase.Val(SubVersions[2]));
                                }
                                else
                                {
                                    throw new Exception("无效的 LabyMod 版本：" + LabyModVersion);
                                }
                            }
                            else if (HasOptiFine)
                            {
                                if (OptiFineVersion == "未知版本")
                                    return 0;
                                // 由对应原版次级版本号（2 位）、字母（2 位）、末尾数字（2 位）、测试标记（2 位，正式版为 99，Pre[x] 为 50+x，Beta[x] 为 x）组成
                                _SortCode = (int)Math.Round((McCodeSub >= 0 ? McCodeSub : 0) * 1000000 + (Strings.Asc(Conversions.ToChar(Strings.Left(OptiFineVersion.ToUpper(), 1))) - Strings.Asc('A') + 1) * 10000 + ModBase.Val(Strings.Right(OptiFineVersion, OptiFineVersion.Length - 1).RegexSeek("[0-9]+")) * 100d);                    // 第一段：原版次级版本号（2 位）
                                                                                                                                                                                                                                                                                                                                                // 第二段：字母编号（2 位），如 G2 中的 G（7）
                                                                                                                                                                                                                                                                                                                                                // 第三段：末尾数字（2 位），如 C5 beta4 中的 5
                                                                                                                                                                                                                                                                                                                                                // 第三段：测试标记
                                if (OptiFineVersion.ContainsF("pre", true))
                                    _SortCode += 50;
                                if (OptiFineVersion.ContainsF("pre", true) || OptiFineVersion.ContainsF("beta", true))
                                {
                                    if (ModBase.Val(Strings.Right(OptiFineVersion, 1)) == 0d && Strings.Right(OptiFineVersion, 1) != "0")
                                    {
                                        _SortCode += 1; // 为 pre 或 beta 结尾，视作 1
                                    }
                                    else
                                    {
                                        _SortCode = (int)Math.Round(_SortCode + ModBase.Val(OptiFineVersion.ToLower().RegexSeek("(?<=((pre)|(beta)))[0-9]+")));
                                    }
                                }
                                else
                                {
                                    _SortCode += 99;
                                }
                            }
                            else
                            {
                                _SortCode = -1;
                            }
                        }
                        catch (Exception ex)
                        {
                            _SortCode = -1;
                            ModBase.Log(ex, "获取 API 版本信息失败：" + ToString());
                        }
                    }
                    return _SortCode;
                }
                set
                {
                    _SortCode = value;
                }
            }
            private int _SortCode = -2;

        }

        /// <summary>
    /// 根据版本名获取对应的愚人节版本描述。非愚人节版本会返回空字符串。
    /// </summary>
        public static string GetMcFoolName(string Name)
        {
            Name = Name.ToLower();
            if (Name.StartsWithF("2.0") || Name.StartsWithF("2point0"))
            {
                string Tag = "";
                if (Name.EndsWith("red"))
                {
                    Tag = "（红色版本）";
                }
                else if (Name.EndsWith("blue"))
                {
                    Tag = "（蓝色版本）";
                }
                else if (Name.EndsWith("purple"))
                {
                    Tag = "（紫色版本）";
                }
                return "2013 | 这个秘密计划了两年的更新将游戏推向了一个新高度！" + Tag;
            }
            else if (Name == "15w14a")
            {
                return "2015 | 作为一款全年龄向的游戏，我们需要和平，需要爱与拥抱。";
            }
            else if (Name == "1.rv-pre1")
            {
                return "2016 | 是时候将现代科技带入 Minecraft 了！";
            }
            else if (Name == "3d shareware v1.34")
            {
                return "2019 | 我们从地下室的废墟里找到了这个开发于 1994 年的杰作！";
            }
            else if (Name.StartsWithF("20w14inf") || Name == "20w14∞")
            {
                return "2020 | 我们加入了 20 亿个新的维度，让无限的想象变成了现实！";
            }
            else if (Name == "22w13oneblockatatime")
            {
                return "2022 | 一次一个方块更新！迎接全新的挖掘、合成与骑乘玩法吧！";
            }
            else if (Name == "23w13a_or_b")
            {
                return "2023 | 研究表明：玩家喜欢作出选择——越多越好！";
            }
            else if (Name == "24w14potato")
            {
                return "2024 | 毒马铃薯一直都被大家忽视和低估，于是我们超级加强了它！";
            }
            else if (Name == "25w14craftmine")
            {
                return "2025 | 你可以合成任何东西——包括合成你的世界！";
            }
            else
            {
                return "";
            }
        }

        /// <summary>
    /// 当前按卡片分类的所有版本列表。
    /// </summary>
        public static Dictionary<McInstanceCardType, List<McInstance>> McInstanceList = new Dictionary<McInstanceCardType, List<McInstance>>();

        #endregion

        #region 实例列表加载

        /// <summary>
    /// 是否要求本次加载强制刷新实例列表。
    /// </summary>
        public static bool McInstanceListForceRefresh = false;
        /// <summary>
    /// 加载 Minecraft 文件夹的实例列表。
    /// </summary>
        public static ModLoader.LoaderTask<string, int> McInstanceListLoader = new ModLoader.LoaderTask<string, int>("Minecraft Version List", McInstanceListLoad) { ReloadTimeout = 1 };

        /// <summary>
    /// 是否为本次打开 PCL 后第一次加载实例列表。
    /// 这会清理所有 .pclignore 文件，而非跳过这些对应实例。
    /// </summary>
        private static bool IsFirstMcInstanceListLoad = true;

        /// <summary>
    /// 开始加载当前 Minecraft 文件夹的实例列表。
    /// </summary>
        private static void McInstanceListLoad(ModLoader.LoaderTask<string, int> Loader)
        {
            // 开始加载
            string Path = Loader.Input;
            try
            {
                // 初始化
                McInstanceList = new Dictionary<McInstanceCardType, List<McInstance>>();

                // 检测缓存是否需要更新
                var FolderList = new List<string>();
                if (Directory.Exists(Path + "versions")) // 不要使用 CheckPermission，会导致写入时间改变，从而使得文件夹被强制刷新
                {
                    try
                    {
                        foreach (DirectoryInfo Folder in new DirectoryInfo(Path + "versions").GetDirectories())
                            FolderList.Add(Folder.Name);
                    }
                    catch (Exception ex)
                    {
                        throw new Exception("无法读取实例文件夹，可能是由于没有权限（" + Path + "versions）", ex);
                    }
                }
                // 不可用
                if (!FolderList.Any())
                {
                    ModBase.WriteIni(Path + "PCL.ini", "InstanceCache", ""); // 清空缓存
                    goto OnLoaded;
                }
                // 有可用实例
                int FolderListCheck = (int)Math.Round(ModBase.GetHash(McInstanceCacheVersion + "#" + FolderList.ToArray().Join("#")) % (decimal)(int.MaxValue - 1)); // 根据文件夹名列表生成辨识码
                if (!McInstanceListForceRefresh && ModBase.Val(ModBase.ReadIni(Path + "PCL.ini", "InstanceCache")) == FolderListCheck)
                {
                    // 可以使用缓存
                    var Result = McInstanceListLoadCache(Path);
                    if (Result is null)
                    {
                        goto Reload;
                    }
                    else
                    {
                        McInstanceList = Result;
                    }
                }
                else
                {
                // 文件夹列表不符
                Reload:
                    ;

                    McInstanceListForceRefresh = false;
                    ModBase.Log("[Minecraft] 文件夹列表变更，重载所有实例");
                    ModBase.WriteIni(Path + "PCL.ini", "InstanceCache", FolderListCheck.ToString());
                    McInstanceList = McInstanceListLoadNoCache(Path);
                }
                IsFirstMcInstanceListLoad = false;

            // 改变当前选择的实例
            OnLoaded:
                ;

                if (Loader.IsAborted)
                    return;
                if (McInstanceList.Any(v => v.Key != McInstanceCardType.Error))
                {
                    // 尝试读取已储存的选择
                    string SavedSelection = ModBase.ReadIni(Path + "PCL.ini", "Version");
                    if (!string.IsNullOrEmpty(SavedSelection))
                    {
                        foreach (KeyValuePair<McInstanceCardType, List<McInstance>> Card in McInstanceList)
                        {
                            foreach (McInstance Instance in Card.Value)
                            {
                                if ((Instance.Name ?? "") == (SavedSelection ?? "") && !(Instance.State == McInstanceState.Error))
                                {
                                    // 使用已储存的选择
                                    McInstanceCurrent = Instance;
                                    ModBase.Setup.Set("LaunchInstanceSelect", McInstanceCurrent.Name);
                                    ModBase.Log("[Minecraft] 选择该文件夹储存的 Minecraft 实例：" + McInstanceCurrent.Path);
                                    return;
                                }
                            }
                        }
                    }
                    if (!(McInstanceList.First().Value[0].State == McInstanceState.Error))
                    {
                        // 自动选择第一项
                        McInstanceCurrent = McInstanceList.First().Value[0];
                        ModBase.Setup.Set("LaunchInstanceSelect", McInstanceCurrent.Name);
                        ModBase.Log("[Launch] 自动选择 Minecraft 实例：" + McInstanceCurrent.Path);
                    }
                }
                else
                {
                    McInstanceCurrent = null;
                    ModBase.Setup.Set("LaunchInstanceSelect", "");
                    ModBase.Log("[Minecraft] 未找到可用 Minecraft 实例");
                }
                if (Conversions.ToBoolean(ModBase.Setup.Get("SystemDebugDelay")))
                    Thread.Sleep(RandomUtils.NextInt(200, 3000));
            }
            catch (ThreadInterruptedException ex)
            {
            }
            catch (Exception ex)
            {
                ModBase.WriteIni(Path + "PCL.ini", "InstanceCache", ""); // 要求下次重新加载
                ModBase.Log(ex, "加载 .minecraft 实例列表失败", ModBase.LogLevel.Feedback);
            }
        }

        // 获取实例列表
        private static Dictionary<McInstanceCardType, List<McInstance>> McInstanceListLoadCache(string Path)
        {
            var ResultInstanceList = new Dictionary<McInstanceCardType, List<McInstance>>();
            try
            {
                int CardCount = Conversions.ToInteger(ModBase.ReadIni(Path + "PCL.ini", "CardCount", (-1).ToString()));
                if (CardCount == -1)
                    return null;
                for (int i = 0, loopTo = CardCount - 1; i <= loopTo; i++)
                {
                    McInstanceCardType CardType = (McInstanceCardType)Conversions.ToInteger(ModBase.ReadIni(Path + "PCL.ini", "CardKey" + (i + 1), ":"));
                    var InstanceList = new List<McInstance>();

                    // 循环读取实例
                    foreach (string Folder in ModBase.ReadIni(Path + "PCL.ini", "CardValue" + (i + 1), ":").Split(":"))
                    {
                        if (string.IsNullOrEmpty(Folder))
                            continue;
                        string VersionFolder = $@"{Path}versions\{Folder}\";
                        if (File.Exists(VersionFolder + ".pclignore"))
                        {
                            if (IsFirstMcInstanceListLoad)
                            {
                                ModBase.Log("[Minecraft] 清理残留的忽略项目：" + VersionFolder); // #2781
                                File.Delete(VersionFolder + ".pclignore");
                            }
                            else
                            {
                                ModBase.Log("[Minecraft] 跳过要求忽略的项目：" + VersionFolder);
                                continue;
                            }
                        }
                        try
                        {

                            // 读取单个实例
                            var Instance = new McInstance(VersionFolder);
                            InstanceList.Add(Instance);
                            Instance.Info = Config.Instance.CustomInfo(Instance.Path);

                            var InstanceCfg = Config.Instance;
                            if (string.IsNullOrEmpty(Instance.Info))
                                Instance.Info = InstanceCfg.Info(Instance.Path);
                            if (!InstanceCfg.LogoPathConfig.IsDefault(Instance.Path))
                                Instance.Logo = InstanceCfg.LogoPath(Instance.Path);
                            if (!InstanceCfg.ReleaseTimeConfig.IsDefault(Instance.Path))
                                Instance.ReleaseTime = InstanceCfg.ReleaseTime(Instance.Path);
                            if (!InstanceCfg.StateConfig.IsDefault(Instance.Path))
                                Instance.State = (McInstanceState)Conversions.ToInteger(InstanceCfg.State(Instance.Path));
                            Instance.IsStar = InstanceCfg.Starred(Instance.Path);
                            Instance.DisplayType = (McInstanceCardType)Conversions.ToInteger(InstanceCfg.CardType(Instance.Path));
                            if (Instance.State != McInstanceState.Error && !InstanceCfg.McVersionConfig.IsDefault(Instance.Path)) // 旧版本可能没有这一项，导致 Instance 不加载（#643）
                            {
                                var InstanceInfo = new McInstanceInfo()
                                {
                                    FabricVersion = InstanceCfg.FabricVersion(Instance.Path),
                                    LegacyFabricVersion = InstanceCfg.LegacyFabricVersion(Instance.Path),
                                    QuiltVersion = InstanceCfg.QuiltVersion(Instance.Path),
                                    ForgeVersion = InstanceCfg.ForgeVersion(Instance.Path),
                                    LabyModVersion = InstanceCfg.LabyModVersion(Instance.Path),
                                    NeoForgeVersion = InstanceCfg.NeoForgeVersion(Instance.Path),
                                    CleanroomVersion = InstanceCfg.CleanroomVersion(Instance.Path),
                                    OptiFineVersion = InstanceCfg.OptiFineVersion(Instance.Path),
                                    HasLiteLoader = InstanceCfg.HasLiteLoader(Instance.Path),
                                    SortCode = InstanceCfg.SortCode(Instance.Path),
                                    McName = InstanceCfg.McVersion(Instance.Path),
                                    McCodeMain = InstanceCfg.VersionMajor(Instance.Path),
                                    McCodeSub = InstanceCfg.VersionMinor(Instance.Path),
                                    IsApiLoaded = true
                                };
                                InstanceInfo.HasFabric = InstanceInfo.FabricVersion.Any();
                                InstanceInfo.HasLegacyFabric = InstanceInfo.LegacyFabricVersion.Any();
                                InstanceInfo.HasQuilt = InstanceInfo.QuiltVersion.Any();
                                InstanceInfo.HasForge = InstanceInfo.ForgeVersion.Any();
                                InstanceInfo.HasNeoForge = InstanceInfo.NeoForgeVersion.Any();
                                InstanceInfo.HasCleanroom = InstanceInfo.CleanroomVersion.Any();
                                InstanceInfo.HasOptiFine = InstanceInfo.OptiFineVersion.Any();
                                Instance.Version = InstanceInfo;
                            }

                            // 重新检查错误实例
                            if (Instance.State == McInstanceState.Error)
                            {
                                // 重新获取实例错误信息
                                string OldDesc = Instance.Info;
                                Instance.State = McInstanceState.Original;
                                Instance.Check();
                                // 校验错误原因是否改变
                                string CustomInfo = Config.Instance.CustomInfo(Instance.Path);
                                if (Instance.State == McInstanceState.Original || string.IsNullOrEmpty(CustomInfo) && !((OldDesc ?? "") == (Instance.Info ?? "")))
                                {
                                    ModBase.Log("[Minecraft] 实例 " + Instance.Name + " 的错误状态已变更，新的状态为：" + Instance.Info);
                                    return null;
                                }
                            }

                            // 校验未加载的实例
                            if (string.IsNullOrEmpty(Instance.Logo))
                            {
                                ModBase.Log("[Minecraft] 实例 " + Instance.Name + " 未被加载");
                                return null;
                            }
                        }

                        catch (Exception ex)
                        {
                            ModBase.Log(ex, "读取实例加载缓存失败（" + Folder + "）", ModBase.LogLevel.Debug);
                            return null;
                        }
                    }

                    if (InstanceList.Any())
                        ResultInstanceList.Add(CardType, InstanceList);
                }
                return ResultInstanceList;
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "读取实例缓存失败");
                return null;
            }
        }
        private static Dictionary<McInstanceCardType, List<McInstance>> McInstanceListLoadNoCache(string Path)
        {
            var InstanceList = new List<McInstance>();

            #region 循环加载每个实例的信息
            foreach (DirectoryInfo Folder in new DirectoryInfo(Path + "versions").GetDirectories())
            {
                if (!Folder.Exists || !Folder.EnumerateFiles().Any())
                {
                    ModBase.Log("[Minecraft] 跳过空文件夹：" + Folder.FullName);
                    continue;
                }
                if ((Folder.Name == "cache" || Folder.Name == "BLClient" || Folder.Name == "PCL") && !File.Exists(Folder.FullName + @"\" + Folder.Name + ".json"))
                {
                    ModBase.Log("[Minecraft] 跳过可能不是实例文件夹的项目：" + Folder.FullName);
                    continue;
                }
                string InstanceFolder = Folder.FullName + @"\";
                if (File.Exists(InstanceFolder + ".pclignore"))
                {
                    if (IsFirstMcInstanceListLoad)
                    {
                        ModBase.Log("[Minecraft] 清理残留的忽略项目：" + InstanceFolder); // #2781
                        try
                        {
                            File.Delete(InstanceFolder + ".pclignore");
                        }
                        catch (Exception ex)
                        {
                            ModBase.Log(ex, "清理残留的忽略项目失败（" + InstanceFolder + "）", ModBase.LogLevel.Hint);
                        }
                    }
                    else
                    {
                        ModBase.Log("[Minecraft] 跳过要求忽略的项目：" + InstanceFolder);
                        continue;
                    }
                }
                var Instance = new McInstance(InstanceFolder);
                InstanceList.Add(Instance);
                Instance.Load();
            }
            #endregion

            var ResultInstanceList = new Dictionary<McInstanceCardType, List<McInstance>>();

            #region 将实例分类到各个卡片
            try
            {

                // 未经过自定义的实例列表
                var InstanceListOriginal = new Dictionary<McInstanceCardType, List<McInstance>>();

                // 单独列出收藏的实例
                var StaredInstances = new List<McInstance>();
                foreach (McInstance Instance in InstanceList.ToList())
                {
                    if (Instance.IsStar && !(Instance.DisplayType == McInstanceCardType.Hidden))
                    {
                        StaredInstances.Add(Instance);
                        InstanceList.Remove(Instance);
                    }
                }
                if (StaredInstances.Any())
                    InstanceListOriginal.Add(McInstanceCardType.Star, StaredInstances);

                // 预先筛选出愚人节和错误的实例
                McInstanceFilter(ref InstanceList, ref InstanceListOriginal, new[] { McInstanceState.Error }, McInstanceCardType.Error);
                McInstanceFilter(ref InstanceList, ref InstanceListOriginal, new[] { McInstanceState.Fool }, McInstanceCardType.Fool);

                // 筛选 API 实例
                McInstanceFilter(ref InstanceList, ref InstanceListOriginal, new[] { McInstanceState.Forge, McInstanceState.NeoForge, McInstanceState.LiteLoader, McInstanceState.Fabric, McInstanceState.LegacyFabric, McInstanceState.Quilt, McInstanceState.Cleanroom, McInstanceState.LabyMod }, McInstanceCardType.API);

                // 将老实例预先分类入不常用，只剩余原版、快照、OptiFine
                var InstanceUseful = new List<McInstance>();
                var InstanceRubbish = new List<McInstance>();
                McInstanceFilter(ref InstanceList, new[] { McInstanceState.Old }, ref InstanceRubbish);

                // 确认最新实例，若为快照则加入常用列表
                McInstance InstanceLatestVersion = null; // 使用最新版本的实例
                foreach (McInstance Instance in InstanceList)
                {
                    if (Instance.State == McInstanceState.Original || Instance.State == McInstanceState.Snapshot)
                    {
                        if (InstanceLatestVersion is null || Instance.ReleaseTime > InstanceLatestVersion.ReleaseTime)
                            InstanceLatestVersion = Instance;
                    }
                }
                if (InstanceLatestVersion is not null && InstanceLatestVersion.State == McInstanceState.Snapshot)
                {
                    InstanceUseful.Add(InstanceLatestVersion);
                    InstanceList.Remove(InstanceLatestVersion);
                }

                // 将剩余的快照全部拖进不常用列表
                McInstanceFilter(ref InstanceList, new[] { McInstanceState.Snapshot }, ref InstanceRubbish);

                // 获取每个大版本下最新的原版与 OptiFine
                var NewerInstance = new Dictionary<string, McInstance>();
                var ExistInstance = new List<int>();
                foreach (McInstance Instance in InstanceList)
                {
                    if (Instance.Version.McCodeMain < 2)
                        continue; // 未获取成功的实例
                    if (!ExistInstance.Contains(Instance.Version.McCodeMain))
                        ExistInstance.Add(Instance.Version.McCodeMain);
                    if (NewerInstance.ContainsKey(Instance.Version.McCodeMain + "-" + ((int)Instance.State).ToString()))
                    {
                        if (Instance.Version.HasOptiFine)
                        {
                            // OptiFine 根据排序识别号判断
                            if (Instance.Version.SortCode > NewerInstance[Instance.Version.McCodeMain + "-" + ((int)Instance.State).ToString()].Version.SortCode)
                                NewerInstance[Instance.Version.McCodeMain + "-" + ((int)Instance.State).ToString()] = Instance;
                        }
                        // 原版根据发布时间判断
                        else if (Instance.ReleaseTime > NewerInstance[Instance.Version.McCodeMain + "-" + ((int)Instance.State).ToString()].ReleaseTime)
                            NewerInstance[Instance.Version.McCodeMain + "-" + ((int)Instance.State).ToString()] = Instance;
                    }
                    else
                    {
                        NewerInstance.Add(Instance.Version.McCodeMain + "-" + ((int)Instance.State).ToString(), Instance);
                    }
                }

                // 将每个大版本下的最常规版本加入
                foreach (int Code in ExistInstance)
                {
                    if (NewerInstance.ContainsKey(Code + "-" + ((int)McInstanceState.OptiFine).ToString()) && NewerInstance.ContainsKey(Code + "-" + ((int)McInstanceState.Original).ToString()))
                    {
                        // 同时存在 OptiFine 与原版
                        var OriginalVersion = NewerInstance[Code + "-" + ((int)McInstanceState.Original).ToString()];
                        var OptiFineVersion = NewerInstance[Code + "-" + ((int)McInstanceState.OptiFine).ToString()];
                        if (OriginalVersion.Version.McCodeSub > OptiFineVersion.Version.McCodeSub)
                        {
                            // 仅在原版比 OptiFine 更新时才加入原版
                            InstanceUseful.Add(OriginalVersion);
                            InstanceList.Remove(OriginalVersion);
                        }
                        InstanceUseful.Add(OptiFineVersion);
                        InstanceList.Remove(OptiFineVersion);
                    }
                    else if (NewerInstance.ContainsKey(Code + "-" + ((int)McInstanceState.OptiFine).ToString()))
                    {
                        // 没有原版，直接加入 OptiFine
                        InstanceUseful.Add(NewerInstance[Code + "-" + ((int)McInstanceState.OptiFine).ToString()]);
                        InstanceList.Remove(NewerInstance[Code + "-" + ((int)McInstanceState.OptiFine).ToString()]);
                    }
                    else if (NewerInstance.ContainsKey(Code + "-" + ((int)McInstanceState.Original).ToString()))
                    {
                        // 没有 OptiFine，直接加入原版
                        InstanceUseful.Add(NewerInstance[Code + "-" + ((int)McInstanceState.Original).ToString()]);
                        InstanceList.Remove(NewerInstance[Code + "-" + ((int)McInstanceState.Original).ToString()]);
                    }
                }

                // 将剩余的东西添加进去
                InstanceRubbish.AddRange(InstanceList);
                if (InstanceUseful.Any())
                    InstanceListOriginal.Add(McInstanceCardType.OriginalLike, InstanceUseful);
                if (InstanceRubbish.Any())
                    InstanceListOriginal.Add(McInstanceCardType.Rubbish, InstanceRubbish);

                // 按照自定义实例分类重新添加
                foreach (var VersionPair in InstanceListOriginal)
                {
                    foreach (McInstance Version in VersionPair.Value)
                    {
                        var RealType = Version.DisplayType == 0 || VersionPair.Key == McInstanceCardType.Star ? VersionPair.Key : Version.DisplayType;
                        if (!ResultInstanceList.ContainsKey(RealType))
                            ResultInstanceList.Add(RealType, new List<McInstance>());
                        ResultInstanceList[RealType].Add(Version);
                    }
                }
            }

            catch (Exception ex)
            {
                ResultInstanceList.Clear();
                ModBase.Log(ex, "分类实例列表失败", ModBase.LogLevel.Feedback);
            }
            #endregion

            #region 对卡片与实例进行排序

            // 对卡片进行整体排序
            var SortedInstanceList = new Dictionary<McInstanceCardType, List<McInstance>>();
            foreach (string SortRule in new[] { McInstanceCardType.Star, McInstanceCardType.API, McInstanceCardType.OriginalLike, McInstanceCardType.Rubbish, McInstanceCardType.Fool, McInstanceCardType.Error, McInstanceCardType.Hidden })
            {
                if (ResultInstanceList.ContainsKey((McInstanceCardType)Conversions.ToInteger(SortRule)))
                    SortedInstanceList.Add((McInstanceCardType)Conversions.ToInteger(SortRule), ResultInstanceList[(McInstanceCardType)Conversions.ToInteger(SortRule)]);
            }
            ResultInstanceList = SortedInstanceList;

            // 常规实例：快照放在最上面，此后按版本号从高到低排序
            if (ResultInstanceList.ContainsKey(McInstanceCardType.OriginalLike))
            {
                var OldList = ResultInstanceList[McInstanceCardType.OriginalLike];
                // 提取快照
                McInstance Snapshot = null;
                foreach (McInstance Instance in OldList)
                {
                    if (Instance.State == McInstanceState.Snapshot)
                    {
                        Snapshot = Instance;
                        break;
                    }
                }
                if (!(Snapshot == null))
                    OldList.Remove(Snapshot);
                // 按版本号排序
                var NewList = OldList.OrderByDescending(v => v.Version.McCodeMain).ToList();
                // 回设
                if (!(Snapshot == null))
                    NewList.Insert(0, Snapshot);
                ResultInstanceList[McInstanceCardType.OriginalLike] = NewList;
            }

            // 不常用实例：按发布时间新旧排序，如果不可用则按名称排序
            if (ResultInstanceList.ContainsKey(McInstanceCardType.Rubbish))
            {
                ResultInstanceList[McInstanceCardType.Rubbish].Sort((Left, Right) =>
        {
            int LeftYear = Left.ReleaseTime.Year; // + If(Left.State = McInstanceState.Original OrElse Left.Version.HasOptiFine, 100, 0)
            int RightYear = Right.ReleaseTime.Year; // + If(Right.State = McInstanceState.Original OrElse Left.Version.HasOptiFine, 100, 0)
            if (LeftYear > 2000 && RightYear > 2000)
            {
                if (LeftYear != RightYear)
                {
                    return LeftYear > RightYear;
                }
                else
                {
                    return Left.ReleaseTime > Right.ReleaseTime;
                }
            }
            else if (LeftYear > 2000 && RightYear < 2000)
            {
                return true;
            }
            else if (LeftYear < 2000 && RightYear > 2000)
            {
                return false;
            }
            else
            {
                return Operators.CompareString(Left.Name, Right.Name, false) > 0;
            }
        });
            }

            // API 实例：优先按版本排序，此后【先放 Fabric / Quilt / Legacy Fabric，再放 Neo/Forge（按版本号从高到低排序），然后放 Cleanroom / LabyMod，最后放 LiteLoader（按名称排序）】
            if (ResultInstanceList.ContainsKey(McInstanceCardType.API))
            {
                ResultInstanceList[McInstanceCardType.API].Sort((Left, Right) =>
        {
            int Basic = VersionSortInteger(Left.Version.McName, Right.Version.McName);
            if (Basic != 0)
            {
                return Basic > 0;
            }
            else if (Left.Version.HasFabric ^ Right.Version.HasFabric)
            {
                return Left.Version.HasFabric;
            }
            else if (Left.Version.HasQuilt ^ Right.Version.HasQuilt)
            {
                return Left.Version.HasQuilt;
            }
            else if (Left.Version.HasLegacyFabric ^ Right.Version.HasLegacyFabric)
            {
                return Left.Version.HasQuilt;
            }
            else if (Left.Version.HasNeoForge ^ Right.Version.HasNeoForge)
            {
                return Left.Version.HasNeoForge;
            }
            else if (Left.Version.HasForge ^ Right.Version.HasForge)
            {
                return Left.Version.HasForge;
            }
            else if (Left.Version.HasCleanroom ^ Right.Version.HasCleanroom)
            {
                return Left.Version.HasCleanroom;
            }
            else if (Left.Version.HasLabyMod ^ Right.Version.HasLabyMod)
            {
                return Left.Version.HasLabyMod;
            }
            else if (!(Left.Version.SortCode != Right.Version.SortCode))
            {
                return Left.Version.SortCode > Right.Version.SortCode;
            }
            else
            {
                return Operators.CompareString(Left.Name, Right.Name, false) > 0;
            }
        });
            }

            #endregion

            #region 保存卡片缓存
            ModBase.WriteIni(Path + "PCL.ini", "CardCount", ResultInstanceList.Count.ToString());
            for (int i = 0, loopTo = ResultInstanceList.Count - 1; i <= loopTo; i++)
            {
                ModBase.WriteIni(Path + "PCL.ini", "CardKey" + (i + 1), ((int)ResultInstanceList.Keys.ElementAtOrDefault(i)).ToString());
                string Value = "";
                foreach (McInstance Instance in ResultInstanceList.Values.ElementAtOrDefault(i))
                    Value += Instance.Name + ":";
                ModBase.WriteIni(Path + "PCL.ini", "CardValue" + (i + 1), Value);
            }
            #endregion

            return ResultInstanceList;
        }
        /// <summary>
    /// 筛选特定种类的实例，并直接添加为卡片。
    /// </summary>
    /// <param name="InstanceList">用于筛选的列表。</param>
    /// <param name="Formula">需要筛选出的实例类型。-2 代表隐藏的实例。</param>
    /// <param name="CardType">卡片的名称。</param>
        private static void McInstanceFilter(ref List<McInstance> InstanceList, ref Dictionary<McInstanceCardType, List<McInstance>> Target, McInstanceState[] Formula, McInstanceCardType CardType)
        {
            var KeepList = InstanceList.Where(v => Formula.Contains(v.State)).ToList();
            // 加入实例列表，并从剩余中删除
            if (KeepList.Any())
            {
                Target.Add(CardType, KeepList);
                foreach (McInstance Instance in KeepList)
                    InstanceList.Remove(Instance);
            }
        }
        /// <summary>
    /// 筛选特定种类的实例，并增加入一个已有列表中。
    /// </summary>
    /// <param name="InstanceList">用于筛选的列表。</param>
    /// <param name="Formula">需要筛选出的实例类型。-2 代表隐藏的实例。</param>
    /// <param name="KeepList">传入需要增加入的列表。</param>
        private static void McInstanceFilter(ref List<McInstance> InstanceList, McInstanceState[] Formula, ref List<McInstance> KeepList)
        {
            KeepList.AddRange(InstanceList.Where(v => Formula.Contains(v.State)));
            // 加入实例列表，并从剩余中删除
            if (KeepList.Any())
            {
                foreach (McInstance Instance in KeepList)
                    InstanceList.Remove(Instance);
            }
        }
        public enum McInstanceCardType
        {
            Star = -1,
            Auto = 0, // 仅用于强制实例分类的自动
            Hidden = 1,
            API = 2,
            OriginalLike = 3,
            Rubbish = 4,
            Fool = 5,
            Error = 6
        }

        #endregion

        #region 皮肤

        public struct McSkinInfo
        {
            public bool IsSlim;
            public string LocalFile;
            public bool IsVaild;
        }
        /// <summary>
    /// 要求玩家选择一个皮肤文件，并进行相关校验。
    /// </summary>
        public static McSkinInfo McSkinSelect()
        {
            string FileName = SystemDialogs.SelectFile("皮肤文件(*.png;*.jpg;*.webp)|*.png;*.jpg;*.webp", "选择皮肤文件");

            // 验证有效性
            if (string.IsNullOrEmpty(FileName))
                return new McSkinInfo() { IsVaild = false };
            try
            {
                var Image = new MyBitmap(FileName);
                if (Image.Pic.Width != 64 || !(Image.Pic.Height == 32 || Image.Pic.Height == 64))
                {
                    ModMain.Hint("皮肤图片大小应为 64x32 像素或 64x64 像素！", ModMain.HintType.Critical);
                    return new McSkinInfo() { IsVaild = false };
                }
                var FileInfo = new FileInfo(FileName);
                if (FileInfo.Length > 24 * 1024)
                {
                    ModMain.Hint("皮肤文件大小需小于 24 KB，而所选文件大小为 " + Math.Round(FileInfo.Length / 1024d, 2) + " KB", ModMain.HintType.Critical);
                    return new McSkinInfo() { IsVaild = false };
                }
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "皮肤文件存在错误", ModBase.LogLevel.Hint);
                return new McSkinInfo() { IsVaild = false };
            }

            // 获取皮肤种类
            int IsSlim = ModMain.MyMsgBox("此皮肤为 Steve 模型（粗手臂）还是 Alex 模型（细手臂）？", "选择皮肤种类", "Steve 模型", "Alex 模型", "我不知道", HighLight: false);
            if (IsSlim == 3)
            {
                ModMain.Hint("请在皮肤下载页面确认皮肤种类后再使用此皮肤！");
                return new McSkinInfo() { IsVaild = false };
            }

            return new McSkinInfo() { IsVaild = true, IsSlim = IsSlim == 2, LocalFile = FileName };
        }

        /// <summary>
    /// 获取 Uuid 对应的皮肤文件地址，失败将抛出异常。
    /// </summary>
        public static string McSkinGetAddress(string Uuid, string Type)
        {
            if (string.IsNullOrEmpty(Uuid))
                throw new Exception("Uuid 为空。");
            if (Uuid.StartsWithF("00000"))
                throw new Exception("离线 Uuid 无正版皮肤文件。");
            // 尝试读取缓存
            string CacheSkinAddress = ModBase.ReadIni(ModBase.PathTemp + @"Cache\Skin\Index" + Type + ".ini", Uuid);
            if (!string.IsNullOrEmpty(CacheSkinAddress))
                return CacheSkinAddress;
            // 获取皮肤地址
            string Url;
            switch (Type ?? "")
            {
                case "Mojang":
                case "Ms":
                    {
                        Url = "https://sessionserver.mojang.com/session/minecraft/profile/";
                        break;
                    }
                case "Auth":
                    {
                        string AuthUrl = ModProfile.SelectedProfile.Server;
                        Url = AuthUrl.Replace("/authserver", "") + "/sessionserver/session/minecraft/profile/";
                        break;
                    }

                default:
                    {
                        throw new ArgumentException("皮肤地址种类无效：" + (Type ?? "null"));
                    }
            }
            var SkinString = ModNet.NetGetCodeByRequestRetry(Url + Uuid);
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(SkinString, "", false)))
                throw new Exception("皮肤返回值为空，可能是未设置自定义皮肤的用户");
            // 处理皮肤地址
            string SkinValue;
            do
            {
                try
                {
                    bool exitTry = false;
                    foreach (var SkinProperty in (IEnumerable)ModBase.GetJson(Conversions.ToString(SkinString))("properties"))
                    {
                        if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(SkinProperty("name"), "textures", false)))
                        {
                            SkinValue = SkinProperty("value").ToString();
                            exitTry = true;
                            break;
                        }
                    }

                    if (exitTry)
                    {
                        break;
                    }
                    throw new Exception("未从皮肤返回值中找到符合条件的 Property");
                }
                catch (Exception ex)
                {
                    ModBase.Log(ex, Conversions.ToString(Operators.ConcatenateObject("无法完成解析的皮肤返回值，可能是未设置自定义皮肤的用户：", SkinString)), ModBase.LogLevel.Developer);
                    throw new Exception("皮肤返回值中不包含皮肤数据项，可能是未设置自定义皮肤的用户", ex);
                }
            }
            while (false);
            SkinString = Encoding.GetEncoding("utf-8").GetString(Convert.FromBase64String(SkinValue));
            JObject SkinJson = (JObject)ModBase.GetJson(Conversions.ToString(((dynamic)SkinString).ToLower));
            if (SkinJson["textures"] is null || SkinJson["textures"]["skin"] is null || SkinJson["textures"]["skin"]["url"] is null)
            {
                throw new Exception("用户未设置自定义皮肤");
            }
            else
            {
                string SkinUrl = SkinJson["textures"]["skin"]["url"].ToString();
                SkinValue = SkinUrl.Contains("minecraft.net/") ? SkinUrl.Replace("http://", "https://") : SkinUrl;
            }
            // 保存缓存
            ModBase.WriteIni(ModBase.PathTemp + @"Cache\Skin\Index" + Type + ".ini", Uuid, SkinValue);
            ModBase.Log("[Skin] UUID " + Uuid + " 对应的皮肤文件为 " + SkinValue);
            return SkinValue;
        }

        private readonly static object McSkinDownloadLock = new object();
        /// <summary>
    /// 从 Url 下载皮肤。返回本地文件路径，失败将抛出异常。
    /// </summary>
        public static string McSkinDownload(string Address)
        {
            string SkinName = ModBase.GetFileNameFromPath(Address);
            string FileAddress = ModBase.PathTemp + @"Cache\Skin\" + ModBase.GetHash(Address) + ".png";
            lock (McSkinDownloadLock)
            {
                if (!File.Exists(FileAddress))
                {
                    ModNet.NetDownloadByClient(Address, FileAddress + ModNet.NetDownloadEnd).GetAwaiter().GetResult();
                    File.Delete(FileAddress);
                    FileSystem.Rename(FileAddress + ModNet.NetDownloadEnd, FileAddress);
                    ModBase.Log("[Minecraft] 皮肤下载成功：" + FileAddress);
                }
                return FileAddress;
            }
        }

        /// <summary>
    /// 获取 Uuid 对应的皮肤，返回“Steve”或“Alex”。
    /// </summary>
        public static string McSkinSex(string Uuid)
        {
            if (!(Uuid.Length == 32))
                return "Steve";
            int a = int.Parse(Conversions.ToString(Uuid[7]), System.Globalization.NumberStyles.AllowHexSpecifier);
            int b = int.Parse(Conversions.ToString(Uuid[15]), System.Globalization.NumberStyles.AllowHexSpecifier);
            int c = int.Parse(Conversions.ToString(Uuid[23]), System.Globalization.NumberStyles.AllowHexSpecifier);
            int d = int.Parse(Conversions.ToString(Uuid[31]), System.Globalization.NumberStyles.AllowHexSpecifier);
            return Conversions.ToBoolean((a ^ b ^ c ^ d) % 2) ? "Alex" : "Steve";
            // Math.floorMod(uuid.hashCode(), 18)

            // Public Function hashCode(ByVal str As String) As Integer
            // Dim hash As Integer = 0
            // Dim n As Integer = str.Length
            // If n = 0 Then
            // Return hash
            // End If
            // For i As Integer = 0 To n - 1
            // hash = hash + Asc(str(i)) * (1 << (n - i - 1))
            // Next
            // Return hash
            // End Function
        }

        #endregion

        #region 支持库文件（Libraries）

        public class McLibToken
        {
            /// <summary>
        /// 文件的完整本地路径。
        /// </summary>
            public string LocalPath;
            /// <summary>
        /// 文件大小。若无有效数据即为 0。
        /// </summary>
            public long Size = 0L;
            /// <summary>
        /// 是否为 Natives 文件。
        /// </summary>
            public bool IsNatives = false;
            /// <summary>
        /// 文件的 SHA1。
        /// </summary>
            public string SHA1 = null;
            /// <summary>
        /// 是否为纯本地文件，若是则不尝试联网下载。
        /// </summary>
            public bool IsLocal = false;
            /// <summary>
        /// 由 JSON 提供的 URL，若没有则为 Nothing。
        /// </summary>
            public string Url
            {
                get
                {
                    return _Url;
                }
                set
                {
                    // 孤儿 Forge 作者喜欢把没有 URL 的写个空字符串
                    _Url = string.IsNullOrWhiteSpace(value) ? null : value;
                }
            }
            private string _Url;
            /// <summary>
        /// 原 JSON 中 Name 项除去版本号部分的较前部分。可能为 Nothing。
        /// </summary>
            public string Name
            {
                get
                {
                    if (OriginalName is null)
                        return null;
                    var Splited = new List<string>(OriginalName.Split(":"));
                    Splited.RemoveAt(2); // Java 的此格式下版本号固定为第三段，第四段可能包含架构、分包等其他信息
                    return Splited.Join(":");
                }
            }
            /// <summary>
        /// 原 JSON 中的 Name 项。
        /// </summary>
            public string OriginalName;

            public override string ToString()
            {
                return (IsNatives ? "[Native] " : "") + ModBase.GetString(Size) + " | " + LocalPath;
            }
        }

        /// <summary>
    /// 检查是否符合 JSON 中的 Rules。
    /// </summary>
    /// <param name="RuleToken">JSON 中的 "rules" 项目。</param>
        public static bool McJsonRuleCheck(JToken RuleToken)
        {
            if (RuleToken is null)
                return true;

            // 初始化
            bool Required = false;
            foreach (JToken Rule in RuleToken)
            {

                // 单条条件验证
                bool IsRightRule = true; // 是否为正确的规则
                if (Rule["os"] is not null) // 操作系统
                {
                    if (Rule["os"]["name"] is not null) // 操作系统名称
                    {
                        string OsName = Rule["os"]["name"].ToString();
                        if (OsName == "unknown")
                        {
                        }
                        else if (OsName == "windows")
                        {
                            if (Rule["os"]["version"] is not null) // 操作系统版本
                            {
                                string Cr = Rule["os"]["version"].ToString();
                                IsRightRule = IsRightRule && OSVersion.RegexCheck(Cr);
                            }
                        }
                        else
                        {
                            IsRightRule = false;
                        }
                    }
                    if (Rule["os"]["arch"] is not null) // 操作系统架构
                    {
                        IsRightRule = IsRightRule && Rule["os"]["arch"].ToString() == "x86" == ModBase.Is32BitSystem;
                    }
                }
                if (!(Rule["features"] == null)) // 标签
                {
                    IsRightRule = IsRightRule && Rule["features"]["is_demo_user"] == null; // 反选是否为 Demo 用户
                    if (((JObject)Rule["features"]).Children().Any((JProperty j) => j.Name.Contains("quick_play")))
                    {
                        IsRightRule = false; // 不开 Quick Play，让玩家自己加去
                    }
                }

                // 反选确认
                if (Rule["action"].ToString() == "allow")
                {
                    if (IsRightRule)
                        Required = true; // allow
                }
                else if (IsRightRule)
                    Required = false; // disallow

            }
            return Required;
        }
        private static string OSVersion = Environment.OSVersion.Version.ToString();

        /// <summary>
    /// 递归获取 Minecraft 某一实例的完整支持库列表。
    /// </summary>
        public static List<McLibToken> McLibListGet(McInstance Instance, bool IncludeInstanceJar)
        {

            // 获取当前支持库列表
            ModBase.Log("[Minecraft] 获取支持库列表：" + Instance.Name);
            var result = McLibListGetWithJson(Instance.JsonObject, TargetInstance: Instance);

            // 需要添加原版 Jar
            if (IncludeInstanceJar)
            {
                McInstance RealInstance;
                string RequiredJar = Instance.JsonObject["jar"]?.ToString();
                if (Instance.IsHmclFormatJson || RequiredJar is null)
                {
                    // HMCL 项直接使用自身的 Jar
                    // 根据 Inherit 获取最深层实例
                    var OriginalInstance = Instance;
                    // 1.17+ 的 Forge 不寻找 Inherit
                    if (!((Instance.Version.HasForge || Instance.Version.HasNeoForge) && Instance.Version.McCodeMain >= 17))
                    {
                        while (!string.IsNullOrEmpty(OriginalInstance.InheritInstance))
                        {
                            if ((OriginalInstance.InheritInstance ?? "") == (OriginalInstance.Name ?? ""))
                                break;
                            OriginalInstance = new McInstance(PathMcFolder + @"versions\" + OriginalInstance.InheritInstance + @"\");
                        }
                    }
                    // 需要新建对象，否则后面的 Check 会导致 McInstanceCurrent 的 State 变回 Original
                    // 复现：启动一个 Snapshot 实例
                    RealInstance = new McInstance(OriginalInstance.Path);
                }
                else
                {
                    // Json 已提供 Jar 字段，使用该字段的信息
                    RealInstance = new McInstance(RequiredJar);
                }
                string ClientUrl;
                string ClientSHA1;
                // 判断需求的实例是否存在
                // 不能调用 RealVersion.Check()，可能会莫名其妙地触发 CheckPermission 正被另一进程使用，导致误判前置不存在
                if (!File.Exists(RealInstance.Path + RealInstance.Name + ".json"))
                {
                    RealInstance = Instance;
                    ModBase.Log("[Minecraft] 可能缺少前置实例 " + RealInstance.Name + "，找不到对应的 JSON 文件", ModBase.LogLevel.Debug);
                }
                // 获取详细下载信息
                if (RealInstance.JsonObject["downloads"] is not null && RealInstance.JsonObject["downloads"]["client"] is not null)
                {
                    ClientUrl = (string)RealInstance.JsonObject["downloads"]["client"]["url"];
                    ClientSHA1 = (string)RealInstance.JsonObject["downloads"]["client"]["sha1"];
                }
                else
                {
                    ClientUrl = null;
                    ClientSHA1 = null;
                }
                // 把所需的原版 Jar 添加进去
                result.Add(new McLibToken() { LocalPath = RealInstance.Path + RealInstance.Name + ".jar", Size = 0L, IsNatives = false, Url = ClientUrl, SHA1 = ClientSHA1 });
            }
            return result;
        }
        /// <summary>
    /// 获取 Minecraft 某一实例忽视继承的支持库列表，即结果中没有继承项。
    /// </summary>
        public static List<McLibToken> McLibListGetWithJson(JObject JsonObject, bool KeepSameNameDifferentVersionResult = false, string CustomMcFolder = null, McInstance TargetInstance = null)
        {
            CustomMcFolder = CustomMcFolder ?? PathMcFolder;
            var BasicArray = new List<McLibToken>();

            // 添加基础 Json 项
            JArray AllLibs = (JArray)JsonObject["libraries"];

            // 转换为 LibToken
            foreach (JObject Library in AllLibs.Children())
            {

                // 清理 null 项（BakaXL 会把没有的项序列化为 null，但会被 Newtonsoft 转换为 JValue，导致 Is Nothing = false；这导致了 #409）
                for (int i = Library.Properties().Count() - 1; i >= 0; i -= 1)
                {
                    if (Library.Properties().ElementAtOrDefault(i).Value.Type == JTokenType.Null)
                        Library.Remove(Library.Properties().ElementAtOrDefault(i).Name);
                }

                // 检查是否需要（Rules）
                if (!McJsonRuleCheck(Library["rules"]))
                    continue;

                // 获取根节点下的 url
                string RootUrl = (string)Library["url"];
                if (RootUrl is not null)
                {
                    RootUrl += McLibGet((string)Library["name"], false, true, CustomMcFolder).Replace(@"\", "/");
                }

                // 是否为纯本地项
                string Hint = (string)Library["hint"];
                bool IsLocal = Hint is not null ? Hint == "local" : false;

                // 根据是否本地化处理（Natives）
                if (Library["natives"] is null) // 没有 Natives
                {
                    string LocalPath;
                    if (IsLocal && TargetInstance is not null) // 纯本地项
                    {
                        LocalPath = TargetInstance.Path + @"libraries\" + Library["name"].ToString().AfterFirst(":").Replace(":", "-") + ".jar";
                    }
                    else
                    {
                        LocalPath = McLibGet((string)Library["name"], CustomMcFolder: CustomMcFolder);
                    }
                    try
                    {
                        if (Library["downloads"] is not null && Library["downloads"]["artifact"] is not null)
                        {
                            McLibToken @init = new McLibToken();
                            BasicArray.Add((@init.OriginalName = (string)Library["name"], @init.Url = (string)(RootUrl ?? Library["downloads"]["artifact"]["url"]), @init.LocalPath = Library["downloads"]["artifact"]["path"] is null ? McLibGet((string)Library["name"], CustomMcFolder: CustomMcFolder) : CustomMcFolder + @"libraries\" + Library["downloads"]["artifact"]["path"].ToString().Replace("/", @"\"), @init.Size = (long)Math.Round(ModBase.Val(Library["downloads"]["artifact"]["size"].ToString())), @init.IsNatives = false, @init.SHA1 = Library["downloads"]["artifact"]["sha1"]?.ToString(), @init.IsLocal = IsLocal, @init).@init);
                        }
                        else
                        {
                            BasicArray.Add(new McLibToken() { OriginalName = (string)Library["name"], Url = RootUrl, LocalPath = LocalPath, Size = 0L, IsNatives = false, SHA1 = null, IsLocal = IsLocal });
                        }
                    }
                    catch (Exception ex)
                    {
                        ModBase.Log(ex, "处理实际支持库列表失败（无 Natives，" + (Library["name"] ?? "Nothing").ToString() + "）");
                        BasicArray.Add(new McLibToken() { OriginalName = (string)Library["name"], Url = RootUrl, LocalPath = LocalPath, Size = 0L, IsNatives = false, SHA1 = null });
                    }
                }
                else if (Library["natives"]["windows"] is not null) // 有 Windows Natives
                {
                    try
                    {
                        if (Library["downloads"] is not null && Library["downloads"]["classifiers"] is not null && Library["downloads"]["classifiers"]["natives-windows"] is not null)
                        {
                            BasicArray.Add(new McLibToken()
                            {
                                OriginalName = (string)Library["name"],
                                Url = (string)(RootUrl ?? Library["downloads"]["classifiers"]["natives-windows"]["url"]),
                                LocalPath = Library["downloads"]["classifiers"]["natives-windows"]["path"] is null ? McLibGet((string)Library["name"], CustomMcFolder: CustomMcFolder).Replace(".jar", "-" + Library["natives"]["windows"].ToString() + ".jar").Replace("${arch}", Environment.Is64BitOperatingSystem ? "64" : "32") : CustomMcFolder + @"libraries\" + Library["downloads"]["classifiers"]["natives-windows"]["path"].ToString().Replace("/", @"\"),
                                Size = (long)Math.Round(ModBase.Val(Library["downloads"]["classifiers"]["natives-windows"]["size"].ToString())),
                                IsNatives = true,
                                SHA1 = Library["downloads"]["classifiers"]["natives-windows"]["sha1"].ToString(),
                                IsLocal = IsLocal
                            });
                        }
                        else
                        {
                            BasicArray.Add(new McLibToken() { OriginalName = (string)Library["name"], Url = RootUrl, LocalPath = McLibGet((string)Library["name"], CustomMcFolder: CustomMcFolder).Replace(".jar", "-" + Library["natives"]["windows"].ToString() + ".jar").Replace("${arch}", Environment.Is64BitOperatingSystem ? "64" : "32"), Size = 0L, IsNatives = true, SHA1 = null, IsLocal = IsLocal });
                        }
                    }
                    catch (Exception ex)
                    {
                        ModBase.Log(ex, "处理实际支持库列表失败（有 Natives，" + (Library["name"] ?? "Nothing").ToString() + "）");
                        BasicArray.Add(new McLibToken() { OriginalName = (string)Library["name"], Url = RootUrl, LocalPath = McLibGet((string)Library["name"], CustomMcFolder: CustomMcFolder).Replace(".jar", "-" + Library["natives"]["windows"].ToString() + ".jar").Replace("${arch}", Environment.Is64BitOperatingSystem ? "64" : "32"), Size = 0L, IsNatives = true, SHA1 = null, IsLocal = false });
                    }
                }

            }

            // 去重
            var ResultArray = new Dictionary<string, McLibToken>();
            // 测试例：
            // D:\Minecraft\test\libraries\net\neoforged\mergetool\2.0.0\mergetool-2.0.0-api.jar
            // D:\Minecraft\test\libraries\org\apache\commons\commons-collections4\4.2\commons-collections4-4.2.jar
            // D:\Minecraft\test\libraries\com\google\guava\guava\31.1-jre\guava-31.1-jre.jar
            string GetVersion(McLibToken Token) => ModBase.GetFolderNameFromPath(ModBase.GetPathFromFullPath(Token.LocalPath));
            for (int i = 0, loopTo = BasicArray.Count - 1; i <= loopTo; i++)
            {
                string Key = BasicArray[i].Name + BasicArray[i].IsNatives.ToString();
                if (ResultArray.ContainsKey(Key))
                {
                    string BasicArrayVersion = GetVersion(BasicArray[i]);
                    string ResultArrayVersion = GetVersion(ResultArray[Key]);
                    if ((BasicArrayVersion ?? "") != (ResultArrayVersion ?? "") && KeepSameNameDifferentVersionResult)
                    {
                        ModBase.Log($"[Minecraft] 发现疑似重复的支持库：{BasicArray[i]} ({BasicArrayVersion}) 与 {ResultArray[Key]} ({ResultArrayVersion})");
                        ResultArray.Add(Key + ModBase.GetUuid(), BasicArray[i]);
                    }
                    else
                    {
                        ModBase.Log($"[Minecraft] 发现重复的支持库：{BasicArray[i]} ({BasicArrayVersion}) 与 {ResultArray[Key]} ({ResultArrayVersion})，已忽略其中之一");
                        if (VersionSortBoolean(BasicArrayVersion, ResultArrayVersion))
                        {
                            ResultArray[Key] = BasicArray[i];
                        }
                    }
                }
                else
                {
                    ResultArray.Add(Key, BasicArray[i]);
                }
            }
            return ResultArray.Values.ToList();
        }

        /// <summary>
    /// 获取实例缺失的支持库文件所对应的 NetTaskFile。
    /// </summary>
        public static List<ModNet.NetFile> McLibFix(McInstance Instance)
        {
            if (!Instance.IsLoaded)
                Instance.Load();
            var Result = new List<ModNet.NetFile>();

            // 更新此方法时需要同步更新 Forge 新版自动安装方法！

            // 主 Jar 文件
            try
            {
                var MainJar = ModDownload.DlClientJarGet(Instance, true);
                if (MainJar is not null)
                    Result.Add(MainJar);
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "实例缺失主 Jar 文件所必须的信息", ModBase.LogLevel.Developer);
            }

            // Library 文件
            Result.AddRange(McLibFixFromLibToken(McLibListGet(Instance, false)));

            // Authlib-Injector 文件
            string AuthlibTargetFile = ModBase.PathPure + @"\authlib-injector.jar";
            JObject AuthlibDownloadInfo = null;
            // 获取下载信息
            try
            {
                ModBase.Log("[Minecraft] 开始获取 Authlib-Injector 下载信息");
                AuthlibDownloadInfo = (JObject)ModBase.GetJson(ModNet.NetGetCodeByLoader(new[] { "https://authlib-injector.yushi.moe/artifact/latest.json", "https://bmclapi2.bangbang93.com/mirrors/authlib-injector/artifact/latest.json" }, IsJson: true));
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "获取 Authlib-Injector 下载信息失败");
            }
            // 校验文件
            if (AuthlibDownloadInfo is not null)
            {
                var Checker = new ModBase.FileChecker(Hash: AuthlibDownloadInfo["checksums"]["sha256"].ToString());
                if (Checker.Check(AuthlibTargetFile) is not null)
                {
                    // 开始下载
                    string DownloadAddress = AuthlibDownloadInfo["download_url"].ToString().Replace("bmclapi2.bangbang93.com/mirrors/authlib-injector", "authlib-injector.yushi.moe");
                    ModBase.Log("[Minecraft] Authlib-Injector 需要更新：" + DownloadAddress, ModBase.LogLevel.Developer);
                    Result.Add(new ModNet.NetFile(new[] { DownloadAddress, DownloadAddress.Replace("authlib-injector.yushi.moe", "bmclapi2.bangbang93.com/mirrors/authlib-injector") }, AuthlibTargetFile, new ModBase.FileChecker(Hash: AuthlibDownloadInfo["checksums"]["sha256"].ToString())));
                }
            }

            // 修改渲染器
            string MesaLoaderWindowsVersion = "25.1.7";
            string MesaLoaderWindowsTargetFile = ModBase.PathPure + @"\mesa-loader-windows\" + MesaLoaderWindowsVersion + @"\Loader.jar";
            int Renderer = 0;
            if (Conversions.ToBoolean(Operators.ConditionalCompareObjectNotEqual(ModBase.Setup.Get("VersionAdvanceRenderer", instance: McInstanceCurrent), 0, false)))
            {
                Renderer = Conversions.ToInteger(Operators.SubtractObject(ModBase.Setup.Get("VersionAdvanceRenderer", instance: McInstanceCurrent), 1));
            }
            else
            {
                Renderer = Conversions.ToInteger(ModBase.Setup.Get("LaunchAdvanceRenderer"));
            }

            if (Renderer != 0 && !File.Exists(MesaLoaderWindowsTargetFile))
            {
                string DownloadAddress = "https://mirrors.cloud.tencent.com/nexus/repository/maven-public/org/glavo/mesa-loader-windows/" + MesaLoaderWindowsVersion + "/mesa-loader-windows-" + MesaLoaderWindowsVersion + "-" + (ModBase.Is32BitSystem ? "x86" : ModBase.IsArm64System ? "arm64" : "x64") + ".jar";
                Result.Add(new ModNet.NetFile(new[] { DownloadAddress }, MesaLoaderWindowsTargetFile));
            }

            // LabyMod Assets 文件
            if (Instance.Version.HasLabyMod)
            {
                if ((Instance.PathIndie ?? "") == (Instance.Path ?? ""))
                {
                    if (Directory.Exists(Instance.Path + "labymod-neo"))
                        Directory.Delete(Instance.Path + "labymod-neo", true);
                    ModBase.CreateSymbolicLink(Instance.Path + "labymod-neo", PathMcFolder + "labymod-neo", 0x2);
                }
                try
                {
                    string ChannelType = Instance.JsonObject["labymod_data"]["channelType"].ToString();
                    Directory.CreateDirectory($@"{PathMcFolder}labymod-neo\libraries");
                    ModBase.Log("[Minecraft] 开始获取 LabyMod 信息");
                    JObject labyManifest = (JObject)ModNet.NetGetCodeByRequestRetry($"https://releases.r2.labymod.net/api/v1/manifest/{ChannelType}/latest.json", IsJson: true);
                    JObject LabyAssets = (JObject)labyManifest["assets"];
                    string LabyModCommitRef = labyManifest["commitReference"].ToString();
                    foreach (KeyValuePair<string, JToken> Asset in LabyAssets)
                    {
                        string AssetName = Asset.Key;
                        string AssetSHA1 = Asset.Value.ToString();
                        string AssetPath = $@"{PathMcFolder}labymod-neo\assets\{AssetName}.jar";
                        string AssetUrl = $"https://releases.r2.labymod.net/api/v1/download/assets/labymod4/{ChannelType}/{LabyModCommitRef}/{AssetName}/{AssetSHA1}.jar";
                        var Checker = new ModBase.FileChecker(Hash: AssetSHA1);
                        if (Checker.Check(AssetPath) is null)
                            continue;
                        Result.Add(new ModNet.NetFile(new[] { AssetUrl }, AssetPath, Checker));
                    }
                }
                catch (Exception ex)
                {
                    ModBase.Log(ex, "获取 LabyMod 信息失败，跳过检查");
                }
            }

            // 跳过校验
            if (Conversions.ToBoolean(ShouldIgnoreFileCheck(Instance)))
            {
                ModBase.Log("[Minecraft] 用户要求尽量忽略文件检查，这可能会保留有误的文件");
                Result = Result.Where(f => { if (File.Exists(f.LocalPath)) { ModBase.Log("[Minecraft] 跳过下载的支持库文件：" + f.LocalPath, ModBase.LogLevel.Debug); return false; } else { return true; } }).ToList();
            }

            return Result;
        }
        /// <summary>
    /// 将 McLibToken 列表转换为 NetFile。无需下载的文件会被自动过滤。
    /// </summary>
        public static List<ModNet.NetFile> McLibFixFromLibToken(List<McLibToken> Libs, string CustomMcFolder = null)
        {
            CustomMcFolder = CustomMcFolder ?? PathMcFolder;
            var Result = new List<ModNet.NetFile>();
            // 获取
            foreach (McLibToken Token in Libs)
            {
                // 检查文件
                var Checker = new ModBase.FileChecker(ActualSize: Token.Size == 0L ? -1 : Token.Size, Hash: Token.SHA1);
                if (Checker.Check(Token.LocalPath) is null)
                    continue;
                if (Token.IsLocal)
                {
                    ModBase.Log("[Download] 已跳过被标记为本地文件的支持库: " + Token.OriginalName);
                    continue;
                }
                // 文件不符合，添加下载
                var Urls = new List<string>();
                if (Token.Url is null && Token.Name == "net.minecraftforge:forge:universal")
                {
                    // 特判修复 Forge 部分 universal 文件缺失 URL（#5455）
                    Token.Url = "https://maven.minecraftforge.net" + Token.LocalPath.Replace(CustomMcFolder + "libraries", "").Replace(@"\", "/");
                }
                if (Token.Url is not null)
                {
                    // 获取 URL 的真实地址
                    Urls.Add(Token.Url);
                    if (Token.Url.Contains("launcher.mojang.com/v1/objects") || Token.Url.Contains("client.txt") || Token.Url.Contains(".tsrg"))
                    {
                        Urls.AddRange(ModDownload.DlSourceLauncherOrMetaGet(Token.Url)); // Mappings（#4425）
                    }
                    if (Token.Url.Contains("maven"))
                    {
                        string BmclapiUrl = Token.Url.Replace(Strings.Mid(Token.Url, 1, Token.Url.IndexOfF("maven")), "https://bmclapi2.bangbang93.com/").Replace("maven.fabricmc.net", "maven").Replace("maven.minecraftforge.net", "maven").Replace("maven.neoforged.net/releases", "maven");
                        if (ModDownload.DlSourcePreferMojang)
                        {
                            Urls.Add(BmclapiUrl); // 官方源优先
                        }
                        else
                        {
                            Urls.Insert(0, BmclapiUrl);
                        } // 镜像源优先
                    }
                }
                if (Token.LocalPath.Contains("transformer-discovery-service"))
                {
                    // Transformer 文件释放
                    if (!File.Exists(Token.LocalPath))
                        ModBase.WriteFile(Token.LocalPath, ModBase.GetResourceStream("Resources/transformer.jar"));
                    ModBase.Log("[Download] 已自动释放 Transformer Discovery Service", ModBase.LogLevel.Developer);
                    continue;
                }
                else if (Token.LocalPath.Contains(@"optifine\OptiFine"))
                {
                    // OptiFine 主 Jar
                    string OptiFineBase = Token.LocalPath.Replace(CustomMcFolder + @"libraries\optifine\OptiFine\", "").Split("_")[0] + "/" + ModBase.GetFileNameFromPath(Token.LocalPath).Replace("-", "_");
                    OptiFineBase = "/maven/com/optifine/" + OptiFineBase;
                    if (OptiFineBase.Contains("_pre"))
                        OptiFineBase = OptiFineBase.Replace("com/optifine/", "com/optifine/preview_");
                    Urls.Add("https://bmclapi2.bangbang93.com" + OptiFineBase);
                }
                else if (Token.Name.Contains("LabyMod"))
                {
                    // LabyMod 只有一个下载源
                    Urls.Add(Token.Url);
                    ModBase.Log($"[Download] 获取到 LabyMod 主要库文件的 Size = {Token.Size},SHA1 = {Token.SHA1}，由于 LabyMod 乱写 Size，已忽略 Size");
                    Checker = new ModBase.FileChecker(Hash: Token.SHA1); // 只校验 SHA1
                }
                else if (Urls.Count <= 2)
                {
                    // 普通文件
                    Urls.AddRange(ModDownload.DlSourceLibraryGet("https://libraries.minecraft.net" + Token.LocalPath.Replace(CustomMcFolder + "libraries", "").Replace(@"\", "/")));
                }
                Result.Add(new ModNet.NetFile(Urls.Distinct(), Token.LocalPath, Checker));
            }
            // 去重并返回
            return Result.Distinct((a, b) => (a.LocalPath ?? "") == (b.LocalPath ?? ""));
        }
        /// <summary>
    /// 获取对应的支持库文件地址。
    /// </summary>
    /// <param name="Original">原始地址，如 com.mumfrey:liteloader:1.12.2-SNAPSHOT。</param>
    /// <param name="WithHead">是否包含 Lib 文件夹头部，若不包含，则会类似以 com\xxx\ 开头。</param>
        public static string McLibGet(string Original, bool WithHead = true, bool IgnoreLiteLoader = false, string CustomMcFolder = null)
        {
            string McLibGetRet = default;
            CustomMcFolder = CustomMcFolder ?? PathMcFolder;
            string[] Splited = Original.Split(":");
            McLibGetRet = (WithHead ? CustomMcFolder + @"libraries\" : "") + Splited[0].Replace(".", @"\") + @"\" + Splited[1] + @"\" + Splited[2] + @"\" + Splited[1] + "-" + Splited[2] + ".jar";
            // 判断 OptiFine 是否应该使用 installer
            if (McLibGetRet.Contains(@"optifine\OptiFine\1.") && Splited[2].Split(".").Count() > 1)
            {
                int MajorVersion = (int)Math.Round(ModBase.Val(Splited[2].Split(".")[1].BeforeFirst("_")));
                int MinorVersion = (int)Math.Round(Splited[2].Split(".").Count() > 2 ? ModBase.Val(Splited[2].Split(".")[2].BeforeFirst("_")) : 0d);
                if ((MajorVersion == 12 || MajorVersion == 20 && MinorVersion >= 4 || MajorVersion >= 21) && File.Exists($@"{CustomMcFolder}libraries\{Splited[0].Replace(".", @"\")}\{Splited[1]}\{Splited[2]}\{Splited[1]}-{Splited[2]}-installer.jar")) // 仅在 1.12 (无法追溯) 和 1.20.4+ (#5376) 遇到此问题
                {
                    ModLaunch.McLaunchLog("已将 " + Original + " 替换为对应的 Installer 文件");
                    McLibGetRet = McLibGetRet.Replace(".jar", "-installer.jar");
                }
            }

            return McLibGetRet;
        }

        /// <summary>
    /// 检查设置，是否应当忽略文件检查？
    /// </summary>
        public static object ShouldIgnoreFileCheck(McInstance Version)
        {
            return ModBase.Setup.Get("VersionAdvanceAssetsV2", instance: Version) || Operators.ConditionalCompareObjectEqual(ModBase.Setup.Get("VersionAdvanceAssets", instance: Version), 2, false);
        }

        #endregion

        #region 资源文件（Assets）

        // 获取索引
        /// <summary>
    /// 获取某实例资源文件索引的对应 Json 项，详见实例 Json 中的 assetIndex 项。失败会抛出异常。
    /// </summary>
        public static JToken McAssetsGetIndex(McInstance Instance, bool ReturnLegacyOnError = false, bool CheckURLEmpty = false)
        {
            string AssetsName;
            try
            {
                while (true)
                {
                    var Index = Instance.JsonObject["assetIndex"];
                    if (Index is not null && Index["id"] is not null)
                        return Index;
                    if (Instance.JsonObject["assets"] is not null)
                        AssetsName = Instance.JsonObject["assets"].ToString();
                    if (CheckURLEmpty && Index["url"] is not null)
                        return Index;
                    // 下一个实例
                    if (string.IsNullOrEmpty(Instance.InheritInstance))
                        break;
                    Instance = new McInstance(PathMcFolder + @"versions\" + Instance.InheritInstance);
                }
            }
            catch
            {
            }
            // 无法获取到下载地址
            if (ReturnLegacyOnError)
            {
                // 返回 assets 文件名会由于没有下载地址导致全局失败
                // If AssetsName IsNot Nothing AndAlso AssetsName <> "legacy" Then
                // Log("[Minecraft] 无法获取资源文件索引下载地址，使用 assets 项提供的资源文件名：" & AssetsName)
                // Return GetJson("{""id"": """ & AssetsName & """}")
                // Else
                ModBase.Log("[Minecraft] 无法获取资源文件索引下载地址，使用默认的 legacy 下载地址");
                return (JToken)ModBase.GetJson(@"{
                ""id"": ""legacy"",
                ""sha1"": ""c0fd82e8ce9fbc93119e40d96d5a4e62cfa3f729"",
                ""size"": 134284,
                ""url"": ""https://launchermeta.mojang.com/mc-staging/assets/legacy/c0fd82e8ce9fbc93119e40d96d5a4e62cfa3f729/legacy.json"",
                ""totalSize"": 111220701
            }");
            }
            // End If
            else
            {
                throw new Exception("该实例不存在资源文件索引信息");
            }
        }
        /// <summary>
    /// 获取某实例资源文件索引名，优先使用 assetIndex，其次使用 assets。失败会返回 legacy。
    /// </summary>
        public static string McAssetsGetIndexName(McInstance Instance)
        {
            try
            {
                while (true)
                {
                    if (Instance.JsonObject["assetIndex"] is not null && Instance.JsonObject["assetIndex"]["id"] is not null)
                    {
                        return Instance.JsonObject["assetIndex"]["id"].ToString();
                    }
                    if (Instance.JsonObject["assets"] is not null)
                    {
                        return Instance.JsonObject["assets"].ToString();
                    }
                    if (string.IsNullOrEmpty(Instance.InheritInstance))
                        break;
                    Instance = new McInstance(PathMcFolder + @"versions\" + Instance.InheritInstance);
                }
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "获取资源文件索引名失败");
            }
            return "legacy";
        }

        // 获取列表
        private struct McAssetsToken
        {
            /// <summary>
        /// 文件的完整本地路径。
        /// </summary>
            public string LocalPath;
            /// <summary>
        /// Json 中书写的源路径。例如 minecraft/sounds/mob/stray/death2.ogg 。
        /// </summary>
            public string SourcePath;
            /// <summary>
        /// 文件大小。若无有效数据即为 0。
        /// </summary>
            public long Size;
            /// <summary>
        /// 文件的 Hash 校验码。
        /// </summary>
            public string Hash;

            public override string ToString()
            {
                return ModBase.GetString(Size) + " | " + LocalPath;
            }
        }
        /// <summary>
    /// 获取 Minecraft 的资源文件列表。失败会抛出异常。
    /// </summary>
        private static List<McAssetsToken> McAssetsListGet(McInstance Instance)
        {
            string IndexName = McAssetsGetIndexName(Instance);
            try
            {

                // 初始化
                if (!File.Exists($@"{PathMcFolder}assets\indexes\{IndexName}.json"))
                    throw new FileNotFoundException("未找到 Asset Index", PathMcFolder + @"assets\indexes\" + IndexName + ".json");
                var Result = new List<McAssetsToken>();
                JsonObject Json = (JsonObject)JsonNode.Parse(ModBase.ReadFile($@"{PathMcFolder}assets\indexes\{IndexName}.json"));

                // 读取列表
                foreach (KeyValuePair<string, JsonNode> File in Json["objects"].AsObject())
                {
                    string LocalPath;
                    if (Json["map_to_resources"] is not null && Json["map_to_resources"].GetValue<bool>())
                    {
                        // Remap
                        LocalPath = Instance.PathIndie + @"resources\" + File.Key.Replace("/", @"\");
                    }
                    else if (Json["virtual"] is not null && Json["virtual"].GetValue<bool>())
                    {
                        // Virtual
                        LocalPath = PathMcFolder + @"assets\virtual\legacy\" + File.Key.Replace("/", @"\");
                    }
                    else
                    {
                        // 正常
                        LocalPath = PathMcFolder + @"assets\objects\" + Strings.Left(File.Value["hash"].ToString(), 2) + @"\" + File.Value["hash"].ToString();
                    }
                    Result.Add(new McAssetsToken()
                    {
                        LocalPath = LocalPath,
                        SourcePath = File.Key,
                        Hash = File.Value["hash"].ToString(),
                        Size = Conversions.ToLong(File.Value["size"].ToString())
                    });
                }
                return Result;
            }

            catch (Exception ex)
            {
                ModBase.Log(ex, "获取资源文件列表失败：" + IndexName);
                throw;
            }
        }

        // 获取缺失列表
        /// <summary>
    /// 获取实例缺失的资源文件所对应的 NetTaskFile。
    /// </summary>
        public static List<ModNet.NetFile> McAssetsFixList(McInstance Instance, bool CheckHash, [Optional] ref ModLoader.LoaderBase ProgressFeed)
        {
            var Result = new List<ModNet.NetFile>();

            List<McAssetsToken> AssetsList;
            try
            {
                AssetsList = McAssetsListGet(Instance);
                McAssetsToken Token;
                if (ProgressFeed is not null)
                    ProgressFeed.Progress = 0.04d;
                for (int i = 0, loopTo = AssetsList.Count - 1; i <= loopTo; i++)
                {
                    // 初始化
                    Token = AssetsList[i];
                    if (ProgressFeed is not null)
                        ProgressFeed.Progress = 0.05d + 0.94d * i / AssetsList.Count;
                    // 检查文件是否存在
                    var File = new FileInfo(Token.LocalPath);
                    if (File.Exists && (Token.Size == 0L || Token.Size == File.Length) && (!CheckHash || Token.Hash is null || (Token.Hash ?? "") == (ModBase.GetFileSHA1(Token.LocalPath) ?? "")))
                        continue;
                    // 文件不存在，添加下载
                    Result.Add(new ModNet.NetFile(ModDownload.DlSourceAssetsGet($"https://resources.download.minecraft.net/{Strings.Left(Token.Hash, 2)}/{Token.Hash}"), Token.LocalPath, new ModBase.FileChecker(ActualSize: Token.Size == 0L ? -1 : Token.Size, Hash: Token.Hash)));
                }
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "获取实例缺失的资源文件下载列表失败");
            }
            if (ProgressFeed is not null)
                ProgressFeed.Progress = 0.99d;

            return Result;
        }

        #endregion

        /// <summary>
    /// 发送 Minecraft 更新提示。
    /// </summary>
        public static void McDownloadClientUpdateHint(string VersionName, JObject Json)
        {
            try
            {

                // 获取对应版本
                JToken Version = null;
                foreach (var Token in Json["versions"])
                {
                    if (Token["id"] is not null && (Token["id"].ToString() ?? "") == (VersionName ?? ""))
                    {
                        Version = Token;
                        break;
                    }
                }
                // 进行提示
                if (Version is null)
                    return;
                DateTime Time = (DateTime)Version["releaseTime"];
                string MsgBoxText = $"新版本：{VersionName}{Constants.vbCrLf}" + ((DateTime.Now - Time).TotalDays > 1d ? "更新时间：" + Time.ToString() : "更新于：" + TimeUtils.GetTimeSpanString(Time - DateTime.Now, false));
                int MsgResult = ModMain.MyMsgBox(MsgBoxText, "Minecraft 更新提示", "确定", "下载", (DateTime.Now - Time).TotalHours > 3d ? "更新日志" : "", Button3Action: () => PCL.ModDownloadLib.McUpdateLogShow(Version));
                // 弹窗结果
                if (MsgResult == 2)
                {
                    // 下载
                    ModBase.RunInUi(() =>
        {
            PCL.PageDownloadInstall.McVersionWaitingForSelect = VersionName;
            ModMain.FrmMain.PageChange((PCL.FormMain.PageStackData)PCL.FormMain.PageType.Download, PCL.FormMain.PageSubType.DownloadInstall);
        });
                }
            }

            catch (Exception ex)
            {
                ModBase.Log(ex, "Minecraft 更新提示发送失败（" + (VersionName ?? "Nothing") + "）", ModBase.LogLevel.Feedback);
            }
        }

        /// <summary>
    /// 比较两个版本名的排序，若 Left 较新或相同则返回 True（Left >= Right）。无法比较两个 Pre 的大小。
    /// 支持的格式范例：未知版本, 1.13.2, 1.7.10-pre4, 1.8_pre, 1.14 Pre-Release 2, 1.14.4 C6
    /// </summary>
        public static bool VersionSortBoolean(string Left, string Right)
        {
            return VersionSortInteger(Left, Right) >= 0;
        }
        /// <summary>
    /// 比较两个版本名的排序，若 Left 较新则返回 1，相同则返回 0，Right 较新则返回 -1。
    /// 支持的格式范例：未知版本, 1.13.2, 1.7.10-pre4, 1.8_pre, 1.14 Pre-Release 2, 1.14.4 C6
    /// </summary>
        public static int VersionSortInteger(string Left, string Right)
        {
            if (Left == "未知版本" || Right == "未知版本")
            {
                if (Left == "未知版本" && Right != "未知版本")
                    return 1;
                if (Left == "未知版本" && Right == "未知版本")
                    return 0;
                if (Left != "未知版本" && Right == "未知版本")
                    return -1;
            }
            Left = Left.ToLowerInvariant();
            Right = Right.ToLowerInvariant();
            var Lefts = Left.Replace("快照", "snapshot").Replace("预览版", "pre").RegexSearch("[a-z]+|[0-9]+");
            var Rights = Right.Replace("快照", "snapshot").Replace("预览版", "pre").RegexSearch("[a-z]+|[0-9]+");
            int i = 0;
            while (true)
            {
                // 两边均缺失，感觉是一个东西
                if (Lefts.Count - 1 < i && Rights.Count - 1 < i)
                {
                    if (Operators.CompareString(Left, Right, false) > 0)
                    {
                        return 1;
                    }
                    else if (Operators.CompareString(Left, Right, false) < 0)
                    {
                        return -1;
                    }
                    else
                    {
                        return 0;
                    }
                }
                // 确定两边的数值
                string LeftValue = Lefts.Count - 1 < i ? "-1" : Lefts[i];
                string RightValue = Rights.Count - 1 < i ? "-1" : Rights[i];
                if ((LeftValue ?? "") == (RightValue ?? ""))
                    goto NextEntry;
                if (LeftValue == "pre" || LeftValue == "snapshot")
                    LeftValue = "-3";
                if (LeftValue == "rc")
                    LeftValue = "-2";
                if (LeftValue == "experimental")
                    LeftValue = "-4";
                double LeftValValue = ModBase.Val(LeftValue);
                if (RightValue == "pre" || RightValue == "snapshot")
                    RightValue = "-3";
                if (RightValue == "rc")
                    RightValue = "-2";
                if (RightValue == "experimental")
                    RightValue = "-4";
                double RightValValue = ModBase.Val(RightValue);
                if (LeftValValue == 0d && RightValValue == 0d)
                {
                    // 如果没有数值则直接比较字符串
                    if (Operators.CompareString(LeftValue, RightValue, false) > 0)
                    {
                        return 1;
                    }
                    else if (Operators.CompareString(LeftValue, RightValue, false) < 0)
                    {
                        return -1;
                    }
                }
                // 如果有数值则比较数值
                // 这会使得一边是数字一边是字母时数字方更大
                else if (LeftValValue > RightValValue)
                {
                    return 1;
                }
                else if (LeftValValue < RightValValue)
                {
                    return -1;
                }

            NextEntry:
                ;

                i += 1;
            }
            return 0;
        }
        /// <summary>
    /// 比较两个版本名的排序器。
    /// </summary>
        public class VersionComparer : IComparer<string>
        {
            public int Compare(string x, string y)
            {
                return VersionSortInteger(x, y);
            }
        }

        /// <summary>
    /// 判断版本名是否类似正式版。
    /// </summary>
        public static bool IsVersionNameLikeRelease(string VerName)
        {
            return VerName.StartsWithF("1.") && !(VerName.Contains("w") || VerName.Contains("pre") || VerName.Contains("rc") || VerName.Contains("-"));
        }

        /// <summary>
    /// 打码字符串中的 AccessToken。
    /// </summary>
        public static string FilterAccessToken(string Raw, char FilterChar)
        {
            // 打码 "accessToken " 后的内容
            if (Raw.Contains("accessToken "))
            {
                foreach (var Token in Raw.RegexSearch("(?<=accessToken ([^ ]{5}))[^ ]+(?=[^ ]{5})"))
                    Raw = Raw.Replace(Token, new string(FilterChar, Token.Count()));
            }
            // 打码当前登录的结果
            string AccessToken = ModLaunch.McLoginLoader.Output.AccessToken;
            if (AccessToken is not null && AccessToken.Length >= 10 && Raw.ContainsF(AccessToken, true) && (ModLaunch.McLoginLoader.Output.Uuid ?? "") != (ModLaunch.McLoginLoader.Output.AccessToken ?? "")) // UUID 和 AccessToken 一样则不打码
            {
                Raw = Raw.Replace(AccessToken, Strings.Left(AccessToken, 5) + new string(FilterChar, AccessToken.Length - 10) + Strings.Right(AccessToken, 5));
            }
            return Raw;
        }
        /// <summary>
    /// 打码字符串中的 Windows 用户名。
    /// </summary>
        public static string FilterUserName(string Raw, char FilterChar)
        {
            string UserProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string UserName = UserProfile.Split(@"\").Last();
            string MaskedProfile = UserProfile.Replace(UserName, new string(FilterChar, UserName.Length));
            return Raw.Replace(UserProfile, MaskedProfile);
        }

    }
}