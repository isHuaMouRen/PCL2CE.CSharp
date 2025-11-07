using System;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageDownloadLabyMod
    {
        public PageDownloadLabyMod()
        {
            this.Initialized += (_, __) => LoaderInit();
            this.Loaded += (_, __) => Init();
        }

        private void LoaderInit()
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.CardVersions, this.CardTip, PCL.ModDownload.DlLabyModListLoader, (_) => Load_OnFinish());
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
                var Versions = PCL.ModDownload.DlLabyModListLoader.Output.Value;
                if (Versions is null)
                    return;
                var ProductionEntry = new JObject();
                ProductionEntry.Add("channel", "production");
                ProductionEntry.Add("version", Versions["production"]["labyModVersion"].ToString());
                var SnapshotEntry = new JObject();
                SnapshotEntry.Add("channel", "snapshot");
                SnapshotEntry.Add("version", Versions["snapshot"]["labyModVersion"].ToString());
                this.PanVersions.Children.Clear();
                this.PanVersions.Children.Add(ModDownloadLib.LabyModDownloadListItem(ProductionEntry, (_, __) => this.LabyMod_Production_Selected()));
                this.PanVersions.Children.Add(ModDownloadLib.LabyModDownloadListItem(SnapshotEntry, (_, __) => this.LabyMod_Snapshot_Selected()));
                this.CardVersions.Title = "版本列表 (" + Versions.Count + ")";
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "可视化 LabyMod 版本列表出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        private void LabyMod_Production_Selected(PCL.MyListItem sender, EventArgs e)
        {
            ModDownloadLib.McDownloadLabyModProductionLoaderSave();
        }

        private void LabyMod_Snapshot_Selected(PCL.MyListItem sender, EventArgs e)
        {
            ModDownloadLib.McDownloadLabyModSnapshotLoaderSave();
        }

        private void BtnWeb_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite("https://labymod.net");
        }

    }
}