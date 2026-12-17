using System.Diagnostics;

namespace SortingComparison;

/// <summary>Результат сортировки.</summary>
public record SortResult(int[] SortedArray, long Comparisons, double ElapsedMilliseconds);

/// <summary>Модель: асинхронные алгоритмы сортировки + общий счётчик сравнений.</summary>
public class ArraySorter
{
    private long _totalComparisons;
    private readonly object _locker = new object();

    public long TotalComparisons
    {
        get { lock (_locker) { return _totalComparisons; } }
    }

    public void ResetTotal()
    {
        lock (_locker) { _totalComparisons = 0; }
    }

    public int[] GenerateRandomArray(int size)
    {
        Random rand = new Random();
        int[] array = new int[size];
        for (int i = 0; i < size; i++)
            array[i] = rand.Next(1000);
        return array;
    }

    // ---------- Публичные асинхронные методы ----------
    public Task<SortResult> BubbleSortAsync(int[] source, CancellationToken ct = default)
        => Task.Run(() => Run(source, BubbleSortCore, ct), ct);

    public Task<SortResult> QuickSortAsync(int[] source, CancellationToken ct = default)
        => Task.Run(() => Run(source, QuickSortCore, ct), ct);

    public Task<SortResult> InsertionSortAsync(int[] source, CancellationToken ct = default)
        => Task.Run(() => Run(source, InsertionSortCore, ct), ct);

    public Task<SortResult> HeapSortAsync(int[] source, CancellationToken ct = default)
        => Task.Run(() => Run(source, HeapSortCore, ct), ct);

    // ---------- Общая обёртка: копия массива, секундомер, счётчик ----------
    private SortResult Run(int[] source, Func<int[], CancellationToken, long> core, CancellationToken ct)
    {
        int[] array = (int[])source.Clone();
        var watch = Stopwatch.StartNew();

        long comparisons = core(array, ct);   // при отмене бросит OperationCanceledException

        watch.Stop();

        lock (_locker)                         // синхронизация общего счётчика
        {
            _totalComparisons += comparisons;
        }
        return new SortResult(array, comparisons, watch.Elapsed.TotalMilliseconds);
    }

    // ---------- Алгоритмы (возвращают число сравнений) ----------
    private static long BubbleSortCore(int[] array, CancellationToken ct)
    {
        long comparisons = 0;
        for (int i = 0; i < array.Length - 1; i++)
        {
            ct.ThrowIfCancellationRequested();
            for (int j = 0; j < array.Length - 1 - i; j++)
            {
                comparisons++;
                if (array[j] > array[j + 1])
                {
                    int temp = array[j];
                    array[j] = array[j + 1];
                    array[j + 1] = temp;
                }
            }
        }
        return comparisons;
    }

    private static long InsertionSortCore(int[] array, CancellationToken ct)
    {
        long comparisons = 0;
        for (int i = 1; i < array.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            int key = array[i];
            int j = i - 1;
            while (j >= 0 && array[j] > key)
            {
                comparisons++;
                array[j + 1] = array[j];
                j--;
            }
            if (j >= 0) comparisons++;
            array[j + 1] = key;
        }
        return comparisons;
    }

    private static long QuickSortCore(int[] array, CancellationToken ct)
    {
        long comparisons = 0;
        QuickSortRecursive(array, 0, array.Length - 1, ref comparisons, ct);
        return comparisons;
    }

    private static void QuickSortRecursive(int[] arr, int left, int right, ref long comparisons, CancellationToken ct)
    {
        if (left < right)
        {
            ct.ThrowIfCancellationRequested();
            int p = Partition(arr, left, right, ref comparisons);
            QuickSortRecursive(arr, left, p - 1, ref comparisons, ct);
            QuickSortRecursive(arr, p + 1, right, ref comparisons, ct);
        }
    }

    private static int Partition(int[] arr, int left, int right, ref long comparisons)
    {
        int pivot = arr[right];
        int i = left - 1;
        for (int j = left; j < right; j++)
        {
            comparisons++;
            if (arr[j] < pivot)
            {
                i++;
                (arr[i], arr[j]) = (arr[j], arr[i]);
            }
        }
        (arr[i + 1], arr[right]) = (arr[right], arr[i + 1]);
        return i + 1;
    }

    // Пирамидальная сортировка (задание для самостоятельного выполнения №1)
    private static long HeapSortCore(int[] a, CancellationToken ct)
    {
        long comparisons = 0;
        int n = a.Length;

        for (int i = n / 2 - 1; i >= 0; i--)
            Heapify(a, n, i, ref comparisons);

        for (int end = n - 1; end > 0; end--)
        {
            ct.ThrowIfCancellationRequested();
            (a[0], a[end]) = (a[end], a[0]);
            Heapify(a, end, 0, ref comparisons);
        }
        return comparisons;
    }

    private static void Heapify(int[] a, int size, int root, ref long comparisons)
    {
        while (true)
        {
            int largest = root;
            int l = 2 * root + 1;
            int r = 2 * root + 2;

            if (l < size)
            {
                comparisons++;
                if (a[l] > a[largest]) largest = l;
            }
            if (r < size)
            {
                comparisons++;
                if (a[r] > a[largest]) largest = r;
            }
            if (largest == root) return;

            (a[root], a[largest]) = (a[largest], a[root]);
            root = largest;
        }
    }
}
