using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Controls;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public static class ModMusic
    {

        #region 播放列表

        /// <summary>
    /// 接下来要播放的音乐文件路径。未初始化时为 Nothing。
    /// </summary>
        public static List<string> MusicWaitingList = null;
        /// <summary>
    /// 全部音乐文件路径。未初始化时为 Nothing。
    /// </summary>
        public static List<string> MusicAllList = null;
        /// <summary>
    /// 初始化音乐播放列表。
    /// </summary>
    /// <param name="ForceReload">强制全部重新载入列表。</param>
    /// <param name="PreventFirst">在重载列表时避免让某项成为第一项。</param>
        private static void MusicListInit(bool ForceReload, string PreventFirst = null)
        {
            if (ForceReload)
                MusicAllList = null;
            try
            {
                // 初始化全部可用音乐列表
                if (MusicAllList is null)
                {
                    MusicAllList = new List<string>();
                    Directory.CreateDirectory(ModBase.ExePath + @"PCL\Musics\");
                    foreach (var File in ModBase.EnumerateFiles(ModBase.ExePath + @"PCL\Musics\"))
                    {
                        // 文件夹可能会被加入 .ini 文件夹配置文件、一些乱七八糟的 .jpg 文件啥的
                        string Ext = File.Extension.ToLower();
                        if (new[] { ".ini", ".jpg", ".txt", ".cfg", ".lrc", ".db", ".png" }.Contains(Ext))
                            continue;
                        MusicAllList.Add(File.FullName);
                    }
                }
                // 打乱顺序播放
                MusicWaitingList = Conversions.ToBoolean(ModBase.Setup.Get("UiMusicRandom")) ? RandomUtils.Shuffle(new List<string>(MusicAllList)) : new List<string>(MusicAllList);
                if (PreventFirst is not null && (MusicWaitingList.FirstOrDefault() ?? "") == (PreventFirst ?? ""))
                {
                    // 若需要避免成为第一项的为第一项，则将它放在最后
                    MusicWaitingList.RemoveAt(0);
                    MusicWaitingList.Add(PreventFirst);
                }
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "初始化音乐列表失败", ModBase.LogLevel.Feedback);
            }
        }
        /// <summary>
    /// 获取下一首播放的音乐路径并将其从列表中移除。
    /// 如果没有，可能会返回 Nothing。
    /// </summary>
        private static string DequeueNextMusicAddress()
        {
            string DequeueNextMusicAddressRet = default;
            // 初始化，确保存在音乐
            if (MusicAllList is null || !MusicAllList.Any() || !MusicWaitingList.Any())
                MusicListInit(false);
            // 出列下一个音乐，如果出列结束则生成新列表
            if (MusicWaitingList.Any())
            {
                DequeueNextMusicAddressRet = MusicWaitingList[0];
                MusicWaitingList.RemoveAt(0);
            }
            else
            {
                DequeueNextMusicAddressRet = null;
            }
            if (!MusicWaitingList.Any())
                MusicListInit(false, DequeueNextMusicAddressRet);
            return DequeueNextMusicAddressRet;
        }

        #endregion

        #region UI 控制

        /// <summary>
    /// 刷新背景音乐按钮 UI 与设置页 UI。
    /// </summary>
        private static void MusicRefreshUI()
        {

            // 无背景音乐
            // 有背景音乐

            ModBase.RunInUi(() => { try { if (!MusicAllList.Any()) { ModMain.FrmMain.BtnExtraMusic.Show = false; } else { ModMain.FrmMain.BtnExtraMusic.Show = true; string ToolTipText; if (MusicState == MusicStates.Pause) { ModMain.FrmMain.BtnExtraMusic.Logo = ModBase.Logo.IconPlay; ModMain.FrmMain.BtnExtraMusic.LogoScale = 0.8d; ToolTipText = "已暂停：" + ModBase.GetFileNameWithoutExtentionFromPath(MusicCurrent); if (MusicAllList.Count > 1) { ToolTipText += Constants.vbCrLf + "左键恢复播放，右键播放下一曲。"; } else { ToolTipText += Constants.vbCrLf + "左键恢复播放，右键重新从头播放。"; } } else { ModMain.FrmMain.BtnExtraMusic.Logo = ModBase.Logo.IconMusic; ModMain.FrmMain.BtnExtraMusic.LogoScale = 1; ToolTipText = "正在播放：" + ModBase.GetFileNameWithoutExtentionFromPath(MusicCurrent); if (MusicAllList.Count > 1) { ToolTipText += Constants.vbCrLf + "左键暂停，右键播放下一曲。"; } else { ToolTipText += Constants.vbCrLf + "左键暂停，右键重新从头播放。"; } } ModMain.FrmMain.BtnExtraMusic.ToolTip = ToolTipText; ToolTipService.SetVerticalOffset(ModMain.FrmMain.BtnExtraMusic, ToolTipText.Contains(Constants.vbLf) ? 10 : 16); } if (ModMain.FrmSetupUI is not null) ModMain.FrmSetupUI.MusicRefreshUI(); } catch (Exception ex) { ModBase.Log(ex, "刷新背景音乐 UI 失败", ModBase.LogLevel.Feedback); } });
        }

        /// <summary>
    /// 让音乐在暂停、播放间切换，并显示提示文本。
    /// </summary>
        public static void MusicControlPause()
        {
            if (MusicNAudio is null)
            {
                ModMain.Hint("音乐播放尚未开始！", ModMain.HintType.Critical);
            }
            else
            {
                switch (MusicState)
                {
                    case MusicStates.Pause:
                        {
                            MusicResume();
                            break;
                        }
                    case MusicStates.Play:
                        {
                            MusicPause();
                            break;
                        }

                    default:
                        {
                            ModBase.Log("[Music] 音乐目前为停止状态，已强制尝试开始播放", ModBase.LogLevel.Debug);
                            MusicRefreshPlay(false);
                            break;
                        }
                }
            }
        }

        /// <summary>
    /// 播放下一曲，并显示提示文本。
    /// </summary>
        public static void MusicControlNext()
        {
            if (MusicAllList.Count == 1)
            {
                MusicStartPlay(MusicCurrent);
                ModMain.Hint("重新播放：" + ModBase.GetFileNameFromPath(MusicCurrent), ModMain.HintType.Finish);
            }
            else
            {
                string Address = DequeueNextMusicAddress();
                if (Address is null)
                {
                    ModMain.Hint("没有可以播放的音乐！", ModMain.HintType.Critical);
                }
                else
                {
                    MusicStartPlay(Address);
                    ModMain.Hint("正在播放：" + ModBase.GetFileNameFromPath(Address), ModMain.HintType.Finish);
                }
            }
            MusicRefreshUI();
        }

        #endregion

        #region 主状态控制

        /// <summary>
    /// 获取当前的音乐播放状态。
    /// </summary>
        public static MusicStates MusicState
        {
            get
            {
                if (MusicNAudio is null)
                    return MusicStates.Stop;
                switch (((dynamic)MusicNAudio).PlaybackState)
                {
                    case var @case when Operators.ConditionalCompareObjectEqual(@case, 0, false): // NAudio.Wave.PlaybackState.Stopped
                        {
                            return MusicStates.Stop;
                        }
                    case var case1 when Operators.ConditionalCompareObjectEqual(case1, 2, false): // NAudio.Wave.PlaybackState.Paused
                        {
                            return MusicStates.Pause;
                        }

                    default:
                        {
                            return MusicStates.Play;
                        }
                }
            }
        }
        public enum MusicStates
        {
            Stop,
            Play,
            Pause
        }

        // 重载与开始

        /// <summary>
    /// 重载播放列表并尝试开始播放背景音乐。
    /// </summary>
    /// <param name="ShowHint">是否显示刷新提示。</param>
        public static void MusicRefreshPlay(bool ShowHint, bool IsFirstLoad = false)
        {
            try
            {

                MusicListInit(true);
                if (!MusicAllList.Any())
                {
                    if (MusicNAudio is null)
                    {
                        if (ShowHint)
                            ModMain.Hint("未检测到可用的背景音乐！", ModMain.HintType.Critical);
                    }
                    else
                    {
                        MusicNAudio = null;
                        if (ShowHint)
                            ModMain.Hint("背景音乐已清除！", ModMain.HintType.Finish);
                    }
                }
                else
                {
                    string Address = DequeueNextMusicAddress();
                    if (Address is null)
                    {
                        if (ShowHint)
                            ModMain.Hint("没有可以播放的音乐！", ModMain.HintType.Critical);
                    }
                    else
                    {
                        try
                        {
                            MusicStartPlay(Address, IsFirstLoad);
                            if (ShowHint)
                                ModMain.Hint("背景音乐已刷新：" + ModBase.GetFileNameFromPath(Address), ModMain.HintType.Finish, false);
                        }
                        catch
                        {
                        }
                    }
                }
                MusicRefreshUI();
            }

            catch (Exception ex)
            {
                ModBase.Log(ex, "刷新背景音乐播放失败", ModBase.LogLevel.Feedback);
            }
        }
        /// <summary>
    /// 开始播放音乐。
    /// </summary>
        private static void MusicStartPlay(string Address, bool IsFirstLoad = false)
        {
            if (Address is null)
                return;
            // If _smtc Is Nothing OrElse Not _smtc.IsEnabled Then EnableSMTCSupport()
            ModBase.Log("[Music] 播放开始：" + Address);
            MusicCurrent = Address;
            // UpdateSMTCInfo()
            ModBase.RunInNewThread(() => MusicLoop(IsFirstLoad), "Music", ThreadPriority.BelowNormal);
        }

        // 播放与暂停

        /// <summary>
    /// 暂停音乐播放，返回是否成功切换了状态。
    /// </summary>
        public static bool MusicPause()
        {
            if (MusicState == MusicStates.Play)
            {
                ModBase.RunInThread(() =>
        {
            ModBase.Log("[Music] 已暂停播放");
            MusicNAudio?.Pause();
            // SetSMTCStatus()
            MusicRefreshUI();
        });
                return true;
            }
            else
            {
                ModBase.Log($"[Music] 无需暂停播放，当前状态为 {MusicState}");
                return false;
            }
        }
        /// <summary>
    /// 继续音乐播放，返回是否成功切换了状态。
    /// </summary>
        public static bool MusicResume()
        {
            if (MusicState == MusicStates.Play || !MusicAllList.Any())
            {
                ModBase.Log($"[Music] 无需继续播放，当前状态为 {MusicState}");
                return false;
            }
            else
            {
                ModBase.RunInThread(() =>
        {
            ModBase.Log("[Music] 已恢复播放");
            try
            {
                MusicNAudio?.Play(); // https://github.com/Meloong-Git/PCL/pull/5415#issuecomment-2751135223
            }
            catch
            {
                MusicNAudio?.Stop();
                MusicNAudio?.Play();
            }
            // SetSMTCStatus()
            MusicRefreshUI();
        });
                return true;
            }
        }

        #endregion

        // TODO 基于底层 COM 交互的 WinRT 调用
        /* TODO ERROR: Skipped IfDirectiveTrivia
        #If False
        *//* TODO ERROR: Skipped DisabledTextTrivia
        #Region "SMTC 控件"
            Private ReadOnly _player = If(Environment.OSVersion.Version.ToString().Substring(0, 4) = "10.0", New Playback.MediaPlayer, Nothing)
            Private _smtc As SystemMediaTransportControls = Nothing

            ''' <summary>
            ''' 启用 SMTC 支持
            ''' </summary>
            Public Sub EnableSMTCSupport()
                If Not Environment.OSVersion.Version.ToString().Substring(0, 4) = "10.0" Then
                    Log("[SMTC] 当前系统不支持 SMTC 控件，不进行 SMTC 控件初始化")
                    Exit Sub
                End If
                If Not Setup.Get("UiMusicSMTC") Then
                    Log("[SMTC] 用户已关闭 SMTC 支持，不进行初始化")
                    Exit Sub
                End If
                Log("[SMTC] 初始化 SMTC 支持")
                '初始化
                _player.CommandManager.IsEnabled = False
                _smtc = _player.SystemMediaTransportControls
                _smtc.IsEnabled = True

                '设置可交互性
                _smtc.IsPlayEnabled = True
                _smtc.IsPauseEnabled = True
                _smtc.IsNextEnabled = True
                _smtc.IsPreviousEnabled = False '暂时没有上一首

                '绑定事件处理
                AddHandler _smtc.ButtonPressed, AddressOf _smtc_ButtonPressed
            End Sub

            ''' <summary>
            ''' 关闭 SMTC 支持
            ''' </summary>
            Public Sub DisableSMTCSupport()
                If _smtc IsNot Nothing AndAlso _smtc.IsEnabled Then
                    Log("[SMTC] 移除 SMTC 信息源")
                    _smtc.IsEnabled = False
                    _smtc = Nothing
                Else
                    Log("[SMTC] 未添加 SMTC 信息，无需移除")
                End If
            End Sub

            ''' <summary>
            ''' 更新 SMTC 信息
            ''' </summary>
            Public Async Sub UpdateSMTCInfo()
                If _smtc Is Nothing Then Exit Sub
                Log($"[SMTC] 更新 SMTC 媒体信息，文件路径: {MusicCurrent}")
                Dim Updater = _smtc.DisplayUpdater

                Try
                    Dim File = TagLib.File.Create(MusicCurrent)

                    Updater.AppMediaId = "Plain Craft Launcher 2 CE" '媒体来源信息
                    Updater.Type = MediaPlaybackType.Music '指定媒体类型

                    Dim Artist As String = File.Tag.FirstPerformer
                    Dim AlbumArtist As String = File.Tag.FirstAlbumArtist
                    Dim AlbumTitle As String = File.Tag.Album
                    Dim Title As String = File.Tag.Title
                    Dim Thumbnail = File.Tag.Pictures.FirstOrDefault()

                    If String.IsNullOrEmpty(Artist) Then
                        Artist = ""
                    End If
                    If String.IsNullOrEmpty(AlbumArtist) Then
                        AlbumArtist = Artist
                    End If
                    If String.IsNullOrEmpty(AlbumTitle) Then
                        AlbumTitle = ""
                    End If
                    If String.IsNullOrEmpty(Title) Then
                        Title = ""
                    End If

                    Updater.MusicProperties.Artist = Artist
                    Updater.MusicProperties.AlbumArtist = AlbumArtist
                    Updater.MusicProperties.AlbumTitle = AlbumTitle
                    Updater.MusicProperties.Title = Title

                    If Thumbnail IsNot Nothing Then
                        Dim MemStream As InMemoryRandomAccessStream = New InMemoryRandomAccessStream()
                        Using Writer As New DataWriter(MemStream)
                            Writer.WriteBytes(Thumbnail.Data.Data)
                            Await Writer.StoreAsync()
                            Writer.DetachStream()
                        End Using
                        Dim ThumbailStream = RandomAccessStreamReference.CreateFromStream(MemStream)

                        Updater.Thumbnail = ThumbailStream
                    Else
                        Updater.Thumbnail = Nothing
                    End If
                Catch
                End Try

                '生效设置
                Updater.Update()
            End Sub

            ''' <summary>
            ''' 设置 SMTC 媒体播放状态
            ''' </summary>
            Public Sub SetSMTCStatus()
                If _smtc Is Nothing Then Exit Sub
                If MusicState = MusicStates.Play Then
                    Log("[SMTC] 更新 SMTC 播放状态为：Playing")
                    _smtc.PlaybackStatus = MediaPlaybackStatus.Playing
                ElseIf MusicState = MusicStates.Pause Then
                    Log("[SMTC] 更新 SMTC 播放状态为：Paused")
                    _smtc.PlaybackStatus = MediaPlaybackStatus.Paused
                Else
                    Log("[SMTC] 更新 SMTC 播放状态为：Stopped")
                    _smtc.PlaybackStatus = MediaPlaybackStatus.Stopped
                End If
            End Sub

            ''' <summary>
            ''' 响应 SMTC 交互
            ''' </summary>
            Public Sub _smtc_ButtonPressed(sender As SystemMediaTransportControls, args As SystemMediaTransportControlsButtonPressedEventArgs)
                If _smtc Is Nothing Then Exit Sub
                Select Case args.Button
                    Case SystemMediaTransportControlsButton.Play
                        Log("[SMTC] 收到 SMTC 控件事件，切换播放状态为：Playing")
                        MusicResume()
                        Exit Select
                    Case SystemMediaTransportControlsButton.Pause
                        Log("[SMTC] 收到 SMTC 控件事件，切换播放状态为：Paused")
                        MusicPause()
                        Exit Select
                    Case SystemMediaTransportControlsButton.Next
                        Log("[SMTC] 收到 SMTC 控件事件，切换到下一曲")
                        MusicControlNext()
                        Exit Select
                End Select
            End Sub

            ''' <summary>
            ''' 更新 SMTC 时间线属性
            ''' </summary>
            ''' <param name="CurrentTime">当前播放进度</param>
            ''' <param name="TotalTime">曲目全长</param>
            Public Sub UpdateSMTCTimeline(CurrentTime As TimeSpan, TotalTime As TimeSpan)
                Dim Properties = New SystemMediaTransportControlsTimelineProperties With {
                    .StartTime = TimeSpan.FromSeconds(0),
                    .MinSeekTime = TimeSpan.FromSeconds(0),
                    .Position = CurrentTime,
                    .MaxSeekTime = CurrentTime,
                    .EndTime = TotalTime
                }

                _smtc.UpdateTimelineProperties(Properties)
            End Sub

            ''' <summary>
            ''' 以 700 ms 为刷新间隔的 SMTC 时间线更新
            ''' </summary>
            Public Sub SMTCTimelineUpdater(CurrentWave As NAudio.Wave.WaveOutEvent, Reader As NAudio.Wave.WaveStream)
                If _smtc Is Nothing Then Exit Sub
                RunInNewThread(Sub()
                                   While CurrentWave.Equals(MusicNAudio) AndAlso CurrentWave.PlaybackState = NAudio.Wave.PlaybackState.Playing AndAlso _smtc IsNot Nothing
                                       RunInNewThread(Sub() UpdateSMTCTimeline(Reader.CurrentTime, Reader.TotalTime))
                                       Thread.Sleep(700)
                                   End While
                                   While CurrentWave.Equals(MusicNAudio) AndAlso CurrentWave.PlaybackState = NAudio.Wave.PlaybackState.Paused AndAlso _smtc IsNot Nothing
                                       Thread.Sleep(700)
                                   End While
                                   If Not CurrentWave.Equals(MusicNAudio) Then Exit Sub
                                   SMTCTimelineUpdater(CurrentWave, Reader)
                               End Sub, "SMTC Updater")
            End Sub
        #End Region
        *//* TODO ERROR: Skipped EndIfDirectiveTrivia
        #End If
        */
        /// <summary>
    /// 当前正在播放的 NAudio.Wave.WaveOutEvent。
    /// </summary>
        public static object MusicNAudio = null;
        /// <summary>
    /// 当前播放的音乐地址。
    /// </summary>
        private static string MusicCurrent = "";
        /// <summary>
    /// 在 MusicUuid 不变的前提下，持续播放某地址的音乐，且在播放结束后随机播放下一曲。
    /// </summary>
        private static void MusicLoop(bool IsFirstLoad = false)
        {
            NAudio.Wave.WaveOutEvent CurrentWave = null;
            NAudio.Wave.WaveStream Reader = null;
            try
            {
                // 开始播放
                CurrentWave = new NAudio.Wave.WaveOutEvent();
                MusicNAudio = CurrentWave;
                CurrentWave.DeviceNumber = -1;
                Reader = new NAudio.Wave.AudioFileReader(MusicCurrent);
                CurrentWave.Init(Reader);
                CurrentWave.Play();
                // 第一次打开的暂停
                if (Conversions.ToBoolean(IsFirstLoad && !ModBase.Setup.Get("UiMusicAuto")))
                {
                    CurrentWave.Pause();
                    // EnableSMTCSupport() '启用 SMTC 支持
                    // UpdateSMTCInfo() '更新 SMTC 媒体信息
                }
                // SetSMTCStatus()
                MusicRefreshUI();
                // 停止条件：播放完毕或变化
                int PreviousVolume = 0;
                // SMTCTimelineUpdater(CurrentWave, Reader) '启动 SMTC 时间轴更新
                while (CurrentWave.Equals(MusicNAudio) && !(CurrentWave.PlaybackState == NAudio.Wave.PlaybackState.Stopped))
                {
                    if (Conversions.ToBoolean(Operators.ConditionalCompareObjectNotEqual(ModBase.Setup.Get("UiMusicVolume"), PreviousVolume, false)))
                    {
                        // 更新音量
                        PreviousVolume = Conversions.ToInteger(ModBase.Setup.Get("UiMusicVolume"));
                        CurrentWave.Volume = (float)(PreviousVolume / 1000d);
                    }
                    // 更新进度条
                    double Percent = Reader.CurrentTime.TotalMilliseconds / Reader.TotalTime.TotalMilliseconds;
                    ModBase.RunInUi(() => ModMain.FrmMain.BtnExtraMusic.Progress = Percent);
                    // 检查 SMTC 状态
                    // If Setup.Get("UiMusicSMTC") AndAlso _smtc Is Nothing Then
                    // EnableSMTCSupport()
                    // UpdateSMTCInfo()
                    // SetSMTCStatus()
                    // SMTCTimelineUpdater(CurrentWave, Reader)
                    // End If
                    // If Not Setup.Get("UiMusicSMTC") AndAlso _smtc IsNot Nothing Then DisableSMTCSupport()
                    Thread.Sleep(100);
                }
                // 当前音乐已播放结束，继续下一曲
                if (CurrentWave.PlaybackState == NAudio.Wave.PlaybackState.Stopped && MusicAllList.Any())
                    MusicStartPlay(DequeueNextMusicAddress());
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "播放音乐出现内部错误（" + MusicCurrent + "）", ModBase.LogLevel.Developer);
                if (ex is NAudio.MmException && ex.Message.Contains("AlreadyAllocated"))
                {
                    ModMain.Hint("你的音频设备正被其他程序占用。请在关闭占用的程序后重启 PCL，才能恢复音乐播放功能！", ModMain.HintType.Critical);
                    Thread.Sleep(1000000000);
                }
                if (ex is NAudio.MmException && (ex.Message.Contains("NoDriver") || ex.Message.Contains("BadDeviceId")))
                {
                    ModMain.Hint("由于音频设备变更，音乐播放功能在重启 PCL 后才能恢复！", ModMain.HintType.Critical);
                    Thread.Sleep(1000000000);
                }
                if (ex.Message.Contains("Got a frame at sample rate") || ex.Message.Contains("does not support changes to"))
                {
                    ModMain.Hint("播放音乐失败（" + ModBase.GetFileNameFromPath(MusicCurrent) + "）：PCL 不支持播放音频属性在中途发生变化的音乐", ModMain.HintType.Critical);
                }
                else if (!(MusicCurrent.EndsWithF(".wav", true) || MusicCurrent.EndsWithF(".mp3", true) || MusicCurrent.EndsWithF(".flac", true)) || ex.Message.Contains("0xC00D36C4")) // #5096：不支持给定的 URL 的字节流类型。 (异常来自 HRESULT:0xC00D36C4)
                {
                    ModMain.Hint("播放音乐失败（" + ModBase.GetFileNameFromPath(MusicCurrent) + "）：PCL 可能不支持此音乐格式，请将格式转换为 .wav、.mp3 或 .flac 后再试", ModMain.HintType.Critical);
                }
                else
                {
                    ModBase.Log(ex, "播放音乐失败（" + ModBase.GetFileNameFromPath(MusicCurrent) + "）", ModBase.LogLevel.Hint);
                }
                // 将播放错误的音乐从列表中移除
                MusicAllList.Remove(MusicCurrent);
                MusicWaitingList.Remove(MusicCurrent);
                MusicRefreshUI();
                // 等待 2 秒后继续播放
                Thread.Sleep(2000);
                if (ex is FileNotFoundException)
                {
                    MusicRefreshPlay(true, IsFirstLoad);
                }
                else
                {
                    MusicStartPlay(DequeueNextMusicAddress(), IsFirstLoad);
                }
            }
            finally
            {
                if (CurrentWave is not null)
                    CurrentWave.Dispose();
                if (Reader is not null)
                    Reader.Dispose();
                MusicRefreshUI();
            }
        }

    }
}