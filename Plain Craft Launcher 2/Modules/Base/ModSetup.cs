using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public class ModSetup : IConfigScope
    {
        #region 基础
        public IEnumerable<string> CheckScope(IReadOnlySet<string> keys)
        {
            MethodInfo[] methods = typeof(ModSetup).GetMethods();
            return methods.Where(@method => keys.Contains(@method.Name)).Select(@method => @method.Name);
        }

        public bool Reset(object argument = null)
        {
            throw new NotSupportedException();
        }

        public bool IsDefault(object argument = null)
        {
            throw new NotSupportedException();
        }

        class _failedMemberConversionMarker1
        {
        }

#error Cannot convert ConstructorBlockSyntax - see comment for details
        /* Cannot convert ConstructorBlockSyntax, CONVERSION ERROR: 值不能为 null。
                参数名: parameterList in 'Public Sub New\r\n  ConfigS...' at character 1020
                   在 Microsoft.CodeAnalysis.CSharp.SyntaxFactory.ConstructorDeclaration(SyntaxList`1 attributeLists, SyntaxTokenList modifiers, SyntaxToken identifier, ParameterListSyntax parameterList, ConstructorInitializerSyntax initializer, BlockSyntax body, ArrowExpressionClauseSyntax expressionBody, SyntaxToken semicolonToken)
                   在 ICSharpCode.CodeConverter.CSharp.DeclarationNodeVisitor.<VisitConstructorBlock>d__98.MoveNext()
                --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                   在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                   在 ICSharpCode.CodeConverter.CSharp.CommentConvertingVisitorWrapper.<ConvertHandledAsync>d__12`1.MoveNext()

                Input:

                    Public Sub New
                        ConfigService.RegisterObserver(Me, New ConfigObserver(
                            Event := ConfigEvent.Changed,
                            Handler := AddressOf OnConfigChanged
                        ))
                    End Sub

                 */
        public void OnConfigChanged(ConfigEventArgs e)
        {
            var @method = typeof(ModSetup).GetMethod(e.Key);
            if (@method is not null)
                @method.Invoke(this, new[] { e.Value ?? GetConfigItem(e.Key).DefaultValueNoType });
        }

        private static ConfigItem GetConfigItem(string key)
        {
            ConfigItem item = default;
            var result = ConfigService.TryGetConfigItemNoType(key, item);
            if (result)
                return item;
            throw new KeyNotFoundException($"配置项 '{key}' 不存在");
        }

        /// <summary>
    /// 改变某个设置项的值。
    /// </summary>
        public void Set(string key, object value, bool forceReload = false, ModMinecraft.McInstance instance = null)
        {
            GetConfigItem(key).SetValueNoType(value, instance?.Path);
        }

        /// <summary>
    /// 应用某个设置项的值。
    /// </summary>
        public object Load(string key, bool forceReload = false, ModMinecraft.McInstance instance = null)
        {
            var value = Get(key, instance);
            var @method = typeof(ModSetup).GetMethod(key);
            if (@method is not null)
                @method.Invoke(this, new[] { value });
            return value;
        }

        /// <summary>
    /// 获取某个设置项的值。
    /// </summary>
        public object Get(string key, ModMinecraft.McInstance instance = null)
        {
            return GetConfigItem(key).GetValueNoType(instance?.Path);
        }

        /// <summary>
    /// 初始化某个设置项的值。
    /// </summary>
        public void Reset(string key, bool forceReload = false, ModMinecraft.McInstance instance = null)
        {
            GetConfigItem(key).Reset(instance?.Path);
        }

        /// <summary>
    /// 获取某个设置项的默认值。
    /// </summary>
        public object GetDefault(string key)
        {
            return GetConfigItem(key).DefaultValueNoType;
        }

        /// <summary>
    /// 某个设置项是否从未被设置过。
    /// </summary>
        public bool IsUnset(string key, ModMinecraft.McInstance instance = null)
        {
            return GetConfigItem(key).IsDefault(instance?.Path);
        }

        #endregion

        #region Launch

        // 切换选择
        public void LaunchInstanceSelect(string Value)
        {
            ModBase.Log("[Setup] 当前选择的 Minecraft 版本：" + Value);
            ModBase.WriteIni(ModMinecraft.PathMcFolder + "PCL.ini", "Version", ModMinecraft.McInstanceCurrent == null ? "" : ModMinecraft.McInstanceCurrent.Name);
        }
        public void LaunchFolderSelect(string Value)
        {
            ModBase.Log("[Setup] 当前选择的 Minecraft 文件夹：" + Value.ToString().Replace("$", ModBase.ExePath));
            ModMinecraft.PathMcFolder = Value.ToString().Replace("$", ModBase.ExePath);
        }

        // 游戏内存
        public void LaunchRamType(int Type)
        {
            if (ModMain.FrmSetupLaunch is null)
                return;
            ModMain.FrmSetupLaunch.RamType(Type);
        }

        #endregion

        #region Tool

        public void ToolDownloadThread(int Value)
        {
            ModNet.NetTaskThreadLimit = Value + 1;
        }
        public void ToolDownloadSpeed(int Value)
        {
            if (Value <= 14)
            {
                ModNet.NetTaskSpeedLimitHigh = (long)Math.Round((Value + 1) * 0.1d * 1024d * 1024d);
            }
            else if (Value <= 31)
            {
                ModNet.NetTaskSpeedLimitHigh = (long)Math.Round((Value - 11) * 0.5d * 1024d * 1024d);
            }
            else if (Value <= 41)
            {
                ModNet.NetTaskSpeedLimitHigh = (Value - 21) * 1024 * 1024L;
            }
            else
            {
                ModNet.NetTaskSpeedLimitHigh = -1;
            }
        }

        #endregion

        #region UI

        // 启动器
        public void UiLauncherTransparent(int Value)
        {
            ModMain.FrmMain.Opacity = Value / 1000d + 0.4d;
        }
        public void UiLauncherTheme(int Value)
        {
            ModSecret.ThemeRefresh(Value);
        }
        public void UiBackgroundColorful(bool Value)
        {
            ModSecret.ThemeRefresh();
        }

        public void UiLockWindowSize(bool Value)
        {
            if (Value)
            {
                ModMain.FrmMain.RemoveResizer();
            }
            else
            {
                ModMain.FrmMain.AddResizer();
            }
        }

        // 视频背景
        public void UiAutoPauseVideo(bool Value)
        {
            if (Value == false)
            {
                ModVideoBack.ForcePlay = true;
                ModVideoBack.VideoPlay();
            }
            else
            {
                ModVideoBack.ForcePlay = false;
                if (ModVideoBack.IsGaming == true)
                    ModVideoBack.VideoPause();
            }
        }
        // 背景图片
        public void UiBackgroundOpacity(int Value)
        {
            ModMain.FrmMain.ImgBack.Opacity = Value / 1000d;
        }
        public void UiBackgroundBlur(int Value)
        {
            if (Value == 0)
            {
                ModMain.FrmMain.ImgBack.Effect = (object)null;
            }
            else
            {
                ModMain.FrmMain.ImgBack.Effect = new BlurEffect() { Radius = Value + 1 };
            }
            ModMain.FrmMain.ImgBack.Margin = new Thickness(-(Value + 1) / 1.8d);
        }
        public void UiBackgroundSuit(int Value)
        {
            if (ModMain.FrmMain.ImgBack.Background == null)
                return;
            double Width = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Width;
            double Height = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Height;
            if (Value == 0)
            {
                // 智能：当图片较小时平铺，较大时适应
                if (Width < ModMain.FrmMain.PanMain.ActualWidth / 2 && Height < ModMain.FrmMain.PanMain.ActualHeight / 2)
                {
                    Value = 4; // 平铺
                }
                else
                {
                    Value = 2;
                } // 适应
            } ((ImageBrush)ModMain.FrmMain.ImgBack.Background).TileMode = TileMode.None;
            ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Viewport = new Rect(0d, 0d, 1d, 1d);
            ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ViewportUnits = BrushMappingMode.RelativeToBoundingBox;
            switch (Value)
            {
                case 1: // 居中
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Center;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Center;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.None;
                        ModMain.FrmMain.ImgBack.Width = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Width;
                        ModMain.FrmMain.ImgBack.Height = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Height;
                        break;
                    }
                case 2: // 适应
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Stretch;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Stretch;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.UniformToFill;
                        ModMain.FrmMain.ImgBack.Width = double.NaN;
                        ModMain.FrmMain.ImgBack.Height = double.NaN;
                        break;
                    }
                case 3: // 拉伸
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Stretch;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Stretch;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.Fill;
                        ModMain.FrmMain.ImgBack.Width = double.NaN;
                        ModMain.FrmMain.ImgBack.Height = double.NaN;
                        break;
                    }
                case 4: // 平铺
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Stretch;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Stretch;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.None;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).TileMode = TileMode.Tile;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Viewport = new Rect(0, 0, ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Width, ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Height);
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ViewportUnits = BrushMappingMode.Absolute;
                        ModMain.FrmMain.ImgBack.Width = double.NaN;
                        ModMain.FrmMain.ImgBack.Height = double.NaN;
                        break;
                    }
                case 5: // 左上
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Left;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Top;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.None;
                        ModMain.FrmMain.ImgBack.Width = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Width;
                        ModMain.FrmMain.ImgBack.Height = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Height;
                        break;
                    }
                case 6: // 右上
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Right;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Top;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.None;
                        ModMain.FrmMain.ImgBack.Width = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Width;
                        ModMain.FrmMain.ImgBack.Height = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Height;
                        break;
                    }
                case 7: // 左下
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Left;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Bottom;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.None;
                        ModMain.FrmMain.ImgBack.Width = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Width;
                        ModMain.FrmMain.ImgBack.Height = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Height;
                        break;
                    }
                case 8: // 右下
                    {
                        ModMain.FrmMain.ImgBack.HorizontalAlignment = HorizontalAlignment.Right;
                        ModMain.FrmMain.ImgBack.VerticalAlignment = VerticalAlignment.Bottom;
                        ((ImageBrush)ModMain.FrmMain.ImgBack.Background).Stretch = Stretch.None;
                        ModMain.FrmMain.ImgBack.Width = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Width;
                        ModMain.FrmMain.ImgBack.Height = ((ImageBrush)ModMain.FrmMain.ImgBack.Background).ImageSource.Height;
                        break;
                    }
            }
        }

        // 字体
        public void UiFont(string value)
        {
            try
            {
                ModBase.SetLaunchFont(value);
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "字体加载失败", ModBase.LogLevel.Hint);
            }
        }

        // 主页
        public void UiCustomType(int Value)
        {
            if (ModMain.FrmSetupUI is null)
                return;
            switch (Value)
            {
                case 0: // 无
                    {
                        ModMain.FrmSetupUI.PanCustomPreset.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.PanCustomLocal.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.PanCustomNet.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.HintCustom.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.HintCustomWarn.Visibility = Visibility.Collapsed;
                        break;
                    }
                case 1: // 本地
                    {
                        ModMain.FrmSetupUI.PanCustomPreset.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.PanCustomLocal.Visibility = Visibility.Visible;
                        ModMain.FrmSetupUI.PanCustomNet.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.HintCustom.Visibility = Visibility.Visible;
                        ModMain.FrmSetupUI.HintCustomWarn.Visibility = Conversions.ToBoolean(ModBase.Setup.Get("HintCustomWarn")) ? Visibility.Collapsed : Visibility.Visible;
                        ModMain.FrmSetupUI.HintCustom.Text = $"从 PCL 文件夹下的 Custom.xaml 读取主页内容。{Constants.vbCrLf}你可以手动编辑该文件，向主页添加文本、图片、常用网站、快捷启动等功能。";
                        ModMain.FrmSetupUI.HintCustom.EventType = "";
                        ModMain.FrmSetupUI.HintCustom.EventData = "";
                        break;
                    }
                case 2: // 联网
                    {
                        ModMain.FrmSetupUI.PanCustomPreset.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.PanCustomLocal.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.PanCustomNet.Visibility = Visibility.Visible;
                        ModMain.FrmSetupUI.HintCustom.Visibility = Visibility.Visible;
                        ModMain.FrmSetupUI.HintCustomWarn.Visibility = Conversions.ToBoolean(ModBase.Setup.Get("HintCustomWarn")) ? Visibility.Collapsed : Visibility.Visible;
                        ModMain.FrmSetupUI.HintCustom.Text = $"从指定网址联网获取主页内容。服主也可以用于动态更新服务器公告。{Constants.vbCrLf}如果你制作了稳定运行的联网主页，可以点击这条提示投稿，若合格即可加入预设！";
                        ModMain.FrmSetupUI.HintCustom.EventType = "打开网页";
                        ModMain.FrmSetupUI.HintCustom.EventData = "https://github.com/Meloong-Git/PCL/discussions/2528";
                        break;
                    }
                case 3: // 预设
                    {
                        ModMain.FrmSetupUI.PanCustomPreset.Visibility = Visibility.Visible;
                        ModMain.FrmSetupUI.PanCustomLocal.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.PanCustomNet.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.HintCustom.Visibility = Visibility.Collapsed;
                        ModMain.FrmSetupUI.HintCustomWarn.Visibility = Visibility.Collapsed;
                        break;
                    }
            }
            ModMain.FrmSetupUI.CardCustom.TriggerForceResize();
        }
        // 颜色模式
        public void UiDarkMode(int Value)
        {
            if (Value == 0)
            {
                ModSecret.IsDarkMode = false;
            }
            else if (Value == 1)
            {
                ModSecret.IsDarkMode = true;
            }
            else
            {
                ModSecret.IsDarkMode = SystemTheme.IsSystemInDarkMode();
            }
            ModSecret.ThemeRefresh();
        }
        // 高级材质
        public void UiBlur(bool Value)
        {
            ModMain.FrmSetupUI.PanBlurValue.Visibility = Value ? Visibility.Visible : Visibility.Collapsed;
            if (Value)
            {
                UiBlurValue(Conversions.ToInteger(ModBase.Setup.Get("UiBlurValue")));
            }
            else
            {
                UiBlurValue(0);
            }
        }
        public void UiBlurValue(int Value)
        {
            PCL.Application.Current.Resources("BlurRadius") = Value * 1.0d;
        }
        public void UiBlurSamplingRate(int Value)
        {
            PCL.Application.Current.Resources("BlurSamplingRate") = Value * 0.01d;
        }
        public void UiBlurType(int Value)
        {
            PCL.Application.Current.Resources("BlurType") = (KernelType)Value;
        }
        // 顶部栏
        public void UiLogoType(int Value)
        {
            switch (Value)
            {
                case 0: // 无
                    {
                        ModMain.FrmMain.ShapeTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.LabTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.ImageTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.CELogo.Visibility = Visibility.Collapsed;
                        if (!(ModMain.FrmSetupUI == null))
                        {
                            ModMain.FrmSetupUI.CheckLogoLeft.Visibility = Visibility.Visible;
                            ModMain.FrmSetupUI.PanLogoText.Visibility = Visibility.Collapsed;
                            ModMain.FrmSetupUI.PanLogoChange.Visibility = Visibility.Collapsed;
                        }

                        break;
                    }
                case 1: // 默认
                    {
                        ModMain.FrmMain.ShapeTitleLogo.Visibility = Visibility.Visible;
                        ModMain.FrmMain.LabTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.ImageTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.CELogo.Visibility = Visibility.Visible;
                        if (!(ModMain.FrmSetupUI == null))
                        {
                            ModMain.FrmSetupUI.CheckLogoLeft.Visibility = Visibility.Collapsed;
                            ModMain.FrmSetupUI.PanLogoText.Visibility = Visibility.Collapsed;
                            ModMain.FrmSetupUI.PanLogoChange.Visibility = Visibility.Collapsed;
                        }

                        break;
                    }
                case 2: // 文本
                    {
                        ModMain.FrmMain.ShapeTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.LabTitleLogo.Visibility = Visibility.Visible;
                        ModMain.FrmMain.ImageTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.CELogo.Visibility = Visibility.Visible;
                        if (!(ModMain.FrmSetupUI == null))
                        {
                            ModMain.FrmSetupUI.CheckLogoLeft.Visibility = Visibility.Collapsed;
                            ModMain.FrmSetupUI.PanLogoText.Visibility = Visibility.Visible;
                            ModMain.FrmSetupUI.PanLogoChange.Visibility = Visibility.Collapsed;
                        }
                        ModBase.Setup.Load("UiLogoText", true);
                        break;
                    }
                case 3: // 图片
                    {
                        ModMain.FrmMain.ShapeTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.LabTitleLogo.Visibility = Visibility.Collapsed;
                        ModMain.FrmMain.ImageTitleLogo.Visibility = Visibility.Visible;
                        ModMain.FrmMain.CELogo.Visibility = Visibility.Visible;
                        if (!(ModMain.FrmSetupUI == null))
                        {
                            ModMain.FrmSetupUI.CheckLogoLeft.Visibility = Visibility.Collapsed;
                            ModMain.FrmSetupUI.PanLogoText.Visibility = Visibility.Collapsed;
                            ModMain.FrmSetupUI.PanLogoChange.Visibility = Visibility.Visible;
                        }
                        try
                        {
                            ModMain.FrmMain.ImageTitleLogo.Source = ModBase.ExePath + @"PCL\Logo.png";
                        }
                        catch (Exception ex)
                        {
                            ModMain.FrmMain.ImageTitleLogo.Source = (object)null;
                            ModBase.Log(ex, "显示标题栏图片失败", ModBase.LogLevel.Msgbox);
                        }

                        break;
                    }
            }
            ModBase.Setup.Load("UiLogoLeft", true);
            if (!(ModMain.FrmSetupUI == null))
                ModMain.FrmSetupUI.CardLogo.TriggerForceResize();
        }
        public void UiLogoText(string Value)
        {
            ModMain.FrmMain.LabTitleLogo.Text = Value;
        }
        public void UiLogoLeft(bool Value)
        {
            ModMain.FrmMain.PanTitleMain.ColumnDefinitions(0).Width = new GridLength(Value && Operators.ConditionalCompareObjectEqual(ModBase.Setup.Get("UiLogoType"), 0, false) ? 0 : 1, GridUnitType.Star);
        }

        // 功能隐藏
        public void UiHiddenPageLink(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenPageDownload(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenPageSetup(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenPageOther(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenFunctionSelect(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenFunctionModUpdate(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenFunctionHidden(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenSetupLaunch(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenSetupUi(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenSetupSystem(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenOtherHelp(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenOtherFeedback(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenOtherVote(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenOtherAbout(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenOtherTest(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionEdit(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionExport(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionSave(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionScreenshot(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionMod(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionResourcePack(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionShader(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }
        public void UiHiddenVersionSchematic(bool Value)
        {
            PCL.PageSetupUI.HiddenRefresh();
        }


        #endregion

        #region System

        // 调试选项
        public void SystemDebugMode(bool Value)
        {
            ModBase.ModeDebug = Value;
        }
        public void SystemDebugAnim(int Value)
        {
            ModAnimation.AniSpeed = Value >= 30 ? 200d : ModBase.MathClamp(Value * 0.1d + 0.1d, 0.1d, 3d);
        }

        public void SystemHttpProxy(string value)
        {
            try
            {
                HttpProxyManager.Instance.CustomProxyAddress = new Uri(value);
            }
            catch (Exception ex)
            {
            }
        }

        public void SystemHttpProxyType(int value)
        {
            HttpProxyManager.Instance.Mode = Enum.Parse(typeof(HttpProxyManager.ProxyMode), value);
        }

        public void SystemHttpProxyCustomUsername(string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                string password = Conversions.ToString(ModBase.Setup.Get("SystemHttpProxyCustomPassword"));
                HttpProxyManager.Instance.Credentials = new NetworkCredential(value, password);
            }
            else
            {
                HttpProxyManager.Instance.Credentials = (object)null;
            }
        }

        public void SystemHttpProxyCustomPassword(string value)
        {
            string username = Conversions.ToString(ModBase.Setup.Get("SystemHttpProxyCustomUsername"));
            if (!string.IsNullOrEmpty(username))
            {
                HttpProxyManager.Instance.Credentials = new NetworkCredential(username, value);
            }
            else
            {
                HttpProxyManager.Instance.Credentials = (object)null;
            }
        }

        #endregion

        #region Version

        // 游戏内存
        public void VersionRamType(int Type)
        {
            if (ModMain.FrmInstanceSetup is null)
                return;
            ModMain.FrmInstanceSetup.RamType(Type);
        }

        // 服务器
        public void VersionServerLogin(int Type)
        {
            if (ModMain.FrmInstanceSetup is null)
                return;
            // 为第三方登录清空缓存以更新描述
            ModBase.WriteIni(ModMinecraft.PathMcFolder + "PCL.ini", "InstanceCache", "");
            if (PCL.PageInstanceLeft.Instance is null)
                return;
            PCL.PageInstanceLeft.Instance = new ModMinecraft.McInstance(PCL.PageInstanceLeft.Instance.Name).Load();
            ModLoader.LoaderFolderRun(ModMinecraft.McInstanceListLoader, ModMinecraft.PathMcFolder, ModLoader.LoaderFolderRunType.ForceRun, MaxDepth: 1, ExtraPath: @"versions\");
        }

        #endregion
    }
}