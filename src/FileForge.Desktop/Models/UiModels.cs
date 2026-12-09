using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using FileForge.Core.Models;

namespace FileForge.Desktop.Models;

public enum OperationState { Ready, Searching, Cancelling, Completed, CompletedWithWarnings, Cancelled, Failed, NoResults }
public enum OutcomeFilter { All, Found, Missing, MultipleMatches, Unresolved, FilteredOut }
public enum EntryFilter { All, Files, Folders }
public sealed record Choice<T>(T Value, string Label, string Description = "")
{
    public override string ToString() => Label;
}
public sealed record ErrorItem(string Path, string Code, string Message, string Impact)
{
    public static ErrorItem From(SearchError error) => new(error.Path, error.Code, error.Message,
        error.Code.StartsWith("Invalid", StringComparison.Ordinal) || error.Code == "NoTerms"
            ? "Search could not start. Correct the configuration and try again."
            : "Results may be incomplete. Unmatched terms remain unresolved.");
    public override string ToString() => $"{Code}: {Message}\nPath: {Path}\nImpact: {Impact}";
}

/// <summary>One collection reset per batch, avoiding thousands of individual UI notifications.</summary>
public sealed class BatchCollection<T> : ObservableCollection<T>
{
    public void ReplaceWith(IEnumerable<T> values)
    {
        var snapshot = values.ToArray();
        Items.Clear();
        foreach (var value in snapshot) Items.Add(value);
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
