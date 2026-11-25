using UnityEngine;
using UnityEngine.Rendering;

// 置く場所の印: 持っているネタを、置いたときの姿（位置・向き・高さ）で、半透明に出す
public class PlacementGhost : MonoBehaviour
{
    [SerializeField] Material ghostMaterial;                               // 半透明のマテリアル（URP/Unlit、Surface Type = Transparent）
    [SerializeField] Color color = new Color(0.4f, 1f, 0.55f, 0.55f);      // 印の色（Alphaが透明度）

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    GameObject ghost;
    Renderer[] rends;
    MaterialPropertyBlock block;

    // 持ち上げたときに呼ぶ: そのネタの見た目をコピーして、印にする
    public void Begin(Neta source, Transform parent)
    {
        End();
        if (ghostMaterial == null) { Debug.LogWarning("[PlacementGhost] Ghost Material が空です"); return; }

        // 非アクティブにして複製する（コピーのスクリプトが、動き出さないように）
        bool wasActive = source.gameObject.activeSelf;
        source.gameObject.SetActive(false);
        ghost = Instantiate(source.gameObject, parent);
        source.gameObject.SetActive(wasActive);

        // 見た目だけを残す
        foreach (var mb in ghost.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (var rb in ghost.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        foreach (var c in ghost.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);

        rends = ghost.GetComponentsInChildren<Renderer>(true);
        block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);

        foreach (var r in rends)
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.SetPropertyBlock(block);
        }

        ghost.name = "PlacementGhost";
        ghost.SetActive(false);       // 位置が決まるまで、隠す
    }

    // 毎フレーム呼ぶ: 置けるときだけ、置いたときの姿で出す
    public void Show(bool visible, Vector3 position, Quaternion rotation)
    {
        if (ghost == null) return;
        if (ghost.activeSelf != visible) ghost.SetActive(visible);
        if (visible) ghost.transform.SetPositionAndRotation(position, rotation);
    }

    // 置いた・捨てたときに呼ぶ
    public void End()
    {
        if (ghost != null) Destroy(ghost);
        ghost = null;
    }

    void OnDestroy() { End(); }
}