using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageDownloadLiteLoader
    {
        public PageDownloadLiteLoader()
        {
            this.Initialized += (_, __) => LoaderInit();
            this.Loaded += (_, __) => Init();
        }

        private void LoaderInit()
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanMain, this.CardTip, PCL.ModDownload.DlLiteLoaderListLoader, (_) => Load_OnFinish());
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
                // 归类
                var Dict = new Dictionary<string, List<PCL.ModDownload.DlLiteLoaderListEntry>>();
                for (int VersionCode = 30; VersionCode >= 0; VersionCode -= 1)
                    Dict.Add("1." + VersionCode, new List<PCL.ModDownload.DlLiteLoaderListEntry>());
                Dict.Add("未知版本", new List<PCL.ModDownload.DlLiteLoaderListEntry>());
                foreach (PCL.ModDownload.DlLiteLoaderListEntry Version in PCL.ModDownload.DlLiteLoaderListLoader.Output.Value)
                {
                    string MainVersion = "1." + Version.Inherit.Split(".")[1];
                    if (Dict.ContainsKey(MainVersion))
                    {
                        Dict[MainVersion].Add(Version);
                    }
                    else
                    {
                        Dict["未知版本"].Add(Version);
                    }
                }
                // 清空当前
                this.PanMain.Children.Clear();
                // 转化为 UI
                foreach (KeyValuePair<string, List<PCL.ModDownload.DlLiteLoaderListEntry>> Pair in Dict)
                {
                    if (!Pair.Value.Any())
                        continue;
                    // 增加卡片
                    var NewCard = new PCL.MyCard() { Title = Pair.Key + " (" + Pair.Value.Count + ")", Margin = new Thickness(0d, 0d, 0d, 15d) };
                    var NewStack = new StackPanel() { Margin = new Thickness(20d, (double)PCL.MyCard.SwapedHeight, 18d, 0d), VerticalAlignment = VerticalAlignment.Top, RenderTransform = new TranslateTransform(0d, 0d), Tag = Pair.Value };
                    NewCard.Children.Add(NewStack);
                    NewCard.SwapControl = NewStack;
                    NewCard.IsSwapped = true;
                    NewCard.InstallMethod = new Action<StackPanel>((Stack) =>
                        {
                            Stack.Tag = PCL.ModBase.Sort((IList<PCL.ModDownload.DlLiteLoaderListEntry>)(List<PCL.ModDownload.DlLiteLoaderListEntry>)Stack.Tag, (a, b) => PCL.ModMinecraft.VersionSortBoolean(a.Inherit, b.Inherit));
                            foreach (var item in (IEnumerable)Stack.Tag)
                                Stack.Children.Add(ModDownloadLib.LiteLoaderDownloadListItem((PCL.ModDownload.DlLiteLoaderListEntry)item, ModDownloadLib.LiteLoaderSave_Click, true));
                        });
                    this.PanMain.Children.Add(NewCard);
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "可视化 LiteLoader 版本列表出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        public void DownloadStart(PCL.MyListItem sender, object e)
        {
            ModDownloadLib.McDownloadLiteLoader((PCL.ModDownload.DlLiteLoaderListEntry)sender.Tag);
        }
        private void BtnWeb_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite("https://www.liteloader.com");
        }

    }
}