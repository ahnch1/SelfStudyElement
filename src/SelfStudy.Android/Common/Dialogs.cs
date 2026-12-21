using Android.App;
using Android.Content;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;

namespace SelfStudy.Droid;

/// <summary>테마 창 (Windows 의 작은 Form 들 대신): 둥근 크림색 판 위에 내용</summary>
public static class Dialogs
{
    /// <summary>내용 뷰를 창으로 띄움. 돌려받은 Dialog 로 닫음</summary>
    public static Dialog Show(Context c, View content, bool cancelable = true, Action? dismissed = null, int widthPx = 0)
    {
        var d = new Dialog(c);
        d.RequestWindowFeature((int)WindowFeatures.NoTitle);
        var frame = new FrameLayout(c);
        var back = new GradientDrawable();
        back.SetColor(AppTheme.Background);
        back.SetCornerRadius(Ui.Sf(20));
        back.SetStroke(Ui.S(2), AppTheme.Line);
        frame.Background = back;
        frame.SetPadding(Ui.S(24), Ui.S(20), Ui.S(24), Ui.S(20));
        frame.AddView(content);
        d.SetContentView(frame);
        d.SetCancelable(cancelable);
        d.Window?.SetBackgroundDrawable(new ColorDrawable(Android.Graphics.Color.Transparent));
        if (dismissed is not null) d.DismissEvent += (_, _) => dismissed();
        d.Show();
        if (widthPx > 0) d.Window?.SetLayout(Math.Min(widthPx, c.Resources!.DisplayMetrics!.WidthPixels - Ui.S(24)), ViewGroup.LayoutParams.WrapContent);
        return d;
    }

    /// <summary>
    /// 묻는 창: 메시지 + 하는 일을 글자로 쓴 버튼들 (Windows ChoiceForm). 누른 버튼 차례 번호, 닫으면 -1
    /// </summary>
    public static void Ask(Context c, string title, string message, Action<int> answer, params (string Text, ButtonStyle Style)[] choices)
    {
        var column = new LinearLayout(c) { Orientation = Orientation.Vertical };
        column.AddView(Ui.Text(c, title, 18f, AppTheme.Text, bold: true), Ui.Lp(-1, -2));
        column.AddView(Ui.Text(c, message, 15f), Ui.Lp(-1, -2, 0, 6));
        LinearLayout row = null!;
        int chosen = -1;
        Dialog? dialog = null;
        int perRow = choices.Length > 3 ? 2 : choices.Length; // 넷 이상이면 두 개씩 줄을 나눔
        for (int i = 0; i < choices.Length; i++)
        {
            if (i % Math.Max(1, perRow) == 0)
            {
                row = new LinearLayout(c) { Orientation = Orientation.Horizontal };
                row.SetGravity(GravityFlags.Center);
                column.AddView(row, Ui.Lp(-1, -2));
            }
            int index = i;
            row.AddView(Ui.Button(c, choices[i].Text, choices[i].Style, 16f, () => { chosen = index; dialog?.Dismiss(); }), Ui.Wrap(6));
        }
        dialog = Show(c, column, dismissed: () => answer(chosen), widthPx: Ui.S(700));
    }

    /// <summary>알림 (확인 버튼 하나)</summary>
    public static void Alert(Context c, string title, string message) =>
        Ask(c, title, message, _ => { }, ("확인", AppTheme.StartButton));
}
