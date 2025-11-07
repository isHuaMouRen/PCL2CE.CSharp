using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageHomepageMarket : PCL.IRefreshable
    {
        public PageHomepageMarket()
        {
            this.Loaded += Page_Loaded;
            this.Loaded += (_, __) => Refresh();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            this.Load.TextErrorInherit = false;
            this.Load.TextError = "加载失败，点击重试";
            this.UpdateLoadingState("正在加载主页市场", PCL.MyLoading.MyLoadingState.Run);
            this.Load.Click += this.OnLoadingClick;

            InitRefreshButton();
            Refresh();
        }

        private void UpdateLoadingState(string text, PCL.MyLoading.MyLoadingState state)
        {
            PCL.ModBase.RunInUi(() =>
                {
                    this.Load.Text = text;
                    this.Load.State.LoadingState = state;
                });
        }

        private void OnLoadingClick(object sender, MouseButtonEventArgs e)
        {
            if (this.Load.State.LoadingState == PCL.MyLoading.MyLoadingState.Error)
            {
                this.UpdateLoadingState("正在重新加载...", PCL.MyLoading.MyLoadingState.Run);
                Refresh();
            }
        }

        private void InitRefreshButton()
        {
            // 检查按钮是否已存在
            foreach (UIElement child in this.PanCustom.Children)
            {
                if (child is Button && ((Button)child).Name == "BtnManualRefresh")
                {
                    BtnManualRefresh = (Button)child;
                    return;
                }
            }

            // 创建新按钮
            BtnManualRefresh = new Button()
            {
                Name = "BtnManualRefresh",
                Content = "刷新",
                Width = 80d,
                Height = 30d,
                Margin = new Thickness(0d, 10d, 15d, 0d),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Visibility = Visibility.Collapsed
            };
            BtnManualRefresh.Click += BtnManualRefresh_Click;

            // 确保按钮在最上层
            Panel.SetZIndex(BtnManualRefresh, 999);
            this.PanCustom.Children.Add(BtnManualRefresh);
        }

        private Button _BtnManualRefresh;

        private Button BtnManualRefresh
        {
            [MethodImpl(MethodImplOptions.Synchronized)]
            get
            {
                return _BtnManualRefresh;
            }

            [MethodImpl(MethodImplOptions.Synchronized)]
            set
            {
                _BtnManualRefresh = value;
            }
        }

        private void BtnManualRefresh_Click(object sender, RoutedEventArgs e)
        {
            ForceRefresh();
        }

        private void Refresh()
        {
            PCL.ModBase.RunInNewThread(() => { try { lock (RefreshLock) RefreshReal(); } catch (Exception ex) { PCL.ModBase.Log(ex, "加载主页市场失败", PCL.ModBase.ModeDebug ? PCL.ModBase.LogLevel.Msgbox : PCL.ModBase.LogLevel.Hint); this.UpdateLoadingState("加载失败，点击重试", PCL.MyLoading.MyLoadingState.Error); } }, $"刷新主页市场 #{PCL.ModBase.GetUuid()}");
        }


        private void RefreshReal()
        {
            string url = "https://pclhomeplazaoss.lingyunawa.top:26994/d/Homepages/JingHai-Lingyun/Custom.xaml";

            try
            {
                string content = Conversions.ToString(PCL.ModNet.NetGetCodeByRequestRetry(url));
                PCL.ModBase.Setup.Set("CacheSavedPageUrl", url);
                PCL.ModBase.WriteFile(PCL.ModBase.PathTemp + @"Cache\Custom.xaml", content);

                PCL.ModBase.RunInUi(() => LoadContent(content));
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"加载主页市场失败 ({url})", PCL.ModBase.LogLevel.Hint);
                this.UpdateLoadingState("加载失败，点击重试", PCL.MyLoading.MyLoadingState.Error);

                PCL.ModBase.RunInUi(() => this.PanMain.Visibility = Visibility.Visible);
            }
        }

        private void LoadContent(string content)
        {
            lock (LoadContentLock)
            {
                try
                {
                    string wrappedXaml = "<StackPanel " + "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " + "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " + "xmlns:local='clr-namespace:PCL;assembly=Plain Craft Launcher 2' " + "xmlns:sys='clr-namespace:System;assembly=System.Runtime'>" + content + "</StackPanel>";

                    // 解析并加载
                    var uiElement = PCL.ModBase.GetObjectFromXML(wrappedXaml);
                    this.PanCustom.Children.Clear();
                    this.PanCustom.Children.Add((UIElement)uiElement);

                    // 加载成功后停止显示加载状态
                    this.Load.State.LoadingState = PCL.MyLoading.MyLoadingState.Stop;

                    PCL.ModBase.RunInUi(() => this.PanMain.Visibility = Visibility.Visible);
                }

                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "解析XAML失败", PCL.ModBase.LogLevel.Msgbox);
                    this.UpdateLoadingState("解析失败，点击重试", PCL.MyLoading.MyLoadingState.Error);

                    PCL.ModBase.RunInUi(() => this.PanMain.Visibility = Visibility.Visible);
                }
            }
        }

        private object RefreshLock = new object();
        private object LoadContentLock = new object();

        public void ForceRefresh()
        {
            ClearCache();
            PCL.ModMain.Hint("正在手动刷新...");
            Refresh();
        }

        void PCL.IRefreshable.Refresh() => ForceRefresh();

        private void ClearCache()
        {
            PCL.ModBase.Setup.Set("CacheSavedPageUrl", "");
            PCL.ModBase.Setup.Set("CacheSavedPageVersion", "");
        }
    }
}