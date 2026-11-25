using UnityEngine;
using UnityEngine.UI;

// ネタの値段の札: 選んでいる（カーソルが乗った・持っている）ネタの近くに、値段を出す
// 札は、そのプレイヤーのCanvasの直下に置いたUI。見た目は、画像に差し替えられる
public class PriceTag : MonoBehaviour
{
    [SerializeField] Camera cam;                  // このプレイヤーのカメラ
    [SerializeField] RectTransform canvasRect;    // このプレイヤーのCanvas
    [SerializeField] GameObject root;             // 札の全体（出す・消す）
    [SerializeField] RectTransform tagRect;       // 札の位置を動かす対象（Canvasの直下に置く）
    [SerializeField] Text priceText;              // 値段の文字
    [SerializeField] string format = "{0}円";     // 背景の画像に「円」が入っているなら "{0}" にする
    [SerializeField] Vector2 offset = new Vector2(0f, 110f);   // ネタの中心から、画面上で上へずらす量（Canvasの単位）
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color shortColor = new Color(1f, 0.35f, 0.35f);   // 予算が足りないとき

    Neta target;
    bool affordable = true;

    void Start()
    {
        if (priceText != null)
            priceText.font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo UI", "MS Gothic" }, 40);
        Hide();
    }

    public void Show(Neta neta, bool canAfford)
    {
        target = neta;
        affordable = canAfford;
    }

    public void Hide()
    {
        target = null;
        if (root != null) root.SetActive(false);
    }

    void LateUpdate()
    {
        // 対象が消えた（捨てた、など）ときも、Unityでは null になる
        if (target == null) { if (root.activeSelf) root.SetActive(false); return; }

        Vector3 sp = cam.WorldToScreenPoint(target.Bounds.center);
        if (sp.z < 0f) { root.SetActive(false); return; }      // カメラの後ろ

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, cam, out Vector2 local);
        Vector2 pos = local + offset;

        // 画面の外に、はみ出さないようにする
        Rect r = canvasRect.rect;
        Vector2 size = tagRect.rect.size;
        Vector2 piv = tagRect.pivot;
        pos.x = Mathf.Clamp(pos.x, r.xMin + size.x * piv.x, r.xMax - size.x * (1f - piv.x));
        pos.y = Mathf.Clamp(pos.y, r.yMin + size.y * piv.y, r.yMax - size.y * (1f - piv.y));
        tagRect.localPosition = pos;

        if (priceText != null)
        {
            priceText.text = string.Format(format, target.Price);
            priceText.color = affordable ? normalColor : shortColor;
        }
        root.SetActive(true);
    }
}