using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace UIFramework;

/// <summary>
/// A table's rows that are replaced as a whole. Cleared and added one by one, a filtered view and its table followed
/// every single row, and the time grew with the square of the rows: 20,000 log entries held the window for seconds.
/// </summary>
internal sealed class ReplaceableRows<T> : ObservableCollection<T>
{
    public ReplaceableRows(IEnumerable<T> rows) : base(rows)
    {
    }

    /// <summary>Puts <paramref name="rows"/> in place of all there are and tells of it once.</summary>
    public void ReplaceAll(IEnumerable<T> rows)
    {
        CheckReentrancy();
        Items.Clear();
        foreach (T row in rows)
            Items.Add(row);
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
