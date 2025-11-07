using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    public partial class MyMsgInput
    {

        private readonly PCL.ModMain.MyMsgBoxConverter MyConverter;
        private readonly int Uuid = PCL.ModBase.GetUuid();

        public MyMsgInput(PCL.ModMain.MyMsgBoxConverter Converter)
        {
            try
            {

                this.InitializeComponent();
                this.Btn1.Name = this.Btn1.Name + PCL.ModBase.GetUuid();
                this.Btn2.Name = this.Btn2.Name + PCL.ModBase.GetUuid();
                MyConverter = Converter;
                this.LabTitle.Text = Converter.Title;
                this.LabText.Text = Converter.Text;
                this.PanText.Visibility = string.IsNullOrEmpty(Converter.Text) ? Visibility.Collapsed : Visibility.Visible;
                this.TextArea.Text = Conversions.ToString(Converter.Content);
                this.TextArea.HintText = Converter.HintText;
                this.TextArea.ValidateRules = Converter.ValidateRules;
                this.Btn1.Text = Converter.Button1;
                if (Converter.IsWarn)
                {
                    this.Btn1.ColorType = MyButton.ColorState.Red;
                    this.LabTitle.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrushRedLight");
                }
                this.Btn2.Text = Converter.Button2;
                this.Btn2.Visibility = string.IsNullOrEmpty(Converter.Button2) ? Visibility.Collapsed : Visibility.Visible;
                this.ShapeLine.StrokeThickness = PCL.ModBase.GetWPFSize(1d);
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "输入弹窗初始化失败", PCL.ModBase.LogLevel.Hint);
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
                this.TextArea.Focus();
                this.TextArea.SelectionStart = this.TextArea.Text.Length;
                // 动画
                this.Opacity = 0d;
                AniStart(AaColor(PCL.ModMain.FrmMain.PanMsgBackground, BlurBorder.BackgroundProperty, (MyConverter.IsWarn ? new PCL.ModBase.MyColor(140d, 80d, 0d, 0d) : new PCL.ModBase.MyColor(90d, 0d, 0d, 0d)) - PCL.ModMain.FrmMain.PanMsgBackground.Background, 200), "PanMsgBackground Background");
                ModAnimation.AniStart(new[] { ModAnimation.AaOpacity(this, 1d, 120, 60), ModAnimation.AaDouble(i => this.TransformPos.Y = Conversions.ToDouble(this.TransformPos.Y + i), -this.TransformPos.Y, 300, 60, new ModAnimation.AniEaseOutBack(ModAnimation.AniEasePower.Weak)), ModAnimation.AaDouble(i => this.TransformRotate.Angle = Conversions.ToDouble(this.TransformRotate.Angle + i), -this.TransformRotate.Angle, 300, 60, new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Weak)) }, "MyMsgBox " + Uuid);
                // 记录日志
                PCL.ModBase.Log("[Control] 输入弹窗：" + this.LabTitle.Text);
            }

            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "输入弹窗加载失败", PCL.ModBase.LogLevel.Hint);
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
            this.TextArea.Validate(); // #5773
            if (MyConverter.IsExited || !this.TextArea.IsValidated)
                return;
            MyConverter.IsExited = true;
            MyConverter.Result = this.TextArea.Text;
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

        private void TextCaption_ValidateChanged(object sender, EventArgs e)
        {
            this.Btn1.IsEnabled = this.TextArea.IsValidated;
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