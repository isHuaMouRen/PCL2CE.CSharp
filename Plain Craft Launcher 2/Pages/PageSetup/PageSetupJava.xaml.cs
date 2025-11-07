using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageSetupJava
    {

        private bool IsLoad = false;

        private PCL.ModLoader.LoaderTask<bool, List<JavaInfo>> JavaPageLoader;

        public PageSetupJava()
        {
            JavaPageLoader = new PCL.ModLoader.LoaderTask<bool, List<JavaInfo>>("JavaPageLoader", this.Load_GetJavaList);
            this.Loaded += PageSetupLaunch_Loaded;
        }
        private void PageSetupLaunch_Loaded(object sender, RoutedEventArgs e)
        {
            this.PageLoaderInit(this.PanLoad, this.CardLoad, this.PanMain, (FrameworkElement)null, JavaPageLoader, (_) => OnLoadFinished(), this.Load_Input);
        }

        private object Load_Input()
        {
            return false;
        }
        private void Load_GetJavaList(PCL.ModLoader.LoaderTask<bool, List<JavaInfo>> loader)
        {
            if (loader.Input)
            {
                JavaService.JavaManager.ScanJavaAsync().GetAwaiter().GetResult();
            }
            loader.Output = PCL.ModJava.Javas.JavaList;
        }

        private void OnLoadFinished()
        {
            PCL.MyListItem ItemBuilder(JavaInfo J)
            {
                var Item = new PCL.MyListItem();
                string VersionTypeDesc = J.IsJre ? "JRE" : "JDK";
                var VersionNameDesc = J.JavaMajorVersion.ToString();
                Item.Title = $"{VersionTypeDesc} {VersionNameDesc}";

                Item.Info = J.JavaFolder;
                var displayTags = new List<string>();
                string DisplayBits = J.Is64Bit ? "64 Bit" : "32 Bit";
                displayTags.Add(DisplayBits);
                var DisplayBrand = J.Brand.ToString();
                displayTags.Add(DisplayBrand);
                Item.Tags = displayTags;

                Item.Type = PCL.MyListItem.CheckType.RadioBox;
                Item.Check += (object sender, global::PCL.ModBase.RouteEventArgs e) => { if (J.IsEnabled) { global::PCL.ModBase.Setup.Set("LaunchArgumentJavaSelect", J.JavaExePath); } else { global::PCL.ModMain.Hint("请先启用此 Java 后再选择其作为默认 Java"); e.Handled = true; } };
                var BtnOpenFolder = new PCL.MyIconButton();
                BtnOpenFolder.Logo = PCL.ModBase.Logo.IconButtonOpen;
                BtnOpenFolder.ToolTip = "打开";
                BtnOpenFolder.Click += () => global::PCL.ModBase.OpenExplorer(J.JavaFolder);
                var BtnInfo = new PCL.MyIconButton();
                BtnInfo.Logo = PCL.ModBase.Logo.IconButtonInfo;
                BtnInfo.ToolTip = "详细信息";
                BtnInfo.Click += () => global::PCL.ModMain.MyMsgBox($"类型: {VersionTypeDesc}" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"版本: {J.Version.ToString()}" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"架构: {J.JavaArch.ToString()} ({DisplayBits})" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"品牌: {DisplayBrand}" + global::Microsoft.VisualBasic.Constants.vbCrLf + $"位置: {J.JavaFolder}", "Java 信息");
                var BtnEnableSwitch = new PCL.MyIconButton();


                Item.Buttons = new[] { BtnOpenFolder, BtnInfo, BtnEnableSwitch };

                void UpdateEnableStyle(bool IsCurEnable) { if (IsCurEnable) { Item.LabTitle.TextDecorations = (TextDecorationCollection)null; Item.LabTitle.Foreground = PCL.ModSecret.DynamicColors.Color1Brush; BtnEnableSwitch.Logo = PCL.ModBase.Logo.IconButtonDisable; BtnEnableSwitch.ToolTip = "禁用此 Java"; } else { Item.LabTitle.TextDecorations = TextDecorations.Strikethrough; Item.LabTitle.Foreground = PCL.ModSecret.ColorGray4; BtnEnableSwitch.Logo = PCL.ModBase.Logo.IconButtonEnable; BtnEnableSwitch.ToolTip = "启用此 Java"; } };
                BtnEnableSwitch.Click += () => { try { var target = global::PCL.ModJava.Javas.JavaList.Where(x => Operators.ConditionalCompareObjectEqual(x.JavaExePath, J.JavaExePath, false)).First(); if (target.IsEnabled && Operators.ConditionalCompareObjectEqual(global::PCL.ModBase.Setup.Get("LaunchArgumentJavaSelect"), target.JavaExePath, false)) { global::PCL.ModMain.Hint("请先取消选择此 Java 作为默认 Java 后再禁用"); return; } target.IsEnabled = !target.IsEnabled; UpdateEnableStyle(target.IsEnabled); JavaService.SaveToConfig(); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, "调整 Java 启用状态失败", global::PCL.ModBase.LogLevel.Hint); } };
                UpdateEnableStyle(J.IsEnabled);

                return Item;
            };
            this.PanContent.Children.Clear();
            var ItemAuto = new PCL.MyListItem()
            {
                Type = PCL.MyListItem.CheckType.RadioBox,
                Title = "自动选择",
                Info = "Java 选择自动挡，依据游戏需要自动选择合适的 Java"
            };
            ItemAuto.Check += () => global::PCL.ModBase.Setup.Set("LaunchArgumentJavaSelect", "");
            this.PanContent.Children.Add(ItemAuto);
            var CurrentSetJava = PCL.ModBase.Setup.Get("LaunchArgumentJavaSelect");
            foreach (var J in PCL.ModJava.Javas.JavaList)
            {
                var item = ItemBuilder(J);
                this.PanContent.Children.Add(item);
                if (Conversions.ToBoolean(Operators.ConditionalCompareObjectEqual(((dynamic)J).JavaExePath, CurrentSetJava, false)))
                    item.SetChecked(true, false, false);
            }
            if (string.IsNullOrEmpty(Conversions.ToString(CurrentSetJava)))
                ItemAuto.SetChecked(true, false, false);
        }

        private void BtnRefresh_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            JavaPageLoader.Start(true, true);
        }

        private async Task BtnAdd_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            var ret = SystemDialogs.SelectFile("Java 程序(java.exe)|java.exe", "选择 Java 程序");
            if (string.IsNullOrEmpty(ret) || !File.Exists(ret))
                return;
            if (JavaService.JavaManager.HasJava(ret))
            {
                PCL.ModMain.Hint("Java 已经存在，不用再次添加……");
            }
            else
            {
                await Task.Run(() =>
                    {
                        JavaService.JavaManager.Add(ret);
                        JavaService.SaveToConfig();
                    });
                if (JavaService.JavaManager.HasJava(ret))
                {
                    PCL.ModMain.Hint("已添加 Java！", PCL.ModMain.HintType.Finish);
                    JavaPageLoader.Start(true, true);
                }
                else
                {
                    PCL.ModMain.Hint("未能成功将 Java 加入列表中", PCL.ModMain.HintType.Critical);
                }
            }
        }

    }
}