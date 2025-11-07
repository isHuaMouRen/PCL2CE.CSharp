using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    [ContentProperty("SearchTags")]
    public partial class PageComp
    {

        #region 属性

        /// <summary>
    /// 用于 XAML 快速设置的 Tag 下拉框列表。
    /// </summary>
        public ItemCollection SearchTags
        {
            get
            {
                return this.ComboSearchTag.Items;
            }
        }

        public static readonly DependencyProperty SupportCurseForgeProperty = DependencyProperty.Register("SupportCurseForge", typeof(bool), typeof(PageComp), new PropertyMetadata(true));

        public bool SupportCurseForge
        {
            get
            {
                return Conversions.ToBoolean(this.GetValue(SupportCurseForgeProperty));
            }
            set
            {
                this.SetValue(SupportCurseForgeProperty, value);
            }
        }

        public static readonly DependencyProperty SupportModrinthProperty = DependencyProperty.Register("SupportModrinth", typeof(bool), typeof(PageComp), new PropertyMetadata(true));

        public bool SupportModrinth
        {
            get
            {
                return Conversions.ToBoolean(this.GetValue(SupportModrinthProperty));
            }
            set
            {
                this.SetValue(SupportModrinthProperty, value);
            }
        }

        /// <summary>
    /// 英文前后不含空格的可读资源类型名，例如 "Mod"、"整合包"。
    /// </summary>
        public string TypeName
        {
            get
            {
                return _TypeName;
            }
            set
            {
                if ((_TypeName ?? "") == (value ?? ""))
                    return;
                _TypeName = value;
                Loader.Name = $"社区资源获取：{value}";
            }
        }
        private string _TypeName = "";

        /// <summary>
    /// 英文前后含一个空格的可读资源类型名，例如 " Mod "、"整合包"。
    /// </summary>
        public string TypeNameSpaced
        {
            get
            {
                return _TypeNameSpaced;
            }
            set
            {
                if ((_TypeNameSpaced ?? "") == (value ?? ""))
                    return;
                _TypeNameSpaced = value;
                this.PanSearchBox.HintText = $"搜索{value}";
                this.Load.Text = $"正在获取{value}列表";
            }
        }
        private string _TypeNameSpaced = "";

        /// <summary>
    /// 该页面对应的资源类型。
    /// </summary>
        public PCL.ModComp.CompType PageType
        {
            get
            {
                return _Type;
            }
            set
            {
                if (_Type == value)
                    return;
                _Type = value;
                this.BtnSearchInstallModPack.Visibility = value == PCL.ModComp.CompType.ModPack ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        private PCL.ModComp.CompType _Type = (PCL.ModComp.CompType)(-1);

        #endregion

        #region 加载

        /// <summary>
    /// 在切换到页面时，应自动将筛选项设置为与该目标 MC 版本和加载器相同。
    /// </summary>
        public static PCL.ModMinecraft.McInstance TargetVersion = (PCL.ModMinecraft.McInstance)null;

        // 在点击 MyCompItem 时会获取 Loader 的输入，以使资源详情页面可以应用相同的筛选项
        public PCL.ModLoader.LoaderTask<PCL.ModComp.CompProjectRequest, int> Loader;

        private bool IsLoaderInited = false;

        public PageComp()
        {
            Loader = new PCL.ModLoader.LoaderTask<PCL.ModComp.CompProjectRequest, int>("社区资源获取：XXX", PCL.ModComp.CompProjectsGet, this.LoaderInput) { ReloadTimeout = 60 * 1000 };
            this.Loaded += PageCompControls_Inited;
            this.IsVisibleChanged += PageComp_IsVisibleChanged;
        }
        private void PageCompControls_Inited(object sender, EventArgs e)
        {
            // 不知道从 Initialized 改成 Loaded 会不会有问题，但用 Initialized 会导致初始的筛选器修改被覆盖回默认值
            if (TargetVersion is not null)
            {
                // 设置目标
                ResetFilter(); // 重置筛选器
                this.TextSearchVersion.Text = TargetVersion.Version.McName;
                PCL.MyComboBoxItem GetTargetItemByName(string Name)
                {
                    foreach (PCL.MyComboBoxItem Item in this.ComboSearchLoader.Items)
                    {
                        if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(Item.Content, Name, false)))
                            return Item;
                    }
                    return (PCL.MyComboBoxItem)this.ComboSearchLoader.Items[0];
                };
                if (TargetVersion.Version.HasForge)
                {
                    this.ComboSearchLoader.SelectedItem = GetTargetItemByName("Forge");
                }
                else if (TargetVersion.Version.HasFabric)
                {
                    this.ComboSearchLoader.SelectedItem = GetTargetItemByName("Fabric");
                }
                else if (TargetVersion.Version.HasNeoForge)
                {
                    this.ComboSearchLoader.SelectedItem = GetTargetItemByName("NeoForge");
                }
                else if (TargetVersion.Version.HasQuilt)
                {
                    this.ComboSearchLoader.SelectedItem = GetTargetItemByName("Quilt");
                }
                TargetVersion = (PCL.ModMinecraft.McInstance)null;
                // 如果已经完成请求，则重新开始
                if (IsLoaderInited)
                    StartNewSearch();
                this.ScrollToHome();
            }
            // 加载器初始化
            if (IsLoaderInited)
                return;
            IsLoaderInited = true;
            ((PCL.MyPageRight)this.Parent).PageLoaderInit(this.Load, this.PanLoad, this.PanContent, this.PanAlways, Loader, (_) => Load_OnFinish(), this.LoaderInput);
            if (ModDownloadLib.McVersionHighest == -1)
                ModDownloadLib.McVersionHighest = Math.Max(ModDownloadLib.McVersionHighest, int.Parse(((PCL.MyComboBoxItem)this.TextSearchVersion.Items[1]).Content.ToString().Split(".")[1]));

            // 根据页面类型控制加载器选择的显示
            if (PageType == PCL.ModComp.CompType.Shader)
            {
                this.LabLoader.Visibility = Visibility.Visible;
                this.ComboSearchLoader.Visibility = Visibility.Collapsed;
                this.ComboSearchShaderLoader.Visibility = Visibility.Visible;
            }
            else if (PageType == PCL.ModComp.CompType.Mod || PageType == PCL.ModComp.CompType.ModPack)
            {
                this.LabLoader.Visibility = Visibility.Visible;
                this.ComboSearchLoader.Visibility = Visibility.Visible;
                this.ComboSearchShaderLoader.Visibility = Visibility.Collapsed;
            }
            else
            {
                this.LabLoader.Visibility = Visibility.Collapsed;
                this.ComboSearchLoader.Visibility = Visibility.Collapsed;
                this.ComboSearchShaderLoader.Visibility = Visibility.Collapsed;
            }
        }

        private void PageComp_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // 当页面变为可见时刷新收藏按钮状态
            if (this.IsVisible)
            {
                RefreshAllFavoriteStatus();
            }
        }

        private PCL.ModComp.CompProjectRequest LoaderInput()
        {
            var Request = new PCL.ModComp.CompProjectRequest(PageType, Storage, (Page + 1) * PageSize);
            string GameVersion = this.TextSearchVersion.Text == "全部 (也可自行输入)" ? (string)null : this.TextSearchVersion.Text.Contains(".") || this.TextSearchVersion.Text.Contains("w") ? this.TextSearchVersion.Text : (string)null;
            var ModLoader = PCL.ModComp.CompLoaderType.Any;
            if (PageType == PCL.ModComp.CompType.Mod || PageType == PCL.ModComp.CompType.ModPack) // 只有 Mod 考虑加载器
            {
                ModLoader = (PCL.ModComp.CompLoaderType)PCL.ModBase.Val(((dynamic)this.ComboSearchLoader.SelectedItem).Tag);
                if (GameVersion is not null && GameVersion.Contains(".") && PCL.ModBase.Val(GameVersion.Split(".")[1]) < 14d && ModLoader == PCL.ModComp.CompLoaderType.Forge) // 1.14-
                                                                                                                                                                               // 选择了 Forge
                {
                    ModLoader = PCL.ModComp.CompLoaderType.Any; // 此时，视作没有筛选 Mod Loader（因为部分老 Mod 没有设置自己支持的加载器）
                }
            }
            Request.SearchText = this.PanSearchBox.Text;
            Request.GameVersion = GameVersion;
            Request.Tag = PageType == PCL.ModComp.CompType.Shader ? string.IsNullOrEmpty(this.ComboSearchShaderLoader.SelectedItem?.Tag?.ToString()) ? (this.ComboSearchTag.SelectedItem?.Tag?.ToString()) : this.ComboSearchTag.SelectedItem?.Tag?.ToString() + this.ComboSearchShaderLoader.SelectedItem?.Tag?.ToString() : (this.ComboSearchTag.SelectedItem?.Tag?.ToString());
            Request.ModLoader = (PCL.ModComp.CompLoaderType)(PageType == PCL.ModComp.CompType.Mod || PageType == PCL.ModComp.CompType.ModPack ? PCL.ModBase.Val(((dynamic)this.ComboSearchLoader.SelectedItem).Tag) : (double)PCL.ModComp.CompLoaderType.Any);
            Request.Source = (PCL.ModComp.CompSourceType)PCL.ModBase.Val(((dynamic)this.ComboSearchSource.SelectedItem).Tag);
            Request.Sort = (PCL.ModComp.CompSortType)PCL.ModBase.Val(((dynamic)this.ComboSearchSort.SelectedItem).Tag);
            return Request;
        }

        #endregion

        public PCL.ModComp.CompProjectStorage Storage = new PCL.ModComp.CompProjectStorage();
        /// <summary>
    /// 每页展示的结果数量。
    /// </summary>
        public const int PageSize = 40;
        public int Page = 0;

        // 结果 UI 化
        private void Load_OnFinish()
        {
            try
            {
                PCL.ModBase.Log($"[Comp] 开始可视化{TypeNameSpaced}列表，已储藏 {Storage.Results.Count} 个结果，当前在第 {Page + 1} 页");
                // 列表项
                this.PanProjects.Children.Clear();
                for (int i = Math.Min(Page * PageSize, Storage.Results.Count - 1), loopTo = Math.Min((Page + 1) * PageSize - 1, Storage.Results.Count - 1); i <= loopTo; i++)
                    this.PanProjects.Children.Add(Storage.Results[i].ToCompItem(ShowMcVersionDesc: Loader.Input.GameVersion is null, ShowLoaderDesc: Loader.Input.ModLoader == PCL.ModComp.CompLoaderType.Any && (PageType == PCL.ModComp.CompType.Mod || PageType == PCL.ModComp.CompType.ModPack)));
                // 页码
                this.CardPages.Visibility = Storage.Results.Count > 40 || Storage.CurseForgeOffset < Storage.CurseForgeTotal || Storage.ModrinthOffset < Storage.ModrinthTotal ? Visibility.Visible : Visibility.Collapsed;
                this.LabPage.Text = (Page + 1).ToString();
                this.BtnPageFirst.IsEnabled = Page > 1;
                this.BtnPageFirst.Opacity = Page > 1 ? 1d : 0.2d;
                this.BtnPageLeft.IsEnabled = Page > 0;
                this.BtnPageLeft.Opacity = Page > 0 ? 1d : 0.2d;
                bool IsRightEnabled = Storage.Results.Count > PageSize * (Page + 1) || Storage.CurseForgeOffset < Storage.CurseForgeTotal || Storage.ModrinthOffset < Storage.ModrinthTotal; // 由于 WPF 的未知 bug，读取到的 IsEnabled 可能是错误的值（#3319）
                this.BtnPageRight.IsEnabled = IsRightEnabled;
                this.BtnPageRight.Opacity = IsRightEnabled ? 1d : 0.2d;
                // 错误信息
                if (Storage.ErrorMessage is null)
                {
                    this.HintError.Visibility = Visibility.Collapsed;
                }
                else
                {
                    this.HintError.Visibility = Visibility.Visible;
                    this.HintError.Text = Storage.ErrorMessage;
                }
                // 强制返回顶部
                this.ScrollToTop();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"可视化{TypeNameSpaced}列表出错", PCL.ModBase.LogLevel.Feedback);
            }
        }

        // 自动重试
        private void Load_State(object sender, PCL.MyLoading.MyLoadingState state, PCL.MyLoading.MyLoadingState oldState)
        {
            switch (Loader.State)
            {
                case PCL.ModBase.LoadState.Failed:
                    {
                        string ErrorMessage = "";
                        if (Loader.Error is not null)
                            ErrorMessage = Loader.Error.Message;
                        if (ErrorMessage.Contains("不是有效的 json 文件"))
                        {
                            PCL.ModBase.Log($"[Download] 下载的{TypeNameSpaced}列表 json 文件损坏，已自动重试", PCL.ModBase.LogLevel.Debug);
                            ((PCL.MyPageRight)this.Parent).PageLoaderRestart();
                        }

                        break;
                    }
            }
        }

        // 切换页码
        private void BtnPageFirst_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(0);
        }
        private void BtnPageLeft_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(Page - 1);
        }
        private void BtnPageRight_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(Page + 1);
        }
        private void ChangePage(int NewPage)
        {
            this.CardPages.IsEnabled = false;
            Page = NewPage;
            PCL.ModMain.FrmMain.BackToTop();
            PCL.ModBase.Log($"[Download] {TypeName}：切换到第 {Page + 1} 页");
            PCL.ModBase.RunInThread(() =>
        {
            Thread.Sleep(100); // 等待向上滚的动画结束
            PCL.ModBase.RunInUi(() => this.CardPages.IsEnabled = true);
            Loader.Start();
        });
        }

        #region 搜索

        // 搜索按钮
        private void StartNewSearch()
        {
            Page = 0;
            object argInput = (object)LoaderInput();
            if (Loader.ShouldStart(ref argInput))
                Storage = new PCL.ModComp.CompProjectStorage(); // 避免连续搜索两次使得 CompProjectStorage 引用丢失（#1311）
            Loader.Start();
        }
        private void EnterTrigger(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                StartNewSearch();
        }

        // 重置按钮
        private void ResetFilter()
        {
            this.PanSearchBox.Text = "";
            this.TextSearchVersion.Text = "全部 (也可自行输入)";
            this.TextSearchVersion.SelectedIndex = 0;
            this.ComboSearchSource.SelectedIndex = 0;
            this.ComboSearchTag.SelectedIndex = 0;
            this.ComboSearchLoader.SelectedIndex = 0;
            this.ComboSearchShaderLoader.SelectedIndex = 0;
            this.ComboSearchSort.SelectedIndex = 0;
            Loader.LastFinishedTime = 0L; // 要求强制重新开始
        }

        #endregion

        // 安装已有整合包按钮
        private void BtnSearchInstallModPack_Click(object sender, EventArgs e)
        {
            PCL.ModModpack.ModpackInstall();
        }

        /// <summary>
    /// 刷新所有已显示项目的收藏状态
    /// </summary>
        public void RefreshAllFavoriteStatus()
        {
            try
            {
                foreach (var item in this.PanProjects.Children)
                {
                    if (item is MyCompItem)
                    {
                        ((MyCompItem)item).RefreshFavoriteStatus();
                    }
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "刷新收藏状态时出错");
            }
        }

    }
}