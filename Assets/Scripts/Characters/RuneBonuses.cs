using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Units))]
public sealed class RuneBonuses : MonoBehaviour
{
    public enum Bonus { Attack, Defense, Heal, Speed }
    readonly float[] expires = new float[4];
    static readonly HashSet<RuneBonuses> smiths = new();
    Units unit;
    bool aura;
    float nextHeal;

    public bool Has(Bonus bonus) => expires[(int)bonus] > 0;
    public bool HasSpeed => aura || Has(Bonus.Speed);

    void Awake() => unit = GetComponent<Units>();

    void OnEnable()
    {
        if (unit.InspectionCard && unit.InspectionCard.runeSmith) smiths.Add(this);
    }

    public void Cast()
    {
        var bonus = (Bonus)Random.Range(0, expires.Length);
        foreach (var ally in FindObjectsByType<Units>(FindObjectsSortMode.None))
            if (IsAdjacentAlly(unit, ally))
                ally.GetRunes().Apply(bonus);
    }

    public static bool IsAdjacentAlly(Units source, Units ally)
    {
        if (!source || !ally || source == ally || !source.isActiveAndEnabled || !ally.isActiveAndEnabled || !source.isAlive || !ally.isAlive || source.team != ally.team)
            return false;

        var map = VoidMapGeneratorGPU.instance;
        if (!map || map.chessTile <= 0f) return false;
        Vector3 distance = source.transform.position - ally.transform.position;
        return new Vector2(distance.x, distance.z).sqrMagnitude <= Mathf.Pow(map.chessTile * 1.15f, 2);
    }

    public float SpeedBonus => (aura ? .5f : 0f) + (Has(Bonus.Speed) ? 1.5f : 0f);

    void Apply(Bonus bonus)
    {
        if (!Has(bonus))
        {
            ChangeStat(bonus, 1);
            if (bonus == Bonus.Heal) nextHeal = Time.time + 1f;
        }
        expires[(int)bonus] = Time.time + 15f;
    }

    void ChangeStat(Bonus bonus, float sign)
    {
        switch (bonus)
        {
            case Bonus.Attack: unit.damagePerAttack += 3f * sign; break;
            case Bonus.Defense: unit.defense += 3f * sign; break;
        }
    }

    void Update()
    {
        bool adjacentSmith = false;
        if (unit.InspectionCard && unit.InspectionCard.dwarf)
        {
            foreach (var smith in smiths)
            {
                if (!IsAdjacentAlly(smith.unit, unit)) continue;
                adjacentSmith = true;
                break;
            }
        }
        aura = adjacentSmith;

        for (int i = 0; i < expires.Length; i++)
        {
            if (expires[i] <= 0 || (unit.isAlive && unit.isGameRunning && Time.time < expires[i])) continue;
            ChangeStat((Bonus)i, -1);
            expires[i] = 0;
        }

        if (Has(Bonus.Heal) && Time.time >= nextHeal)
        {
            unit.hp = Mathf.Min(unit.totalHealth, unit.hp + 3f);
            nextHeal += 1f;
        }
    }

    void OnDisable()
    {
        smiths.Remove(this);
        aura = false;
        for (int i = 0; i < expires.Length; i++)
        {
            if (expires[i] <= 0) continue;
            ChangeStat((Bonus)i, -1);
            expires[i] = 0;
        }
    }
}
