using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{

    [ContentProperty("Inlines")]
    public partial class MyCheckBox
    {

        // 基础

        public int Uuid = PCL.ModBase.GetUuid();
        /// <summary>
    /// 复选框勾选状态改变。
    /// </summary>
    /// <param name="user">是否为用户手动改变的勾选状态。</param>
        public event ChangeEventHandler Change;

        public delegate void ChangeEventHandler(object sender, bool user);
        public event PreviewChangeEventHandler PreviewChange;

        public delegate void PreviewChangeEventHandler(object sender, PCL.ModBase.RouteEventArgs e);

        public MyCheckBox()
        {
            this.MouseLeftButtonUp += (_, __) => Checkbox_MouseUp();
            this.MouseLeftButtonDown += (_, __) => Checkbox_MouseDown();
            this.MouseLeave += (_, __) => Checkbox_MouseLeave();
            this.IsEnabledChanged += (_, __) => Checkbox_IsEnabledChanged();
            this.MouseEnter += (_, __) => Checkbox_MouseEnterAnimation();
            this.MouseLeave += (_, __) => Checkbox_MouseLeaveAnimation();
        }
        public void RaiseChange()
        {
            Change?.Invoke(this, false);
        } // 使外部程序引发本控件的 Change 事件

        // 自定义属性
        public bool? Checked
        {
            get
            {
                return (bool?)this.GetValue(CheckedProperty);
            }
            set
            {
                SetChecked(value, false);
            }
        }
        // 在使用 XAML 设置 Checked 属性时，不会触发 Checked_Set 方法，所以需要在这里手动触发 UI 改变
        public static readonly DependencyProperty CheckedProperty = DependencyProperty.Register("Checked", typeof(bool?), typeof(MyCheckBox), new PropertyMetadata(false, (d, e) => { if (!d.IsLoaded) d.SyncUI(); }));

        public bool IsThreeState
        {
            get
            {
                return Conversions.ToBoolean(this.GetValue(IsThreeStateProperty));
            }
            set
            {
                this.SetValue(IsThreeStateProperty, value);
            }
        } // 是否为三态复选框
          /// <summary>
    /// 是否为三态复选框。
    /// </summary>
        public static readonly DependencyProperty IsThreeStateProperty = DependencyProperty.Register("IsThreeState", typeof(bool), typeof(MyCheckBox), new PropertyMetadata(false));

        private const int AnimationTimeOfCheck = 150; // 勾选状态变更动画长度
        private bool? _previousState = false; // 上一次的勾选状态
                                              /// <summary>
    /// 手动设置 Checked 属性。
    /// </summary>
    /// <param name="value">新的 Checked 属性。</param>
    /// <param name="user">是否由用户引发。</param>
        public void SetChecked(bool? value, bool user)
        {
            try
            {
                if (Checked is var arg1 && value.HasValue && arg1.HasValue && value.Value == arg1.Value)
                    return;

                // Preview 事件
                if ((!value.HasValue || value.Value) && user && value.HasValue)
                {
                    var e = new PCL.ModBase.RouteEventArgs(user);
                    PreviewChange?.Invoke(this, e);
                    if (e.Handled)
                    {
                        MouseDowned = true;
                        Checkbox_MouseLeave();
                        MouseDowned = false;
                        return;
                    }
                }

                // 判断真实勾选状态
                var isChecked = GetFinalState(value, IsThreeState);

                _previousState = Checked; // 记录上一次的勾选状态
                this.SetValue(CheckedProperty, isChecked);
                if (this.IsLoaded)
                    Change?.Invoke(this, user);

                // 更改动画
                SyncUI();
            }
            catch (Exception ex)
            {
                PCL.ModBase.Log(ex, "设置 Checked 失败");
            }
        }
        private void SyncUI()
        {
            if (ModAnimation.AniControlEnabled == 0 && this.IsLoaded) // 防止默认属性变更触发动画
            {
                AllowMouseDown = false;

                var isChecked = GetFinalState(Checked, IsThreeState);

                switch (true)
                {
                    case object _ when isChecked.HasValue ? isChecked.Value == true : (bool?)null:
                        {
                            switch (true)
                            {
                                case object _ when _previousState.HasValue ? _previousState.Value == false : (bool?)null:
                                    {
                                        // 由无变有
                                        AniBackgroundScale();
                                        AniCheckShow();
                                        AniColorChecked();
                                        AniAllowMouseDown();
                                        break;
                                    }
                                case object _ when _previousState is null:
                                    {
                                        // 由空变有
                                        AniBackgroundScale();
                                        AniIndeterminateHide();
                                        AniCheckShow();
                                        AniColorChecked();
                                        AniAllowMouseDown();
                                        break;
                                    }
                            }

                            break;
                        }

                    case object _ when isChecked.HasValue ? isChecked.Value == false : (bool?)null:
                        {
                            switch (true)
                            {
                                case object _ when _previousState.HasValue ? _previousState.Value == true : (bool?)null:
                                    {
                                        // 由有变无
                                        AniBackgroundScale();
                                        AniCheckHide();
                                        AniColorUnchecked();
                                        AniAllowMouseDown();
                                        break;
                                    }
                                case object _ when _previousState is null:
                                    {
                                        // 由空变无
                                        AniBackgroundScale();
                                        AniIndeterminateHide();
                                        AniCheckHide();
                                        AniColorUnchecked();
                                        AniAllowMouseDown();
                                        break;
                                    }
                            }

                            break;
                        }
                    case object _ when isChecked is null:
                        {
                            switch (true)
                            {
                                case object _ when _previousState.HasValue ? _previousState.Value == true : (bool?)null:
                                    {
                                        // 由有变空
                                        AniBackgroundScale();
                                        AniCheckHide();
                                        AniIndeterminateShow();
                                        AniColorUnchecked();
                                        AniAllowMouseDown();
                                        break;
                                    }
                                case object _ when _previousState.HasValue ? _previousState.Value == false : (bool?)null:
                                    {
                                        // 由无变空
                                        AniBackgroundScale();
                                        AniIndeterminateShow();
                                        AniColorUnchecked();
                                        AniAllowMouseDown();
                                        break;
                                    }
                            }

                            break;
                        }
                }
            }

            // If Checked Then
            // '由无变有
            // AniStart({
            // AaScale(ShapeBorder, 12 - ShapeBorder.Width, AnimationTimeOfCheck, , New AniEaseOutFluent, , True),
            // AaScaleTransform(ShapeCheck, 1 - CType(ShapeCheck.RenderTransform, ScaleTransform).ScaleX, AnimationTimeOfCheck * 2, AnimationTimeOfCheck * 0.7, New AniEaseOutBack(AniEasePower.Weak)),
            // AaScale(ShapeBorder, 6, AnimationTimeOfCheck * 2, AnimationTimeOfCheck * 0.7, New AniEaseOutBack, , True)
            // }, "MyCheckBox Scale " & Uuid)
            // AniStart({
            // AaColor(ShapeBorder, Border.BorderBrushProperty, If(IsEnabled, If(IsMouseOver, "ColorBrush3", "ColorBrush2"), "ColorBrushGray4"), AnimationTimeOfCheck)
            // }, "MyCheckBox BorderColor " & Uuid)
            // AniStart({
            // AaCode(Sub() AllowMouseDown = True, AnimationTimeOfCheck * 2)
            // }, "MyCheckBox AllowMouseDown " & Uuid)
            // Else
            // '由有变无
            // AniStart({
            // AaScale(ShapeBorder, 12 - ShapeBorder.Width, AnimationTimeOfCheck, , New AniEaseOutFluent, , True),
            // AaScaleTransform(ShapeCheck, -CType(ShapeCheck.RenderTransform, ScaleTransform).ScaleX, AnimationTimeOfCheck * 0.9, , New AniEaseInFluent(AniEasePower.Weak)),
            // AaScale(ShapeBorder, 6, AnimationTimeOfCheck * 2, AnimationTimeOfCheck * 0.7, New AniEaseOutBack, , True)
            // }, "MyCheckBox Scale " & Uuid)
            // AniStart({
            // AaColor(ShapeBorder, Border.BorderBrushProperty, If(IsEnabled, If(IsMouseOver, "ColorBrush3", "ColorBrush1"), "ColorBrushGray4"), AnimationTimeOfCheck)
            // }, "MyCheckBox BorderColor " & Uuid)
            // AniStart({
            // AaCode(Sub() AllowMouseDown = True, AnimationTimeOfCheck * 2)
            // }, "MyCheckBox AllowMouseDown " & Uuid)
            // End If
            else
            {
                // 不使用动画
                ModAnimation.AniStop("MyCheckBox Background Scale " + Uuid);
                ModAnimation.AniStop("MyCheckBox Check Scale Show" + Uuid);
                ModAnimation.AniStop("MyCheckBox Check Scale Hide" + Uuid);
                ModAnimation.AniStop("MyCheckBox Indeterminate Scale Show" + Uuid);
                ModAnimation.AniStop("MyCheckBox Indeterminate Scale Hide" + Uuid);
                ModAnimation.AniStop("MyCheckBox BorderColor " + Uuid);
                ModAnimation.AniStop("MyCheckBox AllowMouseDown " + Uuid);
                if (Checked == true)
                {
                    ((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleX = 1d;
                    ((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleY = 1d;
                    this.ShapeBorder.SetResourceReference(Border.BorderBrushProperty, this.IsEnabled ? "ColorBrush2" : "ColorBrushGray4");
                }
                else
                {
                    ((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleX = 0d;
                    ((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleY = 0d;
                    this.ShapeBorder.SetResourceReference(Border.BorderBrushProperty, this.IsEnabled ? "ColorBrush1" : "ColorBrushGray4");
                }
            }
        }

        public InlineCollection Inlines
        {
            get
            {
                return this.LabText.Inlines;
            }
        }
        public string Text
        {
            get
            {
                return Conversions.ToString(this.GetValue(TextProperty));
            }
            set
            {
                this.SetValue(TextProperty, value);
            }
        } // 内容
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register("Text", typeof(string), typeof(MyCheckBox), new PropertyMetadata(new PropertyChangedCallback((sender, e) => { if (!(sender == null)) ((MyCheckBox)sender).LabText.Text = Conversions.ToString(e.NewValue); })));

        // 点击事件

        private bool MouseDowned = false;
        private bool AllowMouseDown = true;
        private void Checkbox_MouseUp()
        {
            if (!MouseDowned)
                return;
            PCL.ModBase.Log("[Control] 按下复选框（" + (!Checked).ToString() + "）：" + Text);
            MouseDowned = false;
            if (IsThreeState)
            {
                switch (true)
                {
                    case object _ when Checked is { } arg2 ? arg2 == true : (bool?)null:
                        {
                            SetChecked(default, true);
                            break;
                        }
                    case object _ when Checked is { } arg3 ? arg3 == false : (bool?)null:
                        {
                            SetChecked(true, true);
                            break;
                        }
                    case object _ when Checked is null:
                        {
                            SetChecked(false, true);
                            break;
                        }
                }
                ModAnimation.AniStart(ModAnimation.AaColor(this.ShapeBorder, Border.BackgroundProperty, "ColorBrushHalfWhite", 100), "MyCheckBox Background " + Uuid);
                return;
            }
            SetChecked(!Checked, true);
            ModAnimation.AniStart(ModAnimation.AaColor(this.ShapeBorder, Border.BackgroundProperty, "ColorBrushHalfWhite", 100), "MyCheckBox Background " + Uuid);
        }
        private void Checkbox_MouseDown()
        {
            if (!AllowMouseDown)
                return;
            MouseDowned = true;
            this.Focus();
            ModAnimation.AniStart(ModAnimation.AaColor(this.ShapeBorder, Border.BackgroundProperty, "ColorBrushBg1", 100), "MyCheckBox Background " + Uuid);
            if (Checked == true)
            {
                ModAnimation.AniStart(new[] { ModAnimation.AaScale(this.ShapeBorder, 16.5d - this.ShapeBorder.Width, 1000, Ease: new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Strong), Absolute: true), ModAnimation.AaScaleTransform(this.ShapeCheck, 0.9d - ((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleX, 1000, Ease: new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Strong)) }, "MyCheckBox Scale " + Uuid);
            }
            else
            {
                ModAnimation.AniStart(ModAnimation.AaScale(this.ShapeBorder, 16.5d - this.ShapeBorder.Width, 1000, Ease: new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Strong), Absolute: true), "MyCheckBox Scale " + Uuid);
            }
        }
        private void Checkbox_MouseLeave()
        {
            if (!MouseDowned)
                return;
            MouseDowned = false;
            ModAnimation.AniStart(ModAnimation.AaColor(this.ShapeBorder, Border.BackgroundProperty, "ColorBrushHalfWhite", 100), "MyCheckBox Background " + Uuid);
            if (Checked == true)
            {
                ModAnimation.AniStart(new[] { ModAnimation.AaScale(this.ShapeBorder, 18d - this.ShapeBorder.Width, 400, Ease: new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Strong), Absolute: true), ModAnimation.AaScaleTransform(this.ShapeCheck, 1d - ((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleX, 500, Ease: new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Strong)) }, "MyCheckBox Scale " + Uuid);
            }
            else
            {
                ModAnimation.AniStart(ModAnimation.AaScale(this.ShapeBorder, 18d - this.ShapeBorder.Width, 400, Ease: new ModAnimation.AniEaseOutFluent(ModAnimation.AniEasePower.Strong), Absolute: true), "MyCheckBox Scale " + Uuid);
            }
        }

        // 指向动画

        private const int AnimationTimeOfMouseIn = 100;
        private const int AnimationTimeOfMouseOut = 200;
        private void Checkbox_IsEnabledChanged()
        {
            if (this.IsLoaded && ModAnimation.AniControlEnabled == 0) // 防止默认属性变更触发动画
            {
                // 有动画
                if (this.IsEnabled)
                {
                    // 可用
                    Checkbox_MouseLeaveAnimation();
                }
                else
                {
                    // 不可用
                    ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.ShapeBorder, Border.BorderBrushProperty, PCL.ModSecret.ColorGray4 - this.ShapeBorder.BorderBrush, AnimationTimeOfMouseOut) }, "MyCheckBox BorderColor " + Uuid);
                    ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.LabText, TextBlock.ForegroundProperty, PCL.ModSecret.ColorGray4 - this.LabText.Foreground, AnimationTimeOfMouseOut) }, "MyCheckBox TextColor " + Uuid);
                }
            }
            else
            {
                // 无动画
                ModAnimation.AniStop("MyCheckBox TextColor " + Uuid);
                ModAnimation.AniStop("MyCheckBox BorderColor " + Uuid);
                this.LabText.SetResourceReference(TextBlock.ForegroundProperty, this.IsEnabled ? "ColorBrush1" : "ColorBrushGray4");
                this.ShapeBorder.SetResourceReference(Border.BorderBrushProperty, this.IsEnabled ? Checked == true ? "ColorBrush2" : "ColorBrush1" : "ColorBrushGray4");
            }
        }
        private void Checkbox_MouseEnterAnimation()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.LabText, TextBlock.ForegroundProperty, "ColorBrush3", AnimationTimeOfMouseIn) }, "MyCheckBox TextColor " + Uuid);
            ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.ShapeBorder, Border.BorderBrushProperty, "ColorBrush3", AnimationTimeOfMouseIn) }, "MyCheckBox BorderColor " + Uuid);
        }
        private void Checkbox_MouseLeaveAnimation()
        {
            if (!this.IsEnabled)
                return; // MouseLeave 比 IsEnabledChanged 后执行，所以如果自定义事件修改了 IsEnabled，将导致显示错误
            ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.LabText, TextBlock.ForegroundProperty, this.IsEnabled ? "ColorBrush1" : "ColorBrushGray4", AnimationTimeOfMouseOut) }, "MyCheckBox TextColor " + Uuid);
            ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.ShapeBorder, Border.BorderBrushProperty, this.IsEnabled ? Checked == true ? "ColorBrush2" : "ColorBrush1" : "ColorBrushGray4", AnimationTimeOfMouseOut) }, "MyCheckBox BorderColor " + Uuid);
        }

        // 动画
        private void AniBackgroundScale()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaScale(this.ShapeBorder, 12d - this.ShapeBorder.Width, AnimationTimeOfCheck, Ease: new ModAnimation.AniEaseOutFluent(), Absolute: true), ModAnimation.AaScale(this.ShapeBorder, 6d, AnimationTimeOfCheck * 2, (int)Math.Round(AnimationTimeOfCheck * 0.7d), new ModAnimation.AniEaseOutBack(), Absolute: true) }, "MyCheckBox Background Scale " + Uuid);
        }
        private void AniCheckShow()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaScaleTransform(this.ShapeCheck, 1d - ((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleX, AnimationTimeOfCheck * 2, (int)Math.Round(AnimationTimeOfCheck * 0.7d), new ModAnimation.AniEaseOutBack(ModAnimation.AniEasePower.Weak)) }, "MyCheckBox Check Scale Show" + Uuid);
        }
        private void AniCheckHide()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaScaleTransform(this.ShapeCheck, -((ScaleTransform)this.ShapeCheck.RenderTransform).ScaleX, (int)Math.Round(AnimationTimeOfCheck * 0.9d), Ease: new ModAnimation.AniEaseInFluent(ModAnimation.AniEasePower.Weak)) }, "MyCheckBox Check Scale Hide" + Uuid);
        }
        private void AniIndeterminateShow()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaScaleTransform(this.ShapeIndeterminate, 1d - ((ScaleTransform)this.ShapeIndeterminate.RenderTransform).ScaleX, AnimationTimeOfCheck * 2, (int)Math.Round(AnimationTimeOfCheck * 0.7d), new ModAnimation.AniEaseOutBack(ModAnimation.AniEasePower.Weak)) }, "MyCheckBox Indeterminate Scale Show" + Uuid);
        }
        private void AniIndeterminateHide()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaScaleTransform(this.ShapeIndeterminate, -((ScaleTransform)this.ShapeIndeterminate.RenderTransform).ScaleX, (int)Math.Round(AnimationTimeOfCheck * 0.9d), Ease: new ModAnimation.AniEaseInFluent(ModAnimation.AniEasePower.Weak)) }, "MyCheckBox Indeterminate Scale Hide" + Uuid);
        }
        private void AniAllowMouseDown()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaCode(() => AllowMouseDown = true, AnimationTimeOfCheck * 2) }, "MyCheckBox AllowMouseDown " + Uuid);
        }
        private void AniColorChecked()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.ShapeBorder, Border.BorderBrushProperty, this.IsEnabled ? this.IsMouseOver ? "ColorBrush3" : "ColorBrush2" : "ColorBrushGray4", AnimationTimeOfCheck) }, "MyCheckBox BorderColor " + Uuid);
        }
        private void AniColorUnchecked()
        {
            ModAnimation.AniStart(new[] { ModAnimation.AaColor(this.ShapeBorder, Border.BorderBrushProperty, this.IsEnabled ? this.IsMouseOver ? "ColorBrush3" : "ColorBrush1" : "ColorBrushGray4", AnimationTimeOfCheck) }, "MyCheckBox BorderColor " + Uuid);
        }

        private bool? GetFinalState(bool? value, bool isThreeState)
        {
            if (isThreeState)
            {
                // 三态复选框
                if (value.HasValue && value.Value == true)
                {
                    return true;
                }
                else if (value.HasValue && value.Value == false)
                {
                    return false;
                }
                else
                {
                    return default;
                } // 空值表示未选中状态
            }
            else
            {
                // 二态复选框
                return value == true ? true : false;
            }
        }
    }
}