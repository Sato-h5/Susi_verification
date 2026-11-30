using System.Collections.Generic;
using UnityEngine;

// 検証用: ネタのラインナップと予算を、シーン開始時にランダムで決める（1Pと2Pは同じ内容）
[DefaultExecutionOrder(-1000)]
public class MakeRandomizer : MonoBehaviour
{
    [SerializeField] Transform[] areas = new Transform[2];   // 1P, 2P（MakeCursorの親）
    [SerializeField] Sushi[] sushis = new Sushi[2];          // 1P, 2P

    [Header("ラインナップ")]
    [SerializeField] bool randomLineup = true;
    [SerializeField] int lineupCount = 8;                    // 出すネタの数
    [SerializeField] string[] alwaysShow;                    // 必ず出すネタの名前

    [Header("予算（1Pと2Pは同額）")]
    [SerializeField] bool randomBudget = true;
    [SerializeField] int minBudget = 1000;
    [SerializeField] int maxBudget = 1400;
    [SerializeField] int budgetStep = 100;

    [SerializeField] int seed = 0;                           // 0 = 毎回ランダム、0以外 = 再現用

    public static string LastLineup { get; private set; } = "";

    void Awake()
    {
        var rng = seed != 0 ? new System.Random(seed) : new System.Random();

        if (randomBudget)
        {
            int steps = Mathf.Max(0, (maxBudget - minBudget) / Mathf.Max(1, budgetStep));
            int budget = minBudget + rng.Next(steps + 1) * budgetStep;
            foreach (var s in sushis) s.SetBudget(budget);
        }
        if (randomLineup) ApplyLineup(rng);
    }

    void ApplyLineup(System.Random rng)
    {
        var names = new List<string>();
        foreach (var n in areas[0].GetComponentsInChildren<Neta>(true))
        {
            if (n.GetComponentInParent<Sushi>() != null) continue;   // シャリに乗っているものは除く
            if (!names.Contains(n.name)) names.Add(n.name);
        }

        var chosen = new List<string>();
        foreach (var a in alwaysShow) if (names.Contains(a) && !chosen.Contains(a)) chosen.Add(a);
        var rest = names.FindAll(x => !chosen.Contains(x));
        while (chosen.Count < lineupCount && rest.Count > 0)
        {
            int i = rng.Next(rest.Count);
            chosen.Add(rest[i]); rest.RemoveAt(i);
        }

        foreach (var area in areas)                              // 1Pと2Pに同じ内容を適用
            foreach (var n in area.GetComponentsInChildren<Neta>(true))
            {
                if (n.GetComponentInParent<Sushi>() != null) continue;
                n.gameObject.SetActive(chosen.Contains(n.name));
            }
        LastLineup = string.Join(";", chosen);
    }
}