using UnityEngine;
using UnityEngine.UI;

// バトルの仮の表示: 1Pと2Pの画面ごとに、残り時間・ゲージ・ネタの数・結果を出す
// シーンに置いたCanvasの部品を参照して、値を入れるだけ（見た目の差し替えは、Canvas側で行う）
public class BattleHud : MonoBehaviour
{
    [System.Serializable]
    public class ScreenUi
    {
        public Text time;                 // 残り時間

        public RawImage selfIcon;         // 自分の寿司のアイコン
        public RawImage otherIcon;        // 相手の寿司のアイコン

        public Image selfBar;             // 自分のゲージ（「いっぱいの画像」のほう）

        public Text selfCount;            // 自分の、残りのネタの数（数字だけ）
        public Text selfLabel;            // 自分の「1P」「2P」の文字
        public GameObject selfLabel1P;    // 自分が1Pのときだけ出す画像など（文字の代わりに使う。空でもよい）
        public GameObject selfLabel2P;    // 自分が2Pのときだけ出す画像など（空でもよい）

        public Image otherBar;            // 相手のゲージ（「いっぱいの画像」のほう）

        public Text otherCount;           // 相手の、残りのネタの数（数字だけ）
        public Text otherLabel;           // 相手の「1P」「2P」の文字
        public GameObject otherLabel1P;   // 相手が1Pのときだけ出す画像など（空でもよい）
        public GameObject otherLabel2P;   // 相手が2Pのときだけ出す画像など（空でもよい）

        public Text result;               // 結果の文字（仮）。画像に差し替えたら、空でよい
        public GameObject win;            // 勝ちの表示（画像など）。勝ったときだけ出る
        public GameObject lose;           // 負けの表示。負けたときだけ出る
        public GameObject draw;           // 引き分けの表示。引き分けのときだけ出る
        public GameObject startPrompt;    // 「Startでタイトルへ」の表示（文字でも、画像でも）
    }

    [SerializeField] BattleManager manager;

    [SerializeField] SushiIcons icons;

    [SerializeField] string countFormat = "{0}";      // 残りのネタの数の書式（{0} = 数）。背景の画像に「ネタ」の文字がなければ、"ネタ {0}" にする
    [SerializeField] string labelFormat = "{0}P";     // 1P / 2P 表示の書式（{0} = 1 または 2）

    [SerializeField] ScreenUi ui1;        // 1Pの画面（Display 1）
    [SerializeField] ScreenUi ui2;        // 2Pの画面（Display 2）

    void Start()
    {
        // 日本語が出るように、Windowsのフォントを使う（仮）
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
        foreach (var ui in new[] { ui1, ui2 })
        {
            SetFont(ui.time, font);
            SetFont(ui.selfCount, font);
            SetFont(ui.selfLabel, font);
            SetFont(ui.otherCount, font);
            SetFont(ui.otherLabel, font);
            SetFont(ui.result, font);

            SetFontIn(ui.win, font);
            SetFontIn(ui.lose, font);
            SetFontIn(ui.draw, font);
            SetFontIn(ui.startPrompt, font);
        }
    }

    static void SetFont(Text t, Font f) { if (t != null) t.font = f; }

    
    // ゲージの更新: 「いっぱいの画像」を、左から、割合の分だけ見せる（Image Type = Filled）
    static void SetBar(Image fill, float ratio)
    {
        if (fill != null) fill.fillAmount = Mathf.Clamp01(ratio);
    }

    static void SetText(Text t, string s) { if (t != null) t.text = s; }

    void Update()
    {
        if (manager == null || manager.Sushi1 == null || manager.Sushi2 == null) return;
        Refresh(ui1, 0);
        Refresh(ui2, 1);
    }

    // screen = その画面の持ち主（0 = 1P, 1 = 2P）
    void Refresh(ScreenUi ui, int screen)
    {
        SushiBody self = screen == 0 ? manager.Sushi1 : manager.Sushi2;
        SushiBody other = screen == 0 ? manager.Sushi2 : manager.Sushi1;
        int selfNo = screen + 1;
        int otherNo = 2 - screen;

        SetText(ui.time, Mathf.CeilToInt(manager.TimeLeft).ToString());

        SetIcon(ui.selfIcon, screen);
        SetIcon(ui.otherIcon, 1 - screen);

        SetBar(ui.selfBar, self.SpinRatio);
        SetBar(ui.otherBar, other.SpinRatio);

        SetText(ui.selfCount, string.Format(countFormat, self.NetaCount));
        SetText(ui.otherCount, string.Format(countFormat, other.NetaCount));

        SetLabel(ui.selfLabel, ui.selfLabel1P, ui.selfLabel2P, selfNo);
        SetLabel(ui.otherLabel, ui.otherLabel1P, ui.otherLabel2P, otherNo);

        // 結果と案内は、同じタイミングで出す（それぞれ、別の表示）
        bool show = manager.ShowResult;
        int winner = manager.Winner;
        SetText(ui.result, show ? ResultText(screen) : "");
        SetShown(ui.win, show && winner == screen);
        SetShown(ui.lose, show && winner != screen && winner != 2);
        SetShown(ui.draw, show && winner == 2);
        SetShown(ui.startPrompt, show);
    }

    // その画面の持ち主にとっての結果
    string ResultText(int screen)
    {
        if (manager.Winner == 2) return "引き分け";
        return manager.Winner == screen ? "勝ち！" : "負け…";
    }

    

    // 「1P」「2P」の表示: 文字と、画像（そのプレイヤーのものだけ表示）の、どちらでも使える
    void SetLabel(Text text, GameObject img1P, GameObject img2P, int playerNo)
    {
        if (text != null) text.text = string.Format(labelFormat, playerNo);
        if (img1P != null) img1P.SetActive(playerNo == 1);
        if (img2P != null) img2P.SetActive(playerNo == 2);
    }

    // アイコンの画像を入れる（まだ作られていないときは、非表示）
    void SetIcon(RawImage img, int player)
    {
        if (img == null) return;
        Texture tex = icons != null ? icons.GetTexture(player) : null;
        img.texture = tex;
        img.enabled = tex != null;
    }

    // 出す・消す（状態が変わったときだけ切り替える。アニメーションは、出るたびに、最初から再生される）
    static void SetShown(GameObject go, bool shown)
    {
        if (go != null && go.activeSelf != shown) go.SetActive(shown);
    }

    // 表示の中の文字に、日本語のフォントを設定する（仮の文字用）
    static void SetFontIn(GameObject go, Font font)
    {
        if (go == null) return;
        foreach (var t in go.GetComponentsInChildren<Text>(true)) t.font = font;
    }
}