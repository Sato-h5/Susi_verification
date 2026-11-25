using UnityEngine;

public class MakeCursor : MonoBehaviour
{
    [SerializeField] int playerIndex;                        // 0 = 1P, 1 = 2P
    [SerializeField] float speed = 8f;
    [SerializeField] Vector2 xRange = new Vector2(-6f, 6f);
    [SerializeField] Vector2 zRange = new Vector2(-6f, 3f);
    [SerializeField] float hoverMargin = 0.2f;
    [SerializeField] float liftHeight = 0.5f;                // 置く場所から浮かせる高さ
    [SerializeField] float rotateSpeed = 150f;               // RTを押している間の、ネタの回転の速さ（度/秒）
    [SerializeField] MakeCamera orbitCamera;                 // このプレイヤーのカメラ
    [SerializeField] PriceTag priceTag;                      // このプレイヤーの、値段の札
    [SerializeField] PlacementGhost ghost;                   // 置く場所の印

    Neta[] shelf;            // 棚に並んでいる元のネタ
    Neta hovered;            // カーソルが乗っているネタ（棚 or 置いてあるもの）
    Neta held;               // 今持っているネタ
    Sushi sushi;             // このエリアの寿司（シャリ＋置いたネタ）

    Quaternion heldRot = Quaternion.identity;     // 持っているネタの向き（ワールド基準。カメラを回しても、変わらない）
    Renderer cursorRenderer;

    float FloorY => transform.parent.position.y;             // 床の高さ（エリアの原点）
    float CamYaw => orbitCamera != null ? orbitCamera.Yaw : 0f;
    public bool IsHolding => held != null;

    void Start()
    {
        shelf = transform.parent.GetComponentsInChildren<Neta>();
        sushi = transform.parent.GetComponentInChildren<Sushi>();
        cursorRenderer = GetComponent<Renderer>();
    }

    void Update()
    {
        // RTを押している間、ネタを持っていれば、左スティックは、カーソルではなく、ネタの回転になる
        bool rotating = held != null && PlayerInputs.GetRotateHeld(playerIndex);

        if (!rotating) Move();

        // 予算が足りない棚のネタは、灰色にする
        foreach (var n in shelf) n.SetInvalid(!sushi.CanAfford(n));

        if (held == null)
        {
            UpdateHover();
            if (hovered != null && PlayerInputs.GetConfirmDown(playerIndex))
                PickUp(hovered);
        }
        else
        {
            if (rotating && held.CanRotate) RotateHeld();

            // 向きは、ワールド基準で固定（カメラを回しても、ネタは、回らない）
            held.transform.rotation = heldRot;

            // 水平位置はカーソルに合わせる
            Vector3 pos = held.transform.position;
            pos.x = transform.position.x;
            pos.z = transform.position.z;
            held.transform.position = pos;

            // 高さは「置いたときの高さ + 少し浮かせる」。足場が変わると滑らかに上下する
            bool canPlace = sushi.TryGetRestY(held, FloorY, out float restY);
            pos.y = Mathf.Lerp(pos.y, restY + liftHeight, 15f * Time.deltaTime);
            held.transform.position = pos;

            // 置けない場所は灰色にして、置けないことを見せる
            held.SetInvalid(!canPlace);

            // 置く場所の印（置けるときだけ、置いたときの姿を、半透明で出す）
            if (ghost != null)
                ghost.Show(canPlace, new Vector3(pos.x, restY, pos.z), held.transform.rotation);

            if (PlayerInputs.GetConfirmDown(playerIndex)) PutDown();
            else if (PlayerInputs.GetCancelDown(playerIndex)) Cancel();
        }

        UpdatePriceTag();
    }

    void Move()
    {
        Vector2 move = PlayerInputs.GetMove(playerIndex);

        // 画面の向き（カメラの回り込み）に合わせて、動かす向きを回す
        Vector3 dir = Quaternion.Euler(0f, CamYaw, 0f) * new Vector3(move.x, 0f, move.y);

        Vector3 p = transform.localPosition;
        p.x = Mathf.Clamp(p.x + dir.x * speed * Time.deltaTime, xRange.x, xRange.y);
        p.z = Mathf.Clamp(p.z + dir.z * speed * Time.deltaTime, zRange.x, zRange.y);
        transform.localPosition = p;
    }

    // 左スティックで、ネタを360度回す（今のカメラから見た向きで）
    void RotateHeld()
    {
        Vector2 s = PlayerInputs.GetMove(playerIndex);
        if (s == Vector2.zero) return;

        float d = rotateSpeed * Time.deltaTime;
        Vector3 camRight = Quaternion.Euler(0f, CamYaw, 0f) * Vector3.right;   // 今のカメラから見た、右の向き

        heldRot = Quaternion.AngleAxis(s.y * d, camRight) * heldRot;           // 上下: カメラから見た左右の軸まわりに倒す
        heldRot = Quaternion.AngleAxis(s.x * d, Vector3.up) * heldRot;         // 左右: 縦軸まわりに回す
        heldRot = Quaternion.Normalize(heldRot);
    }

    void UpdateHover()
    {
        Neta nearest = null;
        float bestTop = float.MinValue;
        float bestDist = float.MaxValue;
        Vector3 pos = transform.position;

        void Check(Neta n)
        {
            Bounds b = n.Bounds;
            b.Expand(new Vector3(hoverMargin * 2f, 0f, hoverMargin * 2f));

            Vector3 p = new Vector3(pos.x, b.center.y, pos.z);
            if (!b.Contains(p)) return;

            float top = n.Bounds.max.y;
            float d = new Vector2(p.x - b.center.x, p.z - b.center.z).sqrMagnitude;

            // 重なっているときは、いちばん上のネタを優先。同じ高さなら中心に近いほう
            bool higher = top > bestTop + 0.01f;
            bool sameHeightCloser = Mathf.Abs(top - bestTop) <= 0.01f && d < bestDist;
            if (higher || sameHeightCloser) { nearest = n; bestTop = top; bestDist = d; }
        }

        foreach (var n in shelf) Check(n);               // 棚のネタ
        foreach (var n in sushi.Parts) Check(n);         // 置いてあるネタ

        if (nearest == hovered) return;
        if (hovered != null) hovered.SetHover(false);
        hovered = nearest;
        if (hovered != null) hovered.SetHover(true);
    }

    void PickUp(Neta target)
    {
        // 棚のネタは、予算が足りないと持ち上げられない
        if (!sushi.Contains(target) && !sushi.CanAfford(target))
        {
            Debug.Log($"{playerIndex + 1}P 予算が足りません（残り {sushi.Remaining}円、{target.name} は {target.Price}円）");
            return;
        }

        target.SetHover(false);
        hovered = null;

        if (sushi.Contains(target))
        {
            // 置いてあるネタを持ち上げ直す（複製ではなく、そのもの）
            sushi.Remove(target, FloorY);
            held = target;
            heldRot = target.PlacedRotation;                    // 置いてあったときの向きのまま
        }
        else
        {
            // 棚のネタは複製して持つ
            held = Instantiate(target, transform.parent);
            heldRot = Quaternion.Euler(0f, CamYaw, 0f);         // 持った瞬間だけ、カメラの向きに合わせる（そのあとは、固定）
        }
        cursorRenderer.enabled = false;

        if (ghost != null) ghost.Begin(held, transform.parent);
    }

    void PutDown()
    {
        if (!sushi.CanPlace(held)) return;        // シャリの上か、ネタの上以外には置けない

        held.SetInvalid(false);
        held.PlacedRotation = held.transform.rotation;
        sushi.Attach(held, FloorY);               // 合体（寿司の子になる）
        if (ghost != null) ghost.End();
        held = null;
        cursorRenderer.enabled = true;
    }

    // 持っているネタを捨てる
    void Cancel()
    {
        Destroy(held.gameObject);
        if (ghost != null) ghost.End();
        held = null;
        cursorRenderer.enabled = true;
    }

    // 時間切れや完了のとき、持っているネタを捨てて、操作を止める
    public void Finish()
    {
        if (held != null) Cancel();
        if (hovered != null) { hovered.SetHover(false); hovered = null; }
        if (priceTag != null) priceTag.Hide();
        cursorRenderer.enabled = false;
        enabled = false;
    }

    // 選んでいるネタ（持っているもの、なければ、カーソルが乗っているもの）の値段を、札に出す
    void UpdatePriceTag()
    {
        if (priceTag == null) return;

        Neta target = held != null ? held : hovered;
        if (target == null || Countdown.InputLocked) { priceTag.Hide(); return; }

        // 棚のネタは、予算が足りないとき、赤で出す（持っているもの・置いてあるものは、いつも普通の色）
        bool affordable = held != null || sushi.Contains(target) || sushi.CanAfford(target);
        priceTag.Show(target, affordable);
    }
}