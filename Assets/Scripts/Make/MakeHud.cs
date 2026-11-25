using UnityEngine;
using UnityEngine.UI;

// 仮の表示: 予算（左上）・残り時間（右上）・完了の印を、1Pと2Pの画面ごとに出す
// シーンに置いた部品を参照して、値を入れるだけ（見た目の差し替えは、Canvas側で行う）
public class MakeHud : MonoBehaviour
{
    [System.Serializable]
    public class ScreenUi
    {
        public Text budget;           // 予算（左上）
        public Text time;             // 残り時間（右上）
        public GameObject ready;      // 「完了」の表示（作成完了したときだけ出る。文字でも画像でもよい）
    }

    [SerializeField] MakeManager manager;
    [SerializeField] Sushi sushi1;                  // 1Pの寿司
    [SerializeField] Sushi sushi2;                  // 2Pの寿司
    [SerializeField] ScreenUi ui1;                  // 1Pの画面（Display 1）
    [SerializeField] ScreenUi ui2;                  // 2Pの画面（Display 2）

    // 文字の書式（背景の画像に、ラベルが入っているときは、数字だけにする）
    [SerializeField] string budgetFormat = "予算 残り {0} / {1} 円";   // {0} = 残り, {1} = 上限
    [SerializeField] string timeFormat = "残り {0} 秒";                // {0} = 秒

    void Start()
    {
        // 日本語が出るように、Windowsのフォントを使う（仮）
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
        foreach (var ui in new[] { ui1, ui2 })
        {
            if (ui.budget != null) ui.budget.font = font;
            if (ui.time != null) ui.time.font = font;
            if (ui.ready != null) 
                foreach (var t in ui.ready.GetComponentsInChildren<Text>(true)) t.font = font;
        }
    }

    void Update()
    {
        Refresh(ui1, sushi1, 0);
        Refresh(ui2, sushi2, 1);
    }

    void Refresh(ScreenUi ui, Sushi sushi, int player)
    {
        if (ui.budget != null)
            ui.budget.text = string.Format(budgetFormat, sushi.Remaining, sushi.Budget);

        if (ui.time != null)
            ui.time.text = string.Format(timeFormat, Mathf.CeilToInt(Mathf.Max(0f, manager.TimeLeft)));

        if (ui.ready != null) 
            ui.ready.SetActive(manager.IsReady(player));
    }
}