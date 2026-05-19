using System.Windows;
using System.Windows.Controls;

namespace AegisSmartOptimizer.Controls;

public partial class LogViewer : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(LogViewer), new PropertyMetadata(string.Empty));

    public LogViewer()
    {
        InitializeComponent();
    }

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
}
