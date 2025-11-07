using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageSetupSystem
    {

        private new bool IsLoaded = false;

        public PageSetupSystem()
        {
            this.Loaded += PageSetupSystem_Loaded;
        }

        private void PageSetupSystem_Loaded(object sender, RoutedEventArgs e)
        {

            // 重复加载部分
            this.PanBack.ScrollToHome();

            // 非重复加载部分
            if (IsLoaded)
                return;
            IsLoaded = true;

            PCL.ModAnimation.AniControlEnabled += 1;
            Reload();
            SliderLoad();
            PCL.ModAnimation.AniControlEnabled -= 1;

        }
        public void Reload()
        {

            // 下载
            this.SliderDownloadThread.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("ToolDownloadThread"));
            this.SliderDownloadSpeed.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("ToolDownloadSpeed"));
            this.ComboDownloadSource.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("ToolDownloadSource"));
            this.ComboDownloadVersion.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("ToolDownloadVersion"));
            this.CheckDownloadAutoSelectVersion.Checked = (bool?)PCL.ModBase.Setup.Get("ToolDownloadAutoSelectVersion");
            this.CheckFixAuthlib.Checked = (bool?)PCL.ModBase.Setup.Get("ToolFixAuthlib");

            // Mod 与整合包
            this.ComboDownloadTranslateV2.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("ToolDownloadTranslateV2"));
            this.ComboDownloadMod.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("ToolDownloadMod"));
            this.ComboModLocalNameStyle.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("ToolModLocalNameStyle"));
            this.CheckDownloadIgnoreQuilt.Checked = (bool?)PCL.ModBase.Setup.Get("ToolDownloadIgnoreQuilt");
            this.CheckDownloadClipboard.Checked = (bool?)PCL.ModBase.Setup.Get("ToolDownloadClipboard");

            // Minecraft 更新提示
            this.CheckUpdateRelease.Checked = (bool?)PCL.ModBase.Setup.Get("ToolUpdateRelease");
            this.CheckUpdateSnapshot.Checked = (bool?)PCL.ModBase.Setup.Get("ToolUpdateSnapshot");

            // 辅助设置
            this.CheckHelpChinese.Checked = (bool?)PCL.ModBase.Setup.Get("ToolHelpChinese");

            // 系统设置
            this.ComboSystemUpdate.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemSystemUpdate"));
            int branch = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemSystemUpdateBranch"));
            this.ComboSystemUpdateBranch.SelectedIndex = branch;
            if (branch == 1)
            {
                this.ComboSystemUpdateBranch.IsEnabled = false;
            }
            else
            {
                this.ComboSystemUpdateBranch.IsEnabled = true;
            }
            this.ComboSystemActivity.SelectedIndex = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemSystemActivity"));
            this.TextSystemCache.Text = Conversions.ToString(PCL.ModBase.Setup.Get("SystemSystemCache"));
            this.CheckSystemDisableHardwareAcceleration.Checked = (bool?)PCL.ModBase.Setup.Get("SystemDisableHardwareAcceleration");
            this.SliderAniFPS.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("UiAniFPS"));
            this.SliderMaxLog.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemMaxLog"));
            this.CheckSystemTelemetry.Checked = (bool?)PCL.ModBase.Setup.Get("SystemTelemetry");

            // 网络
            this.TextSystemHttpProxy.Text = Conversions.ToString(PCL.ModBase.Setup.Get("SystemHttpProxy"));
            this.TextSystemHttpProxyCustomUsername.Text = Conversions.ToString(PCL.ModBase.Setup.Get("SystemHttpProxyCustomUsername"));
            this.TextSystemHttpProxyCustomPassword.Text = Conversions.ToString(PCL.ModBase.Setup.Get("SystemHttpProxyCustomPassword"));
            ((PCL.MyRadioBox)this.FindName($"RadioHttpProxyType{PCL.ModBase.Setup.Get("SystemHttpProxyType")}")).SetChecked(true, false);

            // 调试选项
            this.CheckDebugMode.Checked = (bool?)PCL.ModBase.Setup.Get("SystemDebugMode");
            this.SliderDebugAnim.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemDebugAnim"));
            this.CheckDebugDelay.Checked = (bool?)PCL.ModBase.Setup.Get("SystemDebugDelay");
            this.CheckDebugSkipCopy.Checked = (bool?)PCL.ModBase.Setup.Get("SystemDebugSkipCopy");

        }

        // 初始化
        public void Reset()
        {
            try
            {
                PCL.ModBase.Setup.Reset("ToolDownloadThread");
                PCL.ModBase.Setup.Reset("ToolDownloadSpeed");
                PCL.ModBase.Setup.Reset("ToolDownloadSource");
                PCL.ModBase.Setup.Reset("ToolDownloadVersion");
                PCL.ModBase.Setup.Reset("ToolDownloadTranslateV2");
                PCL.ModBase.Setup.Reset("ToolDownloadIgnoreQuilt");
                PCL.ModBase.Setup.Reset("ToolDownloadClipboard");
                PCL.ModBase.Setup.Reset("ToolDownloadMod");
                PCL.ModBase.Setup.Reset("ToolDownloadAutoSelectVersion");
                PCL.ModBase.Setup.Reset("ToolFixAuthlib");
                PCL.ModBase.Setup.Reset("ToolModLocalNameStyle");
                PCL.ModBase.Setup.Reset("ToolUpdateRelease");
                PCL.ModBase.Setup.Reset("ToolUpdateSnapshot");
                PCL.ModBase.Setup.Reset("ToolHelpChinese");
                PCL.ModBase.Setup.Reset("SystemDebugMode");
                PCL.ModBase.Setup.Reset("SystemDebugAnim");
                PCL.ModBase.Setup.Reset("SystemDebugDelay");
                PCL.ModBase.Setup.Reset("SystemDebugSkipCopy");
                PCL.ModBase.Setup.Reset("SystemSystemCache");
                PCL.ModBase.Setup.Reset("SystemSystemUpdate");
                PCL.ModBase.Setup.Reset("SystemSystemActivity");
                PCL.ModBase.Setup.Reset("SystemDisableHardwareAcceleration");
                PCL.ModBase.Setup.Reset("SystemHttpProxy");
                PCL.ModBase.Setup.Reset("SystemHttpProxyType");
                PCL.ModBase.Setup.Reset("SystemHttpProxyCustomUsername");
                PCL.ModBase.Setup.Reset("SystemHttpProxyCustomPassword");
                PCL.ModBase.Setup.Reset("SystemUseDefaultProxy");
                PCL.ModBase.Setup.Reset("UiAniFPS");

                PCL.ModBase.Log("[Setup] 已初始化启动器页设置");
                PCL.ModMain.Hint("已初始化启动器页设置！", PCL.ModMain.HintType.Finish, false);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "初始化启动器页设置失败", PCL.ModBase.LogLevel.Msgbox);
            }

            Reload();
        }

        // 将控件改变路由到设置改变
        private static void CheckBoxChange(PCL.MyCheckBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Checked);
        }
        private static void SliderChange(PCL.MySlider sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Value);
        }
        private static void ComboChange(PCL.MyComboBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.SelectedIndex);
        }
        private static void TextBoxChange(PCL.MyTextBox sender, object e)
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Text);
        }
        private static void RadioBoxChange(PCL.MyRadioBox sender, object e)
        {
            string[] gotCfg = sender.Tag.ToString().Split("/");
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModBase.Setup.Set(gotCfg[0], int.Parse(gotCfg[1]));
        }

        // 网络
        private void ApplyHttpProxyBtn_OnClicked(object sender, MouseButtonEventArgs e)
        {
            PCL.ModBase.Setup.Set("SystemHttpProxy", this.TextSystemHttpProxy.Text);
            PCL.ModBase.Setup.Set("SystemHttpProxyCustomPassword", this.TextSystemHttpProxyCustomPassword.Text);
            PCL.ModBase.Setup.Set("SystemHttpProxyCustomUsername", this.TextSystemHttpProxyCustomUsername.Text);
        }

        // 滑动条
        private void SliderLoad()
        {
            this.SliderDownloadThread.GetHintText = new Func<object, object>(v => Operators.AddObject(v, 1));
            this.SliderDownloadSpeed.GetHintText = new Func<object, object>(v => { switch (v) { case var @case when Operators.ConditionalCompareObjectLessEqual(@case, 14, false): { return $"{Operators.MultiplyObject(Operators.AddObject(v, 1), 0.1d):F1} M/s"; } case var case1 when Operators.ConditionalCompareObjectLessEqual(case1, 31, false): { return $"{Operators.MultiplyObject(Operators.SubtractObject(v, 11), 0.5d):F1} M/s"; } case var case2 when Operators.ConditionalCompareObjectLessEqual(case2, 41, false): { return Operators.ConcatenateObject(Operators.SubtractObject(v, 21), " M/s"); } default: { return "无限制"; } } });
            this.SliderDebugAnim.GetHintText = new Func<object, object>(v => Conversions.ToBoolean(Operators.ConditionalCompareObjectGreater(v, 29, false)) ? "关闭" : Operators.ConcatenateObject(Math.Round(Operators.AddObject(Operators.DivideObject(v, 10), 0.1d), 1), "x"));
            this.SliderAniFPS.GetHintText = new Func<object, string>(v => $"{Operators.AddObject(v, 1)} FPS");
            // y = 10x + 50 (0 <= x <= 5, 50 <= y <= 100)
            // y = 50x - 150 (5 < x <= 13, 100 < y <= 500)
            // y = 100x - 800 (13 < x <= 28, 500 < y <= 2000)
            this.SliderMaxLog.GetHintText = new Func<object, object>(v => { switch (v) { case var @case when Operators.ConditionalCompareObjectLessEqual(@case, 5, false): { return Operators.AddObject(Operators.MultiplyObject(v, 10), 50); } case var case1 when Operators.ConditionalCompareObjectLessEqual(case1, 13, false): { return Operators.SubtractObject(Operators.MultiplyObject(v, 50), 150); } case var case2 when Operators.ConditionalCompareObjectLessEqual(case2, 28, false): { return Operators.SubtractObject(Operators.MultiplyObject(v, 100), 800); } default: { return "无限制"; } } });
        }
        private void SliderDownloadThread_PreviewChange(object sender, PCL.ModBase.RouteEventArgs e)
        {
            if (this.SliderDownloadThread.Value < 100)
                return;
            if (Conversions.ToBoolean(!PCL.ModBase.Setup.Get("HintDownloadThread")))
            {
                PCL.ModBase.Setup.Set("HintDownloadThread", true);
                PCL.ModMain.MyMsgBox("如果设置过多的下载线程，可能会导致下载时出现非常严重的卡顿。" + Constants.vbCrLf + "一般设置 64 线程即可满足大多数下载需求，除非你知道你在干什么，否则不建议设置更多的线程数！", "警告", "我知道了", IsWarn: true);
            }
        }

        // 硬件加速
        private void Check_DisableHardwareAcceleration(object sender, bool user)
        {
            PCL.ModMain.Hint("此项变更将在重启 PCL 后生效");
        }

        // 调试模式
        private void CheckDebugMode_Change()
        {
            if (PCL.ModAnimation.AniControlEnabled == 0)
                PCL.ModMain.Hint("部分调试信息将在刷新或启动器重启后切换显示！", Log: false);
        }

        // 自动更新
        private void ComboSystemActivity_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (this.ComboSystemActivity.SelectedIndex != 2)
                return;
            if (PCL.ModMain.MyMsgBox("若选择此项，即使在将来出现严重问题时，你也无法获取相关通知。" + Constants.vbCrLf + "例如，如果发现某个版本游戏存在严重 Bug，你可能就会因为无法得到通知而导致无法预知的后果。" + Constants.vbCrLf + Constants.vbCrLf + "一般选择 仅在有重要通知时显示公告 就可以让你尽量不受打扰了。" + Constants.vbCrLf + "除非你在制作服务器整合包，或时常手动更新启动器，否则极度不推荐选择此项！", "警告", "我知道我在做什么", "取消", IsWarn: true) == 2)
            {
                this.ComboSystemActivity.SelectedItem = e.RemovedItems[0];
            }
        }
        private void ComboSystemUpdate_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (this.ComboSystemUpdate.SelectedIndex != 3)
                return;
            if (PCL.ModMain.MyMsgBox("若选择此项，即使在启动器将来出现严重问题时，你也无法获取更新并获得修复。" + Constants.vbCrLf + "例如，如果官方修改了登录方式，从而导致现有启动器无法登录，你可能就会因为无法更新而无法开始游戏。" + Constants.vbCrLf + Constants.vbCrLf + "一般选择 仅在有重大漏洞更新时显示提示 就可以让你尽量不受打扰了。" + Constants.vbCrLf + "除非你在制作服务器整合包，或时常手动更新启动器，否则极度不推荐选择此项！", "警告", "我知道我在做什么", "取消", IsWarn: true) == 2)
            {
                this.ComboSystemUpdate.SelectedItem = e.RemovedItems[0];
            }
        }
        private void ComboSystemUpdateBranch_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PCL.ModAnimation.AniControlEnabled != 0)
                return;
            if (this.ComboSystemUpdateBranch.SelectedIndex != 1)
                return;
            if (PCL.ModMain.MyMsgBox("你正在切换启动器更新通道到 Fast Ring。" + Constants.vbCrLf + "Fast Ring 可以提供下个版本更新内容的预览，但可能会包含未经充分测试的功能，稳定性欠佳。" + Constants.vbCrLf + Constants.vbCrLf + "在升级到 Fast Ring 版本后，只能手动重新下载启动器来切换回 Slow Ring。" + Constants.vbCrLf + "该选项仅推荐具有一定基础知识和能力的用户选择。如果你正在制作整合包，请使用 Slow Ring！", "继续之前...", "我已知晓", "取消", IsWarn: true) == 2)
            {
                this.ComboSystemUpdateBranch.SelectedItem = e.RemovedItems[0];
            }
            else
            {
                PCL.ModSecret.UpdateCheckByButton();
            }
        }
        private void BtnSystemUpdate_Click(object sender, EventArgs e)
        {
            PCL.ModSecret.UpdateCheckByButton();
        }
        private void BtnSystemMirrorChyanKey_Click(object sender, EventArgs e)
        {
            string ret = PCL.ModMain.MyMsgBoxInput("设置 Mirror 酱 CDK", $"Mirror 酱(https://mirrorchyan.com/)是一个付费的第三方应用分发平台，用于提供国内有偿高速下载源{Constants.vbCrLf}这是一项可选服务，不填入 CDK 不影响软件的正常使用。你如果拥有 Mirror 酱的 CDK，可以提供给 PCL-CE，启动器会优先使用他们的高速下载源下载版本更新，同时也能缓解社区公益更新服务器的一些压力……");
            if (ret is null)
                return;
            if (string.IsNullOrWhiteSpace(ret))
            {
                PCL.ModBase.Setup.Reset("SystemMirrorChyanKey");
                PCL.ModMain.Hint("已移除 Mirror 酱 CDK！", PCL.ModMain.HintType.Finish);
            }
            else
            {
                PCL.ModBase.Setup.Set("SystemMirrorChyanKey", ret);
                PCL.ModMain.Hint("设置 Mirror 酱 CDK 成功！", PCL.ModMain.HintType.Finish);
            }
        }
        private void BtnSystemMirrorChyanGetKey_Click(object sender, EventArgs e)
        {
            PCL.ModBase.OpenWebsite("https://mirrorchyan.com/zh/projects?rid=PCL2-CE&source=pcl2ce-app");
        }
        /// <summary>
    /// 启动器是否已经是最新版？
    /// 若返回 Nothing，则代表无更新缓存文件或出错。
    /// </summary>
        public static bool? IsLauncherNewest()
        {
            try
            {
                return PCL.ModSecret.IsVerisonLatest();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "确认启动器更新失败", PCL.ModBase.LogLevel.Feedback);
                return default;
            }
        }

        #region 导出 / 导入设置

        private void BtnSystemSettingExp_Click(object sender, MouseButtonEventArgs e)
        {
            string savePath = SystemDialogs.SelectSaveFile("选择保存位置", "PCL 全局配置.json", "PCL 配置文件(*.json)|*.json", PCL.ModBase.ExePath);
            if (string.IsNullOrWhiteSpace())
                return;
            File.Copy(ConfigService.SharedConfigPath, savePath, true);
            PCL.ModMain.Hint("配置导出成功！", PCL.ModMain.HintType.Finish);
            PCL.ModBase.OpenExplorer(savePath);
        }
        private void BtnSystemSettingImp_Click(object sender, MouseButtonEventArgs e)
        {
            string sourcePath = SystemDialogs.SelectFile("PCL 配置文件(*.json)|*.json", "选择配置文件");
            if (string.IsNullOrWhiteSpace())
                return;
            File.Copy(sourcePath, ConfigService.SharedConfigPath, true);
            PCL.ModMain.MyMsgBox("配置导入成功！请重启 PCL 以应用配置……", Button1: "重启", ForceWait: true);
            Process.Start(new ProcessStartInfo(PCL.ModBase.ExePathWithName));
            PCL.FormMain.EndProgramForce(PCL.ModBase.ProcessReturnValues.Success);
        }

        #endregion

    }
}