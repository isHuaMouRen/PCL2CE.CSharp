using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualBasic.CompilerServices;

namespace PCL
{
    public partial class MySearchBox : MyCard
    {

        public event TextChangedEventHandler TextChanged;

        public delegate void TextChangedEventHandler(object sender, EventArgs e);

        public MySearchBox()
        {
            Loaded += MySearchBox_Loaded;
        }
        private void MySearchBox_Loaded(object sender, RoutedEventArgs e)
        {
            this.TextBox.Focus();
        }

        // 属性
        public string HintText
        {
            get
            {
                return this.TextBox.HintText;
            }
            set
            {
                this.TextBox.HintText = value;
            }
        }
        public string Text
        {
            get
            {
                return this.TextBox.Text;
            }
            set
            {
                this.TextBox.Text = value;
            }
        }
        public Visibility SearchButtonVisibility
        {
            get
            {
                return (Visibility)Conversions.ToByte(this.BtnSearch.Visibility == Visibility.Visible);
            }
            set
            {
                this.BtnClear.Margin = new Thickness(0d, 0d, value == Visibility.Visible ? 70 : 10, 0d);
                this.BtnSearch.Visibility = value;
            }
        }

        private void Text_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(this.TextBox.Text))
            {
                ModAnimation.AniStart(ModAnimation.AaOpacity(this.BtnClear, -this.BtnClear.Opacity, 90), "MySearchBox ClearBtn " + Uuid);
                this.BtnClear.IsHitTestVisible = false;
            }
            else
            {
                ModAnimation.AniStart(ModAnimation.AaOpacity(this.BtnClear, 1d - this.BtnClear.Opacity, 90), "MySearchBox ClearBtn " + Uuid);
                this.BtnClear.IsHitTestVisible = true;
            }
            TextChanged?.Invoke(sender, e);
        }
        private void BtnClear_Click(object sender, EventArgs e)
        {
            this.TextBox.Text = "";
            this.TextBox.Focus();
        }
        public event SearchEventHandler Search;

        public delegate void SearchEventHandler(object sender, EventArgs e);
        private void BtnSearch_Click(object sender, EventArgs e)
        {
            Search?.Invoke(sender, e);
        }

    }
}