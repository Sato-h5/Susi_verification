using UnityEngine;

// ネタ1つ分。強調表示と選択状態の見た目を担当する（モデルが複数のメッシュでもOK）
public class Neta : MonoBehaviour
{
    [SerializeField] float hoverScale = 1.15f;   // カーソルが乗ったときの拡大率
    [SerializeField] bool canRotate = true;      // 向き固定のネタは false にする
    [SerializeField] float weight = 1f;          // バトルでの重さ（プレイヤーには見せない）
    [SerializeField] int price = 100;            // 値段（予算用）

    [SerializeField] Transform model;   // 見た目と当たり判定をまとめた子（原点がずれているモデルを、中心に合わせるために使う）

    [SerializeField] Transform pivotMarker;   // 原点にしたい位置の目印（空なら、モデルの見た目の中心）
    public bool CanRotate => canRotate;
    public float Weight => weight;
    public int Price => price;
    public Quaternion PlacedRotation { get; set; } = Quaternion.identity;   // 置いたときの向き
    public Collider[] Cols { get; private set; }   // 当たり判定（子のコライダーも含む。置く高さの計算に使う）

    public bool SupportKnown { get; set; }       // 乗っているものを、記録済みか（手で置いた寿司や、古いデータでは false）
    public bool OnShari { get; set; }            // シャリに乗っている
    public Neta[] Supporters { get; set; }       // 下で支えているネタ

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    Renderer[] rends;
    Color[] baseColors;
    Vector3 baseScale;
    bool hover;
    bool selected;
    bool invalid;

    void Awake()
    {
        CenterModelNow();      // 大きさや位置を変えても、実行時に必ず原点に合わせる

        rends = GetComponentsInChildren<Renderer>();
        baseScale = transform.localScale;
        Cols = GetComponentsInChildren<Collider>();

        // .material で、ネタごとにマテリアルのコピーを作る（色の変更が、ほかのネタに影響しない）
        baseColors = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++)
        {
            Material m = rends[i].material;
            baseColors[i] = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
        }
    }

    // 全部のRendererをまとめた大きさ
    public Bounds Bounds
    {
        get
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }
    }

    public void SetHover(bool value)
    {
        hover = value;
        Refresh();
    }

    public void SetSelected(bool value)
    {
        selected = value;
        Refresh();
    }

    // 置けない場所にあるとき true（灰色になる）
    public void SetInvalid(bool value)
    {
        if (invalid == value) return;
        invalid = value;
        Refresh();
    }

    void Refresh()
    {
        transform.localScale = hover ? baseScale * hoverScale : baseScale;

        for (int i = 0; i < rends.Length; i++)
        {
            Material m = rends[i].material;
            if (!m.HasProperty(BaseColorId)) continue;

            Color c = baseColors[i];
            if (selected) c = Color.Lerp(c, Color.white, 0.6f);
            if (invalid) c = Color.Lerp(c, Color.gray, 0.75f);
            m.SetColor(BaseColorId, c);
        }
    }

    // モデルの見た目の中心（目印があれば、その位置）を、このネタの原点に合わせる
    void CenterModelNow()
    {
        if (model == null) return;

        Vector3 center;
        if (pivotMarker != null)
        {
            center = pivotMarker.position;           // 目印の位置を、原点にする
        }
        else
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            center = b.center;
        }

        model.position += transform.position - center;
        Physics.SyncTransforms();                     // コライダーの位置も、すぐに合わせる
    }

#if UNITY_EDITOR
    // エディターで、ずれを確認したいとき用（Inspectorの「⋮」から実行する）
    [ContextMenu("モデルの中心を原点に合わせる")]
    void CenterModelInEditor()
    {
        if (model == null) { Debug.LogWarning("Model が空です"); return; }
        UnityEditor.Undo.RecordObject(model, "モデルの中心を原点に合わせる");
        CenterModelNow();
    }
#endif
}