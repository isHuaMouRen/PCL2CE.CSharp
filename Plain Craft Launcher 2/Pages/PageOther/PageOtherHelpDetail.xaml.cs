using System;
using System.Windows;
using Microsoft.VisualBasic;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class PageOtherHelpDetail : PCL.IRefreshable
    {
        public PCL.ModMain.HelpEntry Entry;

        public PageOtherHelpDetail()
        {
            this.Loaded += PageOtherHelpDetail_Loaded;
        }

        public void Refresh()
        {
            Init(new PCL.ModMain.HelpEntry(Entry.RawPath));
        }

        private void PageOtherHelpDetail_Loaded(object sender, RoutedEventArgs e)
        {
            this.PanBack.ScrollToTop();
        }

        /// <summary>
    /// 根据特定帮助项初始化页面 UI，返回是否成功加载。
    /// </summary>
        public bool Init(PCL.ModMain.HelpEntry Entry)
        {
            string Content = Entry.XamlContent ?? "";
            if (string.IsNullOrEmpty(Content))
                throw new Exception("帮助 xaml 文件为空");
            try
            {
                // 修改时应同时修改 PageLaunchRight.LoadContent
                Content = PCL.ModMain.HelpArgumentReplace(Content);
                if (Content.Contains("xmlns"))
                    Content = Content.RegexReplace("xmlns[^\"']*(\"|')[^\"']*(\"|')", "").Replace("xmlns", ""); // 禁止声明命名空间
                Content = "<StackPanel xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:sys=\"clr-namespace:System;assembly=System.Runtime\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:local=\"clr-namespace:PCL;assembly=Plain Craft Launcher 2\">" + Content + "</StackPanel>";
                this.Entry = Entry;
                this.PanCustom.Children.Clear();
                this.PanCustom.Children.Add((UIElement)PCL.ModBase.GetObjectFromXML(Content));
                return true;
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log("[System] 自定义信息内容：" + Constants.vbCrLf + Content);
                PCL.ModBase.Log(ex, "加载帮助 XAML 文件失败", PCL.ModBase.LogLevel.Msgbox);
                return false;
            }
        }

    }
}