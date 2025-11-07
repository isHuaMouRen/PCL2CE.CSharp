using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class MyMsgSelect
    {

        private readonly PCL.ModMain.MyMsgBoxConverter MyConverter;
        private readonly int Uuid = PCL.ModBase.GetUuid();

        public MyMsgSelect(PCL.ModMain.MyMsgBoxConverter Converter)
        {
            try
            {

                this.InitializeComponent();
                this.Btn1.Name = this.Btn1.Name + PCL.ModBase.GetUuid();
                this.Btn2.Name = this.Btn2.Name + PCL.ModBase.GetUuid();
                MyConverter = Converter;
                this.LabTitle.Text = Converter.Title;
                this.Btn1.Text = Converter.Button1;
                if (Converter.IsWarn)
                {
                    this.Btn1.ColorType = MyButton.ColorState.Red;
                    this.LabTitle.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushRedLight");
                }
                this.Btn2.Text = Converter.Button2;
                this.Btn2.Visibility = string.IsNullOrEmpty(Converter.Button2) ? Visibility.Collapsed : Visibility.Visible;
                this.ShapeLine.StrokeThickness = PCL.ModBase.GetWPFSize(1d);
                // 添加选择控件
                this.Btn1.IsEnabled = false;
                foreach (IMyRadio Selection in (IEnumerable)Converter.Content)
                {
                    this.PanSelection.Children.Add((UIElement)Selection);
                    Selection.Check += (_, __) => this.OnChecked();
                    if (Selection is MyListItem)
                    {
                        ((MyListItem)Selection).Type = MyListItem.CheckType.RadioBox;
                        ((MyListItem)Selection).MinHeight = 24d;
                    }
                    else
                    {
                        ((MyRadioBox)Selection).MinHeight = 24d;
                    }
                }
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "选择弹窗初始化失败", PCL.ModBase.LogLevel.Hint);
            }

            base.Loaded += Load;
        }

        private void Load(object sender, EventArgs e)
        {
            try
            {

                // UI 初始化
                if (this.Btn2.IsVisible && !(this.Btn1.ColorType == MyButton.ColorState.Red))
                    this.Btn1.ColorType = MyButton.ColorState.Highlight;
                // 动画
                this.Opacity = 0d;
                AniStart(AaColor(PCL.ModMain.FrmMain.PanMsgBackground, BlurBorder.BackgroundProperty, (MyConverter.IsWarn ? new PCL.ModBase.MyColor(140d, 80d, 0d, 0d) : new PCL.ModBase.MyColor(90d, 0d, 0d, 0d)) - PCL.ModMain.FrmMain.PanMsgBackground.Background, 200), "PanMsgBackground Background");
                ModAnimation.AniStart(new[] { ModAnimation.AaOpacity(this, 1d, 120, 60), ModAnimation.AaDouble(i => this.TransformPos.Y = Conversions.ToDouble(this.TransformPos.Y + i), -this.TransformPos.Y, 300, 60, new ModAnimation.AniEaseOutBack(ModAnimation.AniEasePower.Weak)), ModAnimation.AaDouble(i => this.TransformRotate.Angle = Conversions.ToDouble(this.TransformRotate.Angle + i), -this.TransformRotate.Angle, 300, 60, new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Weak)) }, "MyMsgBox " + Uuid);
                // 记录日志
                PCL.ModBase.Log("[Control] 选择弹窗：" + this.LabTitle.Text);
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "选择弹窗加载失败", PCL.ModBase.LogLevel.Hint);
            }
        }
        private void Close()
        {
            // 结束线程阻塞
            MyConverter.WaitFrame.Continue = false;
            System.Windows.Interop.ComponentDispatcher.PopModal();
            // 动画
            AniStart(new[] { ModAnimation.AaCode(() => { if (!PCL.ModMain.WaitingMyMsgBox.Any()) { AniStart(AaColor(PCL.ModMain.FrmMain.PanMsgBackground, BlurBorder.BackgroundProperty, new PCL.ModBase.MyColor(0d, 0d, 0d, 0d) - PCL.ModMain.FrmMain.PanMsgBackground.Background, 200, Ease: new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Weak))); } }, 30), ModAnimation.AaOpacity(this, -this.Opacity, 80, 20), ModAnimation.AaDouble(i => this.TransformPos.Y = Conversions.ToDouble(this.TransformPos.Y + i), 20d - this.TransformPos.Y, 150, 0, new ModAnimation.AniEaseOutFluent()), ModAnimation.AaDouble(i => this.TransformRotate.Angle = Conversions.ToDouble(this.TransformRotate.Angle + i), 6d - this.TransformRotate.Angle, 150, 0, new ModAnimation.AniEaseInFluent(ModAnimation.AniEasePower.Weak)), ModAnimation.AaCode(() => ((Grid)this.Parent).Children.Remove(this), After: true) }, "MyMsgBox " + Uuid);
        }

        public void Btn1_Click()
        {
            if (MyConverter.IsExited || SelectedIndex == -1)
                return;
            MyConverter.IsExited = true;
            MyConverter.Result = SelectedIndex;
            Close();
        }
        public void Btn2_Click()
        {
            if (MyConverter.IsExited)
                return;
            MyConverter.IsExited = true;
            MyConverter.Result = (object)null;
            Close();
        }

        private int SelectedIndex = -1;
        private void OnChecked(IMyRadio sender, EventArgs e)
        {
            this.Btn1.IsEnabled = true;
            SelectedIndex = this.PanSelection.Children.IndexOf((UIElement)sender);
        }
        private void Drag(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    if (e.GetPosition(this.ShapeLine).Y <= 2d)
                    {
                        PCL.ModMain.FrmMain.DragMove();
                    }
                }
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "拖拽移动失败", PCL.ModBase.LogLevel.Hint);
            }
        }

    }
}