namespace FocusFlow.BLL.Calculators;

public static class RankingCalculator
{
    public static IReadOnlyList<(T Item, int Rank)> Rank<T>(IEnumerable<T> orderedItems, Func<T, int> scoreSelector)
    {
        var result = new List<(T, int)>();
        var lastScore = int.MinValue;
        var currentRank = 0;
        var index = 0;

        foreach (var item in orderedItems)
        {
            index++;
            var score = scoreSelector(item);
            if (index == 1 || score != lastScore)
            {
                currentRank = index;
            }

            result.Add((item, currentRank));
            lastScore = score;
        }

        return result;
    }
}
