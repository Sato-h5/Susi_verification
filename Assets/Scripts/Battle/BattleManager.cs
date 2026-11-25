using UnityEngine;
using UnityEngine.SceneManagement;

// バトルの進行管理: 制限時間、勝敗の判定、やり直し（表示は BattleHud が担当）
public class BattleManager : MonoBehaviour
{
    [SerializeField] SushiBody sushi1;          // 1P
    [SerializeField] SushiBody sushi2;          // 2P
    [SerializeField] float timeLimit = 45f;     // 制限時間（秒）
    [SerializeField] float resultDelay = 1.5f;  // 決着から、結果と「Startでタイトルへ」を出すまでの時間（秒）。この時から、タイトルへ戻れる
    [SerializeField] string titleScene = "TitleScene";

    float timeLeft;
    float finishedAt;

    public SushiBody Sushi1 => sushi1;
    public SushiBody Sushi2 => sushi2;
    public float TimeLeft => Mathf.Max(0f, timeLeft);
    public bool Finished { get; private set; }
    public int Winner { get; private set; } = -1;   // -1 = 決着前, 0 = 1Pの勝ち, 1 = 2Pの勝ち, 2 = 引き分け
    public bool ShowResult => Finished && Time.time - finishedAt >= resultDelay;   // 結果と案内を、同時に出す
    public bool CanRetry => ShowResult;                                            // タイトルへ戻れるのも、同じタイミング

    public void SetSushi(SushiBody a, SushiBody b) { sushi1 = a; sushi2 = b; }

    void Start()
    {
        timeLeft = timeLimit;
    }

    void Update()
    {
        if (Countdown.InputLocked) return;     // カウントダウンの間は、時間も、判定も、止める
        if (Finished)
        {
            // どちらかがStartボタンを押したら、ネタ作りに戻る
            if (CanRetry && (PlayerInputs.GetReadyDown(0) || PlayerInputs.GetReadyDown(1)))
                ReturnToTitle();
            return;
        }


        if (sushi1 == null || sushi2 == null) return;      // 寿司がそろうまで、何もしない
        if (Time.timeSinceLevelLoad < 0.3f) return;        // シーンが読み込まれた直後は、判定しない
        timeLeft -= Time.deltaTime;

        bool lose1 = sushi1.IsDefeated;
        bool lose2 = sushi2.IsDefeated;

        if (lose1 && lose2) Finish(2, "引き分け");
        else if (lose1) Finish(1, "2P の勝ち");
        else if (lose2) Finish(0, "1P の勝ち");
        else if (timeLeft <= 0f) JudgeTimeUp();
    }

    // 時間切れ: 残りのネタが多いほうの勝ち（同数なら引き分け）
    void JudgeTimeUp()
    {
        int n1 = sushi1.NetaCount;
        int n2 = sushi2.NetaCount;

        if (n1 > n2) Finish(0, $"時間切れ: 1P の勝ち（ネタ {n1} 対 {n2}）");
        else if (n2 > n1) Finish(1, $"時間切れ: 2P の勝ち（ネタ {n1} 対 {n2}）");
        else Finish(2, $"時間切れ: 引き分け（ネタ {n1} 対 {n2}）");
    }

    void Finish(int winner, string log)
    {
        Finished = true;
        finishedAt = Time.time;
        Winner = winner;
        sushi1.Stop();
        sushi2.Stop();
        Debug.Log(log);
    }

    // ネタ作りに戻る
    // タイトルに戻る
    void ReturnToTitle()
    {
        // シーンをまたいで持ち越してきた寿司を消す（残すと、次のバトルで重複する）
        foreach (var c in FindObjectsByType<CarriedSushi>())
            Destroy(c.gameObject);

        SceneManager.LoadScene(titleScene);
    }
}