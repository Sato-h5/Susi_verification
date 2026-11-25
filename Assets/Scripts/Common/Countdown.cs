using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 開始前のカウントダウン（3 → 2 → 1 → スタート）
// 見た目は、シーンのUIで差し替える（4つのオブジェクトを、順に表示するだけ）
public class Countdown : MonoBehaviour
{
    [Serializable]
    public class ScreenSteps
    {
        // 0 = 「3」, 1 = 「2」, 2 = 「1」, 3 = 「スタート」 の順に入れる（文字でも、画像でも、アニメーションでもよい）
        public GameObject[] steps = new GameObject[4];
    }

    [SerializeField] ScreenSteps[] screens = new ScreenSteps[2];   // 0 = 1Pの画面, 1 = 2Pの画面
    [SerializeField] float startDelay = 0.5f;     // シーンが始まってから、カウントダウンを始めるまでの待ち（秒）
    [SerializeField] float stepSeconds = 1f;      // 「3」「2」「1」を、それぞれ見せる長さ（秒）
    [SerializeField] float goSeconds = 0.8f;      // 「スタート」を見せる長さ（秒）

    // true の間は、プレイヤーの操作と、制限時間・回転の進行が、止まる
    public static bool InputLocked { get; private set; }

    public static event Action<int> StepChanged;   // 0 = 3, 1 = 2, 2 = 1, 3 = スタート（効果音をつけるときに使う）
    public static event Action Started;            // 「スタート」になった瞬間

    void Awake()
    {
        InputLocked = true;
        HideAll();
        SetJapaneseFont();
    }

    void OnDestroy()
    {
        InputLocked = false;     // 途中でシーンが切り替わっても、ロックが残らないようにする
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(startDelay);

        for (int i = 0; i < 3; i++)
        {
            Show(i);
            yield return new WaitForSeconds(stepSeconds);
        }

        // 「スタート」と同時に、操作できるようにする
        Show(3);
        InputLocked = false;
        Started?.Invoke();

        yield return new WaitForSeconds(goSeconds);
        HideAll();
    }

    // 指定した番号のオブジェクトだけを表示する（切り替わるたびに、アニメーションも、最初から再生される）
    void Show(int index)
    {
        foreach (var s in screens)
        {
            if (s == null) continue;
            for (int i = 0; i < s.steps.Length; i++)
                if (s.steps[i] != null) s.steps[i].SetActive(i == index);
        }
        StepChanged?.Invoke(index);
    }

    void HideAll()
    {
        foreach (var s in screens)
        {
            if (s == null) continue;
            foreach (var go in s.steps)
                if (go != null) go.SetActive(false);
        }
    }

    // 仮の文字用: 日本語が出るフォントを設定する（画像やアニメーションに差し替えたら、何も起きない）
    void SetJapaneseFont()
    {
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
        foreach (var s in screens)
        {
            if (s == null) continue;
            foreach (var go in s.steps)
            {
                if (go == null) continue;
                foreach (var t in go.GetComponentsInChildren<Text>(true))
                    t.font = font;
            }
        }
    }
}