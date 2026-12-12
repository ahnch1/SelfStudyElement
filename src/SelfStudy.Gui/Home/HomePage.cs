using SelfStudy.Gui.Arithmetic;
using SelfStudy.Gui.Common;
using SelfStudy.Gui.Vocab;

namespace SelfStudy.Gui.Home;

/// <summary>시작 화면: 국어 단어장 / 수학 연습</summary>
public sealed class HomePage : StudyPage
{
    public HomePage(AppServices services) : base(services)
    {
        var layout = Ui.Stack(28, 0, 44, 0, 28);
        layout.Controls.Add(Ui.Label("오늘도 즐겁게 공부해 볼까요?", 26f, Theme.Text, bold: true, ContentAlignment.BottomCenter), 0, 0);
        layout.Controls.Add(Ui.Label("공부할 과목을 골라요", 15f, Theme.SubText), 0, 1);

        var vocab = Tile("국어 단어장\n\n가  나  다", Theme.Blue, (_, _) => Navigator.Show(new VocabPage(Services)));
        var math = Tile("수학 연습\n\n1 + 2 = ?", Theme.Orange, (_, _) => Navigator.Show(new MathSetupPage(Services)));
        var tiles = Ui.CenteredRow(vocab, math);
        tiles.AutoSize = false;
        layout.Controls.Add(tiles, 0, 2);

        int stars = Services.Records.Data.StarsOn(DateTime.Today);
        string starText = stars > 0 ? $"오늘 모은 별  ★ {stars}개" : "수학 문제를 한 번에 맞히면 별을 모을 수 있어요  ★";
        layout.Controls.Add(Ui.Label(starText, 16f, Theme.Orange, bold: true), 0, 3);
        Controls.Add(layout);
    }

    static Button Tile(string text, Color color, EventHandler click)
    {
        var b = Ui.Button(text, color, 28f, click);
        b.AutoSize = false;
        b.Size = new Size(Ui.S(340), Ui.S(260));
        b.Margin = new Padding(Ui.S(24));
        return b;
    }
}
