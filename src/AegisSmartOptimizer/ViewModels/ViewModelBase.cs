using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    public abstract string Title { get; }
}
