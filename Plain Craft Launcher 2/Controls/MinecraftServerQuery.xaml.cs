using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PCL
{


    public partial class MinecraftServerQuery : Grid
    {
        private async Task BtnServerQuery_Click(object sender, MouseButtonEventArgs e)
        {
            await this.PanMcServer.UpdateServerInfoAsync(this.LabServerIp.Text);
            this.ServerInfo.Visibility = Visibility.Visible;
        }
    }
}