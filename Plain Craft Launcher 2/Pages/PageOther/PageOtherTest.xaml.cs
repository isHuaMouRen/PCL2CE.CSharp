using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public partial class PageOtherTest
    {
        public PageOtherTest()
        {
            Loaded += (object sender, global::System.Windows.RoutedEventArgs e) => MeLoaded();
            this.InitializeComponent();
        }
        private void MeLoaded()
        {
            this.BtnDownloadStart.IsEnabled = false;

            this.TextDownloadFolder.Text = Conversions.ToString(PCL.ModBase.Setup.Get("CacheDownloadFolder"));
            this.TextDownloadFolder.Validate();

            if (!string.IsNullOrEmpty(this.TextDownloadFolder.ValidateResult) || string.IsNullOrEmpty(this.TextDownloadFolder.Text))
            {
                this.TextDownloadFolder.Text = PCL.ModBase.ExePath + @"PCL\MyDownload\";
            }

            this.TextDownloadFolder.Validate();
            this.TextDownloadName.Validate();
            this.TextUserAgent.Text = Conversions.ToString(PCL.ModBase.Setup.Get("ToolDownloadCustomUserAgent"));
        }
        private void StartButtonRefresh()
        {
            this.BtnDownloadStart.IsEnabled = string.IsNullOrEmpty(this.TextDownloadFolder.ValidateResult) && string.IsNullOrEmpty(this.TextDownloadUrl.ValidateResult) && string.IsNullOrEmpty(this.TextDownloadName.ValidateResult);

            this.BtnDownloadOpen.IsEnabled = string.IsNullOrEmpty(this.TextDownloadFolder.ValidateResult);

            this.BtnAchievementPreview.IsEnabled = string.IsNullOrEmpty(this.AchievementBlockTextBox.ValidateResult) && string.IsNullOrEmpty(this.AchievementTitleTextBox.ValidateResult) && string.IsNullOrEmpty(this.AchievementString1TextBox.ValidateResult);

            this.BtnAchievementSave.IsEnabled = string.IsNullOrEmpty(this.AchievementBlockTextBox.ValidateResult) && string.IsNullOrEmpty(this.AchievementTitleTextBox.ValidateResult) && string.IsNullOrEmpty(this.AchievementString1TextBox.ValidateResult);
        }
        private void SaveCacheDownloadFolder()
        {
            PCL.ModBase.Setup.Set("CacheDownloadFolder", this.TextDownloadFolder.Text);
            this.TextDownloadName.Validate();
        }
        private void SaveCustomUserAgent()
        {
            PCL.ModBase.Setup.Set("ToolDownloadCustomUserAgent", this.TextUserAgent.Text);

        }
        private static void DownloadState(PCL.ModLoader.LoaderCombo<int> Loader)
        {
            try
            {
                switch (Loader.State)
                {
                    case PCL.ModBase.LoadState.Finished:
                        {
                            PCL.ModMain.Hint(Loader.Name + "完成！", PCL.ModMain.HintType.Finish, true);
                            Interaction.Beep();
                            break;
                        }
                    case PCL.ModBase.LoadState.Failed:
                        {
                            PCL.ModBase.Log(Loader.Error, Loader.Name + "失败", PCL.ModBase.LogLevel.Msgbox, "出现错误");
                            Interaction.Beep();
                            break;
                        }
                    case PCL.ModBase.LoadState.Aborted:
                        {
                            PCL.ModMain.Hint(Loader.Name + "已取消！", PCL.ModMain.HintType.Info, true);
                            break;
                        }
                }
            }
            catch (Exception ex)
            {
            }
        }

        public static void StartCustomDownload(string Url, string FileName, string Folder = null, string UserAgent = "")
        {

            try
            {
                if (string.IsNullOrWhiteSpace(Folder))
                {
                    Folder = SystemDialogs.SelectSaveFile("选择文件保存位置", FileName, default, default);
                    if (!Folder.Contains(@"\"))
                    {
                        return;
                    }
                    if (Folder.EndsWith(FileName))
                    {
                        Folder = Strings.Mid(Folder, 1, Folder.Length - FileName.Length);
                    }
                }
                Folder = Folder.Replace("/", @"\").TrimEnd(new char[] { '\\' }) + @"\";
                try
                {
                    Directory.CreateDirectory(Folder);
                    PCL.ModBase.CheckPermissionWithException(Folder);
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "访问文件夹失败（" + Folder + "）", PCL.ModBase.LogLevel.Hint, "出现错误");
                    return;
                }
                PCL.ModBase.Log("[Download] 自定义下载文件名：" + FileName, PCL.ModBase.LogLevel.Normal, "出现错误");
                PCL.ModBase.Log("[Download] 自定义下载文件目标：" + Folder, PCL.ModBase.LogLevel.Normal, "出现错误");
                int uuid = PCL.ModBase.GetUuid();
                PCL.ModLoader.LoaderBase loaderdownload;
                if (string.IsNullOrEmpty(new PCL.ValidateHttp().Validate(Url)))
                {
                    loaderdownload = new PCL.ModNet.LoaderDownload("自定义下载文件：" + FileName + " ", new List<PCL.ModNet.NetFile>() { new PCL.ModNet.NetFile(new string[] { Url }, Folder + FileName, (PCL.ModBase.FileChecker)null, true, UserAgent) });
                }
                else // UNC 路径
                {
                    loaderdownload = new PCL.ModNet.LoaderDownloadUnc("自定义下载文件：" + FileName + " ", new Tuple<string, string>(Url, Folder + FileName));
                }
                var loaderCombo = new PCL.ModLoader.LoaderCombo<int>("自定义下载 (" + uuid.ToString() + ") ", new PCL.ModLoader.LoaderBase[] { loaderdownload }) { OnStateChanged = (_) => PageOtherTest.DownloadState() };
                loaderCombo.Start();
                LoaderTaskbarAdd<int>(loaderCombo);
                PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "开始自定义下载失败", PCL.ModBase.LogLevel.Feedback, "出现错误");
            }
        }

        public static void Jrrp()
        {
            var random = new Random(GenerateDailySeed());
            int luckValue = random.Next(0, 101);
            string rating = GetRating(luckValue);
            string currentDate = DateTime.Now.ToString("yyyy/MM/dd");
            string title = $"今日人品 - {currentDate}";

            if (luckValue >= 60)
            {
                PCL.ModMain.MyMsgBox($"你今天的人品值是：{luckValue}！{rating}", title);
            }
            else
            {
                PCL.ModMain.MyMsgBox($"你今天的人品值是：{luckValue}... {rating}", title, IsWarn: luckValue <= 30);
            }

        }
        public static void RubbishClear()
        {
            PCL.ModBase.RunInUi(() => { if (!(PCL.ModMain.FrmOtherTest == null) && !(PCL.ModMain.FrmOtherTest.BtnClear == null)) { PCL.ModMain.FrmOtherTest.BtnClear.IsEnabled = false; } });
            // 只有当没有运行中的Minecraft游戏且启动器不在加载状态时才能清理

            // 清理的文件数量
            // 所有 Minecraft 文件夹


            // 寻找所有 Minecraft 文件夹

            // 删除 Minecraft 的缓存
            // 删除日志和崩溃报告并计数

            // 删除 Natives 文件

            // 删除 PCL 的缓存

            PCL.ModBase.RunInNewThread(() => { try { if (!PCL.ModWatcher.HasRunningMinecraft && PCL.ModLaunch.McLaunchLoader.State != PCL.ModBase.LoadState.Loading) { if (PCL.ModNet.HasDownloadingTask()) { PCL.ModMain.Hint("请在所有下载任务完成后再来清理吧……"); return; } if (!PCL.ModMinecraft.McFolderList.Any()) { PCL.ModMinecraft.McFolderListLoader.Start(); } PCL.ModBase.Log(string.Format("[Test] 当前缓存文件夹：{0}，默认缓存文件夹：{1}", PCL.ModBase.PathTemp, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PCL"))); if (string.Compare(PCL.ModBase.PathTemp, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PCL")) == 0) { if (Conversions.ToBoolean(Operators.ConditionalCompareObjectLessEqual(PCL.ModBase.Setup.Get("HintClearRubbish"), 2, false))) { if (PCL.ModMain.MyMsgBox("即将清理游戏日志、错误报告、缓存等文件。" + Constants.vbCrLf + "虽然应该没人往这些地方放重要文件，但还是问一下，是否确认继续？" + Constants.vbCrLf + Constants.vbCrLf + "在完成清理后，PCL 将自动重启。", "清理确认", "确定", "取消") == 2) { return; } PCL.ModBase.Setup.Set("HintClearRubbish", Operators.AddObject(PCL.ModBase.Setup.Get("HintClearRubbish"), 1)); } } else if (PCL.ModMain.MyMsgBox("即将清理游戏日志、错误报告、缓存等文件。" + Constants.vbCrLf + Constants.vbCrLf + ("你已将缓存文件夹手动修改为：" + PCL.ModBase.PathTemp + Constants.vbCrLf) + "清理过程中，将删除该文件夹中的所有内容，且无法恢复。请确认其中没有除了 PCL 缓存以外的重要文件！" + Constants.vbCrLf + Constants.vbCrLf + "在完成清理后，PCL 将自动重启。", "清理确认", "确定", "取消") == 2) { return; } int num = 0; var cleanMcFolderList = new List<DirectoryInfo>(); if (!PCL.ModMinecraft.McFolderList.Any()) { PCL.ModMinecraft.McFolderListLoader.WaitForExit(); } foreach (PCL.ModMinecraft.McFolder mcFolder in PCL.ModMinecraft.McFolderList) { cleanMcFolderList.Add(new DirectoryInfo(mcFolder.Path)); var dirInfo = new DirectoryInfo(mcFolder.Path + "versions"); if (dirInfo.Exists) { foreach (DirectoryInfo item in dirInfo.EnumerateDirectories()) cleanMcFolderList.Add(item); } } foreach (DirectoryInfo dirInfo in cleanMcFolderList) { num += PCL.ModBase.DeleteDirectory(dirInfo.FullName + (dirInfo.FullName.EndsWith(@"\") ? "" : @"\") + @"crash-reports\", true); num += PCL.ModBase.DeleteDirectory(dirInfo.FullName + (dirInfo.FullName.EndsWith(@"\") ? "" : @"\") + @"logs\", true); foreach (FileInfo fileInfo in dirInfo.EnumerateFiles("*")) { if (fileInfo.Name.StartsWith("hs_err_pid") || fileInfo.Name.EndsWith(".log") || fileInfo.Name == "WailaErrorOutput.txt") { fileInfo.Delete(); num += 1; } } foreach (DirectoryInfo dirInfo2 in dirInfo.EnumerateDirectories()) { if ((dirInfo2.Name ?? "") == (dirInfo2.Name + "-natives" ?? "") || dirInfo2.Name == "natives-windows-x86_64") { num += PCL.ModBase.DeleteDirectory(dirInfo2.FullName, true); } } } num += PCL.ModBase.DeleteDirectory(PCL.ModBase.PathTemp, true); num += PCL.ModBase.DeleteDirectory(PCL.ModBase.OsDrive + @"ProgramData\PCL\", true); if (num != 0) { PCL.ModMain.MyMsgBox(string.Format("清理了 {0} 个文件！", num) + Constants.vbCrLf + "PCL 即将自动重启……", "缓存已清理", "确定", "", "", false, true, true, (Action)null, (Action)null, (Action)null); Process.Start(new ProcessStartInfo(PCL.ModBase.ExePathWithName)); PCL.FormMain.EndProgramForce(PCL.ModBase.ProcessReturnValues.Success); } else { PCL.ModMain.Hint("没有找到任何可以清理的文件！", PCL.ModMain.HintType.Info, true); } } else { PCL.ModMain.Hint("请先关闭所有运行中的游戏……"); } } catch (Exception ex) { PCL.ModBase.Log(ex, "清理垃圾失败", PCL.ModBase.LogLevel.Hint, "出现错误"); } finally { PCL.ModBase.RunInUiWait(() => { if (!(PCL.ModMain.FrmOtherTest == null) && !(PCL.ModMain.FrmOtherTest.BtnClear == null)) { PCL.ModMain.FrmOtherTest.BtnClear.IsEnabled = true; } }); } }, "Rubbish Clear");
        }
        [StructLayout(LayoutKind.Sequential)]
        private class TokenPrivileges
        {
            public int PrivilegeCount = 1;
            public LUID Luid;
            public int Attributes;
        }
        private struct LUID
        {
            public int LowPart;
            public int HighPart;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_FILECACHE_INFORMATION
        {
            public nuint CurrentSize;
            public nuint PeakSize;
            public uint PageFaultCount;
            public nuint MinimumWorkingSet;
            public nuint MaximumWorkingSet;
            public nuint CurrentSizeIncludingTransitionInPages;
            public nuint PeakSizeIncludingTransitionInPages;
            public uint TransitionRePurposeCount;
            public uint Flags;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORY_COMBINE_INFORMATION_EX
        {
            public nint Handle;
            public nuint PagesCombined;
            public uint Flags;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern nint GetCurrentProcess();
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern bool CloseHandle(nint handle);
        [DllImport("advapi32.dll", CharSet = CharSet.Auto)]
        private static extern bool OpenProcessToken(HandleRef ProcessHandle, int DesiredAccess, out nint TokenHandle);
        [DllImport("advapi32.dll", CharSet = CharSet.Auto)]
        private static extern bool LookupPrivilegeValue([MarshalAs(UnmanagedType.LPTStr)] string lpSystemName, [MarshalAs(UnmanagedType.LPTStr)] string lpName, out LUID lpLuid);
        [DllImport("advapi32.dll", CharSet = CharSet.Auto)]
        private static extern bool AdjustTokenPrivileges(HandleRef TokenHandle, bool DisableAllPrivileges, TokenPrivileges NewState, int BufferLength, nint PreviousState, nint ReturnLength);
        [DllImport("ntdll.dll", CharSet = CharSet.Ansi)]
        private static extern uint NtSetSystemInformation(int SystemInformationClass, nint SystemInformation, int SystemInformationLength);
        private static object IsMemoryOptimizing;
        public static void MemoryOptimize(bool ShowHint)
        {
            if (Conversions.ToBoolean(IsMemoryOptimizing))
            {
                if (ShowHint)
                {
                    PCL.ModMain.Hint("内存优化尚未结束，请稍等！", PCL.ModMain.HintType.Info, true);
                    return;
                }
            }
            else
            {
                IsMemoryOptimizing = true;
                long num;
                if (ProcessInterop.IsAdmin())
                {
                    num = (long)KernelInterop.GetAvailablePhysicalMemoryBytes();
                    try
                    {
                        MemoryOptimizeInternal(ShowHint);
                    }
                    catch (Exception ex)
                    {
                        PCL.ModBase.Log(ex, "内存优化失败", ShowHint ? PCL.ModBase.LogLevel.Hint : PCL.ModBase.LogLevel.Debug, "出现错误");
                        return;
                    }
                    finally
                    {
                        IsMemoryOptimizing = false;
                    }
                    num = Convert.ToInt64(decimal.Subtract(new decimal(KernelInterop.GetAvailablePhysicalMemoryBytes()), new decimal(num)));
                }
                else
                {
                    PCL.ModBase.Log("[Test] 没有管理员权限，将以命令行方式进行内存优化");
                    try
                    {
                        num = (long)ProcessInterop.StartAsAdmin("--memory").ExitCode * 1024L;
                    }
                    catch (Exception ex2)
                    {
                        PCL.ModBase.Log(ex2, "命令行形式内存优化失败");
                        if (ShowHint)
                        {
                            PCL.ModMain.Hint(string.Concat(new string[] { "获取管理员权限失败，请尝试右键 PCL，选择 ", Conversions.ToString(PCL.ModBase.vbLQ), "以管理员身份运行", Conversions.ToString(PCL.ModBase.vbRQ), "！" }), PCL.ModMain.HintType.Critical, true);
                        }
                        return;
                    }
                    finally
                    {
                        IsMemoryOptimizing = false;
                    }
                    if (num < 0L)
                    {
                        return;
                    }
                }
                string MemAfter = PCL.ModBase.GetString((long)KernelInterop.GetAvailablePhysicalMemoryBytes());
                PCL.ModBase.Log(string.Format("[Test] 内存优化完成，可用内存改变量：{0}，大致剩余内存：{1}", PCL.ModBase.GetString(num), MemAfter));
                if (num > 0L)
                {
                    if (ShowHint)
                    {
                        PCL.ModMain.Hint(string.Format("内存优化完成，可用内存增加了 {0}，目前剩余内存 {1}！", PCL.ModBase.GetString((long)Math.Round(Math.Round(num * 0.8d))), MemAfter), PCL.ModMain.HintType.Finish, true);
                        return;
                    }
                }
                else if (ShowHint)
                {
                    PCL.ModMain.Hint(string.Format("内存优化完成，已经优化到了最佳状态，目前剩余内存 {0}！", MemAfter), PCL.ModMain.HintType.Info, true);
                }
            }
        }
        public static void MemoryOptimizeInternal(bool ShowHint)
        {
            if (!ProcessInterop.IsAdmin())
            {
                throw new Exception("内存优化功能需要管理员权限！" + Constants.vbCrLf + "如果需要自动以管理员身份启动 PCL，可以右键 PCL，打开 属性 → 兼容性 → 以管理员身份运行此程序。");
            }
            PCL.ModBase.Log("[Test] 获取内存优化权限");

            // 提权部分
            try
            {
                var processId = GetCurrentProcess();
                LUID luid1 = default;
                LUID luid2 = default;
                nint hToken = 0;
                if (PageOtherTest.OpenProcessToken(new HandleRef(null, processId), 32, ref hToken))
                {
                    string arglpSystemName = null;
                    string arglpName = "SeProfileSingleProcessPrivilege";
                    PageOtherTest.LookupPrivilegeValue(ref arglpSystemName, ref arglpName, ref luid1);
                    string arglpSystemName1 = null;
                    string arglpName1 = "SeIncreaseQuotaPrivilege";
                    PageOtherTest.LookupPrivilegeValue(ref arglpSystemName1, ref arglpName1, ref luid2);

                    var tokenPrivileges1 = new TokenPrivileges();
                    tokenPrivileges1.Luid = luid1;
                    tokenPrivileges1.Attributes = 2;
                    var tokenPrivileges2 = new TokenPrivileges();
                    tokenPrivileges2.Luid = luid2;
                    tokenPrivileges2.Attributes = 2;

                    AdjustTokenPrivileges(new HandleRef(null, hToken), false, tokenPrivileges1, 0, nint.Zero, nint.Zero);
                    AdjustTokenPrivileges(new HandleRef(null, hToken), false, tokenPrivileges2, 0, nint.Zero, nint.Zero);

                    CloseHandle(hToken);
                }
            }
            catch (Exception ex)
            {
                throw new Exception(string.Format("获取内存优化权限失败（错误代码：{0}）", Marshal.GetLastWin32Error()));
            }

            if (ShowHint)
            {
                PCL.ModMain.Hint("正在进行内存优化……", PCL.ModMain.HintType.Info, true);
            }

            // 内存优化部分
            string NowType = "None";
            try
            {
                int info;
                var scfi = default(SYSTEM_FILECACHE_INFORMATION);
                var combineInfoEx = default(MEMORY_COMBINE_INFORMATION_EX);
                GCHandle _gcHandle;

                NowType = "MemoryEmptyWorkingSets";
                info = 2;
                _gcHandle = GCHandle.Alloc(info, GCHandleType.Pinned);
                NtSetSystemInformation(80, _gcHandle.AddrOfPinnedObject(), Marshal.SizeOf(info));
                _gcHandle.Free();
                NowType = "SystemFileCacheInformation";
                scfi.MaximumWorkingSet = uint.MaxValue;
                scfi.MinimumWorkingSet = uint.MaxValue;
                _gcHandle = GCHandle.Alloc(scfi, GCHandleType.Pinned);
                NtSetSystemInformation(81, _gcHandle.AddrOfPinnedObject(), Marshal.SizeOf(scfi));
                _gcHandle.Free();
                NowType = "MemoryFlushModifiedList";
                info = 3;
                _gcHandle = GCHandle.Alloc(info, GCHandleType.Pinned);
                NtSetSystemInformation(80, _gcHandle.AddrOfPinnedObject(), Marshal.SizeOf(info));
                _gcHandle.Free();
                NowType = "MemoryPurgeStandbyList";
                info = 4;
                _gcHandle = GCHandle.Alloc(info, GCHandleType.Pinned);
                NtSetSystemInformation(80, _gcHandle.AddrOfPinnedObject(), Marshal.SizeOf(info));
                _gcHandle.Free();
                NowType = "MemoryPurgeLowPriorityStandbyList";
                info = 5;
                _gcHandle = GCHandle.Alloc(info, GCHandleType.Pinned);
                NtSetSystemInformation(80, _gcHandle.AddrOfPinnedObject(), Marshal.SizeOf(info));
                _gcHandle.Free();
                NowType = "SystemRegistryReconciliationInformation";
                NtSetSystemInformation(155, new nint(default(int)), 0);
                NowType = "SystemCombinePhysicalMemoryInformation";
                _gcHandle = GCHandle.Alloc(combineInfoEx, GCHandleType.Pinned);
                NtSetSystemInformation(130, _gcHandle.AddrOfPinnedObject(), Marshal.SizeOf(combineInfoEx));
                _gcHandle.Free();
            }
            catch (Exception ex)
            {
                throw new Exception(string.Format("内存优化操作 {0} 失败（错误代码：{1}）", NowType));
            }

        }
        public static string GetRandomCave()
        {
            return "为便于维护，社区版中不包含百宝箱功能……";
        }
        public static string GetRandomHint()
        {
            return "为便于维护，社区版中不包含百宝箱功能……";
        }
        public static string GetRandomPresetHint()
        {
            return "为便于维护，社区版中不包含百宝箱功能……";
        }

        private void TextDownloadUrl_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(this.TextDownloadName.Text) || string.IsNullOrEmpty(this.TextDownloadUrl.Text))
                {
                    return;
                }
                this.TextDownloadName.Text = PCL.ModBase.GetFileNameFromPath(WebUtility.UrlDecode(this.TextDownloadUrl.Text));
            }
            catch
            {
            }
        }

        private void MyTextButton_Click(object sender, EventArgs e)
        {
            var text = SystemDialogs.SelectFolder("选择文件夹");
            if (!string.IsNullOrEmpty(text))
            {
                this.TextDownloadFolder.Text = text;
            }
        }

        private void BtnDownloadOpen_Click(object sender, MouseButtonEventArgs e)
        {
            try
            {
                string text = this.TextDownloadFolder.Text;
                Directory.CreateDirectory(text);
                Basics.OpenPath(text);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "打开下载文件夹失败", PCL.ModBase.LogLevel.Debug, "出现错误");
            }
        }

        private void BtnDownloadStart_Click(object sender, MouseButtonEventArgs e)
        {
            PageOtherTest.StartCustomDownload(this.TextDownloadUrl.Text, this.TextDownloadName.Text, this.TextDownloadFolder.Text, this.TextUserAgent.Text);
            this.TextDownloadUrl.Text = "";
            this.TextDownloadUrl.Validate();
            this.TextDownloadUrl.ForceShowAsSuccess();
            this.TextDownloadName.Text = "";
            this.TextDownloadName.Validate();
            this.TextDownloadName.ForceShowAsSuccess();
            StartButtonRefresh();
        }

        private void TextDownloadUrl_ValidateChanged(object sender, EventArgs e)
        {
            StartButtonRefresh();
        }
        private void TextDownloadFolder_ValidateChanged(object sender, EventArgs e)
        {
            StartButtonRefresh();
        }
        private void TextDownloadName_ValidateChanged(object sender, EventArgs e)
        {
            StartButtonRefresh();
        }
        private void BtnClear_Click(object sender, MouseButtonEventArgs e)
        {
            RubbishClear();
        }
        private void BtnMemory_Click(object sender, MouseButtonEventArgs e)
        {
            PCL.ModBase.RunInThread(() => MemoryOptimize(true));
        }

        // 下载正版玩家皮肤
        private void BtnSkinSave_Click(object sender, EventArgs e)
        {
            string ID = this.TextSkinID.Text;
            PCL.ModMain.Hint("正在获取皮肤...");
            PCL.ModBase.RunInNewThread(() =>
                {
                    try
                    {
                        if (ID.Count < 3)
                        {
                            PCL.ModMain.Hint("这不是一个有效的 ID...");
                        }
                        else
                        {
                            string Result = Conversions.ToString(PCL.ModProfile.McLoginMojangUuid(ID, true));
                            Result = PCL.ModMinecraft.McSkinGetAddress(Result, "Mojang");
                            Result = PCL.ModMinecraft.McSkinDownload(Result);
                            PCL.ModBase.RunInUi(() =>
             {
                                string Path = SystemDialogs.SelectSaveFile("保存皮肤", ID + ".png", "皮肤图片文件(*.png)|*.png");
                                PCL.ModBase.CopyFile(Result, Path);
                                PCL.ModMain.Hint($"玩家 {ID} 的皮肤已保存！", PCL.ModMain.HintType.Finish);
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        if (ex.ToString().Contains("429"))
                        {
                            PCL.ModMain.Hint("获取皮肤太过频繁，请 5 分钟之后再试！", PCL.ModMain.HintType.Critical);
                            PCL.ModBase.Log("获取正版皮肤失败（" + ID + "）：获取皮肤太过频繁，请 5 分钟后再试！");
                        }
                        else
                        {
                            PCL.ModBase.Log(ex, "获取正版皮肤失败（" + ID + "）");
                        }
                    }
                });
        }

        // 今日人品
        private void BtnLuck_Click(object sender, MouseButtonEventArgs e)
        {
            Jrrp();
        }

        public static int GenerateDailySeed()
        {
            string datePart = DateTime.Today.ToString("yyyyMMdd");
            string secretCode = PCL.ModSecret.SecretGetRawCode();
            return DJB2Hash(datePart + secretCode);
        }
        private static int DJB2Hash(string str)
        {
            long hash = 5381L;
            long prime = 33L;
            foreach (char c in str)
            {
                long charValue = Strings.AscW(c);
                hash = (hash * prime + charValue) % 0x100000000L;
            }
            return (int)(hash & 0x7FFFFFFFL);
        }
        public static string GetRating(int luckValue)
        {
            if (luckValue == 100)
            {
                return "100！100！" + Constants.vbCrLf + "隐藏主题 欧皇…… 不对，社区版应该没有这玩意……";
            }
            else
            {
                return luckValue >= 95 ? "差一点就到100了呢..." : luckValue >= 90 ? "好评如潮！" : luckValue >= 60 ? "还行啦，还行啦" : luckValue >= 40 ? "勉强还行吧..." : luckValue >= 30 ? "呜..." : luckValue >= 10 ? "不会吧！" : "（是百分制哦）";
            }
        }

        private void BtnCreateShortcut_Click(object sender, MouseButtonEventArgs e)
        {
            const string shortcutName = "PCL 社区版.lnk";
            const string desktopName = "桌面";
            const string startName = "开始菜单";
            var desktop = FileService.GetSpecialPath(Environment.SpecialFolder.Desktop, shortcutName);
            var start = FileService.GetSpecialPath(Environment.SpecialFolder.StartMenu, @"Programs\" + shortcutName);
            int choice = PCL.ModMain.MyMsgBox("这个快捷方式不会自动移除，在删除/移动启动器前请手动移除快捷方式。" + Constants.vbCrLf + Constants.vbCrLf + desktopName + "位置: " + desktop + Constants.vbCrLf + startName + "位置: " + start, "选择快捷方式位置", "取消", desktopName, startName);
            if (choice == 1)
                return;
            var shortcutPath = choice == 2 ? desktop : start;
            string locationName = choice == 2 ? desktopName : startName;
            Files.CreateShortcut(shortcutPath, Basics.ExecutablePath);
            PCL.ModMain.Hint("已在" + locationName + "创建快捷方式", PCL.ModMain.HintType.Finish);
        }

        // 启动计数显示
        private void BtnLaunchCount_Click(object sender, MouseButtonEventArgs e)
        {
            int launchCount = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemLaunchCount"));
            PCL.ModMain.MyMsgBox($"PCL 已经为你启动了 {launchCount} 次游戏了。", "启动次数");
        }

        private async void BtnAchievementPreview_Click(object sender, MouseButtonEventArgs e)
        {
            string url = GetAchievementUrl();
            PCL.ModBase.Log("[Net] 获取网络结果" + url);
            await LoadImageAsync(url);
        }

        private async Task LoadImageAsync(string imageUrl)
        {
            var client = NetworkService.GetClient();
            try
            {
                HttpResponseMessage response = await client.GetAsync(imageUrl);
                if (response.IsSuccessStatusCode)
                {
                    using (var stream = await response.Content.ReadAsStreamAsync())
                    {
                        var bitmapImage = new BitmapImage();
                        bitmapImage.BeginInit();
                        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                        bitmapImage.StreamSource = stream;
                        bitmapImage.EndInit();
                        bitmapImage.Freeze();

                        this.Dispatcher.Invoke(() =>
                            {
                                this.AchievementImage.Source = bitmapImage;
                                this.AchievementImage.Visibility = Visibility.Visible;
                            });
                    }
                }
                else if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    this.Dispatcher.Invoke(() =>
                        {
                            PCL.ModBase.Log("获取成就图片失败（404）");
                            PCL.ModMain.Hint("获取成就图片失败，请检查文字是否包含特殊字符", PCL.ModMain.HintType.Critical);
                        });
                }
                else
                {
                    this.Dispatcher.Invoke(() => PCL.ModBase.Log("获取成就图片失败（" + ((int)response.StatusCode).ToString() + "）"));
                }
            }

            catch (Exception ex)
            {
                this.Dispatcher.Invoke(() => PCL.ModBase.Log(ex, "获取成就图片失败"));
            }
        }

        private async void BtnAchievementSave_Click(object sender, MouseButtonEventArgs e)
        {
            string url = GetAchievementUrl();
            await DownloadImageToLocalAsync(url);
        }

        private async Task DownloadImageToLocalAsync(string imageUrl)
        {
            string savePath = PCL.ModBase.PathTemp + @"Download\" + PCL.ModBase.GetHash(imageUrl) + ".png";
            var client = NetworkService.GetClient();
            try
            {
                // 异步发送 GET 请求
                HttpResponseMessage response = await client.GetAsync(imageUrl);

                // 如果响应状态码是成功的，则继续
                if (response.IsSuccessStatusCode)
                {
                    // 异步读取响应内容为字节流
                    byte[] imageBytes = await response.Content.ReadAsByteArrayAsync();

                    // 将字节写入本地文件
                    File.WriteAllBytes(savePath, imageBytes);

                    string path = SystemDialogs.SelectSaveFile("保存皮肤", this.AchievementTitleTextBox.Text + ".png", "PNG 图片|*.png");
                    if (string.IsNullOrEmpty(path))
                    {
                        PCL.ModBase.Log("用户取消了保存操作");
                        File.Delete(savePath);
                        return;
                    }
                    PCL.ModBase.CopyFile(savePath, path);
                    File.Delete(savePath);
                    PCL.ModMain.Hint("自定义成就图片已保存！", PCL.ModMain.HintType.Finish);
                }
                // 下载成功，返回 True
                else if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    // 捕获 404 错误
                    PCL.ModBase.Log("获取成就图片失败（404）");
                    PCL.ModMain.Hint("获取成就图片失败，请检查文字是否包含特殊字符", PCL.ModMain.HintType.Critical);
                }
                else
                {
                    // 处理其他非成功状态码
                    PCL.ModBase.Log("获取成就图片失败（" + ((int)response.StatusCode).ToString() + "）");
                }
            }

            catch (Exception ex)
            {
                // 捕获所有其他异常（如网络连接问题）
                PCL.ModBase.Log(ex, "获取成就图片失败");
            }
        }

        private string GetAchievementUrl()
        {
            string block = this.AchievementBlockTextBox.Text.Trim();
            string title = this.AchievementTitleTextBox.Text.Replace(" ", "..");
            string str1 = this.AchievementString1TextBox.Text.Replace(" ", "..");
            string str2 = this.AchievementString2TextBox.Text.Replace(" ", "..");
            string url = $"https://minecraft-api.com/api/achivements/{block}/{title}/{str1}";
            if (!string.IsNullOrEmpty(str2))
            {
                url += $"/{str2}";
            }
            return url;
        }

        private void BtnCrash_Click(object sender, MouseButtonEventArgs e)
        {
            if (PCL.ModMain.MyMsgBoxInput("崩溃确认", "你一定是点错了，如果没错请在下方确认", "确认", HintText: "\"sURe\".ToUpper()", IsWarn: true) == "SURE")
            {
                throw new Exception("手动崩溃");
            }
        }
    }
}