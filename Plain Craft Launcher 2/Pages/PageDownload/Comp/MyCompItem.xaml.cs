using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{
    public partial class MyCompItem
    {

        #region 基础属性
        public int Uuid = PCL.ModBase.GetUuid();

        // Logo
        public string Logo
        {
            get
            {
                return this.PathLogo.Source;
            }
            set
            {
                this.PathLogo.Source = value;
            }
        }

        // 标题
        public string Title
        {
            get
            {
                return this.LabTitle.Text;
            }
            set
            {
                if ((this.LabTitle.Text ?? "") == (value ?? ""))
                    return;
                this.LabTitle.Text = value;
            }
        }

        // 副标题
        public string SubTitle
        {
            get
            {
                return (this.LabTitleRaw?.Text) ?? "";
            }
            set
            {
                if ((this.LabTitleRaw.Text ?? "") == (value ?? ""))
                    return;
                this.LabTitleRaw.Text = value;
                this.LabTitleRaw.Visibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        // 描述
        public string Description
        {
            get
            {
                return this.LabInfo.Text;
            }
            set
            {
                if ((this.LabInfo.Text ?? "") == (value ?? ""))
                    return;
                this.LabInfo.Text = value;
            }
        }

        public MyCompItem()
        {
            Click += MyCompItem_Click;
            this.PreviewMouseLeftButtonUp += Button_MouseUp;
            this.PreviewMouseLeftButtonDown += Button_MouseDown;
            this.MouseLeave += Button_MouseLeave;
            this.PreviewMouseLeftButtonUp += Button_MouseLeave;
            this.MouseEnter += RefreshColor;
            this.MouseLeave += RefreshColor;
            this.MouseLeftButtonDown += RefreshColor;
            this.MouseLeftButtonUp += RefreshColor;
        }
        // 指向时扩展描述
        private void LabInfo_MouseEnter(object sender, MouseEventArgs e)
        {
            if (this.IsTextTrimmed(this.LabInfo))
            {
                this.ToolTipInfo.Content = this.LabInfo.Text;
                this.ToolTipInfo.Width = this.LabInfo.ActualWidth + 25d;
                this.LabInfo.ToolTip = this.ToolTipInfo;
            }
            else
            {
                this.LabInfo.ToolTip = (object)null;
            }
        }
        private bool IsTextTrimmed(TextBlock textBlock)
        {
            var typeface = new Typeface(textBlock.FontFamily, textBlock.FontStyle, textBlock.FontWeight, textBlock.FontStretch);
            var formattedText = new FormattedText(textBlock.Text, Thread.CurrentThread.CurrentCulture, textBlock.FlowDirection, typeface, textBlock.FontSize, textBlock.Foreground, (double)PCL.ModBase.DPI);
            return formattedText.Width > textBlock.ActualWidth;
        }

        // Tag
        public List<string> Tags
        {
            set
            {
                this.PanTags.Children.Clear();
                this.PanTags.Visibility = value.Any() ? Visibility.Visible : Visibility.Collapsed;
                foreach (var TagText in value)
                {
                    var NewTag = new Border()
                    {
                        Background = new SolidColorBrush(Color.FromArgb(17, 0, 0, 0)),
                        Padding = new Thickness(3d, 1d, 3d, 1d),
                        CornerRadius = new CornerRadius(3d),
                        Margin = new Thickness(0d, 0d, 3d, 0d),
                        SnapsToDevicePixels = true,
                        UseLayoutRounding = false
                    };
                    var TagTextBlock = new TextBlock()
                    {
                        Text = TagText,
                        Foreground = new SolidColorBrush(Color.FromRgb(134, 134, 134)),
                        FontSize = 11d
                    };
                    NewTag.Child = TagTextBlock;
                    this.PanTags.Children.Add(NewTag);
                }
            }
        }

        // ‘ 收藏按钮
        public bool ShowFavoriteBtn
        {
            set
            {
                this.PanButtons.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            }
            get
            {
                return this.PanButtons.Visibility == Visibility.Visible;
            }

        }

        /// <summary>
    /// 刷新收藏状态
    /// </summary>
        public void RefreshFavoriteStatus()
        {
            if (this.Tag is PCL.ModComp.CompProject)
            {
                PCL.ModComp.CompProject project = (PCL.ModComp.CompProject)this.Tag;
                ShowFavoriteBtn = PCL.ModComp.CompFavorites.IsFavourite(project.Id);
            }
        }
        #endregion

        #region 点击

        // 触发点击事件
        public event ClickEventHandler Click;

        public delegate void ClickEventHandler(object sender, MouseButtonEventArgs e);

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (this.PanButtons.Opacity > 0d && this.Tag is PCL.ModComp.CompProject)
            {
                PCL.ModComp.CompProject project = (PCL.ModComp.CompProject)this.Tag;
                PCL.ModComp.CompFavorites.ShowMenu(project, (UIElement)sender, new Action(() => RefreshFavoriteStatus()));
            }
        }

        private void MyCompItem_Click(MyCompItem sender, EventArgs e)
        {
            // 记录当前展开的卡片标题（#2712）
            var Titles = new List<string>();
            if (PCL.ModMain.FrmMain.PageCurrent.Page == PCL.FormMain.PageType.CompDetail)
            {
                foreach (PCL.MyCard Card in PCL.ModMain.FrmDownloadCompDetail.PanResults.Children)
                {
                    if (!string.IsNullOrEmpty(Card.Title) && !Card.IsSwapped)
                        Titles.Add(Card.Title);
                }
                PCL.ModBase.Log("[Comp] 记录当前已展开的卡片：" + string.Join("、", Titles));
                PCL.ModMain.FrmMain.PageCurrent.Additional(1) = Titles;
            }
            // 打开详情页
            var TargetType = default(PCL.ModComp.CompType);
            string TargetVersion = null;
            var TargetLoader = PCL.ModComp.CompLoaderType.Any;
            if (PCL.ModMain.FrmMain.PageCurrent.Page == PCL.FormMain.PageType.Download)
            {
                if (PCL.ModMain.FrmMain.PageCurrentSub == PCL.FormMain.PageSubType.DownloadCompFavorites)
                {
                    TargetVersion = "";
                    TargetLoader = PCL.ModComp.CompLoaderType.Any;
                }
                else
                {
                    // 从下载页进入
                    switch (PCL.ModMain.FrmMain.PageCurrentSub)
                    {
                        case PCL.FormMain.PageSubType.DownloadMod:
                            {
                                TargetType = PCL.ModComp.CompType.Mod;
                                TargetVersion = PCL.ModMain.FrmDownloadMod.Content.Loader.Input.GameVersion;
                                TargetLoader = PCL.ModMain.FrmDownloadMod.Content.Loader.Input.ModLoader;
                                break;
                            }
                        case PCL.FormMain.PageSubType.DownloadPack:
                            {
                                TargetType = PCL.ModComp.CompType.ModPack;
                                TargetVersion = PCL.ModMain.FrmDownloadPack.Content.Loader.Input.GameVersion;
                                break;
                            }
                        case PCL.FormMain.PageSubType.DownloadDataPack:
                            {
                                TargetType = PCL.ModComp.CompType.DataPack;
                                TargetVersion = PCL.ModMain.FrmDownloadDataPack.Content.Loader.Input.GameVersion;
                                break;
                            }
                        case PCL.FormMain.PageSubType.DownloadResourcePack:
                            {
                                TargetType = PCL.ModComp.CompType.ResourcePack;
                                TargetVersion = PCL.ModMain.FrmDownloadResourcePack.Content.Loader.Input.GameVersion;
                                break;
                            }
                        case PCL.FormMain.PageSubType.DownloadShader:
                            {
                                TargetType = PCL.ModComp.CompType.Shader;
                                TargetVersion = PCL.ModMain.FrmDownloadShader.Content.Loader.Input.GameVersion;
                                break;
                            }
                        case PCL.FormMain.PageSubType.DownloadWorld:
                            {
                                TargetType = PCL.ModComp.CompType.World;
                                TargetVersion = PCL.ModMain.FrmDownloadWorld.Content.Loader.Input.GameVersion;
                                break;
                            }
                    }
                }
            }
            else if (PCL.ModMain.FrmMain.PageCurrent.Page == PCL.FormMain.PageType.InstanceSetup)
            {
                // 从实例设置页进入（查看整合包信息）
                TargetType = PCL.ModComp.CompType.ModPack;
            }
            else
            {
                // 从详情页进入（查看前置）
                TargetType = PCL.ModComp.CompType.Any; // 允许任意类别
                TargetVersion = Conversions.ToString(PCL.ModMain.FrmMain.PageCurrent.Additional(2));
                TargetLoader = (PCL.ModComp.CompLoaderType)Conversions.ToInteger(PCL.ModMain.FrmMain.PageCurrent.Additional(3));
            }
            PCL.ModMain.FrmMain.PageChange(new PCL.FormMain.PageStackData()
            {
                Page = PCL.FormMain.PageType.CompDetail,
                Additional = new[] { sender.Tag, new List<string>(), TargetVersion, TargetLoader, TargetType }
            });
        }

        // 鼠标点击判定
        private bool IsMouseDown = false;
        // 触发点击事件
        private void Button_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!IsMouseDown)
                return;
            Click?.Invoke(sender, e);
        }
        private void Button_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!CanInteraction)
                return;
            // 检查点击位置是否在按钮区域内
            var clickPosition = e.GetPosition(this);
            bool isClickOnButton = false;

            if (this.PanButtons.Visibility == Visibility.Visible)
            {
                var buttonBounds = new Rect(this.BtnDelete.TranslatePoint(new Point(0d, 0d), this), this.BtnDelete.RenderSize);
                isClickOnButton = buttonBounds.Contains(clickPosition);
            }

            // 如果点击在按钮上，不处理主项目点击事件
            if (isClickOnButton)
            {
                return;
            }

            // 如果点击在其他区域，按原逻辑处理
            // 也要检查是否点击在LabInfo区域（支持ToolTip点击）
            bool isClickOnLabInfo = false;
            if (this.LabInfo.Visibility == Visibility.Visible)
            {
                var labInfoBounds = new Rect(this.LabInfo.TranslatePoint(new Point(0d, 0d), this), this.LabInfo.RenderSize);
                isClickOnLabInfo = labInfoBounds.Contains(clickPosition);
            }

            if (this.IsMouseDirectlyOver || isClickOnLabInfo)
            {
                IsMouseDown = true;
            }
        }
        private void Button_MouseLeave(object sender, object e)
        {
            IsMouseDown = false;
        }

        #endregion

        #region 后加载指向背景

        private Border _RectBack = null;
        public Border RectBack
        {
            get
            {
                if (_RectBack is null)
                {
                    var Rect = new Border()
                    {
                        Name = "RectBack",
                        CornerRadius = new CornerRadius(3d),
                        RenderTransform = new ScaleTransform(0.8d, 0.8d),
                        RenderTransformOrigin = new Point(0.5d, 0.5d),
                        BorderThickness = new Thickness(PCL.ModBase.GetWPFSize(1d)),
                        SnapsToDevicePixels = true,
                        IsHitTestVisible = false,
                        Opacity = 0d
                    };
                    Rect.SetResourceReference(Border.BackgroundProperty, "ColorBrush7");
                    Rect.SetResourceReference(Border.BorderBrushProperty, "ColorBrush6");
                    Grid.SetColumnSpan(Rect, 999);
                    Grid.SetRowSpan(Rect, 999);
                    this.Children.Insert(0, Rect);
                    _RectBack = Rect;
                    // <!--<corelocal:BlurBorder x:Name = "RectBack" CornerRadius="3" RenderTransformOrigin="0.5,0.5" SnapsToDevicePixels="True" 
                    // IsHitTestVisible = "False" Opacity="0" BorderThickness="1" 
                    // Grid.ColumnSpan = "4" Background="{DynamicResource ColorBrush7}" BorderBrush="{DynamicResource ColorBrush6}"/>-->
                }
                return _RectBack;
            }
        }

        #endregion

        private string StateLast;
        /// <summary>
    /// 是否允许交互。目前仅用于 PageDownloadCompDetail 的顶部栏展示：若关闭碰撞检测，则无法展开 Tooltip。
    /// </summary>
        public bool CanInteraction { get; set; } = true;
        public void RefreshColor(object sender, EventArgs e)
        {
            if (!CanInteraction)
                return;
            // 判断当前颜色
            string StateNew;
            int Time;
            if (this.IsMouseOver)
            {
                if (IsMouseDown)
                {
                    StateNew = "MouseDown";
                    Time = 120;
                }
                else
                {
                    StateNew = "MouseOver";
                    Time = 120;
                }
            }
            else
            {
                StateNew = "Idle";
                Time = 180;
            }
            if ((StateLast ?? "") == (StateNew ?? ""))
                return;
            StateLast = StateNew;
            // 触发颜色动画
            if (this.IsLoaded && PCL.ModAnimation.AniControlEnabled == 0) // 防止默认属性变更触发动画
            {
                // 有动画
                var Ani = new List<PCL.ModAnimation.AniData>();
                if (this.IsMouseOver)
                {
                    if (this.PanButtons is not null && ShowFavoriteBtn)
                    {
                        Ani.Add(PCL.ModAnimation.AaOpacity(this.PanButtons, 1d - this.PanButtons.Opacity, (int)Math.Round(Time * 0.35d), (int)Math.Round(Time * 0.15d)));
                    }
                    Ani.AddRange(new[] { PCL.ModAnimation.AaColor(RectBack, Border.BackgroundProperty, IsMouseDown ? "ColorBrush6" : "ColorBrushBg1", Time), PCL.ModAnimation.AaOpacity(RectBack, 1d - RectBack.Opacity, Time, Ease: new PCL.ModAnimation.AniEaseOutFluent()) });
                    if (IsMouseDown)
                    {
                        Ani.Add(PCL.ModAnimation.AaScaleTransform(RectBack, 0.996d - ((ScaleTransform)RectBack.RenderTransform).ScaleX, (int)Math.Round(Time * 1.2d), Ease: new PCL.ModAnimation.AniEaseOutFluent()));
                    }
                    else
                    {
                        Ani.Add(PCL.ModAnimation.AaScaleTransform(RectBack, 1d - ((ScaleTransform)RectBack.RenderTransform).ScaleX, (int)Math.Round(Time * 1.2d), Ease: new PCL.ModAnimation.AniEaseOutFluent()));
                    }
                }
                else
                {
                    if (this.PanButtons is not null && ShowFavoriteBtn)
                    {
                        Ani.Add(PCL.ModAnimation.AaOpacity(this.PanButtons, -this.PanButtons.Opacity, (int)Math.Round(Time * 0.4d)));
                    }
                    Ani.AddRange(new[] { PCL.ModAnimation.AaOpacity(RectBack, -RectBack.Opacity, Time), PCL.ModAnimation.AaColor(RectBack, Border.BackgroundProperty, IsMouseDown ? "ColorBrush6" : "ColorBrush7", Time), PCL.ModAnimation.AaScaleTransform(RectBack, 0.996d - ((ScaleTransform)RectBack.RenderTransform).ScaleX, Time, Ease: new PCL.ModAnimation.AniEaseOutFluent()), PCL.ModAnimation.AaScaleTransform(RectBack, -0.196d, 1, After: true) });
                }
                PCL.ModAnimation.AniStart(Ani, "CompItem Color " + Uuid);
            }
            else
            {
                // 无动画
                PCL.ModAnimation.AniStop("CompItem Color " + Uuid);
                if (_RectBack is not null)
                    RectBack.Opacity = 0d;
                if (this.PanButtons is not null)
                    this.PanButtons.Opacity = 0d;
            }
        }

    }
}