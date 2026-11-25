using UnityEngine;
using UnityEngine.SceneManagement;

// ネタ作りの進行管理: 制限時間、作成完了の確定、バトルへの引き継ぎ
public class MakeManager : MonoBehaviour
{
    [SerializeField] MakeCursor[] cursors = new MakeCursor[2];   // 1P, 2P
    [SerializeField] Sushi[] sushis = new Sushi[2];              // 1P, 2P
    [SerializeField] float timeLimit = 60f;                      // 制限時間（秒）
    [SerializeField] string battleScene = "BattleScene";

    float timeLeft;
    readonly bool[] ready = new bool[2];
    bool loading;

    public float TimeLeft => timeLeft;
    public bool IsReady(int player) => ready[player];

    void Start()
    {
        timeLeft = timeLimit;
    }

    void Update()
    {
        if (loading || Countdown.InputLocked) return;

        timeLeft -= Time.deltaTime;

        // 作成完了ボタン: ネタを1つ以上置いていれば、確定できる
        for (int p = 0; p < 2; p++)
        {
            if (ready[p] || !PlayerInputs.GetReadyDown(p)) continue;
            if (sushis[p].Parts.Count == 0) continue;
            ready[p] = true;
            cursors[p].Finish();
        }

        if (timeLeft <= 0f || (ready[0] && ready[1]))
            GoToBattle();
    }

    void GoToBattle()
    {
        loading = true;

        for (int p = 0; p < 2; p++)
        {
            cursors[p].Finish();               // 持っているネタは、捨てる

            // 寿司を、シーンをまたいで持ち越す
            Transform t = sushis[p].transform;
            t.SetParent(null, true);
            t.gameObject.AddComponent<CarriedSushi>().playerIndex = p;
            DontDestroyOnLoad(t.gameObject);
        }

        SceneManager.LoadScene(battleScene);
    }
}
