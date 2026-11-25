using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// タイトル（仮）: どちらかがStartボタンを押すと、ネタ作りへ進む
public class TitleManager : MonoBehaviour
{
    [SerializeField] Text[] texts;                  // 画面ごとの TitleText（日本語のフォントを設定する）
    [SerializeField] string nextScene = "MakeScene";
    [SerializeField] float inputDelay = 0.3f;       // 開始直後の、押しっぱなしによる誤入力を防ぐ（秒）

    bool loading;

    void Start()
    {
       // Font font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
       // foreach (var t in texts)
           // if (t != null) t.font = font;
    }

    void Update()
    {
        if (loading || Time.timeSinceLevelLoad < inputDelay) return;

        // Start（キーボードは、1PがF、2Pが右Ctrl）
        if (PlayerInputs.GetReadyDown(0) || PlayerInputs.GetReadyDown(1))
        {
            loading = true;
            SceneManager.LoadScene(nextScene);
        }
    }
}