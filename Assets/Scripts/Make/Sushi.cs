using System.Collections.Generic;
using UnityEngine;

// 握った寿司1つ分。シャリと、その上に置かれたネタをまとめる（= 合体）。
public class Sushi : MonoBehaviour
{
    [SerializeField] Renderer shari;                 // シャリの見た目（大きさの基準。コライダーも、同じ物から探す）
    [SerializeField] int budget = 500;               // 予算（円）
    [SerializeField] float maxStackHeight = 0.9f;    // シャリの上面から、積み上げの一番上までの高さの上限（仮）

    const float ScanStep = 0.1f;   // 上から下へ探すときの刻み
    const float Skin = 0.005f;     // これ以下の食い込みは「触れていない」とみなす

    readonly List<Neta> parts = new List<Neta>();    // 置いた順に並ぶ
    readonly List<Neta> below = new List<Neta>();    // 判定用の作業リスト
    Collider shariCol;                               // シャリの当たり判定

    public IReadOnlyList<Neta> Parts => parts;
    public bool Contains(Neta neta) => parts.Contains(neta);

    public int Budget => budget;
    public int Spent { get { int s = 0; foreach (var p in parts) s += p.Price; return s; } }
    public int Remaining => budget - Spent;
    public bool CanAfford(Neta neta) => Remaining >= neta.Price;

    public void SetBudget(int value) { budget = Mathf.Max(0, value); }
    float FloorY => transform.parent.position.y;     // 床の高さ（エリアの原点）

    void Awake()
    {
        if (shari != null) shariCol = shari.GetComponentInParent<Collider>();
        if (shariCol == null) Debug.LogWarning("[Sushi] シャリのコライダーが見つかりません");
    }

    // 上から見て、2つの範囲が重なっているか
    static bool OverlapsXZ(Bounds a, Bounds b)
    {
        return a.min.x < b.max.x && a.max.x > b.min.x
            && a.min.z < b.max.z && a.max.z > b.min.z;
    }

    // 置ける場所か: 真上から降ろしたとき、シャリか、置いてあるネタに触れる場所
    public bool CanPlace(Neta neta) => Resolve(neta, FloorY, out _);

    // 置けるかどうかと、置いたときの中心の高さを、いっしょに求める（置けないときは、床に置いた高さを返す）
    public bool TryGetRestY(Neta neta, float floorY, out float restY) => Resolve(neta, floorY, out restY);

    // このネタを置いたときの中心の高さ
    public float GetRestY(Neta neta, float floorY)
    {
        Resolve(neta, floorY, out float y);
        return y;
    }

    // 置ける場所なら true。restY は、置いたときの高さ
    //  ・真上から降ろして、最初に触れる高さ（コライダーの形どおり）
    //  ・触れるのは、シャリ か、置いてあるネタ
    bool Resolve(Neta neta, float floorY, out float restY)
    {
        Physics.SyncTransforms();      // 持っているネタを動かした位置を、当たり判定にも反映する

        Transform t = neta.transform;
        float toBottom = t.position.y - neta.Bounds.min.y;       // 中心から最下点までの距離
        float floorRest = floorY + toBottom;                     // 床に置いたときの高さ
        restY = floorRest;

        // 真下にある、支えになりそうなものを集める（範囲が上から見て重なっているもの）
        Bounds nb = neta.Bounds;
        bool shariNear = shariCol != null && OverlapsXZ(nb, shari.bounds);
        float topY = floorRest;
        if (shariNear) topY = Mathf.Max(topY, shari.bounds.max.y + toBottom);

        below.Clear();
        foreach (var p in parts)
        {
            if (!OverlapsXZ(nb, p.Bounds)) continue;
            below.Add(p);
            topY = Mathf.Max(topY, p.Bounds.max.y + toBottom);   // ここまで上げれば、必ず上に出る
        }
        if (!shariNear && below.Count == 0) return false;        // 真下に、何もない

        // コライダーがないネタは、四角い範囲で判定する
        if (neta.Cols.Length == 0)
        {
            restY = topY;
            return WithinStackLimit(neta, restY);
        }

        // 高い所から、少しずつ下げて、最初に触れる高さを探す
        float free = topY;                                        // 触れない高さ
        float y = topY;
        while (y > floorRest)
        {
            y = Mathf.Max(y - ScanStep, floorRest);
            if (Hits(neta, y, shariNear, true))
            {
                // y（触れる）と free（触れない）の間を絞り込む
                float lo = y, hi = free;
                for (int i = 0; i < 6; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (Hits(neta, mid, shariNear, true)) lo = mid; else hi = mid;
                }
                restY = hi;

                // ネタの上に乗っているなら、積み上げの高さの上限を見る（シャリだけに乗っているときは、見ない）
                bool onNeta = below.Count > 0 && Hits(neta, lo, false, true);
                return !onNeta || WithinStackLimit(neta, restY);
            }
            free = y;
        }
        return false;                                             // どれにも触れなかった
    }

    // ネタを高さ y に置いたとき、シャリ・下のネタに食い込むか（子のコライダーを全部、組み合わせて調べる）
    bool Hits(Neta neta, float y, bool withShari, bool withNeta)
    {
        // ルートを高さ y に動かしたときの、ずれ（子のコライダーも、同じだけ動く）
        Vector3 delta = new Vector3(0f, y - neta.transform.position.y, 0f);

        foreach (var c in neta.Cols)
        {
            Bounds cb = c.bounds;
            cb.center += delta;                                   // 高さ y に置いたときの、このコライダーの範囲
            Vector3 pos = c.transform.position + delta;

            if (withShari && shariCol != null && cb.Intersects(shariCol.bounds) && Penetrates(c, pos, shariCol))
                return true;

            if (!withNeta) continue;
            foreach (var o in below)
            {
                foreach (var oc in o.Cols)
                {
                    if (!cb.Intersects(oc.bounds)) continue;      // 範囲が重ならなければ、細かい判定は飛ばす
                    if (Penetrates(c, pos, oc)) return true;
                }
            }
        }
        return false;
    }

    static bool Penetrates(Collider c, Vector3 pos, Collider other)
    {
        return Physics.ComputePenetration(c, pos, c.transform.rotation,
                   other, other.transform.position, other.transform.rotation,
                   out _, out float depth) && depth > Skin;
    }

    // 積み上げの高さの上限内か（シャリの上面から、このネタの上端まで）
    bool WithinStackLimit(Neta neta, float restY)
    {
        float top = restY + (neta.Bounds.max.y - neta.transform.position.y);
        return top <= shari.bounds.max.y + maxStackHeight;
    }

    // 上限の高さを、Sceneビューに黄色い枠で表示する（Sushiを選択したときだけ）
    void OnDrawGizmosSelected()
    {
        if (shari == null) return;
        Bounds s = shari.bounds;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(
            new Vector3(s.center.x, s.max.y + maxStackHeight, s.center.z),
            new Vector3(s.size.x, 0f, s.size.z));
    }

    // 合体: 足場の上に乗せて、この寿司の子にする
    public void Attach(Neta neta, float floorY)
    {
        Resolve(neta, floorY, out float y);
        Vector3 p = neta.transform.position;
        p.y = y;
        neta.transform.position = p;
        RecordSupports(neta, y);                       // 何に乗っているかを、記録する
        neta.transform.SetParent(transform, true);
        parts.Add(neta);
    }

    // 置いたネタを取り出す（持ち上げ直す用）。支えを失ったネタは落ちて消える
    public void Remove(Neta neta, float floorY)
    {
        if (!parts.Remove(neta)) return;
        neta.transform.SetParent(transform.parent, true);   // エリア直下に戻す
        Resettle(floorY);
    }

    // 最後に置いたネタを取り消す（今は使っていない）
    public bool UndoLast()
    {
        if (parts.Count == 0) return false;
        Neta last = parts[parts.Count - 1];
        parts.RemoveAt(parts.Count - 1);
        Destroy(last.gameObject);
        return true;
    }

    // 置いた順に、足場を取り直して、高さを合わせ直す
    void Resettle(float floorY)
    {
        var order = new List<Neta>(parts);
        parts.Clear();
        foreach (var p in order)
        {
            // シャリにも、他のネタにも、触れなくなったネタは、落ちて消える
            if (!Resolve(p, floorY, out float y))
            {
                Destroy(p.gameObject);
                continue;
            }

            Vector3 pos = p.transform.position;
            pos.y = y;
            p.transform.position = pos;
            RecordSupports(p, y);                      // 乗っているものを、記録し直す
            parts.Add(p);
        }
    }

    const float SupportProbe = 0.03f;     // この距離だけ下げたとき、触れるなら「乗っている」とみなす

    // このネタが、シャリ・下のネタの、どれに乗っているかを記録する（置いた高さで、少し下げて、触れるかどうか）
    void RecordSupports(Neta neta, float y)
    {
        if (neta.Cols.Length == 0) { neta.SupportKnown = false; return; }

        Physics.SyncTransforms();
        float probe = y - SupportProbe;

        neta.OnShari = HitsShariOnly(neta, probe);

        var list = new List<Neta>();
        foreach (var p in parts)                                  // parts には、先に置いたネタだけが入っている
            if (p != neta && HitsOneNeta(neta, probe, p)) list.Add(p);
        neta.Supporters = list.ToArray();

        // 判定の誤差で、何にも触れなかったときは、シャリに乗っているものとして扱う（誤って、落とさないため）
        if (!neta.OnShari && list.Count == 0) neta.OnShari = true;

        neta.SupportKnown = true;
    }

    bool HitsShariOnly(Neta neta, float y)
    {
        if (shariCol == null) return false;
        Vector3 delta = new Vector3(0f, y - neta.transform.position.y, 0f);
        foreach (var c in neta.Cols)
        {
            Bounds cb = c.bounds;
            cb.center += delta;
            if (cb.Intersects(shariCol.bounds) && Penetrates(c, c.transform.position + delta, shariCol))
                return true;
        }
        return false;
    }

    bool HitsOneNeta(Neta neta, float y, Neta other)
    {
        Vector3 delta = new Vector3(0f, y - neta.transform.position.y, 0f);
        foreach (var c in neta.Cols)
        {
            Bounds cb = c.bounds;
            cb.center += delta;
            Vector3 pos = c.transform.position + delta;
            foreach (var oc in other.Cols)
            {
                if (!cb.Intersects(oc.bounds)) continue;
                if (Penetrates(c, pos, oc)) return true;
            }
        }
        return false;
    }
}