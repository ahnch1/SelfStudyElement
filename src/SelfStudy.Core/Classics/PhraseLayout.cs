namespace SelfStudy.Core.Classics;

/// <summary>카드의 글자 칸 배치 (Windows · Android 가 같이 씀)</summary>
public static class PhraseLayout
{
    /// <summary>마디 글자 수들을 줄로 나눔 (마디가 한 줄보다 길면 쪼갬). 줄마다 [마디 글자 수 …]</summary>
    public static List<List<int>> Rows(List<int> words, float cell, float width)
    {
        int perRow = Math.Max(1, (int)(width / cell));
        var rows = new List<List<int>> { new() };
        float x = 0, gap = cell * 0.35f;
        foreach (int word in words)
        {
            int left = word;
            while (left > 0)
            {
                var row = rows[^1];
                float need = (row.Count > 0 ? gap : 0) + left * cell;
                if (need <= width - x + 0.5f)
                {
                    row.Add(left);
                    x += need;
                    left = 0;
                }
                else if (row.Count == 0 || left > perRow)
                {
                    int fit = Math.Clamp((int)((width - x - (row.Count > 0 ? gap : 0)) / cell), 1, left);
                    if (row.Count > 0 && fit < 2) { rows.Add([]); x = 0; continue; }
                    row.Add(fit);
                    left -= fit;
                    rows.Add([]);
                    x = 0;
                }
                else { rows.Add([]); x = 0; }
            }
        }
        if (rows[^1].Count == 0) rows.RemoveAt(rows.Count - 1);
        return rows;
    }
}
