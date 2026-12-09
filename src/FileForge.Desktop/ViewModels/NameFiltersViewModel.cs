using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FileForge.Core.Matching;
using FileForge.Core.Models;
using FileForge.Desktop.Models;
namespace FileForge.Desktop.ViewModels;
public sealed record NegativeNameChip(string Text,RelayCommand RemoveCommand);
public sealed class NameFiltersViewModel:ObservableObject
{
    private string contains="",negativeText="",patternText="";private bool parentheses;private MatchMode patternMode=MatchMode.Contains;
    public event Action? Changed;
    public BatchCollection<NegativeNameChip> Chips {get;}=new();
    public string NameContains {get=>contains;set{if(SetProperty(ref contains,value))Changed?.Invoke();}}
    public string NegativeText {get=>negativeText;set=>SetProperty(ref negativeText,value);}
    public string PatternText {get=>patternText;set{if(SetProperty(ref patternText,value))Changed?.Invoke();}}
    public bool ExcludeParentheses {get=>parentheses;set{if(SetProperty(ref parentheses,value))Changed?.Invoke();}}
    public MatchMode PatternMode {get=>patternMode;set{if(SetProperty(ref patternMode,value))Changed?.Invoke();}}
    public IReadOnlyList<Choice<MatchMode>> PatternModes {get;}=new[]{new Choice<MatchMode>(MatchMode.Contains,"Text"),new(MatchMode.Wildcard,"Wildcard"),new(MatchMode.Regex,"Regex")};
    public string[] Negatives=>Chips.Select(x=>x.Text).ToArray();
    public string[] Patterns=>PatternText.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
    public bool HasFilters=>NameContains.Length>0||Chips.Count>0||ExcludeParentheses||PatternText.Length>0;
    public RelayCommand AddCommand {get;}
    public NameFiltersViewModel()
    {
        AddCommand=new(()=>{foreach(var text in NegativeText.Split([';','\r','\n'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {if(Chips.Any(x=>x.Text==text))continue;Chips.Add(new(text,new(()=>{var item=Chips.First(x=>x.Text==text);Chips.Remove(item);Changed?.Invoke();})));}NegativeText="";Changed?.Invoke();});
    }
    public SearchOptions Apply(SearchOptions options)=>options with{NameContains=NameContains,NameExcludes=Negatives,ExcludeParentheses=ExcludeParentheses,ExcludePatterns=Patterns,ExcludePatternMode=PatternMode};
    public void Clear(){contains=patternText=negativeText="";parentheses=false;Chips.Clear();OnPropertyChanged(nameof(NameContains));OnPropertyChanged(nameof(PatternText));OnPropertyChanged(nameof(ExcludeParentheses));OnPropertyChanged(nameof(NegativeText));Changed?.Invoke();}
}
