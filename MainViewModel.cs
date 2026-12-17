using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SortingComparison;

public partial class MainViewModel : ObservableObject
{
    private const string RunningText = "Сортируется...";

    private readonly ArraySorter _sorter;
    private int[] _originalArray;
    private CancellationTokenSource _cts;
    private int _runningCount;   // число активных сортировок (меняется только в UI-потоке)

    // ---------- Наблюдаемые свойства ----------
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateArrayCommand))]
    private int _arraySize = 1000;

    [ObservableProperty]
    private string _originalArrayString;

    [ObservableProperty]
    private string _bubbleSortResult;

    [ObservableProperty]
    private string _quickSortResult;

    [ObservableProperty]
    private string _insertionSortResult;

    [ObservableProperty]
    private string _heapSortResult;

    [ObservableProperty]
    private string _totalComparisons = "Общее число сравнений: 0";

    // ---------- Команды ----------
    public IAsyncRelayCommand GenerateArrayCommand { get; }
    public IAsyncRelayCommand BubbleSortCommand { get; }
    public IAsyncRelayCommand QuickSortCommand { get; }
    public IAsyncRelayCommand InsertionSortCommand { get; }
    public IAsyncRelayCommand HeapSortCommand { get; }
    public IRelayCommand CancelAllCommand { get; }

    public MainViewModel()
    {
        _sorter = new ArraySorter();

        GenerateArrayCommand = new AsyncRelayCommand(GenerateArrayAsync, CanGenerateArray);
        BubbleSortCommand = new AsyncRelayCommand(BubbleSortAsync, CanSortBubble);
        QuickSortCommand = new AsyncRelayCommand(QuickSortAsync, CanSortQuick);
        InsertionSortCommand = new AsyncRelayCommand(InsertionSortAsync, CanSortInsertion);
        HeapSortCommand = new AsyncRelayCommand(HeapSortAsync, CanSortHeap);
        CancelAllCommand = new RelayCommand(CancelAll);
    }

    // ---------- Условия выполнения команд ----------
    private bool CanGenerateArray() => ArraySize > 0 && _runningCount == 0 && !GenerateArrayCommand.IsRunning;
    private bool CanSortBubble() => _originalArray != null && !BubbleSortCommand.IsRunning;
    private bool CanSortQuick() => _originalArray != null && !QuickSortCommand.IsRunning;
    private bool CanSortInsertion() => _originalArray != null && !InsertionSortCommand.IsRunning;
    private bool CanSortHeap() => _originalArray != null && !HeapSortCommand.IsRunning;

    // ---------- Генерация ----------
    private async Task GenerateArrayAsync()
    {
        await Task.Delay(100); // имитация небольшой задержки (можно убрать)

        int size = ArraySize;
        _originalArray = await Task.Run(() => _sorter.GenerateRandomArray(size));
        _sorter.ResetTotal();

        OriginalArrayString = "Исходный массив: " + string.Join(", ", _originalArray.Take(20))
                              + (_originalArray.Length > 20 ? "..." : "");

        BubbleSortResult = QuickSortResult = InsertionSortResult = HeapSortResult = null;
        TotalComparisons = "Общее число сравнений: 0";

        BubbleSortCommand.NotifyCanExecuteChanged();
        QuickSortCommand.NotifyCanExecuteChanged();
        InsertionSortCommand.NotifyCanExecuteChanged();
        HeapSortCommand.NotifyCanExecuteChanged();
    }

    // ---------- Сортировки ----------
    private Task BubbleSortAsync() =>
        RunSortAsync(_sorter.BubbleSortAsync, "Пузырьковая", s => BubbleSortResult = s);

    private Task QuickSortAsync() =>
        RunSortAsync(_sorter.QuickSortAsync, "Быстрая", s => QuickSortResult = s);

    private Task InsertionSortAsync() =>
        RunSortAsync(_sorter.InsertionSortAsync, "Вставками", s => InsertionSortResult = s);

    private Task HeapSortAsync() =>
        RunSortAsync(_sorter.HeapSortAsync, "Пирамидальная", s => HeapSortResult = s);

    /// <summary>Общий шаблон запуска сортировки: статус, await, вывод результата, обработка отмены.</summary>
    private async Task RunSortAsync(
        Func<int[], CancellationToken, Task<SortResult>> sort,
        string title,
        Action<string> setResult)
    {
        var data = _originalArray;
        var token = GetToken();

        setResult(RunningText);
        _runningCount++;
        GenerateArrayCommand.NotifyCanExecuteChanged();

        try
        {
            var result = await sort(data, token);   // после await — снова UI-поток
            setResult($"{title}: {FormatArray(result.SortedArray)}, время: {result.ElapsedMilliseconds:F2} мс, сравнений: {result.Comparisons}");
            UpdateTotalComparisons();
        }
        catch (OperationCanceledException)
        {
            setResult($"{title}: отменено");
        }
        finally
        {
            _runningCount--;
            GenerateArrayCommand.NotifyCanExecuteChanged();
        }
    }

    // ---------- Отмена ----------
    private CancellationToken GetToken()
    {
        if (_cts == null || _cts.IsCancellationRequested)
            _cts = new CancellationTokenSource();
        return _cts.Token;
    }

    private void CancelAll() => _cts?.Cancel();

    // ---------- Вспомогательные ----------
    private void UpdateTotalComparisons()
    {
        TotalComparisons = $"Общее число сравнений: {_sorter.TotalComparisons}";
    }

    private static string FormatArray(int[] arr)
    {
        if (arr.Length <= 10)
            return string.Join(", ", arr);
        return string.Join(", ", arr.Take(5)) + "...";
    }
}
