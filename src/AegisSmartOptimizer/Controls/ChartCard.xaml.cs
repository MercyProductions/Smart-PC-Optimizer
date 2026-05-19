using System.Windows;
using System.Windows.Controls;

namespace AegisSmartOptimizer.Controls;

public partial class ChartCard : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(ChartCard), new PropertyMetadata(string.Empty));
    public static readonly DependencyProperty DetailProperty = DependencyProperty.Register(nameof(Detail), typeof(string), typeof(ChartCard), new PropertyMetadata(string.Empty));
    public static readonly DependencyProperty HeaderContentProperty = DependencyProperty.Register(nameof(HeaderContent), typeof(object), typeof(ChartCard), new PropertyMetadata(null));
    public static readonly DependencyProperty ChartContentProperty = DependencyProperty.Register(nameof(ChartContent), typeof(object), typeof(ChartCard), new PropertyMetadata(null));

    public ChartCard()
    {
        InitializeComponent();
    }

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Detail { get => (string)GetValue(DetailProperty); set => SetValue(DetailProperty, value); }
    public object HeaderContent { get => GetValue(HeaderContentProperty); set => SetValue(HeaderContentProperty, value); }
    public object ChartContent { get => GetValue(ChartContentProperty); set => SetValue(ChartContentProperty, value); }
}
