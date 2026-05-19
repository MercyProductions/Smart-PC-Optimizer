using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Models;

public sealed class MetricCard : ObservableObject
{
    private string _title = string.Empty;
    private string _value = string.Empty;
    private string _detail = string.Empty;
    private string _status = "Normal";

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }

    public string Detail
    {
        get => _detail;
        set => SetProperty(ref _detail, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
