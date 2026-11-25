using UnityEngine;

// メイクシーンのカメラ: 右スティックで、シャリのまわりを回り込む（左右）・高さを変える（上下）。十字キー上下でズーム
public class MakeCamera : MonoBehaviour
{
    [SerializeField] int playerIndex;                 // 0 = 1P, 1 = 2P
    [SerializeField] Transform pivot;                 // 回り込む中心（そのプレイヤーの Sushi）
    [SerializeField] float orbitSpeed = 90f;          // 左右に回り込む速さ（度/秒）
    [SerializeField] float elevateSpeed = 60f;        // 上下に動く速さ（度/秒）
    [SerializeField] float minElevation = -15f;       // 最初の高さから、どこまで低くできるか（度）
    [SerializeField] float maxElevation = 35f;        // 最初の高さから、どこまで高くできるか（度）
    [SerializeField] float zoomSpeed = 0.8f;          // ズームの速さ（最初の距離に対する割合/秒）
    [SerializeField] float minZoom = 0.45f;           // 最も近づいたときの、最初の距離に対する割合
    [SerializeField] float maxZoom = 1.3f;            // 最も遠ざかったときの割合
    [SerializeField] float smooth = 12f;              // 追従のなめらかさ（大きいほど、すぐ追いつく）
    [SerializeField] bool invertX;                    // 左右の向きを、逆にする
    [SerializeField] bool invertY;                    // 上下の向きを、逆にする

    Vector3 startOffset;        // 中心から見た、カメラの最初の位置
    Quaternion startRotation;   // カメラの最初の向き
    Vector3 startRight;         // カメラの最初の「右」の向き（高さを変える軸）
    float targetYaw, yaw;
    float targetElev, elev;
    float targetZoom = 1f, zoom = 1f;

    // 今の回り込みの角度（度）。カーソルの移動や、ネタを回す向きの基準になる
    public float Yaw => yaw;

    void Start()
    {
        startOffset = transform.position - pivot.position;
        startRotation = transform.rotation;
        startRight = startRotation * Vector3.right;
    }

    void LateUpdate()
    {
        Vector2 s = PlayerInputs.GetRotate(playerIndex);    // 右スティック

        targetYaw += (invertX ? s.x : -s.x) * orbitSpeed * Time.deltaTime;
        targetElev = Mathf.Clamp(targetElev + (invertY ? -s.y : s.y) * elevateSpeed * Time.deltaTime,
                                 minElevation, maxElevation);
        targetZoom = Mathf.Clamp(targetZoom - PlayerInputs.GetZoom(playerIndex) * zoomSpeed * Time.deltaTime,
                                 minZoom, maxZoom);

        float t = 1f - Mathf.Exp(-smooth * Time.deltaTime);
        yaw = Mathf.Lerp(yaw, targetYaw, t);
        elev = Mathf.Lerp(elev, targetElev, t);
        zoom = Mathf.Lerp(zoom, targetZoom, t);

        // 中心のまわりを、円を描いて動く。距離は、ズームの割合で、伸び縮みする
        Quaternion q = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(elev, startRight);
        transform.position = pivot.position + q * (startOffset * zoom);
        transform.rotation = q * startRotation;
    }
}