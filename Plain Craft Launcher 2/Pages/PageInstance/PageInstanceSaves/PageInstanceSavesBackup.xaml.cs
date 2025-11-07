using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class PageInstanceSavesBackup : PCL.IRefreshable
    {
        public PageInstanceSavesBackup()
        {
            this.Loaded += (_, __) => Init();
        }

        private void IRefreshable_Refresh()
        {
            Refresh();
        }

        void PCL.IRefreshable.Refresh() => IRefreshable_Refresh();
        public void Refresh()
        {
            RefreshList();
        }

        private bool _loaded;
        private void Init()
        {
            this.PanBack.ScrollToHome();

            RefreshList();

            _loaded = true;
            if (_loaded)
                return;

        }

        private void RefreshList()
        {
            try
            {
                this.PanList.Children.Clear();
                List<VersionData> versions;
                using (var snap = new SnapLiteVersionControl(PageInstanceSavesLeft.CurrentSave))
                {
                    versions = snap.GetVersions();
                    if (versions.Any())
                    {
                        this.PanDisplay.Visibility = Visibility.Visible;
                        this.PanEmpty.Visibility = Visibility.Collapsed;
                    }
                    else
                    {
                        this.PanDisplay.Visibility = Visibility.Collapsed;
                        this.PanEmpty.Visibility = Visibility.Visible;
                    }
                }
                if (versions is null || !versions.Any())
                    return;
                foreach (var item in versions)
                {
                    var newItem = new PCL.MyListItem()
                    {
                        Title = item.Name,
                        Info = item.Desc,
                        Tags = new[] { item.Created.ToString() }.ToList()
                    };

                    var btnApply = new PCL.MyIconButton()
                    {
                        Logo = PCL.ModBase.Logo.IconPlayGame,
                        ToolTip = "回到到此快照"
                    };

                    btnApply.Click += () =>
                        {
                            try
                            {
                                if (global::PCL.ModMain.MyMsgBox("确定要应用此备份吗？请确保当前的存档已完成备份或者十分确定不再使用！", Button1: "确定", Button2: "取消") == 2)
                                    return;
                                global::PCL.ModMain.Hint("应用快照中，请勿执行其他操作！");
                                var loaders = new global::System.Collections.Generic.List<global::PCL.ModLoader.LoaderBase>();
                                loaders.Add(new global::PCL.ModLoader.LoaderTask<int, int>("搜寻并应用文件", (global::PCL.ModLoader.LoaderTask<int, int> load) =>
     {
                                    load.Progress = 0.2d;
                                    ;
                                    load.Progress = 1d;
                                }));
                                var loader = new global::PCL.ModLoader.LoaderCombo<int>($"{item.Name} - 备份应用", loaders) { OnStateChanged = global::PCL.ModDownloadLib.LoaderStateChangedHintOnly };
                                loader.Start(1);
                                global::PCL.ModLoader.LoaderTaskbarAdd(loader);
                                global::PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                                global::PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
                            }
                            catch (global::System.Exception ex)
                            {
                                global::PCL.ModBase.Log(ex, "应用快照过程中出现错误", global::PCL.ModBase.LogLevel.Msgbox);
                            }
                        };

                    var btnExport = new PCL.MyIconButton()
                    {
                        Logo = PCL.ModBase.Logo.IconButtonSave,
                        ToolTip = "导出到压缩包"
                    };

                    btnExport.Click += () =>
                        {
                            try
                            {
                                var savePath = SystemDialogs.SelectSaveFile("选择保存备份导出的位置", $"{item.Name}.zip", "压缩文件(*.zip)|*.zip", global::PCL.ModBase.ExePath);
                                if (string.IsNullOrEmpty(savePath))
                                    return;
                                global::PCL.ModMain.Hint("快照导出中，请勿执行其他操作！");
                                var loaders = new global::System.Collections.Generic.List<global::PCL.ModLoader.LoaderBase>();
                                loaders.Add(new global::PCL.ModLoader.LoaderTask<int, int>("制作压缩包", (global::PCL.ModLoader.LoaderTask<int, int> load) =>
    {
                                    load.Progress = 0.2d;
                                    ;
                                    load.Progress = 1d;
                                }));
                                var loader = new global::PCL.ModLoader.LoaderCombo<int>($"{item.Name} - 导出备份", loaders) { OnStateChanged = global::PCL.ModDownloadLib.LoaderStateChangedHintOnly };
                                loader.Start(1);
                                global::PCL.ModLoader.LoaderTaskbarAdd(loader);
                                global::PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                                global::PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
                            }
                            catch (global::System.Exception ex)
                            {
                                global::PCL.ModBase.Log(ex, "备份导出过程中出现错误", global::PCL.ModBase.LogLevel.Msgbox);
                            }
                        };

                    var btnDelete = new PCL.MyIconButton()
                    {
                        Logo = PCL.ModBase.Logo.IconButtonDelete,
                        ToolTip = "删除"
                    };

                    btnDelete.Click += () => { try { if (global::PCL.ModMain.MyMsgBox($"你确定要删除备份 {item.Name} 吗？{global::Microsoft.VisualBasic.Constants.vbCrLf}描述：{item.Desc}{global::Microsoft.VisualBasic.Constants.vbCrLf}创建时间：{item.Created}", "删除确认", "确认", "取消") == 2) return; using (var snap = new SnapLiteVersionControl(global::PCL.PageInstanceSavesLeft.CurrentSave)) { snap.DeleteVersion(item.NodeId); } RefreshList(); global::PCL.ModMain.Hint("已删除！", global::PCL.ModMain.HintType.Finish); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, $"执行删除任务失败"); } };

                    var btnInfo = new PCL.MyIconButton()
                    {
                        Logo = PCL.ModBase.Logo.IconButtonInfo,
                        ToolTip = "信息"
                    };


                    btnInfo.Click += () => { try { global::System.Collections.Generic.List<FileVersionObjects> data; using (var snap = new SnapLiteVersionControl(global::PCL.PageInstanceSavesLeft.CurrentSave)) { data = snap.GetNodeObjects(item.NodeId); } long totalSize = data.Select(x => x.Length).Sum(); global::PCL.ModMain.MyMsgBox($@"描述: {item.Desc}
创建时间: {item.Created}
存档大小: {ByteStream.GetReadableLength(totalSize)} ({data.Count} 个对象)", item.Name); } catch (global::System.Exception ex) { global::PCL.ModBase.Log(ex, $"执行删除任务失败"); } };

                    newItem.Buttons = new[] { btnDelete, btnExport, btnInfo, btnApply };

                    this.PanList.Children.Add(newItem);
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "获取备份信息失败", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        private void BtnCreate_Click()
        {
            try
            {
                string input = PCL.ModMain.MyMsgBoxInput("请输入名称", DefaultInput: $"{DateTime.Now:yyyy/dd/MM-HH:mm:ss}");
                if (input is null)
                    return;
                if (string.IsNullOrWhiteSpace(input))
                    input = null;
                if (PCL.ModMain.MyMsgBox("备份功能不具备热备份功能，请确你没有在使用存档内的任何文件！", "请注意！", "继续", "返回") == 2)
                    return;
                this.BtnCreate.IsEnabled = false;
                PCL.ModMain.Hint("开始备份任务，请勿执行其他操作！");
                var loaders = new List<PCL.ModLoader.LoaderBase>();
                loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("搜寻并制作备份", (PCL.ModLoader.LoaderTask<int, int> load) =>
                    {
                        load.Progress = 0.2d;
                        ;
                        load.Progress = 1d;
                        PCL.ModBase.RunInUi(() => RefreshList());
                    }));
                var loader = new PCL.ModLoader.LoaderCombo<int>($"{input} - 制作备份", (IEnumerable<PCL.ModLoader.LoaderBase>)loaders) { OnStateChanged = ModDownloadLib.LoaderStateChangedHintOnly };
                loader.Start(1);
                PCL.ModLoader.LoaderTaskbarAdd(loader);
                PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
                PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
                this.BtnCreate.IsEnabled = true;
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, $"备份过程中出现错误", PCL.ModBase.LogLevel.Msgbox);
            }
        }

        private void BtnClean_Click()
        {
            if (PCL.ModMain.MyMsgBox("此功能可以清理备份文件中已不再需要的文件，建议在发生备份删除后使用。", "确定使用吗？", "确定", "返回") == 2)
                return;
            var loaders = new List<PCL.ModLoader.LoaderBase>();
            loaders.Add(new PCL.ModLoader.LoaderTask<int, int>("寻找并清理备份文件", (PCL.ModLoader.LoaderTask<int, int> load) =>
                {
                    load.Progress = 0.2d;
                    ;
                    load.Progress = 1d;
                }));
            var loader = new PCL.ModLoader.LoaderCombo<int>($"{PCL.ModBase.GetFolderNameFromPath(PageInstanceSavesLeft.CurrentSave)} - 备份清理", (IEnumerable<PCL.ModLoader.LoaderBase>)loaders) { OnStateChanged = ModDownloadLib.LoaderStateChangedHintOnly };
            loader.Start(1);
            PCL.ModLoader.LoaderTaskbarAdd(loader);
            PCL.ModMain.FrmMain.BtnExtraDownload.ShowRefresh();
            PCL.ModMain.FrmMain.BtnExtraDownload.Ribble();
        }

    }
}