using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Xml.Linq;
using fNbt;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageInstanceServer : PCL.MyPageRight
    {

        public readonly static List<MinecraftServerInfo> ServerList = new List<MinecraftServerInfo>();
        private readonly static List<ServerCard> ServerCardList = new List<ServerCard>();

        private DateTime _lastRefresh = DateTime.MinValue;
        private const int DebounceInterval = 2000;

        public PageInstanceServer()
        {
            this.Loaded += PageLoaded;
            this.IsVisibleChanged += PageInstanceServer_IsVisibleChanged;
        }

        private async void PageLoaded(object e, RoutedEventArgs sender)
        {
            ServerList.Clear();
            ServerCardList.Clear();
            this.PanServers.Children.Clear();

            await LoadServersFromFile();
            RefreshTip();

            foreach (var server in ServerList)
            {
                var serverCard = new ServerCard();
                serverCard.RemoveServer += RemoveServerEvent;
                serverCard.EditServer += (_, __) => this.EditServer();
                serverCard.UpdateServerInfo(server);
                ServerCardList.Add(serverCard);
                this.PanServers.Children.Add(serverCard);
            }

            PingAllServers();
        }

        private void PageInstanceServer_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!this.IsVisible)
            {
                if (_cts is not null)
                {
                    _cts.Cancel();
                    _cts.Dispose(); // 清理旧的 CancellationTokenSource
                    _cts = null;
                }
            }
        }

        private async void RemoveServerEvent(object sender, EventArgs e)
        {
            // Get server index
            int index = this.PanServers.Children.IndexOf((UIElement)sender);
            if (index < 0)
            {
                PCL.ModMain.Hint("无法找到服务器在列表中的索引", PCL.ModMain.HintType.Critical);
                return;
            }

            // Read NBT file
            NbtList nbtData = await NbtFileHandler.ReadTagInNbtFileAsync<NbtList>(System.IO.Path.Combine(PageInstanceLeft.Instance.PathIndie, "servers.dat"), "servers");
            if (nbtData is null)
            {
                PCL.ModMain.Hint("无法读取服务器数据文件", PCL.ModMain.HintType.Critical);
                return;
            }

            // Remove server from NBT data
            nbtData.RemoveAt(index);
            NbtList clonedNbtData = (NbtList)nbtData.Clone();

            // Write back to NBT file
            if (!await NbtFileHandler.WriteTagInNbtFileAsync(clonedNbtData, PageInstanceLeft.Instance.PathIndie + "servers.dat"))
            {
                PCL.ModMain.Hint("无法写入服务器数据文件", PCL.ModMain.HintType.Critical);
                return;
            }

            // Remove server from list and UI
            ServerList.RemoveAt(index);
            ServerCardList.Remove((ServerCard)sender);
            if (ServerList.Count == 0)
            {
                RefreshTip();
            }

            // Remove UI element
            this.PanServers.Children.Remove((UIElement)sender);

            // Success message
            PCL.ModMain.Hint("服务器已移除", PCL.ModMain.HintType.Finish);
        }

        private async void EditServer(object sender, ServerCard.ResultEventArgs e)
        {
            // Read NBT file
            NbtList nbtData = await NbtFileHandler.ReadTagInNbtFileAsync<NbtList>(PageInstanceLeft.Instance.PathIndie + "servers.dat", "servers");
            if (nbtData is null)
            {
                PCL.ModMain.Hint("无法读取服务器数据文件", PCL.ModMain.HintType.Critical);
                return;
            }

            // Get server index
            int index = this.PanServers.Children.IndexOf((UIElement)sender);
            if (index < 0 || index >= nbtData.Count)
            {
                PCL.ModMain.Hint("无法找到服务器在列表中的索引", PCL.ModMain.HintType.Critical);
                return;
            }

            // Verify server data
            NbtCompound server = nbtData[index] as NbtCompound;

            // Update server data
            server["name"] = new NbtString("name", e.Param1);
            server["ip"] = new NbtString("ip", e.Param2);

            // Write updated NBT data
            NbtList clonedNbtData = (NbtList)nbtData.Clone();
            if (!await NbtFileHandler.WriteTagInNbtFileAsync(clonedNbtData, PageInstanceLeft.Instance.PathIndie + "servers.dat"))
            {
                PCL.ModMain.Hint("无法写入服务器数据文件", PCL.ModMain.HintType.Critical);
                return;
            }

            ServerCard serverCard = sender as ServerCard;

            serverCard.Server.Name = e.Param1;
            serverCard.Server.Address = e.Param2;

            await serverCard.RefreshServerStatus(true);

            // Success message
            PCL.ModMain.Hint("服务器信息已更新", PCL.ModMain.HintType.Finish);
        }

        /// <summary>
    /// 刷新服务器列表
    /// </summary>
        public async void RefreshServers()
        {
            PCL.ModBase.Log("刷新服务器列表");
            try
            {
                // 读取服务器信息
                await LoadServersFromFile();

                // 在UI线程中更新界面
                PCL.ModBase.RunInUi(() => UpdateServerUi());

                // 异步ping所有服务器
                PingAllServers();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新服务器列表失败", PCL.ModBase.LogLevel.Feedback);
                PCL.ModBase.RunInUi(() => PCL.ModMain.Hint("刷新服务器列表失败：" + ex.Message, PCL.ModMain.HintType.Critical));
            }
        }

        private void BtnRefresh_Click(object sender, MouseButtonEventArgs e)
        {
            if ((DateTime.Now - _lastRefresh).TotalMilliseconds < DebounceInterval)
            {
                PCL.ModMain.Hint("请勿频繁刷新！", PCL.ModMain.HintType.Info);
                return;
            }
            _lastRefresh = DateTime.Now;
            PCL.ModMain.Hint("正在刷新服务器列表，请稍候...", PCL.ModMain.HintType.Info);
            try
            {
                RefreshServers();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新服务器列表失败", PCL.ModBase.LogLevel.Feedback);
                PCL.ModMain.Hint("刷新服务器列表失败：" + ex.Message, PCL.ModMain.HintType.Critical);
            }
        }

        private async void BtnAddServer_Click(object sender, MouseButtonEventArgs e)
        {
            var result = GetServerInfo(new MinecraftServerInfo() { Name = "Minecraft服务器", Address = "" });
            if (result.Success)
            {
                var newServer = new MinecraftServerInfo()
                {
                    Name = result.Name,
                    Address = result.Address,
                    Status = ServerStatus.Unknown
                };
                ServerList.Add(newServer);

                RefreshTip();

                var serverCard = new ServerCard();
                serverCard.RemoveServer += RemoveServerEvent;
                serverCard.EditServer += (_, __) => this.EditServer();
                serverCard.UpdateServerInfo(newServer);
                ServerCardList.Add(serverCard);
                this.PanServers.Children.Add(serverCard);

                Task.Run(async () => await serverCard.RefreshServerStatus(false));

                string serversDatPath = System.IO.Path.Combine(PageInstanceLeft.Instance.PathIndie, "servers.dat");

                object nbtData;
                if (!File.Exists(serversDatPath))
                {
                    nbtData = new NbtList("servers", NbtTagType.Compound);
                    RefreshTip();
                }
                else
                {
                    nbtData = await NbtFileHandler.ReadTagInNbtFileAsync<NbtList>(serversDatPath, "servers");
                }
                if (nbtData is not null)
                {
                    var server = new NbtCompound();
                    server["name"] = new NbtString("name", result.Name);
                    server["ip"] = new NbtString("ip", result.Address);
                    ((dynamic)nbtData).Add(server);
                    NbtList clonedNbtData = (NbtList)((dynamic)nbtData).Clone();
                    await NbtFileHandler.WriteTagInNbtFileAsync(clonedNbtData, serversDatPath);
                }
            }
        }

        public static (string Name, string Address, bool Success) GetServerInfo(MinecraftServerInfo server)
        {
            string newName = PCL.ModMain.MyMsgBoxInput("编辑服务器信息", "请输入新的服务器名称：", server.Name, new Collection<PCL.ValidateType>() { new PCL.ValidateNullOrWhiteSpace() });

            if (string.IsNullOrEmpty(newName))
            {
                return (string.Empty, string.Empty, false);
            }

            string newAddress = PCL.ModMain.MyMsgBoxInput("编辑服务器信息", "请输入新的服务器地址：", server.Address, new Collection<PCL.ValidateType>() { new PCL.ValidateNullOrWhiteSpace() });
            if (string.IsNullOrEmpty(newAddress))
            {
                return (string.Empty, string.Empty, false);
            }
            return (newName, newAddress, true);
        }

        /// <summary>
    /// 从servers.dat文件读取服务器信息
    /// </summary>
        private async Task LoadServersFromFile()
        {
            ServerList.Clear();

            string serversFile = PageInstanceLeft.Instance.PathIndie + "servers.dat";
            if (!File.Exists(serversFile))
                return;

            try
            {
                // 读取NBT格式的servers.dat文件
                var nbtData = await NbtFileHandler.ReadTagInNbtFileAsync<NbtList>(serversFile, "servers");
                ParseServersFromNBT(nbtData);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "读取servers.dat文件失败", PCL.ModBase.LogLevel.Debug);
            }
        }

        /// <summary>
    /// 解析NBT格式的服务器数据
    /// </summary>
        private void ParseServersFromNBT(NbtList serversList)
        {
            if (serversList is not null)
            {
                PCL.ModBase.Log($"Found {serversList.Count} servers:");

                // 遍历 servers 列表中的每个服务器
                for (int i = 0, loopTo = serversList.Count - 1; i <= loopTo; i++)
                {
                    NbtCompound server = serversList[i] as NbtCompound;
                    if (server is not null)
                    {
                        // 提取服务器信息
                        // Dim hidden As Byte = If(server.Get(Of NbtByte)("hidden")?.Value, 0)
                        string ip = (server.Get<NbtString>("ip")?.Value) ?? "Unknown";
                        string name = (server.Get<NbtString>("name")?.Value) ?? "Unknown";
                        string iconBase64 = server.Get<NbtString>("icon")?.Value;

                        PCL.ModBase.Log($"服务器 {i + 1}:");
                        PCL.ModBase.Log($"  名字: {name}");
                        PCL.ModBase.Log($"  IP: {ip}");
                        // Log($"  Hidden: {If(hidden = 1, "Yes", "No")}")
                        ServerList.Add(new MinecraftServerInfo()
                        {
                            Name = name,
                            Address = ip,
                            Status = ServerStatus.Unknown,
                            Icon = iconBase64
                        });
                    }
                }
            }
            else
            {
                PCL.ModBase.Log("No 'servers' list found in servers.dat.");
            }
        }

        /// <summary>
    /// 更新服务器UI显示
    /// </summary>
        private void UpdateServerUi()
        {
            this.PanServers.Children.Clear();

            RefreshTip();

            foreach (var server in ServerList)
            {
                var serverCard = new ServerCard();
                serverCard.RemoveServer += RemoveServerEvent;
                serverCard.EditServer += (_, __) => this.EditServer();
                serverCard.UpdateServerInfo(server);
                ServerCardList.Add(serverCard);
                this.PanServers.Children.Add(serverCard);
            }
        }

        private void RefreshTip()
        {
            if (ServerList.Count == 0)
            {
                PCL.ModBase.Log("没有找到任何服务器");
                this.PanNoServer.Visibility = Visibility.Visible;
                this.PanContent.Visibility = Visibility.Collapsed;
                this.PanServers.Visibility = Visibility.Collapsed;
                return;
            }
            PCL.ModBase.Log("找到服务器列表");
            this.PanNoServer.Visibility = Visibility.Collapsed;
            this.PanContent.Visibility = Visibility.Visible;
            this.PanServers.Visibility = Visibility.Visible;
        }

        private CancellationTokenSource _cts = null;

        private async void PingAllServers()
        {
            if (_cts is not null)
            {
                _cts.Cancel();
                _cts.Dispose();
            }

            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            var semaphore = new SemaphoreSlim(5); // 限制最多 5 个并发任务

            var tasks = new List<Task>();
            try
            {
                var snapshot = ServerCardList.ToList();
                foreach (var server in snapshot)
                {
                    var currentServer = server;
                    await semaphore.WaitAsync(token);
                    tasks.Add(Task.Run(async () => { try { await currentServer.RefreshServerStatus(false, token); } catch (Exception ex) { PCL.ModBase.Log(ex, $"Ping 服务器失败: {currentServer}", PCL.ModBase.LogLevel.Debug); } finally { semaphore.Release(); } }, token));
                }

                await Task.WhenAll(tasks); // 等待所有任务完成
            }
            catch (OperationCanceledException ex)
            {
                PCL.ModBase.Log("PingAllServers 被取消", PCL.ModBase.LogLevel.Debug);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "PingAllServers 失败", PCL.ModBase.LogLevel.Debug);
            }
        }

        /// <summary>
    /// ping单个服务器
    /// </summary>
        public async static Task<MinecraftServerInfo> PingServer(MinecraftServerInfo server, CancellationToken token)
        {
            try
            {
                var addr = await ServerAddressResolver.GetReachableAddressAsync(server.Address, token);
                using (var query = new McPing(addr.Ip, addr.Port))
                {
                    McPingResult result;
                    PCL.ModBase.Log("Pinging server: " + server.Address + ":" + addr.Port);
                    result = await query.PingAsync(token); // 传递 token
                    PCL.ModBase.Log("Ping result: " + (result is not null ? "Success" : "Failed"));
                    if (result is not null)
                    {
                        server.Status = ServerStatus.Online;
                        server.PlayerCount = result.Players.Online;
                        server.MaxPlayers = result.Players.Max;
                        server.Description = result.Description;
                        server.Version = result.Version.Name;
                        server.Ping = result.Latency;
                        server.Icon = result.Favicon;
                    }
                    else
                    {
                        server.Status = ServerStatus.Offline;
                    }
                }
            }
            catch (OperationCanceledException ex)
            {
                server.Status = ServerStatus.Offline;
                PCL.ModBase.Log("Ping 服务器被取消: " + server.Address, PCL.ModBase.LogLevel.Debug);
            }
            catch (Exception ex)
            {
                server.Status = ServerStatus.Offline;
                PCL.ModBase.Log(ex, $"Ping 服务器失败: {server.Address}:{server.Port}", PCL.ModBase.LogLevel.Debug);
            }
            return server;
        }
    }

    /// <summary>
/// Minecraft服务器信息类
/// </summary>
    public class MinecraftServerInfo
    {
        public string Name { get; set; }
        public string Address { get; set; }
        public int Port { get; set; } = 25565;
        public ServerStatus Status { get; set; } = ServerStatus.Unknown;
        public int PlayerCount { get; set; } = 0;
        public int MaxPlayers { get; set; } = 0;
        public string Description { get; set; } = "";
        public string Version { get; set; } = "";
        public int Ping { get; set; } = 0;
        public string Icon { get; set; } = "";
    }

    /// <summary>
/// 服务器状态枚举
/// </summary>
    public enum ServerStatus
    {
        Unknown,
        Online,
        Offline,
        Pinging
    }
}