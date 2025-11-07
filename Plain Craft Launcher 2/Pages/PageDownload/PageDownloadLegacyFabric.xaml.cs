using System;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageDownloadLegacyFabric
    {
        public PageDownloadLegacyFabric()
        {
            this.Initialized += (_, __) => LoaderInit();
            this.Loaded += (_, __) => Init();
        }

        private void LoaderInit()
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.CardVersions, this.CardTip, PCL.ModDownload.DlLegacyFabricListLoader, (_) => Load_OnFinish());
        }
        private void Init()
        {
            this.PanBack.ScrollToHome();
        }

        private void Load_OnFinish()
        {
            // 结果数据化
            try
            {
                JArray Versions = (JArray)PCL.ModDownload.DlLegacyFabricListLoader.Output.Value["installer"];
                this.PanVersions.Children.Clear();
                foreach (var Version in Versions)
                    this.PanVersions.Children.Add(ModDownloadLib.LegacyFabricDownloadListItem((JObject)Version, (_, __) => this.LegacyFabric_Selected()));
                this.CardVersions.Title = "版本列表 (" + Versions.Count + ")";
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "可视化 LegacyFabric 版本列表出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        private void LegacyFabric_Selected(PCL.MyListItem sender, EventArgs e)
        {
            ModDownloadLib.McDownloadLegacyFabricLoaderSave((JObject)sender.Tag);
        }

        private void BtnWeb_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite("https://legacyfabric.net/");
        }

    }
}