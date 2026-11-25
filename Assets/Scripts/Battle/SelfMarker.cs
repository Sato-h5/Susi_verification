using UnityEngine;
using UnityEngine.UI;

// バトル中の、自分の寿司の目印: 自分の画面だけに、自分の寿司の上に、矢印や吹き出しを出す
// 見た目は、画像に差し替えられる（このスクリプトは、位置を動かして、出す・消すだけ）
public class SelfMarker : MonoBehaviour
{
    [SerializeField] BattleManager manager;
    [SerializeField] int player;                    // この画面の持ち主（0 = 1P, 1 = 2P）
    [SerializeField] Camera cam;                    // この画面のカメラ
    [SerializeField] RectTransform canvasRect;      // この画面のCanvas
    [SerializeField] RectTransform marker;          // 目印の全体（Canvasの直下。Pivotは、矢印の先）
    [SerializeField] float worldHeight = 2.2f;      // 寿司の原点から、目印までの高さ（ワールドの単位）
    [SerializeField] Vector2 screenOffset = Vector2.zero;   // 画面上での微調整（Canvasの単位）
    [SerializeField] float bobAmount = 12f;         // 上下に揺れる大きさ（0で揺れない）
    [SerializeField] float bobSpeed = 5f;

    void Start()
    {
        // 日本語が出るように、フォントを設定する（仮の文字用。画像に替えたら、何も起きない）
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
        foreach (var t in marker.GetComponentsInChildren<Text>(true)) t.font = font;
    }

    void LateUpdate()
    {
        SushiBody sushi = player == 0 ? manager.Sushi1 : manager.Sushi2;

        // 寿司が落ちた・決着がついたら、消す
        if (sushi == null || sushi.RingOut || manager.Finished) { Hide(); return; }

        Vector3 sp = cam.WorldToScreenPoint(sushi.transform.position + Vector3.up * worldHeight);
        if (sp.z < 0f) { Hide(); return; }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, cam, out Vector2 local);
        Vector2 pos = local + screenOffset + Vector2.up * (Mathf.Sin(Time.time * bobSpeed) * bobAmount);

        // 画面の外に、はみ出さないようにする
        Rect r = canvasRect.rect;
        Vector2 size = marker.rect.size;
        Vector2 piv = marker.pivot;
        pos.x = Mathf.Clamp(pos.x, r.xMin + size.x * piv.x, r.xMax - size.x * (1f - piv.x));
        pos.y = Mathf.Clamp(pos.y, r.yMin + size.y * piv.y, r.yMax - size.y * (1f - piv.y));

        marker.localPosition = pos;
        if (!marker.gameObject.activeSelf) marker.gameObject.SetActive(true);
    }

    void Hide()
    {
        if (marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
    }
}