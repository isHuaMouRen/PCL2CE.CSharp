using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageDownloadForge
    {
        public PageDownloadForge()
        {
            this.Initialized += (_, __) => LoaderInit();
            this.Loaded += (_, __) => Init();
        }

        private void LoaderInit()
        {
            this.PageLoaderInit(this.Load, this.PanLoad, this.PanMain, this.CardTip, PCL.ModDownload.DlForgeListLoader, (_) => Load_OnFinish());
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
                // 清空当前
                this.PanMain.Children.Clear();
                // 转化为 UI
                foreach (string Version in PCL.ModDownload.DlForgeListLoader.Output.Value.Sort(PCL.ModMinecraft.VersionSortBoolean))
                {
                    // 增加卡片
                    var NewCard = new PCL.MyCard() { Title = Version.Replace("_p", " P"), Margin = new Thickness(0d, 0d, 0d, 15d) };
                    var NewStack = new StackPanel() { Margin = new Thickness(20d, (double)PCL.MyCard.SwapedHeight, 18d, 0d), VerticalAlignment = VerticalAlignment.Top, RenderTransform = new TranslateTransform(0d, 0d), Tag = Version };
                    NewCard.Children.Add(NewStack);
                    NewCard.SwapControl = NewStack;
                    NewCard.InstallMethod = new Action<StackPanel>((Stack) =>
                        {
                            var LoadingPickaxe = new PCL.MyLoading() { Text = "正在获取版本列表", Margin = new Thickness(5d) };
                            var Loader = new PCL.ModLoader.LoaderTask<string, List<PCL.ModDownload.DlForgeVersionEntry>>("DlForgeVersion Main", PCL.ModDownload.DlForgeVersionMain);
                            LoadingPickaxe.State = Loader;
                            Loader.Start(Stack.Tag);
                            LoadingPickaxe.StateChanged += (_, __, ___) => global::PCL.ModMain.FrmDownloadForge.Forge_StateChanged();
                            LoadingPickaxe.Click += (_, __) => global::PCL.ModMain.FrmDownloadForge.Forge_Click();
                            Stack.Children.Add(LoadingPickaxe);
                        });
                    NewCard.IsSwapped = true;
                    this.PanMain.Children.Add(NewCard);
                }
            }
            // '非官方源警示
            // If Setup.Get("ToolDownloadOutOfDate") AndAlso Not DlForgeListLoader.Output.IsOfficial Then
            // Dim CardWarn As New MyCard With {.Title = "过期提示", .Margin = New Thickness(0, 0, 0, 15)}
            // CardWarn.Children.Add(New TextBlock With {
            // .Margin = New Thickness(25, MyCard.SwapedHeight, 15, 15), .VerticalAlignment = VerticalAlignment.Top, .HorizontalAlignment = HorizontalAlignment.Left, .TextTrimming = TextTrimming.None, .TextWrapping = TextWrapping.Wrap,
            // .Text = "获取官方源失败，正在使用 " & DlForgeListLoader.Output.SourceName & " 镜像源，版本列表可能并非最新。" & vbCrLf & "官方源错误原因：" & If(DlForgeListLoader.Output.OfficialError, New Exception("连接服务器超时")).Message})
            // PanMain.Children.Insert(0, CardWarn)
            // End If
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "可视化 Forge 版本列表出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // Forge 版本列表加载
        public void Forge_Click(PCL.MyLoading sender, MouseButtonEventArgs e)
        {
            if (sender.State.LoadingState == PCL.MyLoading.MyLoadingState.Error)
            {
                ((PCL.ModLoader.LoaderTask<string, List<PCL.ModDownload.DlForgeVersionEntry>>)sender.State).Start(IsForceRestart: true);
            }
        }
        public void Forge_StateChanged(PCL.MyLoading sender, PCL.MyLoading.MyLoadingState newState, PCL.MyLoading.MyLoadingState oldState)
        {
            if (newState != PCL.MyLoading.MyLoadingState.Stop)
                return;

            PCL.MyCard Card = (PCL.MyCard)((FrameworkElement)sender.Parent).Parent;
            PCL.ModLoader.LoaderTask<string, List<PCL.ModDownload.DlForgeVersionEntry>> Loader = (PCL.ModLoader.LoaderTask<string, List<PCL.ModDownload.DlForgeVersionEntry>>)sender.State;
            // 载入列表
            ((dynamic)Card.SwapControl).Children.Clear();
            ((dynamic)Card.SwapControl).Tag = Loader.Output;
            Card.InstallMethod = new Action<StackPanel>((Stack) =>
                {
                    Stack.Tag = PCL.ModBase.Sort((IList<PCL.ModDownload.DlForgeVersionEntry>)(List<PCL.ModDownload.DlForgeVersionEntry>)Stack.Tag, (a, b) => a.Version > b.Version);
                    ModDownloadLib.ForgeDownloadListItemPreload(Stack, (List<PCL.ModDownload.DlForgeVersionEntry>)Stack.Tag, ModDownloadLib.ForgeSave_Click, true);
                    foreach (var item in (IEnumerable)Stack.Tag)
                        Stack.Children.Add(ModDownloadLib.ForgeDownloadListItem((PCL.ModDownload.DlForgeVersionEntry)item, ModDownloadLib.ForgeSave_Click, true));
                });
            Card.StackInstall();
        }

        // 介绍栏
        private void BtnWeb_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite("https://files.minecraftforge.net");
        }

    }
}