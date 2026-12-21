namespace SelfStudy.Core.Vocab;

/// <summary>단어 카드 넘기기: 순서대로 / 무작위, 끝에서 다음은 처음으로</summary>
public sealed class WordDeck(Random rng)
{
    readonly List<WordEntry> cards = [];

    public bool Shuffled { get; private set; }
    public int Index { get; private set; }
    public int Count => cards.Count;
    public WordEntry? Current => cards.Count == 0 ? null : cards[Index];

    /// <summary>카드 묶음을 새로 정함. 지금 보던 낱말이 새 묶음에 있으면 그 카드에 머묾 (무작위면 처음부터)</summary>
    public void Reset(IEnumerable<WordEntry> words, bool shuffle)
    {
        var keep = Current;
        cards.Clear();
        cards.AddRange(words);
        Shuffled = shuffle;
        if (shuffle) cards.Shuffle(rng);
        int i = keep is null || shuffle ? -1 : cards.IndexOf(keep);
        Index = Math.Max(0, i);
    }

    /// <summary>아무 카드로나 건너뜀 (처음 열 때 무작위 낱말)</summary>
    public void JumpRandom() { if (cards.Count > 0) Index = rng.Next(cards.Count); }

    public void Next() { if (cards.Count > 0) Index = (Index + 1) % cards.Count; }

    public void Previous() { if (cards.Count > 0) Index = (Index - 1 + cards.Count) % cards.Count; }

    public IReadOnlyList<WordEntry> Cards => cards;
}
