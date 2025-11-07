using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using Microsoft.VisualBasic;
using Microsoft.VisualBasic.CompilerServices;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public static class ModMain
    {

        #region 弹出提示

        /// <summary>
    /// 提示信息的种类。
    /// </summary>
        public enum HintType
        {
            /// <summary>
        /// 信息，通常是蓝色的“i”。
        /// </summary>
        /// <remarks></remarks>
            Info,
            /// <summary>
        /// 已完成，通常是绿色的“√”。
        /// </summary>
        /// <remarks></remarks>
            Finish,
            /// <summary>
        /// 错误，通常是红色的“×”。
        /// </summary>
        /// <remarks></remarks>
            Critical
        }
        private struct HintMessage
        {
            public string Text;
            public HintType Type;
            public bool Log;
        }

        /// <summary>
    /// 等待弹出的提示列表。以 {String, HintType, Log As Boolean} 形式存储为数组。
    /// </summary>
        private static ModBase.SafeList<HintMessage> HintWaiting = HintWaiting ?? new ModBase.SafeList<HintMessage>();
        /// <summary>
    /// 在窗口左下角弹出提示文本。
    /// </summary>
        public static void Hint(string Text, HintType Type = HintType.Info, bool Log = true)
        {
            if (HintWaiting is null)
                HintWaiting = new ModBase.SafeList<HintMessage>();
            HintWaiting.Add(new HintMessage() { Text = Text ?? "", Type = Type, Log = Log });
        }

        private static void HintTick()
        {
            try
            {

                // Tag 存储了：{ 是否可以重用, Uuid }
                if (!HintWaiting.Any())
                    return;
                while (HintWaiting.Any())
                {
                    // '清除空提示
                    // If IsNothing(HintWaiting(0)) OrElse IsNothing(HintWaiting(0)(0)) Then
                    // HintWaiting.RemoveAt(0)
                    // Continue Do
                    // End If
                    var CurrentHint = HintWaiting[0];
                    // 去回车
                    CurrentHint.Text = CurrentHint.Text.Replace(Constants.vbCrLf, " ").Replace(Constants.vbCr, " ").Replace(Constants.vbLf, " ");
                    // 超量提示直接忽略
                    if (FrmMain.PanHint.Children.Count >= 20)
                        goto EndHint;
                    // 检查是否有重复提示
                    Border DoubleStack = null;
                    foreach (Border stack in FrmMain.PanHint.Children)
                    {
                        if (Conversions.ToBoolean(stack.Tag(0) && (((TextBlock)stack.Child).Text ?? "") == (CurrentHint.Text ?? "")))
                            DoubleStack = stack;
                    }
                    // 获取渐变颜色
                    ModBase.MyColor TargetColor0, TargetColor1;
                    double Percent = 0.3d;
                    switch (CurrentHint.Type)
                    {
                        case HintType.Info:
                            {
                                TargetColor0 = new ModBase.MyColor(215d, 37d, 155d, 252d);
                                TargetColor1 = new ModBase.MyColor(215d, 10d, 142d, 252d);
                                break;
                            }
                        case HintType.Finish:
                            {
                                TargetColor0 = new ModBase.MyColor(215d, 33d, 177d, 33d);
                                TargetColor1 = new ModBase.MyColor(215d, 29d, 160d, 29d); // HintType.Critical
                                break;
                            }

                        default:
                            {
                                TargetColor0 = new ModBase.MyColor(215d, 255d, 53d, 11d);
                                TargetColor1 = new ModBase.MyColor(215d, 255d, 43d, 0d);
                                break;
                            }
                    }
                    if (!(DoubleStack == null))
                    {
                        // 有重复提示，且该提示的进入动画已播放
                        if (!ModAnimation.AniIsRun(Conversions.ToString(Operators.ConcatenateObject("Hint Show ", DoubleStack.Tag(1)))))
                        {
                            ModAnimation.AniStop(Conversions.ToString(Operators.ConcatenateObject("Hint Hide ", DoubleStack.Tag(1))));
                            double Delay = (800d + ModBase.MathClamp(CurrentHint.Text.Length, 5d, 23d) * 180d) * ModAnimation.AniSpeed;
                            AniStart(new[] {
                            ModAnimation.AaX(DoubleStack, -12 - DoubleStack.Margin.Left, 50, Ease: new ModAnimation.AniEaseOutFluent()),
                            ModAnimation.AaX(DoubleStack, -8, 50, 50, new ModAnimation.AniEaseInFluent()),
                            ModAnimation.AaX(DoubleStack, 8d, 50, 100, new ModAnimation.AniEaseOutFluent()),
                            ModAnimation.AaX(DoubleStack, -8, 50, 150, new ModAnimation.AniEaseInFluent()),
                            ModAnimation.AaDouble(i =>
                                {
                                         Percent = Conversions.ToDouble(Percent + i);
                                         LinearGradientBrush Gradient = (LinearGradientBrush)DoubleStack.Background;
                                         Gradient.GradientStops[0].Color = TargetColor0 * Percent + new ModBase.MyColor(255d, 255d, 255d) * (1d - Percent);
                                         Gradient.GradientStops[1].Color = TargetColor1 * Percent + new ModBase.MyColor(255d, 255d, 255d) * (1d - Percent);
                                     }, 0.7d, 250),
                            ModAnimation.AaX(DoubleStack, -50, 200, (int)Math.Round(Delay), new ModAnimation.AniEaseInFluent()),
                            ModAnimation.AaOpacity(DoubleStack, -1, 150, (int)Math.Round(Delay)),
                            ModAnimation.AaCode(() => DoubleStack.Tag(0) = false, (int)Math.Round(Delay)),
                            ModAnimation.AaHeight(DoubleStack, -26, 100, Ease: new ModAnimation.AniEaseOutFluent(), After: true),
                            ModAnimation.AaCode(() => FrmMain.PanHint.Children.Remove(DoubleStack), After: true)
                      }, Operators.ConcatenateObject("Hint Hide ", DoubleStack.Tag(1)));
                        }
                    }
                    else
                    {
                        // 准备控件
                        var NewHintControl = new Border() { Tag = new[] { true, ModBase.GetUuid() }, Margin = new Thickness(-70, 0d, 20d, 0d), Opacity = 0d, Height = 0d, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(0d, 6d, 6d, 0d) };
                        NewHintControl.Background = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>() { new GradientStop(TargetColor0 * Percent + new ModBase.MyColor(255d, 255d, 255d) * (1d - Percent), 0d), new GradientStop(TargetColor1 * Percent + new ModBase.MyColor(255d, 255d, 255d) * (1d - Percent), 1d) }), 90d);
                        NewHintControl.Child = new TextBlock() { TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 13d, Text = CurrentHint.Text, Foreground = new ModBase.MyColor(255d, 255d, 255d), Margin = new Thickness(33d, 5d, 8d, 5d) };
                        // AddHandler NewHintControl.MouseLeftButtonDown, AddressOf HideAllHint
                        FrmMain.PanHint.Children.Add(NewHintControl);
                        // 控件动画
                        var Animations = new List<ModAnimation.AniData>();
                        if (FrmMain.PanHint.Children.Count > 1)
                        {
                            // 已有提示
                            Animations.Add(ModAnimation.AaHeight(NewHintControl, 26d, 150, Ease: new ModAnimation.AniEaseOutFluent()));
                        }
                        else
                        {
                            // 是唯一提示
                            NewHintControl.Height = 26d;
                        }
                        // 开始动画
                        Animations.AddRange(new[] {
                        ModAnimation.AaX(NewHintControl, 30d, 400, Ease: new ModAnimation.AniEaseOutElastic(ModAnimation.AniEasePower.Weak)),
                        ModAnimation.AaX(NewHintControl, 20d, 200, Ease: new ModAnimation.AniEaseOutFluent()),
                        ModAnimation.AaOpacity(NewHintControl, 1d, 100),
                        ModAnimation.AaDouble(i =>
                            {
                                     Percent = Conversions.ToDouble(Percent + i);
                                     LinearGradientBrush Gradient = (LinearGradientBrush)NewHintControl.Background;
                                     Gradient.GradientStops[0].Color = TargetColor0 * Percent + new ModBase.MyColor(255d, 255d, 255d) * (1d - Percent);
                                     Gradient.GradientStops[1].Color = TargetColor1 * Percent + new ModBase.MyColor(255d, 255d, 255d) * (1d - Percent);
                                 }, 0.7d, 250, 100)
                    });
                        ModAnimation.AniStart(Animations, Conversions.ToString(Operators.ConcatenateObject("Hint Show ", NewHintControl.Tag(1))));
                        // 结束动画
                        double Delay = (800d + ModBase.MathClamp(CurrentHint.Text.Length, 5d, 23d) * 180d) * ModAnimation.AniSpeed;
                        AniStart(new[] { ModAnimation.AaX(NewHintControl, -50, 200, (int)Math.Round(Delay), new ModAnimation.AniEaseInFluent()), ModAnimation.AaOpacity(NewHintControl, -1, 150, (int)Math.Round(Delay)), ModAnimation.AaCode(() => NewHintControl.Tag(0) = false, (int)Math.Round(Delay)), ModAnimation.AaHeight(NewHintControl, -26, 100, Ease: new ModAnimation.AniEaseOutFluent(), After: true), ModAnimation.AaCode(() => FrmMain.PanHint.Children.Remove(NewHintControl), After: true) }, Operators.ConcatenateObject("Hint Hide ", NewHintControl.Tag(1)));
                    }
                // 结束处理
                EndHint:
                    ;

                    if (CurrentHint.Log)
                        ModBase.Log("[UI] 弹出提示：" + CurrentHint.Text);
                    HintWaiting.RemoveAt(0);
                }
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "显示弹出提示失败", ModBase.LogLevel.Normal);
            }
        }
        private static void HideAllHint()
        {
            foreach (Border Control in FrmMain.PanHint.Children)
            {
                Control.IsHitTestVisible = false;
                AniStart(new[] { ModAnimation.AaX(Control, -50, 200, Ease: new ModAnimation.AniEaseInFluent()), ModAnimation.AaOpacity(Control, -1, 150, Ease: new ModAnimation.AniEaseInFluent()), ModAnimation.AaCode(() => Control.Tag(0) = false), ModAnimation.AaHeight(Control, -26, 100, Ease: new ModAnimation.AniEaseOutFluent(), After: true), ModAnimation.AaCode(() => FrmMain.PanHint.Children.Remove(Control), After: true) }, Operators.ConcatenateObject("Hint Hide ", Control.Tag(1)));
            }
        }

        #endregion

        #region 弹窗

        /// <summary>
    /// 存储弹窗信息的转换器。
    /// </summary>
        public class MyMsgBoxConverter
        {
            public MyMsgBoxType Type;
            public string Title;
            public string Text;
            /// <summary>
        /// 输入模式：文本框的文本。
        /// 选择模式：需要放进去的 List(Of MyListItem)。
        /// 登录模式：登录步骤 1 中返回的 JSON。
        /// </summary>
            public object Content;

            // 设置轮询 Url
            public object AuthUrl = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";
            /// <summary>
        /// 输入模式：输入验证规则。
        /// </summary>
            public System.Collections.ObjectModel.Collection<ValidateType> ValidateRules;
            /// <summary>
        /// 输入模式：提示文本。
        /// </summary>
            public string HintText = "";
            /// <summary>
        /// 有多个按钮时，是否给第一个按钮加高亮。
        /// </summary>
            public bool HighLight;
            public string Button1 = "确定";
            public string Button2 = "";
            public string Button3 = "";
            /// <summary>
        /// 点击第一个按钮将执行该方法，不关闭弹窗。
        /// </summary>
            public Action Button1Action = null;
            /// <summary>
        /// 点击第二个按钮将执行该方法，不关闭弹窗。
        /// </summary>
            public Action Button2Action = null;
            /// <summary>
        /// 点击第三个按钮将执行该方法，不关闭弹窗。
        /// </summary>
            public Action Button3Action = null;
            public bool IsWarn = false;
            public bool ForceWait = false;
            public DispatcherFrame WaitFrame = new DispatcherFrame(true);
            /// <summary>
        /// 弹窗是否已经关闭。
        /// </summary>
            public bool IsExited = false;
            /// <summary>
        /// 输入模式：输入的文本。若点击了 非 第一个按钮，则为 Nothing。
        /// 选择模式：点击的按钮编号，从 1 开始。
        /// 登录模式：字符串数组 {AccessToken, RefreshToken} 或一个 Exception。
        /// </summary>
            public object Result;
        }
        public enum MyMsgBoxType
        {
            Text,
            Select,
            Input,
            Login,
            Markdown
        }

        /// <summary>
    /// 显示弹窗，返回点击按钮的编号（从 1 开始）。
    /// </summary>
    /// <param name="Title">弹窗的标题。</param>
    /// <param name="Caption">弹窗的内容。</param>
    /// <param name="Button1">显示的第一个按钮，默认为“确定”。</param>
    /// <param name="Button2">显示的第二个按钮，默认为空。</param>
    /// <param name="Button3">显示的第三个按钮，默认为空。</param>
    /// <param name="Button1Action">点击第一个按钮将执行该方法，不关闭弹窗。</param>
    /// <param name="Button2Action">点击第二个按钮将执行该方法，不关闭弹窗。</param>
    /// <param name="Button3Action">点击第三个按钮将执行该方法，不关闭弹窗。</param>
    /// <param name="IsWarn">是否为警告弹窗，若为 True，弹窗配色和背景会变为红色。</param>
        public static int MyMsgBox(string Caption, string Title = "提示", string Button1 = "确定", string Button2 = "", string Button3 = "", bool IsWarn = false, bool HighLight = true, bool ForceWait = false, Action Button1Action = null, Action Button2Action = null, Action Button3Action = null)
        {
            // 将弹窗列入队列
            var Converter = new MyMsgBoxConverter() { Type = MyMsgBoxType.Text, Button1 = Button1, Button2 = Button2, Button3 = Button3, Text = Caption, IsWarn = IsWarn, Title = Title, HighLight = HighLight, ForceWait = true, Button1Action = Button1Action, Button2Action = Button2Action, Button3Action = Button3Action };
            WaitingMyMsgBox.Add(Converter);
            if (ModBase.RunInUi())
            {
                // 若为 UI 线程，立即执行弹窗刻， 避免快速（连点器）点击时多次弹窗
                MyMsgBoxTick();
            }
            if (Button2.Length > 0 || ForceWait)
            {
                // 若有多个按钮则开始等待
                if (FrmMain is null || FrmMain.PanMsg is null && ModBase.RunInUi())
                {
                    // 主窗体尚未加载，用老土的弹窗来替代
                    WaitingMyMsgBox.Remove(Converter);
                    if (Button2.Length > 0)
                    {
                        var RawResult = Interaction.MsgBox(Caption, (MsgBoxStyle)((int)(Button3.Length > 0 ? MsgBoxStyle.YesNoCancel : MsgBoxStyle.YesNo) + (int)(IsWarn ? MsgBoxStyle.Critical : MsgBoxStyle.Question)), Title);
                        switch (RawResult)
                        {
                            case MsgBoxResult.Yes:
                                {
                                    Converter.Result = 1;
                                    break;
                                }
                            case MsgBoxResult.No:
                                {
                                    Converter.Result = 2;
                                    break;
                                }
                            case MsgBoxResult.Cancel:
                                {
                                    Converter.Result = 3;
                                    break;
                                }
                        }
                    }
                    else
                    {
                        Interaction.MsgBox(Caption, (MsgBoxStyle)((int)MsgBoxStyle.OkOnly + (int)(IsWarn ? MsgBoxStyle.Critical : MsgBoxStyle.Question)), Title);
                        Converter.Result = 1;
                    }
                    ModBase.Log("[Control] 主窗体加载完成前出现意料外的等待弹窗：" + Button1 + "," + Button2 + "," + Button3, ModBase.LogLevel.Debug);
                }
                else
                {
                    try
                    {
                        FrmMain.DragStop();
                        ComponentDispatcher.PushModal();
                        Dispatcher.PushFrame(Converter.WaitFrame);
                    }
                    finally
                    {
                        ComponentDispatcher.PopModal();
                    }
                }
                ModBase.Log(Conversions.ToString(Operators.ConcatenateObject("[Control] 普通弹框返回：", Converter.Result ?? "null")));
                return Conversions.ToInteger(Converter.Result);
            }
            else
            {
                // 不进行等待，直接返回
                return 1;
            }
        }
        /// <summary>
    /// 显示弹窗，返回点击按钮的编号（从 1 开始）。
    /// </summary>
    /// <param name="Title">弹窗的标题。</param>
    /// <param name="Caption">弹窗的内容。</param>
    /// <param name="Button1">显示的第一个按钮，默认为“确定”。</param>
    /// <param name="Button2">显示的第二个按钮，默认为空。</param>
    /// <param name="Button3">显示的第三个按钮，默认为空。</param>
    /// <param name="Button1Action">点击第一个按钮将执行该方法，不关闭弹窗。</param>
    /// <param name="Button2Action">点击第二个按钮将执行该方法，不关闭弹窗。</param>
    /// <param name="Button3Action">点击第三个按钮将执行该方法，不关闭弹窗。</param>
    /// <param name="IsWarn">是否为警告弹窗，若为 True，弹窗配色和背景会变为红色。</param>
        public static int MyMsgBoxMarkdown(string Caption, string Title = "提示", string Button1 = "确定", string Button2 = "", string Button3 = "", bool IsWarn = false, bool HighLight = true, bool ForceWait = false, Action Button1Action = null, Action Button2Action = null, Action Button3Action = null)
        {
            // 将弹窗列入队列
            var Converter = new MyMsgBoxConverter() { Type = MyMsgBoxType.Markdown, Button1 = Button1, Button2 = Button2, Button3 = Button3, Text = Caption, IsWarn = IsWarn, Title = Title, HighLight = HighLight, ForceWait = true, Button1Action = Button1Action, Button2Action = Button2Action, Button3Action = Button3Action };
            WaitingMyMsgBox.Add(Converter);
            if (ModBase.RunInUi())
            {
                // 若为 UI 线程，立即执行弹窗刻， 避免快速（连点器）点击时多次弹窗
                MyMsgBoxTick();
            }
            if (Button2.Length > 0 || ForceWait)
            {
                // 若有多个按钮则开始等待
                if (FrmMain is null || FrmMain.PanMsg is null && ModBase.RunInUi())
                {
                    // 主窗体尚未加载，用老土的弹窗来替代
                    WaitingMyMsgBox.Remove(Converter);
                    if (Button2.Length > 0)
                    {
                        var RawResult = Interaction.MsgBox(Caption, (MsgBoxStyle)((int)(Button3.Length > 0 ? MsgBoxStyle.YesNoCancel : MsgBoxStyle.YesNo) + (int)(IsWarn ? MsgBoxStyle.Critical : MsgBoxStyle.Question)), Title);
                        switch (RawResult)
                        {
                            case MsgBoxResult.Yes:
                                {
                                    Converter.Result = 1;
                                    break;
                                }
                            case MsgBoxResult.No:
                                {
                                    Converter.Result = 2;
                                    break;
                                }
                            case MsgBoxResult.Cancel:
                                {
                                    Converter.Result = 3;
                                    break;
                                }
                        }
                    }
                    else
                    {
                        Interaction.MsgBox(Caption, (MsgBoxStyle)((int)MsgBoxStyle.OkOnly + (int)(IsWarn ? MsgBoxStyle.Critical : MsgBoxStyle.Question)), Title);
                        Converter.Result = 1;
                    }
                    ModBase.Log("[Control] 主窗体加载完成前出现意料外的等待弹窗：" + Button1 + "," + Button2 + "," + Button3, ModBase.LogLevel.Debug);
                }
                else
                {
                    try
                    {
                        FrmMain.DragStop();
                        ComponentDispatcher.PushModal();
                        Dispatcher.PushFrame(Converter.WaitFrame);
                    }
                    finally
                    {
                        ComponentDispatcher.PopModal();
                    }
                }
                ModBase.Log(Conversions.ToString(Operators.ConcatenateObject("[Control] 普通弹框返回：", Converter.Result ?? "null")));
                return Conversions.ToInteger(Converter.Result);
            }
            else
            {
                // 不进行等待，直接返回
                return 1;
            }
        }
        /// <summary>
    /// 显示输入框并返回输入的文本。若点击第二个按钮，则返回 Nothing。
    /// </summary>
    /// <param name="Title">弹窗的标题。</param>
    /// <param name="ValidateRules">文本框的输入检测。</param>
    /// <param name="Text">弹窗的介绍文本。</param>
    /// <param name="DefaultInput">文本框的默认内容。</param>
    /// <param name="HintText">文本框的提示内容。</param>
    /// <param name="Button1">显示的第一个按钮，默认为“确定”。</param>
    /// <param name="Button2">显示的第二个按钮，默认为“取消”。</param>
    /// <param name="IsWarn">是否为警告弹窗，若为 True，弹窗配色和背景会变为红色。</param>
        public static string MyMsgBoxInput(string Title, string Text = "", string DefaultInput = "", System.Collections.ObjectModel.Collection<ValidateType> ValidateRules = null, string HintText = "", string Button1 = "确定", string Button2 = "取消", bool IsWarn = false)
        {
            // 将弹窗列入队列
            var Converter = new MyMsgBoxConverter() { Text = Text, HintText = HintText, Type = MyMsgBoxType.Input, ValidateRules = ValidateRules ?? new System.Collections.ObjectModel.Collection<ValidateType>(), Button1 = Button1, Button2 = Button2, Content = DefaultInput, IsWarn = IsWarn, Title = Title };
            WaitingMyMsgBox.Add(Converter);
            // 虽然我也不知道这是啥但是能用就成了 :)
            try
            {
                if (FrmMain is not null)
                    FrmMain.DragStop();
                ComponentDispatcher.PushModal();
                Dispatcher.PushFrame(Converter.WaitFrame);
            }
            finally
            {
                ComponentDispatcher.PopModal();
            }
            ModBase.Log(Conversions.ToString(Operators.ConcatenateObject("[Control] 输入弹框返回：", Converter.Result ?? "null")));
            return Conversions.ToString(Converter.Result);
        }
        /// <summary>
    /// 显示选择框并返回选择的第几项（从 0 开始）。若点击第二个按钮，则返回 Nothing。
    /// </summary>
    /// <param name="Title">弹窗的标题。</param>
    /// <param name="Button1">显示的第一个按钮，默认为 “确定”。</param>
    /// <param name="Button2">显示的第二个按钮，默认为空。</param>
    /// <param name="IsWarn">是否为警告弹窗，若为 True，弹窗配色和背景会变为红色。</param>
        public static int? MyMsgBoxSelect(List<PCL.IMyRadio> Selections, string Title = "提示", string Button1 = "确定", string Button2 = "", bool IsWarn = false)
        {
            // 将弹窗列入队列
            var Converter = new MyMsgBoxConverter() { Type = MyMsgBoxType.Select, Button1 = Button1, Button2 = Button2, Content = Selections, IsWarn = IsWarn, Title = Title };
            WaitingMyMsgBox.Add(Converter);
            // 虽然我也不知道这是啥但是能用就成了 :)
            try
            {
                if (FrmMain is not null)
                    FrmMain.DragStop();
                ComponentDispatcher.PushModal();
                Dispatcher.PushFrame(Converter.WaitFrame);
            }
            finally
            {
                ComponentDispatcher.PopModal();
            }
            ModBase.Log(Conversions.ToString(Operators.ConcatenateObject("[Control] 选择弹框返回：", Converter.Result ?? "null")));
            return (int?)Converter.Result;
        }

        /// <summary>
    /// 等待显示的弹窗。
    /// </summary>
        public static List<MyMsgBoxConverter> WaitingMyMsgBox = WaitingMyMsgBox ?? new List<MyMsgBoxConverter>();
        public static void MyMsgBoxTick()
        {
            try
            {
                if (FrmMain is null || FrmMain.PanMsg is null || FrmMain.WindowState == WindowState.Minimized)
                    return;
                if (FrmMain.PanMsg.Children.Count > 0)
                {
                    // 弹窗中
                    FrmMain.PanMsgBackground.Visibility = Visibility.Visible;
                }
                else if (WaitingMyMsgBox.Any())
                {
                    // 没有弹窗，显示一个等待的弹窗
                    FrmMain.PanMsgBackground.Visibility = Visibility.Visible;
                    switch (WaitingMyMsgBox[0].Type)
                    {
                        case MyMsgBoxType.Input:
                            {
                                FrmMain.PanMsg.Children.Add(new PCL.MyMsgInput(WaitingMyMsgBox[0]));
                                break;
                            }
                        case MyMsgBoxType.Select:
                            {
                                FrmMain.PanMsg.Children.Add(new PCL.MyMsgSelect(WaitingMyMsgBox[0]));
                                break;
                            }
                        case MyMsgBoxType.Text:
                            {
                                FrmMain.PanMsg.Children.Add(new PCL.MyMsgText(WaitingMyMsgBox[0]));
                                break;
                            }
                        case MyMsgBoxType.Login:
                            {
                                FrmMain.PanMsg.Children.Add(new PCL.MyMsgLogin(WaitingMyMsgBox[0]));
                                break;
                            }
                        case MyMsgBoxType.Markdown:
                            {
                                FrmMain.PanMsg.Children.Add(new PCL.MyMsgMarkdown(WaitingMyMsgBox[0]));
                                break;
                            }
                    }
                    WaitingMyMsgBox.RemoveAt(0);
                }
                // 没有弹窗，没有等待的弹窗
                else if (!(FrmMain.PanMsgBackground.Visibility == Visibility.Collapsed))
                    FrmMain.PanMsgBackground.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "处理等待中的弹窗失败", ModBase.LogLevel.Feedback);
            }
        }

        #endregion

        #region 页面声明
        // 在最后进行页面声明，避免颜色尚未加载完毕

        // 窗体声明
        public static PCL.FormMain FrmMain;
        public static SplashScreen FrmStart;

        // 页面声明（出于单元测试考虑，初始化页面已转入 FormMain 中）
        public static PCL.PageLaunchLeft FrmLaunchLeft;
        public static PCL.PageLaunchRight FrmLaunchRight;
        public static PCL.PageLogLeft FrmLogLeft;
        public static PCL.PageLogRight FrmLogRight;
        public static PCL.PageSelectLeft FrmSelectLeft;
        public static PCL.PageSelectRight FrmSelectRight;
        public static PCL.PageSpeedLeft FrmSpeedLeft;
        public static PCL.PageSpeedRight FrmSpeedRight;

        // 联机页面声明
        public static PCL.PageLinkLeft FrmLinkLeft;
        public static PCL.PageLinkLobby FrmLinkLobby;
        public static PCL.PageLinkSetup FrmSetupLink;
        public static PCL.PageLinkQA FrmLinkHelp;
        public static PCL.PageLinkFeedback FrmLinkFeedback;

        // 下载页面声明
        public static PCL.PageDownloadLeft FrmDownloadLeft;
        public static PCL.PageDownloadInstall FrmDownloadInstall;
        public static PCL.PageDownloadClient FrmDownloadClient;
        public static PCL.PageDownloadOptiFine FrmDownloadOptiFine;
        public static PCL.PageDownloadLiteLoader FrmDownloadLiteLoader;
        public static PCL.PageDownloadForge FrmDownloadForge;
        public static PCL.PageDownloadNeoForge FrmDownloadNeoForge;
        public static PCL.PageDownloadCleanroom FrmDownloadCleanroom;
        public static PCL.PageDownloadFabric FrmDownloadFabric;
        public static PCL.PageDownloadQuilt FrmDownloadQuilt;
        public static PCL.PageDownloadLabyMod FrmDownloadLabyMod;
        public static PCL.PageDownloadLegacyFabric FrmDownloadLegacyFabric;
        public static PCL.PageDownloadMod FrmDownloadMod;
        public static PCL.PageDownloadPack FrmDownloadPack;
        public static PCL.PageDownloadDataPack FrmDownloadDataPack;
        public static PCL.PageDownloadShader FrmDownloadShader;
        public static PCL.PageDownloadResourcePack FrmDownloadResourcePack;
        public static PCL.PageDownloadWorld FrmDownloadWorld;
        public static PCL.PageDownloadCompFavorites FrmDownloadCompFavorites;

        // 设置页面声明
        public static PCL.PageSetupLeft FrmSetupLeft;
        public static PCL.PageSetupLaunch FrmSetupLaunch;
        public static PCL.PageSetupUI FrmSetupUI;
        public static PCL.PageSetupSystem FrmSetupSystem;
        public static PCL.PageSetupJava FrmSetupJava;
        public static PCL.PageHomepageMarket FrmHomePageMarket;

        // 其他页面声明
        public static PCL.PageOtherLeft FrmOtherLeft;
        public static PCL.PageOtherHelp FrmOtherHelp;
        public static PCL.PageOtherAbout FrmOtherAbout;
        public static PCL.PageOtherTest FrmOtherTest;
        public static PCL.PageOtherFeedback FrmOtherFeedback;
        public static PCL.PageOtherVote FrmOtherVote;
        public static PCL.PageOtherLog FrmOtherLog;

        // 登录页面声明
        public static PCL.PageLoginAuth FrmLoginAuth;
        public static PCL.PageLoginMs FrmLoginMs;
        public static PCL.PageLoginProfile FrmLoginProfile;
        public static PCL.PageLoginProfileSkin FrmLoginProfileSkin;
        public static PCL.PageLoginOffline FrmLoginOffline;

        // 实例设置页面声明
        public static PCL.PageInstanceLeft FrmInstanceLeft;
        public static PCL.PageInstanceOverall FrmInstanceOverall;
        public static PCL.PageInstanceCompResource FrmInstanceMod;
        public static PCL.PageInstanceModDisabled FrmInstanceModDisabled;
        public static PCL.PageInstanceScreenshot FrmInstanceScreenshot;
        public static PCL.PageInstanceSaves FrmInstanceSaves;
        public static PCL.PageInstanceCompResource FrmInstanceShader;
        public static PCL.PageInstanceCompResource FrmInstanceSchematic;
        public static PCL.PageInstanceCompResource FrmInstanceResourcePack;
        public static PCL.PageInstanceSetup FrmInstanceSetup;
        public static PCL.PageInstanceInstall FrmInstanceInstall;
        public static PCL.PageInstanceExport FrmInstanceExport;
        public static PCL.PageInstanceServer FrmInstanceServer;
        // 实例存档页面
        public static PCL.PageInstanceSavesLeft FrmInstanceSavesLeft;
        public static PCL.PageInstanceSavesInfo FrmInstanceSavesInfo;
        public static PCL.PageInstanceSavesBackup FrmInstanceSavesBackup;

        // 资源信息分页声明
        public static PCL.PageDownloadCompDetail FrmDownloadCompDetail;

        #endregion

        #region 帮助

        public class HelpEntry
        {
            /// <summary>
        /// 原始信息路径。用于刷新。
        /// </summary>
            public string RawPath;

            // 基础

            /// <summary>
        /// 显示标题。
        /// </summary>
            public string Title;
            /// <summary>
        /// 显示描述。
        /// </summary>
            public string Desc;
            /// <summary>
        /// 检索关键字。
        /// </summary>
            public string Search;
            /// <summary>
        /// 用于分类的标签列表。
        /// </summary>
            public List<string> Types;

            // 显示（可选）

            /// <summary>
        /// 帮助项的自定义图标。可能为 Nothing。
        /// </summary>
            public string Logo = null;
            /// <summary>
        /// 是否显示在搜索结果。默认为 True。
        /// </summary>
            public bool ShowInSearch = true;
            /// <summary>
        /// 是否在公开版的 PCL 中显示（这会影响主页与搜索）。默认为 True。
        /// </summary>
            public bool ShowInPublic = true;
            /// <summary>
        /// 是否在快照版的 PCL 中显示（这会影响主页与搜索）。默认为 True。
        /// </summary>
            public bool ShowInSnapshot = true;

            // 动作

            /// <summary>
        /// 是否为 “执行事件”。
        /// </summary>
            public bool IsEvent;
            public string EventType;
            public string EventData;
            /// <summary>
        /// 若非执行事件，其对应的 .xaml 本地文件内容。
        /// </summary>
            public string XamlContent;

            // 转换

            /// <summary>
        /// 从文件初始化 HelpEntry 对象，失败会抛出异常。
        /// </summary>
            public HelpEntry(string FilePath)
            {
                RawPath = FilePath;
                JObject JsonData = (JObject)ModBase.GetJson(HelpArgumentReplace(ModBase.ReadFile(FilePath)));
                if (JsonData is null)
                    throw new FileNotFoundException("未找到帮助文件：" + FilePath, FilePath);
                // 加载常规信息
                if (JsonData["Title"] is not null)
                {
                    Title = (string)JsonData["Title"];
                }
                else
                {
                    throw new ArgumentException("未找到 Title 项");
                }
                Desc = (string)(JsonData["Description"] ?? "");
                Search = (string)(JsonData["Keywords"] ?? "");
                Logo = (string)JsonData["Logo"]; // 为保持 Nothing，不要加 If
                ShowInSearch = (bool)(JsonData["ShowInSearch"] ?? ShowInSearch);
                ShowInPublic = (bool)(JsonData["ShowInPublic"] ?? ShowInPublic);
                ShowInSnapshot = (bool)(JsonData["ShowInSnapshot"] ?? ShowInSnapshot);
                Types = new List<string>();
                foreach (var NameOfType in (IEnumerable)(JsonData["Types"] ?? ModBase.GetJson("[]")))
                    Types.Add(Conversions.ToString(NameOfType));
                // 加载事件信息
                if ((bool)(JsonData["IsEvent"] ?? false))
                {
                    EventType = (string)JsonData["EventType"];
                    if (EventType is null)
                        throw new ArgumentException("未找到 EventType 项");
                    EventData = (string)(JsonData["EventData"] ?? "");
                    IsEvent = true;
                }
                else
                {
                    string XamlAddress = FilePath.ToLower().Replace(".json", ".xaml");
                    if (File.Exists(XamlAddress))
                    {
                        XamlContent = ModBase.ReadFile(XamlAddress);
                        IsEvent = false;
                    }
                    else
                    {
                        throw new FileNotFoundException("未找到帮助条目 .json 对应的 .xaml 文件（" + XamlAddress + "）");
                    }
                }
            }
            /// <summary>
        /// 获取该 HelpEntry 对应的 MyListItem。
        /// </summary>
            public PCL.MyListItem ToListItem()
            {
                return SetToListItem(new PCL.MyListItem());
            }
            /// <summary>
        /// 将属性设置入一个现有的 ListItem。
        /// </summary>
            public PCL.MyListItem SetToListItem(PCL.MyListItem Item)
            {
                string Logo;
                if (IsEvent)
                {
                    if (EventType == "弹出窗口")
                    {
                        Logo = ModBase.PathImage + "Blocks/GrassPath.png";
                    }
                    else
                    {
                        Logo = ModBase.PathImage + "Blocks/CommandBlock.png";
                    }
                }
                else
                {
                    Logo = ModBase.PathImage + "Blocks/Grass.png";
                }
                // 设置属性
                Item.SnapsToDevicePixels = true;
                Item.Title = Title;
                Item.Info = Desc;
                Item.Logo = this.Logo ?? Logo;
                Item.Height = 42d;
                Item.Type = PCL.MyListItem.CheckType.Clickable;
                Item.Tag = this;
                Item.EventType = (string)null;
                Item.EventData = (string)null;
                // 项目的点击事件
                Item.Click += (sender, e) => global::PCL.PageOtherHelp.OnItemClick((global::PCL.ModMain.HelpEntry)((dynamic)sender).Tag);
                return Item;
            }

        }

        public static ModLoader.LoaderTask<int, List<HelpEntry>> HelpLoader = new ModLoader.LoaderTask<int, List<HelpEntry>>("Help Page", HelpLoad, null, ThreadPriority.BelowNormal);
        private readonly static object HelpLoadLock = new object();
        /// <summary>
    /// 初始化帮助列表对象。
    /// </summary>
        private static void HelpLoad(ModLoader.LoaderTask<int, List<HelpEntry>> Loader)
        {
            lock (HelpLoadLock) // 避免重复解压文件导致出错
            {
                try
                {

                    // 解压内置文件
                    HelpExtract();

                    // 遍历文件
                    var FileList = new List<string>();
                    try
                    {
                        var IgnoreList = new List<string>();
                        // 读取自定义文件
                        if (Directory.Exists(ModBase.ExePath + @"PCL\Help\"))
                        {
                            foreach (var File in ModBase.EnumerateFiles(ModBase.ExePath + @"PCL\Help\"))
                            {
                                switch (File.Extension.ToLower() ?? "")
                                {
                                    case ".helpignore":
                                        {
                                            // 加载忽略列表
                                            ModBase.Log("[Help] 发现 .helpignore 文件：" + File.FullName);
                                            foreach (var Line in ModBase.ReadFile(File.FullName).Split(Constants.vbCrLf.ToCharArray()))
                                            {
                                                string RealString = Line.BeforeFirst("#").Trim();
                                                if (string.IsNullOrWhiteSpace(RealString))
                                                    continue;
                                                IgnoreList.Add(RealString);
                                                if (ModBase.ModeDebug)
                                                    ModBase.Log("[Help]  > " + RealString);
                                            }

                                            break;
                                        }
                                    case ".json":
                                        {
                                            FileList.Add(File.FullName);
                                            break;
                                        }
                                }
                            }
                        }
                        ModBase.Log("[Help] 已扫描 PCL 文件夹下的帮助文件，目前总计 " + FileList.Count + " 条");
                        // 读取自带文件
                        foreach (var File in ModBase.EnumerateFiles(ModBase.PathHelpFolder))
                        {
                            // 跳过非 Json 文件与以 . 开头的文件夹
                            if (File.Extension.ToLower() != ".json" || File.Directory.FullName.Replace(ModBase.PathHelpFolder.TrimEnd('\\'), "").Contains(@"\."))
                                continue;
                            // 检查忽略列表
                            string RealPath = File.FullName.Replace(ModBase.PathHelpFolder.TrimEnd('\\'), "");
                            foreach (var Ignore in IgnoreList)
                            {
                                if (RealPath.RegexCheck(Ignore))
                                {
                                    if (ModBase.ModeDebug)
                                        ModBase.Log("[Help] 已忽略 " + RealPath + "：" + Ignore);
                                    goto NextFile;
                                }
                            }
                            FileList.Add(File.FullName);
                        NextFile:
                            ;

                        }
                        ModBase.Log("[Help] 已扫描缓存文件夹下的帮助文件，目前总计 " + FileList.Count + " 条");
                    }
                    catch (Exception ex)
                    {
                        ModBase.Log(ex, "检查帮助文件夹失败", ModBase.LogLevel.Msgbox);
                    }
                    if (Loader.IsAborted)
                        return;

                    // 将文件实例化
                    var Dict = new List<HelpEntry>();
                    foreach (string FilePath in FileList)
                    {
                        try
                        {
                            var Entry = new HelpEntry(FilePath);
                            Dict.Add(Entry);
                            if (ModBase.ModeDebug)
                                ModBase.Log("[Help] 已加载的帮助条目：" + Entry.Title + " ← " + FilePath);
                        }
                        catch (Exception ex)
                        {
                            ModBase.Log(ex, "初始化帮助条目失败（" + FilePath + "）", ModBase.LogLevel.Msgbox);
                        }
                    }

                    // 回设
                    if (!Dict.Any())
                        throw new Exception("未找到可用的帮助；若不需要帮助页面，可以在 设置 → 个性化 → 功能隐藏 中将其隐藏");
                    if (Loader.IsAborted)
                        return;
                    Loader.Output = Dict;
                }

                catch (Exception ex)
                {
                    ModBase.Log(ex, "帮助列表初始化失败");
                    throw;
                }
            }
        }
        /// <summary>
    /// 解压内置帮助文件。
    /// </summary>
        public static void HelpExtract()
        {
            ModBase.DeleteDirectory(ModBase.PathTemp + @"CE\Help");
            Directory.CreateDirectory(ModBase.PathTemp + @"CE\Help");
            ModBase.WriteFile(ModBase.PathTemp + @"CE\Cache\Help.zip", ModBase.GetResourceStream("Resources/Help.zip"));
            ModBase.ExtractFile(ModBase.PathTemp + @"CE\Cache\Help.zip", ModBase.PathTemp + @"CE\Help", Encoding.UTF8);
            ModBase.Log("[Help] 已解压内置帮助文件，目前状态：" + File.Exists(ModBase.PathTemp + @"CE\Help\启动器\备份设置.xaml"), ModBase.LogLevel.Debug);
        }
        /// <summary>
    /// 对帮助文件约定的替换标记进行处理，如果遇到需要转义的字符会进行转义。
    /// </summary>
        public static string HelpArgumentReplace(string Xaml)
        {
            string Result = Xaml.Replace("{path}", ModBase.EscapeXML(ModBase.ExePath));
            Result = Result.RegexReplaceEach(@"\{hint\}", () => ModBase.EscapeXML(PCL.PageOtherTest.GetRandomHint()));
            Result = Result.RegexReplaceEach(@"\{cave\}", () => ModBase.EscapeXML(PCL.PageOtherTest.GetRandomCave()));
            return Result;
        }

        #endregion

        #region 愚人节

        public static bool IsAprilEnabled = DateTime.Now.Month == 4 && DateTime.Now.Day == 1;
        public static bool IsAprilGiveup = false;
        private static Vector AprilSpeed = new Vector(0d, 0d);
        private static int AprilIdieCount = 0;
        private static Point AprilMousePosLast = new Point(0d, 0d);
        private static int AprilDistance = 0;
        private static void TimerFool()
        {
            try
            {
                if (FrmLaunchLeft is null || FrmLaunchLeft.AprilPosTrans is null || FrmMain.lastMouseArg is null)
                    return;
                if (IsAprilGiveup || FrmMain.PageCurrent != (PCL.FormMain.PageStackData)PCL.FormMain.PageType.Launch || ModAnimation.AniControlEnabled != 0 || !FrmLaunchLeft.BtnLaunch.IsLoaded)
                    return;

                // 计算是否空闲
                var MousePos = FrmMain.lastMouseArg.GetPosition((IInputElement)FrmMain);
                if (MousePos == AprilMousePosLast)
                {
                    AprilIdieCount += 1;
                }
                else
                {
                    AprilMousePosLast = MousePos;
                    AprilIdieCount = 0;
                }
                // 计算躲避移动
                Vector Direction;
                double Distance;
                double ButtonWidth = FrmLaunchLeft.BtnLaunch.ActualWidth / 2d;
                double ButtonHeight = FrmLaunchLeft.BtnLaunch.ActualHeight / 2d;
                Vector Vec = (Vector)(FrmMain.lastMouseArg.GetPosition(FrmLaunchLeft.BtnLaunch) - new Vector(ButtonWidth, ButtonHeight));
                var Dir = new Vector(Vec.X, Vec.Y);
                Dir.Normalize();
                Direction = -Dir;
                Distance = new Vector(Math.Max(0d, Math.Abs(Vec.X) - ButtonWidth), Math.Max(0d, Math.Abs(Vec.Y) - ButtonHeight)).Length;
                double BreathScale = Math.Sin(Timer150Count / 37.5d * Math.PI);
                var Acc = Math.Max(0d, BreathScale * 0.25d - 0.65d - Math.Log((Distance + 0.4d) / 200d)) * Direction; // 加速度
                                                                                                                      // 计算回归移动
                if (AprilIdieCount >= 64 * 5)
                {
                    Vector SafeDist = FrmMain.lastMouseArg.GetPosition(FrmMain.PanMain) - new Vector(ButtonWidth, FrmMain.PanMain.ActualHeight - ButtonHeight * 3d);
                    var Back = new Vector(FrmLaunchLeft.AprilPosTrans.X, FrmLaunchLeft.AprilPosTrans.Y);
                    if (SafeDist.Length > 250d && Back.Length > 0.4d)
                    {
                        Acc -= Back * 0.0005d;
                        Back.Normalize();
                        Acc -= Back * 0.15d;
                    }
                }
                // 回到边界
                var Relative = FrmLaunchLeft.BtnLaunch.TranslatePoint(new Point(0d, 0d), FrmMain.PanForm);
                if (Relative.X < -ButtonWidth * 2d)
                {
                    FrmLaunchLeft.AprilPosTrans.X += FrmMain.PanForm.ActualWidth + ButtonWidth * 2d; // 离开左边界
                    AprilSpeed.X -= 80d;
                    if (Relative.Y < 0d)
                    {
                        FrmLaunchLeft.AprilPosTrans.Y += ButtonHeight * 2.5d;
                    }
                    else if (Relative.Y > FrmMain.PanForm.ActualHeight - ButtonHeight * 2d)
                    {
                        FrmLaunchLeft.AprilPosTrans.Y -= ButtonHeight * 2.5d;
                    }
                }
                else if (Relative.X > FrmMain.PanForm.ActualWidth)
                {
                    FrmLaunchLeft.AprilPosTrans.X -= FrmMain.PanForm.ActualWidth + ButtonWidth * 2d; // 离开右边界
                    AprilSpeed.X += 80d;
                    if (Relative.Y < 0d)
                    {
                        FrmLaunchLeft.AprilPosTrans.Y += ButtonHeight * 2.5d;
                    }
                    else if (Relative.Y > FrmMain.PanForm.ActualHeight - ButtonHeight * 2d)
                    {
                        FrmLaunchLeft.AprilPosTrans.Y -= ButtonHeight * 2.5d;
                    }
                }
                else if (Relative.Y < -ButtonHeight * 2d)
                {
                    FrmLaunchLeft.AprilPosTrans.Y += FrmMain.PanForm.ActualHeight + ButtonHeight * 2d; // 离开上边界
                    AprilSpeed.Y -= 25d;
                    if (Relative.X < 0d)
                    {
                        FrmLaunchLeft.AprilPosTrans.X += ButtonWidth * 2d;
                    }
                    else if (Relative.X > FrmMain.PanForm.ActualWidth - ButtonWidth * 2d)
                    {
                        FrmLaunchLeft.AprilPosTrans.X -= ButtonWidth * 2d;
                    }
                }
                else if (Relative.Y > FrmMain.PanForm.ActualHeight)
                {
                    FrmLaunchLeft.AprilPosTrans.Y -= FrmMain.PanForm.ActualHeight + ButtonHeight * 2d; // 离开下边界
                    AprilSpeed.Y += 25d;
                    if (Relative.X < 0d)
                    {
                        FrmLaunchLeft.AprilPosTrans.X += ButtonWidth * 2d;
                    }
                    else if (Relative.X > FrmMain.PanForm.ActualWidth - ButtonWidth * 2d)
                    {
                        FrmLaunchLeft.AprilPosTrans.X -= ButtonWidth * 2d;
                    }
                }
                // 移动
                AprilSpeed = AprilSpeed * 0.8d + Acc;
                double SpeedValue = Math.Min(60d, AprilSpeed.Length);
                if (SpeedValue < 0.01d)
                    return;
                AprilSpeed.Normalize();
                AprilSpeed *= SpeedValue;
                AprilDistance = (int)Math.Round(AprilDistance + SpeedValue);
                FrmLaunchLeft.AprilPosTrans.X += AprilSpeed.X;
                FrmLaunchLeft.AprilPosTrans.Y += AprilSpeed.Y;
                // 大小改变
                FrmLaunchLeft.AprilScaleTrans.ScaleX = ModBase.MathClamp(1d - (Math.Abs(Direction.X) - Math.Abs(Direction.Y)) * (SpeedValue / 160d), 0.2d, 1.8d);
                FrmLaunchLeft.AprilScaleTrans.ScaleY = ModBase.MathClamp(1d - (Math.Abs(Direction.Y) - Math.Abs(Direction.X)) * (SpeedValue / 100d), 0.2d, 1.8d);
                // 放弃提示
                if (AprilDistance > 4000)
                {
                    AprilDistance = -4000;
                    switch (RandomUtils.NextInt(0, 3))
                    {
                        case 0:
                            {
                                Hint("放弃吧！只需要点一下右下角的小白旗……");
                                break;
                            }
                        case 1:
                            {
                                Hint("看到右下角的那面小白旗了吗？");
                                break;
                            }
                        case 2:
                            {
                                Hint("这里建议点一下右下角的小白旗投降呢.jpg");
                                break;
                            }
                        case 3:
                            {
                                Hint("右下角的小白旗永远等着你……");
                                break;
                            }
                    }
                }
            }

            catch (Exception ex)
            {
                ModBase.Log(ex, "愚人节移动出错", ModBase.LogLevel.Feedback);
            }
        }

        #endregion

        #region 系统

        /// <summary>
    /// 把某个 PCL 窗口拖到最前面。
    /// </summary>
        public static void ShowWindowToTop(nint Handle)
        {
            try
            {
                PostMessage(Handle, 400 * 16 + 2, 0L, 0L);
                SetForegroundWindow(Handle); // 不在这里放不行，神秘 WinAPI，建议别动
            }
            catch (Exception ex)
            {
                ModBase.Log(ex, "设置窗口置顶失败", ModBase.LogLevel.Hint);
            }
        }
        [DllImport("user32", EntryPoint = "FindWindowA")]
        public static extern nint FindWindow(string ClassName, string WindowName);
        [DllImport("user32")]
        public static extern int SetForegroundWindow(nint hWnd);
        [DllImport("user32", EntryPoint = "PostMessageA")]
        private static extern bool PostMessage(nint hWnd, uint msg, long wParam, long lParam);

        /// <summary>
    /// 将特定程序设置为使用高性能显卡启动。
    /// 如果失败，则抛出异常。
    /// </summary>
        public static void SetGPUPreference(string Executeable, bool WantHighPerformance = true)
        {
            const string GPU_PERFERENCE_REG_KEY = @"Software\Microsoft\DirectX\UserGpuPreferences";
            const string GPU_PERFERENCE_REG_VALUE_HIGH = "GpuPreference=2;";
            const string GPU_PERFERENCE_REG_VALUE_DEFAULT = "GpuPreference=0;";
            // Const GPU_PERFERENCE_REG_VALUE_POWER_SAVING As String = "GpuPreference=1;"

            bool IsCurrentHighPerformance = false;
            // 查看现有设置
            // 就知道 My.Computer，改个注册表 Microsoft.Win32.Registry 几年前的 API 了不用，还在这 My.Computer 都 5202 年了 My 你大爷
            using (var ReadOnlyKey = Registry.CurrentUser.OpenSubKey(GPU_PERFERENCE_REG_KEY, false))
            {
                if (ReadOnlyKey is not null)
                {
                    var CurrentValue = ReadOnlyKey.GetValue(Executeable);
                    if (GPU_PERFERENCE_REG_VALUE_HIGH == (CurrentValue?.ToString() ?? ""))
                    {
                        IsCurrentHighPerformance = true;
                    }
                }
                else
                {
                    // 创建父级键
                    ModBase.Log($"[System] 需要创建显卡设置的父级键");
                    Registry.CurrentUser.CreateSubKey(GPU_PERFERENCE_REG_KEY);
                }
            }
            ModBase.Log($"[System] 当前程序 ({Executeable}) 的显卡设置为高性能: {IsCurrentHighPerformance}");
            if (IsCurrentHighPerformance ^ WantHighPerformance)
            {
                // 写入新设置
                using (var WriteKey = Registry.CurrentUser.OpenSubKey(GPU_PERFERENCE_REG_KEY, true))
                {
                    WriteKey.SetValue(Executeable, WantHighPerformance ? GPU_PERFERENCE_REG_VALUE_HIGH : GPU_PERFERENCE_REG_VALUE_DEFAULT);
                    ModBase.Log($"[System] 已调整程序 ({Executeable}) 显卡设置: {WantHighPerformance}");
                }
            }
        }

        #endregion

        #region 任务缓存

        private static bool IsTaskTempCleared = false;
        private static bool IsTaskTempClearing = false;

        /// <summary>
    /// 尝试清理任务缓存文件夹。
    /// 在整次运行中只会实际清理一次。
    /// </summary>
        public static void TryClearTaskTemp()
        {
            if (!IsTaskTempCleared)
            {
                IsTaskTempCleared = true;
                IsTaskTempClearing = true;
                try
                {
                    ModBase.Log("[System] 开始清理任务缓存文件夹");
                    ModBase.DeleteDirectory($@"{ModBase.OsDrive}ProgramData\PCL\TaskTemp\");
                    ModBase.DeleteDirectory($@"{ModBase.PathTemp}TaskTemp\");
                    ModBase.Log("[System] 已清理任务缓存文件夹");
                }
                catch (Exception ex)
                {
                    ModBase.Log(ex, "清理任务缓存文件夹失败");
                }
                finally
                {
                    IsTaskTempClearing = false;
                }
            }
            else if (IsTaskTempClearing)
            {
                // 等待另一个清理步骤完成
                while (IsTaskTempClearing)
                    Thread.Sleep(1);
            }
        }

        /// <summary>
    /// 申请一个可用于任务缓存的临时文件夹，以 \ 结尾。这些文件夹无需进行后续清理。
    /// 若所有缓存位置均没有权限，会抛出异常。
    /// </summary>
    /// <param name="RequireNonSpace">是否要求路径不包含空格。</param>
        public static string RequestTaskTempFolder(bool RequireNonSpace = false)
        {
            TryClearTaskTemp();
            string ResultFolder;
            do
            {
                try
                {
                    ResultFolder = $@"{ModBase.PathTemp}TaskTemp\{ModBase.GetUuid()}-{RandomUtils.NextInt(0, 1000000)}\";
                    if (RequireNonSpace && ResultFolder.Contains(" "))
                        break; // 带空格
                    Directory.CreateDirectory(ResultFolder);
                    ModBase.CheckPermissionWithException(ResultFolder);
                    return ResultFolder;
                }
                catch
                {
                }
            }
            while (false);
            // 使用备用路径
            ResultFolder = $@"{ModBase.OsDrive}ProgramData\PCL\TaskTemp\{ModBase.GetUuid()}-{RandomUtils.NextInt(0, 1000000)}\";
            Directory.CreateDirectory(ResultFolder);
            ModBase.CheckPermission(ResultFolder);
            return ResultFolder;
        }

        #endregion

        public static object DragControl = null;
        private static int Timer4Count = 0;
        private static int Timer150Count = 0;
        private static void TimerMain()
        {
            try
            {
                #region 每 50ms 执行一次的代码
                HintTick();
                MyMsgBoxTick();
                FrmMain.DragTick();
                ModLoader.LoaderTaskbarProgressRefresh();
                if (ModSecret.ThemeDontClick == 2)
                    ModSecret.ThemeRefresh();
            }
            #endregion
            catch (Exception ex)
            {
                ModBase.Log(ex, "短程主时钟执行异常", ModBase.LogLevel.Critical);
            }
            Timer4Count += 1;
            if (Timer4Count == 4)
            {
                Timer4Count = 0;
                try
                {
                    #region 每 250ms 执行一次的代码
                    if (ModSecret.ThemeNow == 12)
                        ModSecret.ThemeRefresh();
                }
                #endregion
                catch (Exception ex)
                {
                    ModBase.Log(ex, "中程主时钟执行异常", ModBase.LogLevel.Debug);
                }
            }
            Timer150Count += 1;
            if (Timer150Count == 150)
            {
                Timer150Count = 0;
                try
                {
                    #region 每 7.5s 执行一次的代码
                    if (FrmMain.BtnExtraApril_ShowCheck() && AprilDistance != 0)
                        FrmMain.BtnExtraApril.Ribble();
                    // 以未知原因窗口被丢到一边去的修复（Top、Left = -25600），还有 #745
                    ModBase.RunInUi(() => { if (!FrmMain.Hidden) { if (FrmMain.Top < -9000) FrmMain.Top = 100; if (FrmMain.Left < -9000) FrmMain.Left = 100; } }); // 窗口拉至最大时 Left = -18.8
                }
                #endregion
                catch (Exception ex)
                {
                    ModBase.Log(ex, "长程主时钟执行异常", ModBase.LogLevel.Critical);
                }
            }
        }
        public static void TimerMainStart()
        {
            ModBase.RunInNewThread(() => { try { while (true) { ModBase.RunInUiWait(TimerMain); Thread.Sleep((int)Math.Round(50d * 0.98d)); } } catch (Exception ex) { ModBase.Log(ex, "程序主时钟出错", ModBase.LogLevel.Feedback); } }, "Timer Main");
            if (!IsAprilEnabled)
                return;
            ModBase.RunInNewThread(() => { try { int LastTime = Environment.TickCount; while (true) { if (LastTime != Environment.TickCount) { LastTime = Environment.TickCount; ModBase.RunInUiWait(TimerFool); } Thread.Sleep(1); } } catch (Exception ex) { ModBase.Log(ex, "愚人节主时钟出错", ModBase.LogLevel.Feedback); } }, "Timer Main Fool");
        }

    }
}