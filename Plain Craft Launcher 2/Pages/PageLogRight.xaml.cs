using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Documents;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageLogRight
    {
        public PageLogRight()
        {
            this.Initialized += (_, __) => Init();
            this.Loaded += PageLogRight_Loaded;
        }
        public void Init()
        {
            this.PanLogCard.Inlines.Clear();
            // TODO(i18n): 文本 @ 标题栏 - 实时日志卡片标题
            this.PanLogCard.Inlines.Add(new Run("实时日志"));
            this.PanLogCard.Inlines.Add(new Run(" | "));
            LabDebug = new Run("0 Debug") { Foreground = PCL.Application.Current.Resources("ColorBrushDebug") };
            this.PanLogCard.Inlines.Add(LabDebug);
            this.PanLogCard.Inlines.Add(new Run(" | "));
            LabInfo = new Run("0 Info") { Foreground = PCL.Application.Current.Resources(PCL.ModSecret.IsDarkMode ? "ColorBrushInfoDark" : "ColorBrushInfo") };
            this.PanLogCard.Inlines.Add(LabInfo);
            this.PanLogCard.Inlines.Add(new Run(" | "));
            LabWarn = new Run("0 Warn") { Foreground = PCL.Application.Current.Resources("ColorBrushWarn") };
            this.PanLogCard.Inlines.Add(LabWarn);
            this.PanLogCard.Inlines.Add(new Run(" | "));
            LabError = new Run("0 Error") { Foreground = PCL.Application.Current.Resources("ColorBrushError") };
            this.PanLogCard.Inlines.Add(LabError);
            this.PanLogCard.Inlines.Add(new Run(" | "));
            LabFatal = new Run("0 Fatal") { Foreground = PCL.Application.Current.Resources("ColorBrushFatal") };
            this.PanLogCard.Inlines.Add(LabFatal);
        }

        private void PageLogRight_Loaded(object sender, RoutedEventArgs e)
        {
            PCL.ModAnimation.AniControlEnabled += 1;
            Reload();
            PCL.ModAnimation.AniControlEnabled -= 1;
        }
        public void Reload()
        {
            // 初始化
            if (PCL.ModMain.FrmLogLeft.CurrentLog is null || PCL.ModMain.FrmLogLeft.CurrentUuid <= 0 || PCL.ModMain.FrmLogLeft.ShownLogs.Count == 0)
            {
                PCL.ModMain.FrmMain.PageChange(PCL.ModMain.FrmMain.PageCurrent);
                return;
            }
            this.PanAllBack.Visibility = Visibility.Visible;
            this.CardOperation.Visibility = Visibility.Visible;
            this.BtnOperationKill.IsEnabled = !PCL.ModMain.FrmLogLeft.CurrentLog.GameProcess.HasExited;
            this.BtnOperationExportStackDump.IsEnabled = !PCL.ModMain.FrmLogLeft.CurrentLog.GameProcess.HasExited & !string.IsNullOrWhiteSpace(PCL.ModMain.FrmLogLeft.CurrentLog.JStackPath);
            this.SliderMaxLog.Value = Conversions.ToInteger(PCL.ModBase.Setup.Get("SystemMaxLog"));
            // y = 10x + 50 (0 <= x <= 5, 50 <= y <= 100)
            // y = 50x - 150 (5 < x <= 13, 100 < y <= 500)
            // y = 100x - 800 (13 < x <= 28, 500 < y <= 2000)
            this.SliderMaxLog.GetHintText = new Func<object, object>(v => { switch (v) { case var @case when Operators.ConditionalCompareObjectLessEqual(@case, 5, false): { return Operators.AddObject(Operators.MultiplyObject(v, 10), 50); } case var case1 when Operators.ConditionalCompareObjectLessEqual(case1, 13, false): { return Operators.SubtractObject(Operators.MultiplyObject(v, 50), 150); } case var case2 when Operators.ConditionalCompareObjectLessEqual(case2, 28, false): { return Operators.SubtractObject(Operators.MultiplyObject(v, 100), 800); } default: { return "无限制"; } } });
            // 绑定日志输出
            this.PanLog.Document = PCL.ModMain.FrmLogLeft.FlowDocuments[PCL.ModMain.FrmLogLeft.CurrentUuid];
            // 绑定事件
            global::PCL.ModMain.FrmLogLeft.CurrentLog.LogOutput += this.OnLogOutput;
            global::PCL.ModMain.FrmLogLeft.CurrentLog.GameExit += this.OnGameExit;
            RefreshLabText();
        }

        private void RefreshLabText()
        {
            // 刷新计数器

            LabFatal.Text = $"{PCL.ModMain.FrmLogLeft.CurrentLog.CountFatal} Fatal";
            LabError.Text = $"{PCL.ModMain.FrmLogLeft.CurrentLog.CountError} Error";
            LabWarn.Text = $"{PCL.ModMain.FrmLogLeft.CurrentLog.CountWarn} Warn";
            LabInfo.Text = $"{PCL.ModMain.FrmLogLeft.CurrentLog.CountInfo} Info";
            LabDebug.Text = $"{PCL.ModMain.FrmLogLeft.CurrentLog.CountDebug} Debug";
        }

        public Run LabDebug = null;
        public Run LabInfo = null;
        public Run LabWarn = null;
        public Run LabError = null;
        public Run LabFatal = null;

        private void OnLogOutput(PCL.ModWatcher.Watcher sender, PCL.ModWatcher.LogOutputEventArgs e)
        {
            PCL.ModBase.RunInUi(() => { if (PCL.ModMain.FrmLogLeft.CurrentLog is not null) { if (this.CheckAutoScroll.Checked == true) this.PanBack.ScrollToBottom(); RefreshLabText(); } });
        }

        #region 卡片按钮
        private void BtnOperationClear_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            PCL.ModMain.FrmLogLeft.FlowDocuments[PCL.ModMain.FrmLogLeft.CurrentUuid].Blocks.Clear();
        }

        private void BtnOperationExport_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            // TODO(i18n): 文本 @ 文件选择弹窗 - 窗口标题 & 类型选择器选项
            string SavePath = SystemDialogs.SelectSaveFile("选择导出位置", $"游戏日志 - {PCL.ModMain.FrmLogLeft.CurrentLog.Version.Name}.log", "游戏日志(*.log)|*.log");
            if (SavePath.Length < 3)
                return;
            File.WriteAllLines(SavePath, PCL.ModMain.FrmLogLeft.CurrentLog.FullLog);
            // TODO(i18n): 文本 @ 左下角提示 - 导出成功提示
            PCL.ModMain.Hint("日志已导出！", PCL.ModMain.HintType.Finish);
            PCL.ModBase.OpenExplorer(SavePath);
        }

        private void BtnOperationKill_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            if (PCL.ModMain.FrmLogLeft.CurrentLog.State <= PCL.ModWatcher.Watcher.MinecraftState.Running)
            {
                PCL.ModMain.FrmLogLeft.CurrentLog.Kill();
                // TODO(i18n): 文本 @ 左下角提示 - 客户端关闭提示
                PCL.ModMain.Hint($"已关闭游戏 {PCL.ModMain.FrmLogLeft.CurrentLog.Version.Name}！", PCL.ModMain.HintType.Finish);
            }
        }

        private void BtnOperationExportStackDump_Click(object sender, PCL.ModBase.RouteEventArgs e)
        {
            string SavePath = SystemDialogs.SelectSaveFile("选择导出位置", $"游戏运行栈 - {DateTime.Now.ToString("G").Replace("/", "-").Replace(":", ".").Replace(" ", "_")}.log", "游戏运行栈(*.log)|*.log");
            if (SavePath.Length < 3)
                return;
            // TODO(i18n): 文本 @ 左下角提示 - 导出运行栈提示
            PCL.ModMain.Hint("正在导出运行栈，请稍等（可能需要 15 秒 ~ 1 分钟）", PCL.ModMain.HintType.Info);
            this.BtnOperationExportStackDump.IsEnabled = false;
            PCL.ModBase.RunInNewThread(() =>
                {
                    var Dump = PCL.ModMain.FrmLogLeft.CurrentLog.ExportStackDump(SavePath);
                    File.WriteAllLines(SavePath, Dump);
                    PCL.ModBase.RunInUi(() =>
     {
         // TODO(i18n): 文本 @ 左下角提示 - 导出运行栈提示
                        PCL.ModMain.Hint("运行栈已导出！", PCL.ModMain.HintType.Finish);
                        this.BtnOperationExportStackDump.IsEnabled = true;
                    });
                    PCL.ModBase.OpenExplorer(SavePath);
                });

        }

        private void OnGameExit()
        {
            PCL.ModBase.RunInUi(() => this.BtnOperationKill.IsEnabled = false);
            PCL.ModBase.RunInUi(() => this.BtnOperationExportStackDump.IsEnabled = false);
        }
        #endregion

        #region 滑动条
        private void SliderMaxLog_ValueChanged(PCL.MySlider sender, bool user)
        {
            PCL.ModBase.Setup.Set(Conversions.ToString(sender.Tag), sender.Value);
            if (PCL.ModMain.FrmSetupSystem is null)
                return;
            PCL.ModMain.FrmSetupSystem.SliderMaxLog.Value = sender.Value;
        }
        #endregion

    }
}