using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.VisualBasic;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageSelectLeft : PCL.IRefreshable
    {
        public PageSelectLeft()
        {
            this.Initialized += PageSelectLeft_Initialized;
            this.Loaded += PageSelectLeft_Loaded;
        }

        private void PageSelectLeft_Initialized(object sender, EventArgs e)
        {
            global::PCL.ModMinecraft.McFolderListLoader.PreviewFinish += () => { if (global::PCL.ModMain.FrmSelectLeft is not null) global::PCL.ModBase.RunInUiWait(this.McFolderListUI); };
        }
        private bool IsFirstLoad = true;
        private void PageSelectLeft_Loaded(object sender, RoutedEventArgs e)
        {
            if (IsFirstLoad)
                McFolderListUI(); // 若已经执行完成，触发首次加载
            IsFirstLoad = false;
        }
        private void McFolderListUI()
        {
            try
            {

                // 确认数据有变化
                if (McFolderListLast is not null && McFolderListLast.Equals(PCL.ModMinecraft.McFolderList))
                {
                    bool IsEqual = true;
                    for (int i = 0, loopTo = McFolderListLast.Count - 1; i <= loopTo; i++)
                    {
                        if (!McFolderListLast[i].Equals(PCL.ModMinecraft.McFolderList[i]))
                        {
                            IsEqual = false;
                            break;
                        }
                    }
                    if (IsEqual)
                        return;
                }
                McFolderListLast = new List<PCL.ModMinecraft.McFolder>((IEnumerable<PCL.ModMinecraft.McFolder>)PCL.ModMinecraft.McFolderList);

                // 创建 UI
                PCL.ModMain.FrmSelectLeft.PanList.Children.Clear();

                // 文件夹列表
                PCL.ModMain.FrmSelectLeft.PanList.Children.Add(new TextBlock() { Text = "文件夹列表", Margin = new Thickness(13d, 18d, 5d, 4d), Opacity = 0.6d, FontSize = 12d });
                for (int i = 0, loopTo1 = PCL.ModMinecraft.McFolderList.Count - 1; i <= loopTo1; i++)
                {
                    var Folder = PCL.ModMinecraft.McFolderList[i];
                    // 添加控件
                    ContextMenu ContMenu = null;
                    switch (Folder.Type)
                    {
                        case PCL.ModMinecraft.McFolderType.Original:
                            {






                                ContMenu = (ContextMenu)PCL.ModBase.GetObjectFromXML(new XElement("ContextMenu", new XAttribute("xmlns", "http://schemas.microsoft.com/winfx/2006/xaml/presentation"), new XAttribute(XNamespace.Xmlns + "x", "http://schemas.microsoft.com/winfx/2006/xaml"), new XAttribute(XNamespace.Xmlns + "local", "clr-namespace:PCL;assembly=Plain Craft Launcher 2"), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Rename"), new XAttribute("Header", "重命名"), new XAttribute("Padding", "0,2,0,0"), new XAttribute("Icon", "F1 M 53.2929,21.2929L 54.7071,22.7071C 56.4645,24.4645 56.4645,27.3137 54.7071,29.0711L 52.2323,31.5459L 44.4541,23.7677L 46.9289,21.2929C 48.6863,19.5355 51.5355,19.5355 53.2929,21.2929 Z M 31.7262,52.052L 23.948,44.2738L 43.0399,25.182L 50.818,32.9601L 31.7262,52.052 Z M 23.2409,47.1023L 28.8977,52.7591L 21.0463,54.9537L 23.2409,47.1023 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "MoveUp"), new XAttribute("Header", "上移"), new XAttribute("Icon", "M104.704 685.248a64 64 0 0 0 90.496 0L512 368.448l316.8 316.8a64 64 0 0 0 90.496-90.496L557.248 232.704a64 64 0 0 0-90.496 0L104.704 594.752a64 64 0 0 0 0 90.496z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "MoveDown"), new XAttribute("Header", "下移"), new XAttribute("Icon", "M104.704 338.752a64 64 0 0 1 90.496 0L512 655.552l316.8-316.8a64 64 0 0 1 90.496 90.496l-362.048 362.048a64 64 0 0 1-90.496 0L104.704 429.248a64 64 0 0 1 0-90.496z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Open"), new XAttribute("Header", "打开"), new XAttribute("Icon", "F1 M 19,50L 28,34L 63,34L 54,50L 19,50 Z M 19,28.0001L 35,28C 36,25 37.4999,24.0001 37.4999,24.0001L 48.75,24C 49.3023,24 50,24.6977 50,25.25L 50,28L 54,28.0001L 54,32L 27,32L 19,46.4L 19,28.0001 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Refresh"), new XAttribute("Header", "刷新"), new XAttribute("Icon", "F1 M 38,20.5833C 42.9908,20.5833 47.4912,22.6825 50.6667,26.046L 50.6667,17.4167L 55.4166,22.1667L 55.4167,34.8333L 42.75,34.8333L 38,30.0833L 46.8512,30.0833C 44.6768,27.6539 41.517,26.125 38,26.125C 31.9785,26.125 27.0037,30.6068 26.2296,36.4167L 20.6543,36.4167C 21.4543,27.5397 28.9148,20.5833 38,20.5833 Z M 38,49.875C 44.0215,49.875 48.9963,45.3932 49.7703,39.5833L 55.3457,39.5833C 54.5457,48.4603 47.0852,55.4167 38,55.4167C 33.0092,55.4167 28.5088,53.3175 25.3333,49.954L 25.3333,58.5833L 20.5833,53.8333L 20.5833,41.1667L 33.25,41.1667L 38,45.9167L 29.1487,45.9167C 31.3231,48.3461 34.483,49.875 38,49.875 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Delete"), new XAttribute("Header", "删除"), new XAttribute("Padding", "0,0,0,2"), new XAttribute("Icon", "F1 M 26.9166,22.1667L 37.9999,33.25L 49.0832,22.1668L 53.8332,26.9168L 42.7499,38L 53.8332,49.0834L 49.0833,53.8334L 37.9999,42.75L 26.9166,53.8334L 22.1666,49.0833L 33.25,38L 22.1667,26.9167L 26.9166,22.1667 Z "))
                            )
                    );
                                break;
                            }
                        case PCL.ModMinecraft.McFolderType.RenamedOriginal:
                            {







                                ContMenu = (ContextMenu)PCL.ModBase.GetObjectFromXML(new XElement("ContextMenu", new XAttribute("xmlns", "http://schemas.microsoft.com/winfx/2006/xaml/presentation"), new XAttribute(XNamespace.Xmlns + "x", "http://schemas.microsoft.com/winfx/2006/xaml"), new XAttribute(XNamespace.Xmlns + "local", "clr-namespace:PCL;assembly=Plain Craft Launcher 2"), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Restore"), new XAttribute("Header", "复原名称"), new XAttribute("Padding", "0,2,0,0"), new XAttribute("Icon", "F1 M 53.2929,21.2929L 54.7071,22.7071C 56.4645,24.4645 56.4645,27.3137 54.7071,29.0711L 52.2323,31.5459L 44.4541,23.7677L 46.9289,21.2929C 48.6863,19.5355 51.5355,19.5355 53.2929,21.2929 Z M 31.7262,52.052L 23.948,44.2738L 43.0399,25.182L 50.818,32.9601L 31.7262,52.052 Z M 23.2409,47.1023L 28.8977,52.7591L 21.0463,54.9537L 23.2409,47.1023 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Rename"), new XAttribute("Header", "重命名"), new XAttribute("Icon", "F1 M 53.2929,21.2929L 54.7071,22.7071C 56.4645,24.4645 56.4645,27.3137 54.7071,29.0711L 52.2323,31.5459L 44.4541,23.7677L 46.9289,21.2929C 48.6863,19.5355 51.5355,19.5355 53.2929,21.2929 Z M 31.7262,52.052L 23.948,44.2738L 43.0399,25.182L 50.818,32.9601L 31.7262,52.052 Z M 23.2409,47.1023L 28.8977,52.7591L 21.0463,54.9537L 23.2409,47.1023 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "MoveUp"), new XAttribute("Header", "上移"), new XAttribute("Icon", "M104.704 685.248a64 64 0 0 0 90.496 0L512 368.448l316.8 316.8a64 64 0 0 0 90.496-90.496L557.248 232.704a64 64 0 0 0-90.496 0L104.704 594.752a64 64 0 0 0 0 90.496z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "MoveDown"), new XAttribute("Header", "下移"), new XAttribute("Icon", "M104.704 338.752a64 64 0 0 1 90.496 0L512 655.552l316.8-316.8a64 64 0 0 1 90.496 90.496l-362.048 362.048a64 64 0 0 1-90.496 0L104.704 429.248a64 64 0 0 1 0-90.496z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Open"), new XAttribute("Header", "打开"), new XAttribute("Icon", "F1 M 19,50L 28,34L 63,34L 54,50L 19,50 Z M 19,28.0001L 35,28C 36,25 37.4999,24.0001 37.4999,24.0001L 48.75,24C 49.3023,24 50,24.6977 50,25.25L 50,28L 54,28.0001L 54,32L 27,32L 19,46.4L 19,28.0001 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Refresh"), new XAttribute("Header", "刷新"), new XAttribute("Icon", "F1 M 38,20.5833C 42.9908,20.5833 47.4912,22.6825 50.6667,26.046L 50.6667,17.4167L 55.4166,22.1667L 55.4167,34.8333L 42.75,34.8333L 38,30.0833L 46.8512,30.0833C 44.6768,27.6539 41.517,26.125 38,26.125C 31.9785,26.125 27.0037,30.6068 26.2296,36.4167L 20.6543,36.4167C 21.4543,27.5397 28.9148,20.5833 38,20.5833 Z M 38,49.875C 44.0215,49.875 48.9963,45.3932 49.7703,39.5833L 55.3457,39.5833C 54.5457,48.4603 47.0852,55.4167 38,55.4167C 33.0092,55.4167 28.5088,53.3175 25.3333,49.954L 25.3333,58.5833L 20.5833,53.8333L 20.5833,41.1667L 33.25,41.1667L 38,45.9167L 29.1487,45.9167C 31.3231,48.3461 34.483,49.875 38,49.875 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Delete"), new XAttribute("Header", "删除"), new XAttribute("Padding", "0,0,0,2"), new XAttribute("Icon", "F1 M 26.9166,22.1667L 37.9999,33.25L 49.0832,22.1668L 53.8332,26.9168L 42.7499,38L 53.8332,49.0834L 49.0833,53.8334L 37.9999,42.75L 26.9166,53.8334L 22.1666,49.0833L 33.25,38L 22.1667,26.9167L 26.9166,22.1667 Z "))
                            )
                    );
                                break;
                            }
                        case PCL.ModMinecraft.McFolderType.Custom:
                            {







                                ContMenu = (ContextMenu)PCL.ModBase.GetObjectFromXML(new XElement("ContextMenu", new XAttribute("xmlns", "http://schemas.microsoft.com/winfx/2006/xaml/presentation"), new XAttribute(XNamespace.Xmlns + "x", "http://schemas.microsoft.com/winfx/2006/xaml"), new XAttribute(XNamespace.Xmlns + "local", "clr-namespace:PCL;assembly=Plain Craft Launcher 2"), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Rename"), new XAttribute("Header", "重命名"), new XAttribute("Padding", "0,2,0,0"), new XAttribute("Icon", "F1 M 53.2929,21.2929L 54.7071,22.7071C 56.4645,24.4645 56.4645,27.3137 54.7071,29.0711L 52.2323,31.5459L 44.4541,23.7677L 46.9289,21.2929C 48.6863,19.5355 51.5355,19.5355 53.2929,21.2929 Z M 31.7262,52.052L 23.948,44.2738L 43.0399,25.182L 50.818,32.9601L 31.7262,52.052 Z M 23.2409,47.1023L 28.8977,52.7591L 21.0463,54.9537L 23.2409,47.1023 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "MoveUp"), new XAttribute("Header", "上移"), new XAttribute("Icon", "M104.704 685.248a64 64 0 0 0 90.496 0L512 368.448l316.8 316.8a64 64 0 0 0 90.496-90.496L557.248 232.704a64 64 0 0 0-90.496 0L104.704 594.752a64 64 0 0 0 0 90.496z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "MoveDown"), new XAttribute("Header", "下移"), new XAttribute("Icon", "M104.704 338.752a64 64 0 0 1 90.496 0L512 655.552l316.8-316.8a64 64 0 0 1 90.496 90.496l-362.048 362.048a64 64 0 0 1-90.496 0L104.704 429.248a64 64 0 0 1 0-90.496z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Open"), new XAttribute("Header", "打开"), new XAttribute("Icon", "F1 M 19,50L 28,34L 63,34L 54,50L 19,50 Z M 19,28.0001L 35,28C 36,25 37.4999,24.0001 37.4999,24.0001L 48.75,24C 49.3023,24 50,24.6977 50,25.25L 50,28L 54,28.0001L 54,32L 27,32L 19,46.4L 19,28.0001 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Refresh"), new XAttribute("Header", "刷新"), new XAttribute("Icon", "F1 M 38,20.5833C 42.9908,20.5833 47.4912,22.6825 50.6667,26.046L 50.6667,17.4167L 55.4166,22.1667L 55.4167,34.8333L 42.75,34.8333L 38,30.0833L 46.8512,30.0833C 44.6768,27.6539 41.517,26.125 38,26.125C 31.9785,26.125 27.0037,30.6068 26.2296,36.4167L 20.6543,36.4167C 21.4543,27.5397 28.9148,20.5833 38,20.5833 Z M 38,49.875C 44.0215,49.875 48.9963,45.3932 49.7703,39.5833L 55.3457,39.5833C 54.5457,48.4603 47.0852,55.4167 38,55.4167C 33.0092,55.4167 28.5088,53.3175 25.3333,49.954L 25.3333,58.5833L 20.5833,53.8333L 20.5833,41.1667L 33.25,41.1667L 38,45.9167L 29.1487,45.9167C 31.3231,48.3461 34.483,49.875 38,49.875 Z")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Remove"), new XAttribute("Header", "移出列表"), new XAttribute("Icon", "F1 M 23.3428,25.205L 23.3805,25.4461C 23.9229,27.177 30.261,29.0992 38,29.0992C 45.7386,29.0992 52.0765,27.1771 52.6194,25.4463L 52.6571,25.205C 52.6571,23.3616 46.0949,21.3109 38,21.3109C 29.9051,21.3109 23.3428,23.3616 23.3428,25.205 Z M 23.3428,53.0204L 19.1571,26.2111C 19.0534,25.8817 19,25.5459 19,25.205C 19,20.9036 27.5066,17.4167 38,17.4167C 48.4934,17.4167 57,20.9036 57,25.205C 57,25.5459 56.9466,25.8818 56.8429,26.2112L 52.6571,53.0204L 52.5974,53.0204C 51.9241,56.1393 45.6457,58.5833 38,58.5833C 30.3543,58.5833 24.076,56.1393 23.4026,53.0204L 23.3428,53.0204 Z M 51.8228,30.5485C 48.3585,32.0537 43.4469,32.9933 38,32.9933C 32.5531,32.9933 27.6415,32.0537 24.1771,30.5484L 27.5988,52.464L 27.6857,52.464C 27.6857,53.3857 32.3036,54.6892 38,54.6892C 43.6964,54.6892 48.3143,53.3857 48.3143,52.464L 48.4011,52.464L 51.8228,30.5485 Z ")), new XElement(XmlImports.local + "MyMenuItem", new XAttribute(XmlImports.x + "Name", "Delete"), new XAttribute("Header", "删除"), new XAttribute("Padding", "0,0,0,2"), new XAttribute("Icon", "F1 M 26.9166,22.1667L 37.9999,33.25L 49.0832,22.1668L 53.8332,26.9168L 42.7499,38L 53.8332,49.0834L 49.0833,53.8334L 37.9999,42.75L 26.9166,53.8334L 22.1666,49.0833L 33.25,38L 22.1667,26.9167L 26.9166,22.1667 Z "))
                            )
                    );
                                break;
                            }
                    }

                    // 根据位置控制上移和下移按钮的显示
                    PCL.MyMenuItem moveUpItem = (PCL.MyMenuItem)ContMenu.FindName("MoveUp");
                    PCL.MyMenuItem moveDownItem = (PCL.MyMenuItem)ContMenu.FindName("MoveDown");

                    // 如果是第一个项目，隐藏上移按钮
                    if (i == 0)
                    {
                        moveUpItem.Visibility = Visibility.Collapsed;
                    }

                    // 如果是最后一个项目，隐藏下移按钮
                    if (i == PCL.ModMinecraft.McFolderList.Count - 1)
                    {
                        moveDownItem.Visibility = Visibility.Collapsed;
                    }

                    if ((Folder.Type == PCL.ModMinecraft.McFolderType.Original || Folder.Type == PCL.ModMinecraft.McFolderType.RenamedOriginal) && (Folder.Path ?? "") == (PCL.ModBase.ExePath + @".minecraft\" ?? "") && PCL.ModMinecraft.McFolderList.Count == 1)
                        ((PCL.MyMenuItem)ContMenu.FindName("Delete")).Header = "清空";
                    // 注册事件
                    if (Folder.Type == PCL.ModMinecraft.McFolderType.Custom)
                        ((PCL.MyMenuItem)ContMenu.FindName("Remove")).AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.Remove_Click));
                    if (Folder.Type == PCL.ModMinecraft.McFolderType.RenamedOriginal)
                        ((PCL.MyMenuItem)ContMenu.FindName("Restore")).AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.Restore_Click));
                    moveUpItem.AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.MoveUp_Click));
                    moveDownItem.AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.MoveDown_Click));
                    ((PCL.MyMenuItem)ContMenu.FindName("Open")).AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.Open_Click));
                    ((PCL.MyMenuItem)ContMenu.FindName("Delete")).AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.Delete_Click));
                    ((PCL.MyMenuItem)ContMenu.FindName("Rename")).AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.Rename_Click));
                    ((PCL.MyMenuItem)ContMenu.FindName("Refresh")).AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(PCL.ModMain.FrmSelectLeft.Refresh_Click));

                    // 构建框架与图表按钮
                    var NewItem = new PCL.MyListItem() { IsScaleAnimationEnabled = false, Type = PCL.MyListItem.CheckType.RadioBox, MinPaddingRight = 30, Title = Folder.Name, Info = Folder.Path, Height = 40d, ContextMenu = ContMenu, Tag = Folder };
                    NewItem.Changed += (_, __) => global::PCL.ModMain.FrmSelectLeft.Folder_Change();

                    // 启用拖拽功能
                    NewItem.AllowDrop = true;
                    NewItem.MouseMove += PCL.ModMain.FrmSelectLeft.Item_MouseMove;
                    NewItem.DragEnter += PCL.ModMain.FrmSelectLeft.Item_DragEnter;
                    NewItem.DragOver += PCL.ModMain.FrmSelectLeft.Item_DragOver;
                    NewItem.DragLeave += PCL.ModMain.FrmSelectLeft.Item_DragLeave;
                    NewItem.Drop += PCL.ModMain.FrmSelectLeft.Item_Drop;

                    var NewIconButton = new PCL.MyIconButton() { Logo = PCL.ModBase.Logo.IconButtonSetup, LogoScale = 1.1d };
                    NewIconButton.Click += (sender, e) =>
                        {
                            ContMenu.PlacementTarget = NewItem;
                            ContMenu.IsOpen = true;
                        };
                    NewItem.Buttons = new[] { NewIconButton };
                    PCL.ModMain.FrmSelectLeft.PanList.Children.Add(NewItem);
                    PCL.ModBase.Log("[Minecraft] 有效的 Minecraft 文件夹：" + Folder.Name + " > " + Folder.Path);
                }

                // 标题文本
                PCL.ModMain.FrmSelectLeft.PanList.Children.Add(new TextBlock() { Text = "添加或导入", Margin = new Thickness(13d, 18d, 5d, 4d), Opacity = 0.6d, FontSize = 12d });

                // 确认创建按钮状态
                if (!Directory.Exists(PCL.ModBase.ExePath + @".minecraft\"))
                {
                    var ItemCreate = new PCL.MyListItem()
                    {
                        IsScaleAnimationEnabled = false,
                        Type = PCL.MyListItem.CheckType.Clickable,
                        Title = "新建 .minecraft 文件夹",
                        Height = 34d,
                        ToolTip = "在 PCL 当前所在文件夹下创建新的 .minecraft 文件夹",
                        LogoScale = 0.9d,
                        Logo = PCL.ModBase.Logo.IconButtonCreate
                    };
                    ToolTipService.SetPlacement(ItemCreate, System.Windows.Controls.Primitives.PlacementMode.Right);
                    ToolTipService.SetHorizontalOffset(ItemCreate, (double)-50);
                    ToolTipService.SetVerticalOffset(ItemCreate, 2.5d);
                    PCL.ModMain.FrmSelectLeft.PanList.Children.Add(ItemCreate);
                    ItemCreate.Click += (_, __) => global::PCL.ModMain.FrmSelectLeft.Create_Click();
                }

                // 添加按钮
                var ItemAdd = new PCL.MyListItem()
                {
                    IsScaleAnimationEnabled = false,
                    Type = PCL.MyListItem.CheckType.Clickable,
                    Title = "添加已有文件夹",
                    Height = 34d,
                    ToolTip = "将一个已有的 Minecraft 文件夹添加到列表",
                    Logo = PCL.ModBase.Logo.IconButtonAdd
                };
                ToolTipService.SetPlacement(ItemAdd, System.Windows.Controls.Primitives.PlacementMode.Right);
                ToolTipService.SetHorizontalOffset(ItemAdd, (double)-50);
                ToolTipService.SetVerticalOffset(ItemAdd, 2.5d);
                PCL.ModMain.FrmSelectLeft.PanList.Children.Add(ItemAdd);
                ItemAdd.Click += (_, __) => global::PCL.ModMain.FrmSelectLeft.Add_Click();

                // 安装按钮
                var ItemInstall = new PCL.MyListItem()
                {
                    IsScaleAnimationEnabled = false,
                    Type = PCL.MyListItem.CheckType.Clickable,
                    Title = "导入整合包",
                    Height = 34d,
                    ToolTip = "在当前选择的 Minecraft 文件夹下安装整合包",
                    Logo = "M512 40.96C249.344 40.96 35.84 252.416 35.84 512s213.504 471.04 476.16 471.04c103.424 0 202.752-33.28 286.72-96.256l1.536-1.536c5.12-5.632 7.68-12.8 7.68-19.968 0-16.896-13.824-30.208-30.72-30.208-7.68 0-15.36 2.56-20.992 7.68h-0.512c-71.68 52.224-155.648 79.36-243.712 79.36-227.328 0-412.16-182.784-412.16-407.552 0-224.768 184.832-407.552 412.16-407.552s412.16 182.784 412.16 407.552c0 68.608-15.872 132.608-46.592 190.464-0.512 1.024-1.024 2.048-1.024 3.072-0.512 2.048-1.536 4.608-1.536 8.192 0 16.896 13.824 30.208 30.72 30.208 12.288 0 23.04-7.168 28.16-18.432 35.84-68.608 53.76-141.312 53.76-216.064 0.512-259.584-212.992-471.04-475.648-471.04z M812.032 483.328c-31.744-20.992-71.68 1.536-78.848 6.144-1.024 0.512-104.448 61.44-128 74.752-8.192 4.608-22.528-0.512-27.136-4.096-31.232-36.352-54.272-70.656-68.608-102.4-13.312-29.184 0.512-41.472 3.072-43.52 7.168-4.608 114.688-68.608 143.36-83.456 24.064-12.288 40.96-25.088 46.08-45.056 3.072-13.312 0-27.136-9.216-39.936-22.016-31.744-172.544-84.992-311.296-3.584-157.184 91.648-152.064 242.688-150.528 292.352v9.216c0 18.944-12.8 37.376-14.848 40.448l-20.992 21.504c-6.144 6.144-9.216 13.824-9.216 22.528 0 8.704 3.584 16.384 9.728 22.528 12.8 12.288 32.768 11.776 45.056-0.512l22.528-23.552 0.512-0.512c3.072-3.584 30.208-38.4 30.208-81.92l-0.512-11.264c-1.536-44.544-5.632-162.816 119.296-235.52 88.064-51.2 173.056-32.256 208.896-19.968-36.864 19.456-143.36 83.456-144.896 84.48-22.016 14.336-55.808 58.88-26.112 122.88 17.408 37.376 43.52 76.8 80.896 120.32 14.336 17.408 62.976 37.376 103.424 15.36 24.576-13.312 125.44-73.216 130.048-75.776 2.048-1.024 4.608-2.56 7.68-3.584 0 2.56-0.512 6.144-1.024 10.752-5.632 35.84-35.328 155.136-191.488 181.76-49.664 8.704-89.6 3.584-121.856-0.512h-0.512c-37.888-4.608-73.216-9.216-101.888 14.336-31.232 26.112-40.96 34.304-35.84 54.272 3.584 14.336 16.384 24.064 30.72 24.064 2.56 0 5.12-0.512 7.68-1.024 6.656-1.536 12.8-5.632 16.896-10.752 2.048-2.048 7.68-6.656 20.992-18.432 6.656-5.632 25.088-3.584 52.736 0 34.816 4.608 81.92 10.24 141.312 0.512 157.184-26.624 228.864-138.752 243.2-234.496 7.68-38.912 0-64.512-21.504-78.336z"
                };
                ToolTipService.SetPlacement(ItemInstall, System.Windows.Controls.Primitives.PlacementMode.Right);
                ToolTipService.SetHorizontalOffset(ItemInstall, (double)-50);
                ToolTipService.SetVerticalOffset(ItemInstall, 2.5d);
                PCL.ModMain.FrmSelectLeft.PanList.Children.Add(ItemInstall);
                ItemInstall.Click += (_, __) => global::PCL.ModModpack.ModpackInstall();

                // 边距
                PCL.ModMain.FrmSelectLeft.PanList.Children.Add(new FrameworkElement() { Height = 10d, IsHitTestVisible = false });

                // 确认勾选状态
                for (int i = 0, loopTo2 = PCL.ModMinecraft.McFolderList.Count - 1; i <= loopTo2; i++)
                {
                    if ((PCL.ModMinecraft.McFolderList[i].Path ?? "") == (PCL.ModMinecraft.PathMcFolder ?? ""))
                    {
                        ((PCL.MyListItem)PCL.ModMain.FrmSelectLeft.PanList.Children[i + 1]).Checked = true; // 去掉第一个标题
                        return;
                    }
                }
                if (!PCL.ModMinecraft.McFolderList.Any())
                {
                    throw new ArgumentNullException("没有可用的 Minecraft 文件夹");
                }
                else
                {
                    PCL.ModBase.Setup.Set("LaunchFolderSelect", PCL.ModMinecraft.McFolderList[0].Path.Replace(PCL.ModBase.ExePath, "$"));
                    ((PCL.MyListItem)PCL.ModMain.FrmSelectLeft.PanList.Children[1]).Checked = true;
                }
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "构建 Minecraft 文件夹列表 UI 出错", PCL.ModBase.LogLevel.Feedback);
            }
            finally
            {
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.RunOnUpdated, MaxDepth: 1, ExtraPath: @"versions\"); // 刷新实例列表
            }
        }
        private List<PCL.ModMinecraft.McFolder> McFolderListLast;

        private void MoveUp_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModMinecraft.McFolder folder = (PCL.ModMinecraft.McFolder)((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Tag;
            int index = PCL.ModMinecraft.McFolderList.IndexOf(folder);
            if (index > 0)
            {
                PCL.ModMinecraft.McFolderList.RemoveAt(index);
                PCL.ModMinecraft.McFolderList.Insert(index - 1, folder);
                UpdateFolderOrder();
            }
        }

        private void MoveDown_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModMinecraft.McFolder folder = (PCL.ModMinecraft.McFolder)((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Tag;
            int index = PCL.ModMinecraft.McFolderList.IndexOf(folder);
            if (index < PCL.ModMinecraft.McFolderList.Count - 1)
            {
                PCL.ModMinecraft.McFolderList.RemoveAt(index);
                PCL.ModMinecraft.McFolderList.Insert(index + 1, folder);
                UpdateFolderOrder();
            }
        }

        private void UpdateFolderOrder()
        {
            var folders = new List<string>();
            foreach (PCL.ModMinecraft.McFolder folder in PCL.ModMinecraft.McFolderList)
                folders.Add(folder.Name + ">" + folder.Path);
            PCL.ModBase.Setup.Set("LaunchFolders", PCL.ModBase.Join(folders.ToArray(), "|"));
            McFolderListUI();
        }

        private void Restore_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModMinecraft.McFolder folder = (PCL.ModMinecraft.McFolder)((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Tag;
            int index = PCL.ModMinecraft.McFolderList.IndexOf(folder);
            PCL.ModMinecraft.McFolderList[index].Type = PCL.ModMinecraft.McFolderType.Original;
            PCL.ModMinecraft.McFolderList[index].Name = "官方启动器文件夹";
            UpdateFolderOrder();
        }

        // 添加文件夹
        private void Add_Click()
        {
            string NewFolder = "";
            // 检查是否有下载任务
            if (PCL.ModNet.HasDownloadingTask())
            {
                PCL.ModMain.Hint("在下载任务进行时，无法添加游戏文件夹！", PCL.ModMain.HintType.Critical);
                return;
            }
            try
            {
                // 获取输入
                NewFolder = SystemDialogs.SelectFolder();
                if (string.IsNullOrEmpty(NewFolder))
                    return;
                if (NewFolder.Contains("!") || NewFolder.Contains(";"))
                {
                    PCL.ModMain.Hint("Minecraft 文件夹路径中不能含有感叹号或分号！", PCL.ModMain.HintType.Critical);
                    return;
                }
                // 要求输入显示名称
                string[] SplitedNames = NewFolder.TrimEnd('\\').Split(@"\");
                string DefaultName = SplitedNames.Last() == ".minecraft" ? SplitedNames.Count() >= 3 ? SplitedNames[SplitedNames.Count() - 2] : "" : SplitedNames.Last();
                if (DefaultName.Length > 40)
                    DefaultName = DefaultName.Substring(0, 39);
                string NewName = PCL.ModMain.MyMsgBoxInput("输入显示名称", "输入该文件夹在左边栏列表中显示的名称。", DefaultName, new System.Collections.ObjectModel.Collection<PCL.ValidateType>() { new PCL.ValidateNullOrWhiteSpace(), new PCL.ValidateLength(1, 30), new PCL.ValidateExcept(new[] { ">", "|" }) });
                if (string.IsNullOrWhiteSpace(NewName))
                    return;
                // 添加文件夹
                AddFolder(NewFolder, NewName, true);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "添加文件夹失败（" + NewFolder + "）", PCL.ModBase.LogLevel.Feedback);
            }
        }
        /// <summary>
    /// 将指定文件夹添加到 Minecraft 文件夹列表，并选中它。
    /// </summary>
        public static void AddFolder(string FolderPath, string DisplayName, bool ShowHint)
        {
            // 检查文件夹权限
            // 检查实际的 Minecraft 文件夹位置（没有问题，或是在子文件夹中）
            // 判断是否已经添加过，若添加过则直接修改自定义名
            // 如果没有添加过，则添加进去
            // 保存
            // 切换选择并更新列表
            // 提示
            // 检查是否为根目录整合包，自动关闭版本隔离
            // 1. 根目录中存在数个 Mod
            // 2. 实例数较少，可能为整合包
            // 3. 能够找到可安装 Mod 的实例
            // 4. 该实例的隔离文件夹下不存在 mods
            // 满足以上全部条件则视为根目录整合包
            PCL.ModBase.RunInThread(() => { try { if (!FolderPath.EndsWith(@"\")) FolderPath += @"\"; if (!PCL.ModBase.CheckPermission(FolderPath)) { if (ShowHint) { PCL.ModMain.Hint("添加文件夹失败：PCL 没有访问该文件夹的权限！", PCL.ModMain.HintType.Critical); return; } else { throw new Exception("PCL 没有访问文件夹的权限：" + FolderPath); } } if (!PCL.ModBase.CheckPermission(FolderPath + @"versions\")) { foreach (DirectoryInfo Folder in new DirectoryInfo(FolderPath).GetDirectories()) { if (PCL.ModBase.CheckPermission(Folder.FullName + @"\versions\")) { FolderPath = Folder.FullName + @"\"; break; } } } var Folders = new List<string>(PCL.ModBase.Setup.Get("LaunchFolders").ToString().Split("|")); bool IsAdded = false; bool IsReplace = false; for (int i = 0, loopTo = Folders.Count - 1; i <= loopTo; i++) { string Folder = Folders[i]; if (string.IsNullOrEmpty(Folder)) continue; if ((Folder.Split(">")[1] ?? "") == (FolderPath ?? "")) { IsAdded = true; if ((Folder.Split(">")[0] ?? "") == (DisplayName ?? "")) { if (ShowHint) PCL.ModMain.Hint("此文件夹已在列表中！", PCL.ModMain.HintType.Info); return; } else { Folders[i] = DisplayName + ">" + FolderPath; IsReplace = true; if (ShowHint) PCL.ModMain.Hint("文件夹名称已更新为 " + DisplayName + " ！", PCL.ModMain.HintType.Finish); } break; } } if (!IsAdded) Folders.Add(DisplayName + ">" + FolderPath); PCL.ModBase.Setup.Set("LaunchFolders", PCL.ModBase.Join(Folders.ToArray(), "|")); PCL.ModBase.Setup.Set("LaunchFolderSelect", FolderPath.Replace(PCL.ModBase.ExePath, "$")); PCL.ModMinecraft.McFolderListLoader.Start(IsForceRestart: true); if (IsReplace) return; if (ShowHint) PCL.ModMain.Hint("文件夹 " + DisplayName + " 已添加！", PCL.ModMain.HintType.Finish); var ModFolder = new DirectoryInfo(FolderPath + @"mods\"); if (!(ModFolder.Exists && ModFolder.EnumerateFiles().Count() >= 3)) return; var VersionFolder = new DirectoryInfo(FolderPath + @"versions\"); if (!(VersionFolder.Exists && VersionFolder.EnumerateDirectories().Count() <= 3)) return; foreach (var VersionPath in VersionFolder.EnumerateDirectories()) { var Version = new PCL.ModMinecraft.McInstance(VersionPath.FullName); Version.Load(); if (!Version.Modable) continue; var ModIndieFolder = new DirectoryInfo(Version.Path + @"mods\"); if (ModIndieFolder.Exists && ModIndieFolder.EnumerateFiles().Any()) return; PCL.ModBase.Setup.Set("VersionArgumentIndie", 2, instance: Version); PCL.ModBase.Setup.Set("VersionArgumentIndieV2", false, instance: Version); PCL.ModBase.Log("[Setup] 已自动关闭单版本隔离：" + Version.Name, PCL.ModBase.LogLevel.Debug); } } catch (Exception ex) { PCL.ModBase.Log(ex, "向文件夹列表中添加新文件夹失败", PCL.ModBase.LogLevel.Feedback); } }); // 加上斜杠……
        }

        // 创建文件夹
        public void Create_Click()
        {
            // 检查是否有下载任务
            if (PCL.ModNet.HasDownloadingTask())
            {
                PCL.ModMain.Hint("在下载任务进行时，无法创建游戏文件夹！", PCL.ModMain.HintType.Critical);
                return;
            }
            if (!Directory.Exists(PCL.ModBase.ExePath + @".minecraft\"))
            {
                Directory.CreateDirectory(PCL.ModBase.ExePath + @".minecraft\");
                Directory.CreateDirectory(PCL.ModBase.ExePath + @".minecraft\versions\");
                PCL.ModBase.Setup.Set("LaunchFolderSelect", @"$.minecraft\");
                PCL.ModMinecraft.McFolderLauncherProfilesJsonCreate(PCL.ModBase.ExePath + @".minecraft\");
                PCL.ModMain.Hint("新建 .minecraft 文件夹成功！", PCL.ModMain.HintType.Finish);
            }
            PCL.ModMinecraft.McFolderListLoader.Start(IsForceRestart: true);
        }

        // 右键菜单
        public void Remove_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                PCL.ModMinecraft.McFolder Folder = (PCL.ModMinecraft.McFolder)((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Tag;
                switch (PCL.ModMain.MyMsgBox("是否需要清理 PCL 在该文件夹中的配置文件？" + Constants.vbCrLf + "这包括各个实例的独立设置（如自定义图标、第三方登录配置）等，对游戏本身没有影响。", "配置文件清理", "删除", "保留", "取消"))
                {
                    case 1:
                        {
                            // 删除配置文件
                            if (File.Exists(Folder.Path + "PCL.ini"))
                                File.Delete(Folder.Path + "PCL.ini");
                            if (Directory.Exists(Folder.Path + @"versions\"))
                            {
                                foreach (var Version in new DirectoryInfo(Folder.Path + @"versions\").EnumerateDirectories())
                                {
                                    if (Directory.Exists(Version.FullName + @"\PCL\"))
                                        Directory.Delete(Version.FullName + @"\PCL\", true);
                                }
                            }

                            break;
                        }
                    case 2:
                        {
                            break;
                        }
                    // 不删除
                    case 3:
                        {
                            // 取消
                            return;
                        }
                }
                // 若修改了本部分代码，应对应修改 Delete_Click 中的代码
                // 获取并删除列表项
                var Folders = new List<string>(PCL.ModBase.Setup.Get("LaunchFolders").ToString().Split("|"));
                string Name = "";
                for (int i = 0, loopTo = Folders.Count - 1; i <= loopTo; i++)
                {
                    if (string.IsNullOrEmpty(Folders[i]))
                        break;
                    if (Folders[i].ToString().EndsWith(Folder.Path))
                    {
                        Name = Folders[i].ToString().BeforeFirst(">");
                        Folders.RemoveAt(i);
                        break;
                    }
                }
                // 保存
                PCL.ModBase.Setup.Set("LaunchFolders", !Folders.Any() ? "" : PCL.ModBase.Join(Folders.ToArray(), "|"));
                PCL.ModMain.Hint(Folder.Type == PCL.ModMinecraft.McFolderType.Custom ? "文件夹 " + Name + " 已从列表中移除！" : "文件夹名称已复原！", PCL.ModMain.HintType.Finish);
                PCL.ModMinecraft.McFolderListLoader.Start(IsForceRestart: true);
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "从列表中移除游戏文件夹失败", PCL.ModBase.LogLevel.Feedback);
            }
        }
        public void Delete_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModMinecraft.McFolder Folder = (PCL.ModMinecraft.McFolder)((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Tag;
            string DeleteText = (Folder.Type == PCL.ModMinecraft.McFolderType.Original || Folder.Type == PCL.ModMinecraft.McFolderType.RenamedOriginal) && (Folder.Path ?? "") == (PCL.ModBase.ExePath + @".minecraft\" ?? "") && PCL.ModMinecraft.McFolderList.Count == 1 ? "清空" : "删除";
            if (PCL.ModMain.MyMsgBox("你确定要" + DeleteText + "这个文件夹吗？" + Constants.vbCrLf + "目标文件夹：" + Folder.Path + Constants.vbCrLf + Constants.vbCrLf + "这会导致该文件夹中的所有存档与其他文件永久丢失，且不可恢复！", "删除警告", "取消", "确认", "取消") != 2)
                return;
            if (PCL.ModMain.MyMsgBox("如果你在该文件夹中存放了除 MC 以外的其他文件，这些文件也会被一同删除！" + Constants.vbCrLf + "继续删除会导致该文件夹中的所有文件永久丢失，请在仔细确认后再继续！" + Constants.vbCrLf + "目标文件夹：" + Folder.Path + Constants.vbCrLf + Constants.vbCrLf + "这是最后一次警告！", "删除警告", "确认" + DeleteText, "取消", IsWarn: true) != 1)
                return;
            // 移出列表
            var Folders = new List<string>(PCL.ModBase.Setup.Get("LaunchFolders").ToString().Split("|"));
            for (int i = Folders.Count - 1; i >= 0; i -= 1)
            {
                if (!string.IsNullOrEmpty(Folders[i]) && Folders[i].ToString().EndsWith(Folder.Path))
                {
                    Folders.RemoveAt(i);
                    break;
                }
            }
            PCL.ModBase.Setup.Set("LaunchFolders", !Folders.Any() ? "" : PCL.ModBase.Join(Folders.ToArray(), "|"));
            // 删除文件夹
            // 刷新列表
            PCL.ModBase.RunInNewThread(() => { try { PCL.ModMain.Hint("正在" + DeleteText + "文件夹 " + Folder.Name + "！", PCL.ModMain.HintType.Info); PCL.ModBase.DeleteDirectory(Folder.Path); if (DeleteText == "清空") Directory.CreateDirectory(Folder.Path); PCL.ModMain.Hint("已" + DeleteText + "文件夹 " + Folder.Name + "！", PCL.ModMain.HintType.Finish); } catch (Exception ex) { PCL.ModBase.Log(ex, DeleteText + "文件夹 " + Folder.Name + " 失败", PCL.ModBase.LogLevel.Hint); } finally { PCL.ModMinecraft.McFolderListLoader.Start(IsForceRestart: true); } }, "Folder Delete " + PCL.ModBase.GetUuid(), ThreadPriority.BelowNormal);
        }
        public void Open_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModBase.OpenExplorer(((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Info);
        }
        public void Refresh_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModMinecraft.McFolder Data = (PCL.ModMinecraft.McFolder)((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Tag;
            PageSelectLeft.RefreshCurrent(Data.Path);
        }
        public void RefreshCurrent()
        {
            PageSelectLeft.RefreshCurrent(PCL.ModMinecraft.PathMcFolder);
        }

        void PCL.IRefreshable.Refresh() => RefreshCurrent();
        public static void RefreshCurrent(string Folder)
        {
            PCL.ModBase.WriteIni(Folder + "PCL.ini", "InstanceCache", ""); // 删除缓存以强制要求下一次加载时更新列表
            if ((Folder ?? "") == (PCL.ModMinecraft.PathMcFolder ?? ""))
                PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
        }
        public void Rename_Click(object sender, RoutedEventArgs e)
        {
            PCL.ModMinecraft.McFolder Folder = (PCL.ModMinecraft.McFolder)((PCL.MyListItem)((System.Windows.Controls.Primitives.Popup)((ContextMenu)((dynamic)sender).Parent).Parent).PlacementTarget).Tag;
            try
            {
                // 获取输入
                string NewName = PCL.ModMain.MyMsgBoxInput("输入新名称", "", Folder.Name, new System.Collections.ObjectModel.Collection<PCL.ValidateType>() { new PCL.ValidateNullOrWhiteSpace(), new PCL.ValidateLength(1, 30), new PCL.ValidateExcept(new[] { ">", "|" }) });
                if (string.IsNullOrWhiteSpace(NewName))
                    return;
                // 修改自定义名
                var Folders = new List<string>(PCL.ModBase.Setup.Get("LaunchFolders").ToString().Split("|"));
                bool IsAdded = false;
                for (int i = 0, loopTo = Folders.Count - 1; i <= loopTo; i++)
                {
                    string FolderCurrent = Folders[i];
                    if (string.IsNullOrEmpty(FolderCurrent))
                        continue;
                    if ((FolderCurrent.Split(">")[1] ?? "") == (Folder.Path ?? ""))
                    {
                        IsAdded = true;
                        if ((FolderCurrent.Split(">")[0] ?? "") == (NewName ?? ""))
                        {
                            // 名称未修改
                            return;
                        }
                        else
                        {
                            Folders[i] = NewName + ">" + Folder.Path;
                        }
                        break;
                    }
                }
                // 如果没有添加过，则添加进去（因为修改了默认项的名称）
                if (!IsAdded)
                    Folders.Add(NewName + ">" + Folder.Path);
                PCL.ModMain.Hint("文件夹名称已更新为 " + NewName + " ！", PCL.ModMain.HintType.Finish);
                // 保存
                PCL.ModBase.Setup.Set("LaunchFolders", PCL.ModBase.Join(Folders.ToArray(), "|"));
                PCL.ModMinecraft.McFolderListLoader.Start(IsForceRestart: true);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "重命名文件夹失败", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 点击选项
        public void Folder_Change(PCL.MyListItem sender, PCL.ModBase.RouteEventArgs e)
        {
            if (!e.RaiseByMouse || !sender.Checked)
                return;
            // 检查是否有下载任务
            if (PCL.ModNet.HasDownloadingTask(true))
            {
                PCL.ModMain.Hint("在下载任务进行时，无法切换游戏文件夹！", PCL.ModMain.HintType.Critical);
                e.Handled = true;
                return;
            }
            // 更换
            PCL.ModBase.Setup.Set("LaunchFolderSelect", ((PCL.ModMinecraft.McFolder)sender.Tag).Path.Replace(PCL.ModBase.ExePath, "$"));
            PCL.ModMinecraft.McFolderListLoader.Start(IsForceRestart: true);
            PCL.ModLoader.LoaderFolderRun(PCL.ModMinecraft.McInstanceListLoader, PCL.ModMinecraft.PathMcFolder, PCL.ModLoader.LoaderFolderRunType.RunOnUpdated, MaxDepth: 1, ExtraPath: @"versions\"); // 刷新实例列表
        }

        #region 拖拽排序功能

        // 拖拽开始时的鼠标移动处理
        private void Item_MouseMove(object sender, MouseEventArgs e)
        {
            PCL.MyListItem Item = (PCL.MyListItem)sender;
            // 当按住鼠标左键时开始拖拽操作
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try
                {
                    DragDrop.DoDragDrop(Item, Item.Tag, DragDropEffects.Move);
                }
                catch (Exception ex)
                {
                    PCL.ModBase.Log(ex, "开始拖拽操作失败", PCL.ModBase.LogLevel.Debug);
                }
            }
        }

        // 拖拽进入时的处理
        private void Item_DragEnter(object sender, DragEventArgs e)
        {
            try
            {
                if (e.Data.GetDataPresent(typeof(PCL.ModMinecraft.McFolder)))
                {
                    e.Effects = DragDropEffects.Move;
                    // 添加视觉反馈
                    PCL.MyListItem Item = (PCL.MyListItem)sender;
                    Item.Opacity = 0.7d;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            catch (Exception ex)
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        // 拖拽悬停时的处理
        private void Item_DragOver(object sender, DragEventArgs e)
        {
            try
            {
                if (e.Data.GetDataPresent(typeof(PCL.ModMinecraft.McFolder)))
                {
                    e.Effects = DragDropEffects.Move;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            catch (Exception ex)
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        // 拖拽离开时的处理
        private void Item_DragLeave(object sender, DragEventArgs e)
        {
            try
            {
                // 恢复视觉状态
                PCL.MyListItem Item = (PCL.MyListItem)sender;
                Item.Opacity = 1.0d;
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "拖拽离开处理失败", PCL.ModBase.LogLevel.Debug);
            }
            e.Handled = true;
        }

        // 拖拽放下时的处理
        private void Item_Drop(object sender, DragEventArgs e)
        {
            try
            {
                PCL.MyListItem TargetItem = (PCL.MyListItem)sender;
                PCL.ModMinecraft.McFolder TargetFolder = (PCL.ModMinecraft.McFolder)TargetItem.Tag;

                // 恢复视觉状态
                TargetItem.Opacity = 1.0d;

                // 检查数据有效性
                if (!e.Data.GetDataPresent(typeof(PCL.ModMinecraft.McFolder)))
                {
                    e.Handled = true;
                    return;
                }

                PCL.ModMinecraft.McFolder SourceFolder = (PCL.ModMinecraft.McFolder)e.Data.GetData(typeof(PCL.ModMinecraft.McFolder));

                // 检查是否为有效的拖拽操作
                if (SourceFolder is null || object.ReferenceEquals(SourceFolder, TargetFolder))
                {
                    e.Handled = true;
                    return;
                }

                // 检查文件夹是否在列表中
                if (!PCL.ModMinecraft.McFolderList.Contains(SourceFolder) || !PCL.ModMinecraft.McFolderList.Contains(TargetFolder))
                {
                    e.Handled = true;
                    return;
                }

                // 获取源文件夹和目标文件夹的索引
                int SourceIndex = PCL.ModMinecraft.McFolderList.IndexOf(SourceFolder);
                int TargetIndex = PCL.ModMinecraft.McFolderList.IndexOf(TargetFolder);

                // 执行移动操作
                if (SourceIndex != TargetIndex)
                {
                    // 先移除源文件夹
                    PCL.ModMinecraft.McFolderList.RemoveAt(SourceIndex);

                    // 计算新的插入位置
                    int NewTargetIndex;

                    if (SourceIndex < TargetIndex)
                    {
                        // 向下拖拽：插入到目标项目的后面
                        // 由于移除了源项目，目标索引已经自动减1，所以直接使用TargetIndex就是插入到目标后面
                        NewTargetIndex = TargetIndex;
                    }
                    else
                    {
                        // 向上拖拽：插入到目标项目的前面
                        NewTargetIndex = TargetIndex;
                    }

                    // 确保插入位置不超出列表范围
                    if (NewTargetIndex > PCL.ModMinecraft.McFolderList.Count)
                    {
                        NewTargetIndex = PCL.ModMinecraft.McFolderList.Count;
                    }
                    else if (NewTargetIndex < 0)
                    {
                        NewTargetIndex = 0;
                    }

                    // 插入到新位置
                    PCL.ModMinecraft.McFolderList.Insert(NewTargetIndex, SourceFolder);

                    // 更新文件夹顺序并刷新UI
                    UpdateFolderOrder();

                    string Direction = SourceIndex < TargetIndex ? "后面" : "前面";
                    PCL.ModBase.Log("[Control] 文件夹拖拽排序：" + SourceFolder.Name + " -> 位置 " + NewTargetIndex + " (在 " + TargetFolder.Name + " " + Direction + ")", PCL.ModBase.LogLevel.Debug);
                }
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "拖拽放下操作失败", PCL.ModBase.LogLevel.Feedback);
            }
            finally
            {
                e.Handled = true;
            }
        }

        #endregion

    }
}