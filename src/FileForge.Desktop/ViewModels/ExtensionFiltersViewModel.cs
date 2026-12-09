using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
namespace FileForge.Desktop.ViewModels;

/// <summary>Two fixed roles with a single expanded category editor and explicit conflict resolution.</summary>
public sealed class ExtensionFiltersViewModel : ObservableObject
{
    public ExtensionSelectorViewModel Include { get; } = new();
    public ExtensionSelectorViewModel Exclude { get; } = new(exclusion:true);
    public event Action? Changed;
    public RelayCommand AllowIncludedFormatsCommand { get; }
    private string[] Conflicts => Include.GetExtensions().Intersect(Exclude.GetExtensions(),StringComparer.OrdinalIgnoreCase).ToArray();
    public bool HasConflicts => Conflicts.Length>0;
    public string ConflictMessage => !HasConflicts?"":
        $"{Format(Conflicts)} {(Conflicts.Length==1?"is":"are")} selected for both search and ignore. Ignored formats will not be found.";
    public string EffectiveSummary
    {
        get
        {
            var include=Include.GetExtensions();var exclude=Exclude.GetExtensions();
            if(include.Length==0)return exclude.Length==0?"All file formats":"All formats except "+Format(exclude);
            var effective=include.Except(exclude,StringComparer.OrdinalIgnoreCase).ToArray();
            return effective.Length==0?"No file formats will match: every selected format is ignored.":"Will search: "+Format(effective);
        }
    }
    private static string Format(IEnumerable<string> extensions)=>string.Join(", ",extensions.Select(x=>"."+x));
    public ExtensionFiltersViewModel()
    {
        AllowIncludedFormatsCommand=new(()=>Exclude.RemoveExtensions(Conflicts),()=>HasConflicts);
        Include.Changed+=SelectionChanged;Exclude.Changed+=SelectionChanged;
        Include.PropertyChanged+=(_,args)=>{if(args.PropertyName==nameof(Include.IsExpanded)&&Include.IsExpanded)Exclude.IsExpanded=false;};
        Exclude.PropertyChanged+=(_,args)=>{if(args.PropertyName==nameof(Exclude.IsExpanded)&&Exclude.IsExpanded)Include.IsExpanded=false;};
    }
    private void SelectionChanged()
    {
        OnPropertyChanged(nameof(HasConflicts));OnPropertyChanged(nameof(ConflictMessage));OnPropertyChanged(nameof(EffectiveSummary));
        AllowIncludedFormatsCommand.NotifyCanExecuteChanged();Changed?.Invoke();
    }
}
