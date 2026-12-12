internal static class CutoffSelection
{
    public static (string[] Included, string[] BoundaryTie) Select(string[][] groups, int capacity)
    {
        List<string> included = [];

        foreach (string[] tier in groups)
        {
            if (included.Count == capacity)
                break;

            if (included.Count + tier.Length > capacity)
                return ([], tier);

            included.AddRange(tier);
        }

        return (included.ToArray(), []);
    }
}