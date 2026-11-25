using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// バトルの寿司アイコン: 作った寿司の見た目を、画面の外にコピーして、撮影して、画像にする。
// 本体のネタが外れると、コピーのネタも消える（アイコンが連動する）
public class SushiIcons : MonoBehaviour
{
    [SerializeField] int textureSize = 512;
    [SerializeField] Vector3 studioOrigin = new Vector3(2000f, 0f, 0f);       // 各カメラの、遠くまで見える距離（Far）より、外に置く
    [SerializeField] Vector3 viewDirection = new Vector3(0f, 0.8f, -0.6f);    // 撮影する向き（上から、斜めに）
    [SerializeField] float margin = 1.15f;                                    // 余白（大きいほど、寿司が小さく写る）
    [SerializeField] float maxZoomOut = 1.8f;    // シャリの大きさの、何倍までを写すか（横長の寿司は、これを超えた分が切り取られる）

    class Icon
    {
        public Transform sushiRoot;          // 本体
        public List<Neta> originals;         // 本体のネタ
        public List<GameObject> copies;      // コピーのネタ（本体と、同じ順番）
        public GameObject copyRoot;
        public GameObject cameraObject;
        public RenderTexture texture;
    }

    readonly Icon[] icons = new Icon[2];

    public Texture GetTexture(int player) => icons[player] != null ? icons[player].texture : null;

    // 寿司の見た目をコピーして、アイコンを作る（player: 0 = 1P, 1 = 2P）
    public void Build(Transform sushiRoot, int player)
    {
        var icon = new Icon { sushiRoot = sushiRoot };
        icon.originals = new List<Neta>(sushiRoot.GetComponentsInChildren<Neta>());

        // コピーを作る。まず、非アクティブな状態で複製して、Awakeが走らないようにする
        bool wasActive = sushiRoot.gameObject.activeSelf;
        sushiRoot.gameObject.SetActive(false);
        GameObject copy = Instantiate(sushiRoot.gameObject);
        sushiRoot.gameObject.SetActive(wasActive);

        // 撮影用の親を作って、その中にコピーを入れる（位置は、親だけで決める）
        var studio = new GameObject($"IconStudio_P{player + 1}");
        SceneManager.MoveGameObjectToScene(studio, gameObject.scene);
        studio.transform.position = studioOrigin + new Vector3(player * 50f, 0f, 0f);

        copy.transform.SetParent(studio.transform, false);
        copy.transform.localPosition = Vector3.zero;
        copy.transform.localRotation = Quaternion.identity;
        copy.transform.localScale = Vector3.one;
        icon.copyRoot = studio;

        // コピーのネタを、本体と同じ順番で、控えておく（スクリプトを消す前に）
        icon.copies = new List<GameObject>();
        foreach (var n in copy.GetComponentsInChildren<Neta>(true)) icon.copies.Add(n.gameObject);

        // 見た目だけを残す: スクリプト → Rigidbody → コライダーの順に消す
        foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (var rb in copy.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        foreach (var col in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);

        copy.name = $"IconSushi_P{player + 1}";
        copy.SetActive(true);

        // 撮影する範囲を、見た目の大きさから決める
        var rends = copy.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) { Debug.LogWarning("[SushiIcons] 見た目（Renderer）がありません"); return; }

        // 全体の大きさと、シャリだけの大きさを求める（ネタの子ではない見た目 = シャリ）
        bool hasAll = false, hasBase = false;
        Bounds all = new Bounds(), baseB = new Bounds();
        foreach (var rd in rends)
        {
            if (!hasAll) { all = rd.bounds; hasAll = true; } else all.Encapsulate(rd.bounds);

            bool isNeta = false;
            foreach (var c in icon.copies)
                if (c != null && rd.transform.IsChildOf(c.transform)) { isNeta = true; break; }
            if (isNeta) continue;

            if (!hasBase) { baseB = rd.bounds; hasBase = true; } else baseB.Encapsulate(rd.bounds);
        }
        if (!hasBase) baseB = all;

        float fitSize = all.extents.magnitude * margin;      // 寿司の全体が入る大きさ
        float baseSize = baseB.extents.magnitude * margin;   // シャリが入る大きさ
        float size = Mathf.Clamp(fitSize, baseSize, baseSize * maxZoomOut);   // 小さくなりすぎないように、上限をつける
        bool cropped = fitSize > size;                       // はみ出して、切り取られるか

        // 切り取るときは、シャリの中心を、アイコンの中心にする
        Vector3 look = cropped ? baseB.center : all.center;
        float r = all.extents.magnitude;

        // 撮影用のカメラ（背景は透明、ポストプロセスなし）
        var camGo = new GameObject($"IconCamera_P{player + 1}");
        camGo.transform.SetParent(transform);
        camGo.transform.position = look + viewDirection.normalized * (r * 3f);
        camGo.transform.LookAt(look);

        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = r * 8f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.allowHDR = false;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;

        var rt = new RenderTexture(textureSize, textureSize, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;

        icon.cameraObject = camGo;
        icon.texture = rt;
        icons[player] = icon;
    }

    // 本体から外れたネタは、コピーからも消す
    void Update()
    {
        foreach (var icon in icons)
        {
            if (icon == null || icon.sushiRoot == null) continue;

            for (int i = 0; i < icon.originals.Count; i++)
            {
                GameObject c = icon.copies[i];
                if (c == null || !c.activeSelf) continue;

                Neta o = icon.originals[i];
                bool attached = o != null && o.transform.IsChildOf(icon.sushiRoot);
                if (!attached) c.SetActive(false);
            }
        }
    }

    void OnDestroy()
    {
        foreach (var icon in icons)
        {
            if (icon == null) continue;
            if (icon.texture != null) { icon.texture.Release(); Destroy(icon.texture); }
            if (icon.copyRoot != null) Destroy(icon.copyRoot);
            if (icon.cameraObject != null) Destroy(icon.cameraObject);
        }
    }
}
