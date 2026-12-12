namespace SelfStudy.Core;

public static class RandomExtensions
{
    /// <summary>Fisher–Yates 셔플 (제자리)</summary>
    public static void Shuffle<T>(this IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <summary>a 이상 b 이하 정수</summary>
    public static int Between(this Random rng, int min, int max) => rng.Next(min, max + 1);

    public static bool Coin(this Random rng) => rng.Next(2) == 0;
}
