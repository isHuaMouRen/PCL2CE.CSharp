using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    class MinecraftServer : Grid
    {

        private const string FallbackImageUri = "pack://application:,,,/Plain Craft Launcher 2;component/Images/Icons/DefaultServer.png";

        public string Address
        {
            get
            {
                return Conversions.ToString(GetValue(AddressProperty));
            }
            set
            {
                SetValue(AddressProperty, value);
            }
        }
        private static readonly DependencyProperty AddressProperty = DependencyProperty.Register(nameof(Address), typeof(string), typeof(MinecraftServer), new PropertyMetadata(string.Empty, OnAddressChanged));

        private static void OnAddressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            MinecraftServer server = (MinecraftServer)d;
            d.Dispatcher.BeginInvoke(new Func<Task>(() => server.UpdateServerInfoAsync(e.NewValue?.ToString())));
        }

        public async Task UpdateServerInfoAsync(string address)
        {
            if (address is null)
                return;
            address = address.Replace("：", ":");
            // 预先重置UI状态
            LabServerDesc.Foreground = Brushes.White;
            LabServerDesc.Text = "查询中...";
            LabServerPlayer.Text = "-/-";
            LabServerPlayer.ToolTip = (object)null;
            ImageLoaderHelper.SetFallbackImage(imgServerLogo, FallbackImageUri);

            try
            {
                // 获取可达地址（DNS解析）
                var addr = await ServerAddressResolver.GetReachableAddressAsync(address);

                // Ping服务器
                using (var query = new McPing(addr.Ip, addr.Port))
                {
                    var ret = await query.PingAsync();

                    if (ret is null)
                    {
                        throw new Exception("未返回服务器信息");
                    }

                    // 处理服务器图标
                    await ImageLoaderHelper.SetServerLogoAsync(ret.Favicon, ImgServerLogo);

                    // 更新UI
                    UpdateServerStatus(ret);
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "[MinecraftServer] 信息查询失败");
                LabServerDesc.Text = $"无法连接: {ex.Message}";
                LabServerDesc.Foreground = Brushes.Red;
                ImageLoaderHelper.SetFallbackImage(ImgServerLogo, FallbackImageUri);
            }
        }

        private void UpdateServerStatus(McPingResult ret)
        {
            // 延迟颜色判断
            string latencyColor = ret.Latency < 150 ? "a" : ret.Latency < 400 ? "6" : "c";

            // 更新描述
            LabServerDesc.Text = "Minecraft 服务器";
            MotdRenderer.RenderMotd(ret.Description, false, 2, 14);
            MotdRenderer.RenderCanvas();

            // 更新玩家信息
            string playerText = $"{ret.Players.Online}/{ret.Players.Max}{Constants.vbCrLf}§{latencyColor}{ret.Latency}ms";
            PCL.ModStyle.MinecraftFormatter.SetColorfulTextLab(playerText, LabServerPlayer, false);

            // 玩家列表提示
            if (ret.Players.Samples?.Any())
            {
                LabServerPlayer.ToolTip = string.Join(Constants.vbCrLf, ret.Players.Samples.Select(x => x.Name));
                ToolTipService.SetPlacement(LabServerPlayer, System.Windows.Controls.Primitives.PlacementMode.Mouse);
            }
        }
    }
}