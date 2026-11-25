using UnityEngine;

// バトルの開始準備: ネタ作りから持ち込まれた寿司を、スタート位置に置いて、コマにする
public class BattleSetup : MonoBehaviour
{
    [SerializeField] BattleManager manager;

    [SerializeField] SushiIcons icons;

    [SerializeField] Transform cam1;    // 1Pのカメラ（Main Camera）
    [SerializeField] Transform cam2;    // 2Pのカメラ（Camera_Display2）

    [SerializeField] Vector3[] spawn = { new Vector3(-3f, 0.05f, 0f), new Vector3(3f, 0.05f, 0f) };

    void Awake()
    {
        var carried = FindObjectsByType<CarriedSushi>();
        Debug.Log($"[BattleSetup] 持ち込まれた寿司: {carried.Length} 個");
        if (carried.Length == 0)
        {
            // 持ち込みがなければ、シーンのテスト用の寿司をそのまま使う（アイコンも、そこから作る）
            if (icons != null && manager.Sushi1 != null && manager.Sushi2 != null)
            {
                icons.Build(manager.Sushi1.transform, 0);
                icons.Build(manager.Sushi2.transform, 1);
            }
            return;
        }

        // テスト用の寿司を消す（持ち込んだ寿司は、消さない）
        foreach (var old in FindObjectsByType<SushiBody>())
        {
            if (old.GetComponent<CarriedSushi>() != null) continue;
            Debug.Log($"[BattleSetup] テスト用の寿司を消す: {old.name}");
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }

        var bodies = new SushiBody[2];
        foreach (var c in carried)
        {
            int p = c.playerIndex;
            c.gameObject.SetActive(true);
            c.transform.SetPositionAndRotation(spawn[p], Quaternion.identity);

            if (icons != null) icons.Build(c.transform, p);     // 見た目をコピーして、アイコンにする
            var body = c.GetComponent<SushiBody>();
            if (body == null) body = c.gameObject.AddComponent<SushiBody>();   // Rigidbodyも自動で付く
            body.SetPlayer(p);
            body.SetCamera(p == 0 ? cam1 : cam2);
            body.Init();                                                       // 準備を、ここで確実に済ませる
            bodies[p] = body;

            Debug.Log($"[BattleSetup] {p + 1}P の寿司を配置: ネタ {body.NetaCount} 個");
        }

        if (bodies[0] == null || bodies[1] == null)
        {
            Debug.LogError("[BattleSetup] 1P と 2P の両方の寿司が、そろっていません");
            return;
        }
        manager.SetSushi(bodies[0], bodies[1]);
    }
}
