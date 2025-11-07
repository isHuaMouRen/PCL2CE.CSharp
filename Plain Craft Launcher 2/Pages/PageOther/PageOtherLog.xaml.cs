using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageOtherLog
    {
        public PageOtherLog()
        {
            this.Loaded += PageOtherLog_Loaded;
        }
        private void PageOtherLog_Loaded(object sender, RoutedEventArgs e)
        {
            // 重复加载部分
            this.PanBack.ScrollToHome();
            LoadList();
            // 非重复加载部分
            if (this.IsLoaded)
                return;

        }

        private static string LogDirectory
        {
            get
            {
                return LogService.Logger.Configuration.StoreFolder;
            }
        }

        private static List<string> CurrentLogs
        {
            get
            {
                var logs = LogService.Logger.LogFiles;
                return logs.ConvertAll(item => System.IO.Path.GetFullPath(Conversions.ToString(item)));
            }
        }

        public void LoadList()
        {
            this.PanList.Children.Clear();
            var current = CurrentLogs;
            foreach (var item in Directory.GetFiles(LogDirectory))
            {
                string fullPath = System.IO.Path.GetFullPath(item);
                string title = System.IO.Path.GetFileName(item);
                if (title.StartsWith("Launch"))
                {
                    title = title.Substring(7, title.Length - 11);
                    DateTime dt;
                    bool r = DateTime.TryParseExact(title, "yyyy-M-d-HHmmssfff", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
                    if (r)
                        title = dt.ToString("yyyy 年 M 月 d 日 HH:mm:ss.fff");
                    if (current.Any(log => log.Equals(fullPath)))
                        title = title + " (当前)";
                }
                else if (title.StartsWith("LastPending"))
                {
                    title = title.Substring(11, title.Length - 15);
                    if (title.Length > 1)
                    {
                        title = "临时存储的日志 (" + title.Substring(1) + ")";
                    }
                    else
                    {
                        title = "临时存储的未输出日志";
                    }
                }
                var ele = new PCL.MyListItem()
                {
                    Type = PCL.MyListItem.CheckType.Clickable,
                    Title = title,
                    Info = fullPath,
                    Tag = fullPath
                };
                ele.Click += (sender, e) =>
    {
        global::PCL.MyListItem s = (global::PCL.MyListItem)sender;
        string @file = Conversions.ToString(s.Tag);
        Basics.OpenPath(@file);
    };
                this.PanList.Children.Add(ele);
            }
        }

        private static void ExportLog(IEnumerable<string> sourceFiles)
        {
            const string filter = "PCL CE 日志压缩包|*.zip";
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string baseName = "PCL_CE_Logs_" + DateTime.Now.ToString("yyyyMMddHHmmss");
            string tempDirName = baseName + ".tmp";
            string fileName = baseName + ".zip";
            var selectedPath = SystemDialogs.SelectSaveFile("导出日志文件", fileName, filter, desktopPath);
            if (string.IsNullOrEmpty(selectedPath))
                return;
            try
            {
                Directory.CreateDirectory(tempDirName);
                if (File.Exists(selectedPath))
                    File.Delete(selectedPath);
                using (var zip = ZipFile.Open(selectedPath, ZipArchiveMode.Create))
                {
                    foreach (var item in sourceFiles)
                    {
                        string itemFileName = System.IO.Path.GetFileName(item);
                        string tempPath = System.IO.Path.Combine(tempDirName, itemFileName);
                        File.Copy(item, tempPath);
                        zip.CreateEntryFromFile(tempPath, itemFileName, CompressionLevel.Fastest);
                        File.Delete(tempPath);
                    }
                }
                PCL.ModMain.Hint("日志保存成功！", PCL.ModMain.HintType.Finish);
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "日志保存失败", PCL.ModBase.LogLevel.Hint);
            }
            finally
            {
                if (Directory.Exists(tempDirName))
                    Directory.Delete(tempDirName);
            }
        }

        private void ButtonOpenDir_OnClick(object sender, MouseButtonEventArgs e)
        {
            Basics.OpenPath(LogDirectory);
        }

        private void ButtonClean_OnClick(object sender, MouseButtonEventArgs e)
        {
            int r = PCL.ModMain.MyMsgBox("是否删除所有历史日志？", "清理历史日志", "确定", "取消", IsWarn: true);
            if (r != 1)
                return;
            var currentSet = new HashSet<string>(CurrentLogs);
            foreach (var item in Directory.GetFiles(LogDirectory))
            {
                if (!currentSet.Contains(item))
                    File.Delete(item);
            }
            PCL.ModMain.Hint("清理日志文件成功！", PCL.ModMain.HintType.Finish);
            LoadList();
        }

        private void ButtonExportAll_OnClick(object sender, MouseButtonEventArgs e)
        {
            ExportLog(Directory.GetFiles(LogDirectory));
        }

        private void ButtonExport_OnClick(object sender, MouseButtonEventArgs e)
        {
            string[] pendingLogs = Array.FindAll(Directory.GetFiles(LogDirectory), s => s.IsMatch(RegexPatterns.LastPendingLogPath));
            ExportLog(CurrentLogs.Concat(pendingLogs));
        }
    }
}