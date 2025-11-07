using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public static class ModJava
    {
        public static int JavaListCacheVersion = 7;

        /// <summary>
    /// 目前所有可用的 Java。
    /// </summary>
        public static JavaManager Javas
        {
            get
            {
                return JavaService.JavaManager;
            }
        }

        /// <summary>
    /// 防止多个需要 Java 的部分同时要求下载 Java（#3797）。
    /// </summary>
        public static object JavaLock = new object();
        /// <summary>
    /// 根据要求返回最适合的 Java，若找不到则返回 Nothing。
    /// 最小与最大版本在与输入相同时也会通过。
    /// 必须在工作线程调用，且必须包括 SyncLock JavaLock。
    /// </summary>
        public static JavaInfo JavaSelect(string CancelException, Version MinVersion = null, Version MaxVersion = null, ModMinecraft.McInstance RelatedVersion = null)
        {
            ModBase.Log($"[Java] 要求选择合适 Java，要求最低版本 {(MinVersion is not null ? MinVersion.ToString() : "未指定")}，要求选择的最高版本 {(MaxVersion is not null ? MaxVersion.ToString() : "未指定")}，关联实例 {(RelatedVersion is not null ? RelatedVersion.Name : "未指定")}");
            bool IsVersionSuit(Version ver) => ver >= MinVersion && ver <= MaxVersion;
            if (RelatedVersion is not null) // 考虑选择的实例指定的 Java
            {
                var userVersionJava = GetVersionUserSetJava(RelatedVersion);
                if (userVersionJava is not null)
                {
                    if (!IsVersionSuit(userVersionJava.Version))
                    {
                        ModMain.Hint("当前实例所指定的 Java 可能不合适，容易导致游戏崩溃");
                    }
                    ModBase.Log($"[Java] 返回实例 {RelatedVersion.Name} 指定的 Java {userVersionJava.ToString()}");
                    return userVersionJava;
                }
            }
            // 考虑用户全局指定的 Java
            string userGlobalJava = Conversions.ToString(ModBase.Setup.Get("LaunchArgumentJavaSelect"));
            var userGlobalJavaSet = JavaInfo.Parse(userGlobalJava);
            if (userGlobalJavaSet is not null)
            {
                ModBase.Log($"[Java] 返回全局指定的 Java {userGlobalJavaSet}");
                return userGlobalJavaSet;
            }
            // 寻找合适 Java
            Javas.CheckJavaAvailability();
            var reqMin = MinVersion ?? new Version(1, 0, 0);
            var reqMax = MaxVersion ?? new Version(999, 999, 999);
            var ret = Javas.SelectSuitableJava(reqMin, reqMax).GetAwaiter().GetResult().FirstOrDefault();
            if (ret is null)
            {
                ModBase.Log("[Java] 没有找到合适的 Java 开始尝试重新搜索后选择");
                Javas.ScanJavaAsync().GetAwaiter().GetResult();
                ret = Javas.SelectSuitableJava(reqMin, reqMax).GetAwaiter().GetResult().FirstOrDefault();
            }
            ModBase.Log($"[Java] 返回自动选择的 Java {(ret is not null ? ret.ToString() : "无结果")}");
            return ret;
        }

        /// <summary>
    /// 获取指定游戏实例所要求的版本
    /// </summary>
    /// <param name="Mc">实例</param>
    /// <returns>如果有设置为 Java 实例，否则为 null</returns>
        public static JavaInfo GetVersionUserSetJava(ModMinecraft.McInstance Mc)
        {
            if (Mc is null)
                return default;
            string UserSetupVersion = Conversions.ToString(ModBase.Setup.Get("VersionArgumentJavaSelect", instance: Mc));
            if (UserSetupVersion == "使用全局设置")
            {
                return default;
            }
            else
            {
                return JavaInfo.Parse(UserSetupVersion);
            }
        }

        /// <summary>
    /// 是否强制指定了 64 位 Java。如果没有强制指定，返回是否安装了 64 位 Java。
    /// </summary>
        public static bool IsGameSet64BitJava(ModMinecraft.McInstance RelatedVersion = null)
        {
            try
            {
                // 检查强制指定
                string UserSetup = Conversions.ToString(ModBase.Setup.Get("LaunchArgumentJavaSelect"));
                if (UserSetup.StartsWith("{")) // 旧版本 Json 格式
                {
                    var js = JToken.Parse(UserSetup);
                    UserSetup = $"{js["Path"]}java.exe";
                    ModBase.Setup.Set("LaunchArgumentJavaSelect", UserSetup);
                }
                if (RelatedVersion is not null)
                {
                    string UserSetupVersion = Conversions.ToString(ModBase.Setup.Get("VersionArgumentJavaSelect", instance: RelatedVersion));
                    if (UserSetupVersion != "使用全局设置")
                    {
                        if (File.Exists(UserSetupVersion))
                        {
                            var k = JavaInfo.Parse(UserSetupVersion);
                            return k is not null && k.Is64Bit;
                        }
                        else
                        {
                            ModBase.Setup.Reset("VersionArgumentJavaSelect", instance: RelatedVersion);
                        }
                    }
                }
                if (!string.IsNullOrEmpty(UserSetup) && !File.Exists(UserSetup))
                {
                    ModBase.Setup.Set("LaunchArgumentJavaSelect", "");
                    UserSetup = string.Empty;
                }
                if (string.IsNullOrEmpty(UserSetup))
                {
                    return Javas.JavaList.Any(x => x.Is64Bit);
                }
                var j = JavaInfo.Parse(UserSetup);
                return j is not null && j.Is64Bit;
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "检查 Java 类别时出错", ModBase.LogLevel.Feedback);
                if (RelatedVersion is not null)
                    ModBase.Setup.Reset("VersionArgumentJavaSelect", instance: RelatedVersion);
                ModBase.Setup.Set("LaunchArgumentJavaSelect", "");
            }
            return true;
        }

        #region 下载

        /// <summary>
    /// 提示 Java 缺失，并弹窗确认是否自动下载。返回玩家选择是否下载。
    /// </summary>
        public static bool JavaDownloadConfirm(string VersionDescription, bool ForcedManualDownload = false)
        {
            if (ForcedManualDownload)
            {
                ModMain.MyMsgBox($"PCL 未找到 {VersionDescription}。" + Constants.vbCrLf + $"请自行搜索并安装 {VersionDescription}，安装后在 设置 → 启动选项 → 游戏 Java 中重新搜索或导入。", "未找到 Java");
                return false;
            }
            else
            {
                return ModMain.MyMsgBox($"PCL 未找到 {VersionDescription}，是否需要 PCL 自动下载？" + Constants.vbCrLf + $"如果你已经安装了 {VersionDescription}，可以在 设置 → 启动选项 → 游戏 Java 中手动导入。", "自动下载 Java？", "自动下载", "取消") == 1;
            }
        }

        /// <summary>
    /// 获取下载 Java 8/14/17/21 的加载器。需要开启 IsForceRestart 以正常刷新 Java 列表。
    /// </summary>
        public static ModLoader.LoaderCombo<int> JavaFixLoaders(int Version)
        {
            var JavaDownloadLoader = new ModNet.LoaderDownload("下载 Java 文件", new List<ModNet.NetFile>()) { ProgressWeight = 10d };
            var Loader = new ModLoader.LoaderCombo<int>($"下载 Java {Version}", new[] { new ModLoader.LoaderTask<int, List<ModNet.NetFile>>("获取 Java 下载信息", JavaFileList) { ProgressWeight = 2d }, JavaDownloadLoader });
            JavaDownloadLoader.OnStateChangedThread += (Raw, NewState, OldState) => { if ((NewState == ModBase.LoadState.Failed || NewState == ModBase.LoadState.Aborted) && LastJavaBaseDir is not null) { ModBase.Log($"[Java] 由于下载未完成，清理未下载完成的 Java 文件：{LastJavaBaseDir}", ModBase.LogLevel.Debug); ModBase.DeleteDirectory(LastJavaBaseDir); } else if (NewState == ModBase.LoadState.Finished) { Javas.ScanJavaAsync().GetAwaiter().GetResult(); LastJavaBaseDir = null; } };
            JavaDownloadLoader.HasOnStateChangedThread = true;
            return Loader;
        }
        private static string LastJavaBaseDir = null; // 用于在下载中断或失败时删除未完成下载的 Java 文件夹，防止残留只下了一半但 -version 能跑的 Java
        private static void JavaFileList(ModLoader.LoaderTask<int, List<ModNet.NetFile>> Loader)
        {
            ModBase.Log("[Java] 开始获取 Java 下载信息");
            string IndexFileStr = ModNet.NetGetCodeByLoader(ModDownload.DlVersionListOrder(new[] { "https://piston-meta.mojang.com/v1/products/java-runtime/2ec0cc96c44e5a76b9c8b7c39df7210883d12871/all.json" }, new[] { "https://bmclapi2.bangbang93.com/v1/products/java-runtime/2ec0cc96c44e5a76b9c8b7c39df7210883d12871/all.json" }), IsJson: true);
            // 获取下载地址
            JObject MainEntry = (JObject)((JObject)ModBase.GetJson(IndexFileStr))[$"windows-x{(ModBase.Is32BitSystem ? "86" : "64")}"];
            var Entries = MainEntry.Children().Reverse().SelectMany((JProperty e) => ((JArray)e.Value).Select(v => new KeyValuePair<string, JObject>(e.Name, (JObject)v))); // 选择最靠后的一项（最新）
            var TargetEntry = Entries.First(t => t.Value["version"][(object)"name"].ToString().StartsWithF(Loader.Input.ToString()));
            string Address = (string)TargetEntry.Value["manifest"]["url"];
            ModBase.Log($"[Java] 准备下载 Java {TargetEntry.Value["version"]["name"]}（{TargetEntry.Key}）：{Address}");
            // 获取文件列表
            string ListFileStr = ModNet.NetGetCodeByLoader(ModDownload.DlSourceOrder(new[] { Address }, new[] { Address.Replace("piston-meta.mojang.com", "bmclapi2.bangbang93.com") }), IsJson: true);
            LastJavaBaseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\.minecraft\runtime\" + TargetEntry.Key + @"\";
            var Results = new List<ModNet.NetFile>();
            foreach (JProperty File in ((JObject)ModBase.GetJson(ListFileStr))["files"])
            {
                if (((JObject)File.Value)["downloads"]?["raw"] is null)
                    continue;
                JObject Info = (JObject)((JObject)File.Value)["downloads"]["raw"];
                var Checker = new ModBase.FileChecker(ActualSize: (long)Info["size"], Hash: (string)Info["sha1"]);
                if (Checker.Hash == "12976a6c2b227cbac58969c1455444596c894656" || Checker.Hash == "c80e4bab46e34d02826eab226a4441d0970f2aba" || Checker.Hash == "84d2102ad171863db04e7ee22a259d1f6c5de4a5")
                {
                    // 跳过 3 个无意义大量重复文件（#3827）
                    continue;
                }
                if (Checker.Check(LastJavaBaseDir + File.Name) is null)
                    continue; // 跳过已存在的文件
                string Url = (string)Info["url"];
                Results.Add(new ModNet.NetFile(ModDownload.DlSourceOrder(new[] { Url }, new[] { Url.Replace("piston-data.mojang.com", "bmclapi2.bangbang93.com") }), LastJavaBaseDir + File.Name, Checker));
            }
            Loader.Output = Results;
            ModBase.Log($"[Java] 需要下载 {Results.Count} 个文件，目标文件夹：{LastJavaBaseDir}");
        }

        #endregion

    }
}