using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.VisualBasic.CompilerServices;
using Newtonsoft.Json.Linq;

namespace PCL
{

    public partial class FontSelector
    {
        public static readonly DependencyProperty TooltipProperty = DependencyProperty.Register("Tooltip", typeof(string), typeof(FontSelector), new PropertyMetadata(null, OnTooltipChanged));


        public string Tooltip
        {
            get
            {
                return Conversions.ToString(this.GetValue(TooltipProperty));
            }
            set
            {
                this.SetValue(TooltipProperty, value);
            }
        }

        public FontSelector()
        {
            this.Loaded += FontSelector_Loaded;
        }

        private static void OnTooltipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FontSelector control = d as FontSelector;
            if (control is not null)
            {
                control.ComboFont.ToolTip = e.NewValue;
            }
        }

        public class CustomFontProperties
        {
            public string Name { get; set; }
            public FontFamily Font { get; set; }
            public string Tag { get; set; }
        }

        public ObservableCollection<CustomFontProperties> CustomFontCollection { get; private set; } = new ObservableCollection<CustomFontProperties>();

        public event SelectionChangedEventHandler SelectionChanged;

        public delegate void SelectionChangedEventHandler(object sender, SelectionChangedEventArgs e);

        private void FontSelector_Loaded(object sender, RoutedEventArgs e)
        {
            if (CustomFontCollection.Count == 0)
            {
                LoadFonts();
            }
        }

        private void LoadFonts()
        {
            this.Dispatcher.BeginInvoke(() =>
                {
                    this.ComboFont.IsEnabled = false;
                    CustomFontCollection.Add(new CustomFontProperties() { Name = "加载中..." });
                    this.ComboFont.SelectedIndex = 0;
                    ;
                    await Task.Run(() =>
                    {
                        foreach (var Font in Fonts.SystemFontFamilies)
                        {
                            try
                            {
                                // 忽略 Global 系列字体
                                if (Font.Source.StartsWith("Global "))
                                    continue;
                                // 尝试加载字体以检测是否可用
                                foreach (var Typeface in Font.GetTypefaces())
                                {
                                    ;
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                                    /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                                                       在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                                                       在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                                                    Input:
                                                                                                Dim glyph As Global.System.Windows.Media.GlyphTypeface = Nothing

                                                                     */
                                    Typeface.TryGetGlyphTypeface(out glyph);
                                    // ReSharper disable once UnusedVariable
                                    if (glyph is null)
                                        throw new NullReferenceException($"字形 {Typeface.FaceNames.GetForCurrentUiCulture("(unknown)")} 无法加载");
                                    ;
#error Cannot convert LocalDeclarationStatementSyntax - see comment for details
                                    /* Cannot convert LocalDeclarationStatementSyntax, System.NullReferenceException: 未将对象引用设置到对象的实例。
                                                                       在 ICSharpCode.CodeConverter.CSharp.CommonConversions.ShouldPreferExplicitType(ExpressionSyntax exp, ITypeSymbol expConvertedType, Boolean& isNothingLiteral)
                                                                       在 ICSharpCode.CodeConverter.CSharp.CommonConversions.<SplitVariableDeclarationsAsync>d__34.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<SplitVariableDeclarationsAsync>d__61.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.MethodBodyExecutableStatementVisitor.<VisitLocalDeclarationStatement>d__31.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.PerScopeStateVisitorDecorator.<AddLocalVariablesAsync>d__6.MoveNext()
                                                                    --- 引发异常的上一位置中堆栈跟踪的末尾 ---
                                                                       在 System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()
                                                                       在 ICSharpCode.CodeConverter.CSharp.CommentConvertingMethodBodyVisitor.<DefaultVisitInnerAsync>d__3.MoveNext()

                                                                    Input:
                                                                                                'ReSharper disable once UnusedVariable
                                                                                                Dim vbSucks = New Global.System.Windows.Media.GlyphTypeface(glyph.FontUri)

                                                                     */
                                }
                                availableFonts.Add(new KeyValuePair<string, FontFamily>(Font.FamilyNames.GetForCurrentUiCulture(), Font));
                            }
                            catch (Exception ex)
                            {
                                PCL.ModBase.Log(ex, "发现了一个无法加载的异常的字体：" + Font.Source, PCL.ModBase.LogLevel.Debug);
                            }
                        }
                        availableFonts.Sort((l, r) => string.Compare(l.Key, r.Key));
                    });
                    CustomFontCollection.Clear();
                    CustomFontCollection.Add(new CustomFontProperties()
                    {
                        Name = "默认",
                        Font = new FontFamily(new Uri("pack://application:,,,/"), "./Resources/#PCL English, Segoe UI, Microsoft YaHei UI"),
                        Tag = ""
                    });
                    foreach (var font in availableFonts)
                        CustomFontCollection.Add(new CustomFontProperties()
                        {
                            Name = font.Key,
                            Font = font.Value,
                            Tag = font.Value.Source
                        });
                    this.ComboFont.IsEnabled = true;

                    // 应用之前待设置的字体
                    if (_pendingFontTag is not null)
                    {
                        string pendingTag = _pendingFontTag;
                        _pendingFontTag = null;
                        SelectedFontTag = pendingTag;
                    }
                });
        }

        private string _pendingFontTag = null;

        public string SelectedFontTag
        {
            get
            {
                if (this.ComboFont.SelectedItem is null)
                    return "";
                CustomFontProperties selectedFont = this.ComboFont.SelectedItem as CustomFontProperties;
                if (selectedFont is null)
                    return "";
                return selectedFont.Tag;
            }
            set
            {
                // 如果字体还在加载中，延迟设置
                if (CustomFontCollection.Count == 0 || CustomFontCollection.Count == 1 && CustomFontCollection[0].Name == "加载中...")
                {
                    _pendingFontTag = value;
                    return;
                }

                var targetSelection = CustomFontCollection.FirstOrDefault(i => (i.Tag ?? "") == (value ?? ""));
                if (targetSelection is null)
                {
                    this.ComboFont.SelectedIndex = 0;
                }
                else
                {
                    this.ComboFont.SelectedItem = targetSelection;
                }
            }
        }

        public int SelectedIndex
        {
            get
            {
                return this.ComboFont.SelectedIndex;
            }
            set
            {
                this.ComboFont.SelectedIndex = value;
            }
        }

        public bool IsEnabled
        {
            get
            {
                return this.ComboFont.IsEnabled;
            }
            set
            {
                this.ComboFont.IsEnabled = value;
            }
        }

        private void ComboFont_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectionChanged?.Invoke(sender, e);
        }

    }
}