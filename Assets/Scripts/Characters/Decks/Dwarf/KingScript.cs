using System.Collections.Generic;
using UnityEngine;

public class King : Dwarf
{
    public override UnitsClass unitsClass => UnitsClass.Support;

    private struct AppliedKingBuff
    {
        public Units unit;
        public float damageBonus;
        public float defenseBonus;
        public float attackRateBonus;
        public float attackRateMultiplier;
        public float shieldBonus;
    }

    [Header("King Condition")]
    [SerializeField] private int requiredDwarvesIncludingKing = 5;
    [SerializeField] private bool allowDiagonalTile = false;

    [Header("Propagated Values")]
    [SerializeField] private float berserkerPassiveDamage = 1f;
    [SerializeField] private float guardPassiveDefense = 1f;
    [SerializeField] private float magePassiveAttackRate = 0.5f;

    [SerializeField] private float berserkerCapacityMultiplier = 2f;
    // [SerializeField] private float mageCapacityDamage = 3f;
    // [SerializeField] private float mageCapacityDefense = 3f;
    // [SerializeField] private float mageCapacityAttackRate = 1.5f;
    // [SerializeField] private float guardCapacityShield = 15f;

    private readonly List<AppliedKingBuff> activeKingBuffs = new List<AppliedKingBuff>();
    private bool isKingAuraActive = false;

    protected override void Start()
    {
        speed = 1f;
        attackRate = 0.8f;
        totalHealth = 12 * multiplierTotalHp;
        damagePerAttack = 3;
        defense = 8;

        manaCost = 6;
        team = UnitsTeam.Player;
        entityType = EntityType.Champion;
        EntityHasCapacity = true;
        base.Start();
    }

    private bool IsWithinOneTile(Units targetUnit)
    {
        if (targetUnit == null || targetUnit == this)
            return false;

        Vector2Int myGridPos = WorldToGridPosition(transform.position);
        Vector2Int targetGridPos = WorldToGridPosition(targetUnit.transform.position);

        int dx = Mathf.Abs(myGridPos.x - targetGridPos.x);
        int dy = Mathf.Abs(myGridPos.y - targetGridPos.y);

        if (dx == 0 && dy == 0)
            return false;

        if (allowDiagonalTile || canMoveDiagonally) {
            return Mathf.Max(dx, dy) == 1;
        }

        return (dx + dy) == 1;
    }

    private int CountNearbyAlliedDwarvesIncludingKing()
    {
        int count = isAlive ? 1 : 0;
        Dwarf[] allDwarves = FindObjectsByType<Dwarf>(FindObjectsSortMode.None);

        foreach (Dwarf dwarf in allDwarves) {
            if (dwarf == null)
                continue;

            Units unit = dwarf.GetComponentInParent<Units>();
            if (unit == null || unit == this || !unit.isAlive || unit.team != team)
                continue;

            if (IsWithinOneTile(unit)) {
                count++;
            }
        }

        return count;
    }

    private void ClearKingBuffs()
    {
        for (int i = 0; i < activeKingBuffs.Count; i++) {
            AppliedKingBuff buff = activeKingBuffs[i];
            if (buff.unit == null)
                continue;

            buff.unit.damagePerAttack -= buff.damageBonus;
            buff.unit.defense -= buff.defenseBonus;
            buff.unit.attackRate -= buff.attackRateBonus;

            if (buff.attackRateMultiplier > 0f && buff.attackRateMultiplier != 1f) {
                buff.unit.attackRate /= buff.attackRateMultiplier;
            }
        }

        activeKingBuffs.Clear();
    }

    protected override void Passif()
    {
        if (!isAlive) {
            ResetPassif();
            return;
        }

        int nearbyCount = CountNearbyAlliedDwarvesIncludingKing();
        bool conditionMet = nearbyCount >= requiredDwarvesIncludingKing;

        if (!conditionMet) {
            if (isKingAuraActive) {
                ResetPassif();
            }
            return;
        }

        if (!isKingAuraActive) {
            isKingAuraActive = true;
            isPassifActivate = true;
            if (GameLogManager.Instance != null) {
                GameLogManager.Instance.AddLog($"King activate Capacity ({nearbyCount} dwarf around him) !");
            }
        }

        Capacite();
    }

    protected override void Capacite()
    {
        if (!isAlive) {
            ResetCapacite();
            return;
        }

        ClearKingBuffs();

        Dwarf[] allDwarves = FindObjectsByType<Dwarf>(FindObjectsSortMode.None);

        bool hasBerserker = false;
        bool hasGuard = false;
        bool hasMage = false;

        foreach (Dwarf dwarf in allDwarves) {
            if (dwarf == null)
                continue;

            Units unit = dwarf.GetComponentInParent<Units>();
            if (unit == null || !unit.isAlive || unit.team != team)
                continue;

            if (dwarf is Berserker) hasBerserker = true;
            else if (dwarf is Guard) hasGuard = true;
            else if (dwarf is Mage) hasMage = true;
        }

        float totalDamageToAdd = (hasBerserker ? berserkerPassiveDamage : 0f);
        float totalDefenseToAdd = (hasGuard ? guardPassiveDefense : 0f);
        float totalAttackRateToAdd = (hasMage ? magePassiveAttackRate : 0f);
        float multToApply = hasBerserker ? berserkerCapacityMultiplier : 1f;

        foreach (Dwarf dwarf in allDwarves) {
            if (dwarf == null)
                continue;

            Units unit = dwarf.GetComponentInParent<Units>();
            if (unit == null || !unit.isAlive || unit.team != team)
                continue;

            unit.damagePerAttack += totalDamageToAdd;
            unit.defense += totalDefenseToAdd;
            unit.attackRate += totalAttackRateToAdd;

            if (multToApply != 1f) {
                unit.attackRate *= multToApply;
            }

            activeKingBuffs.Add(new AppliedKingBuff {
                unit = unit,
                damageBonus = totalDamageToAdd,
                defenseBonus = totalDefenseToAdd,
                attackRateBonus = totalAttackRateToAdd,
                attackRateMultiplier = multToApply,
                shieldBonus = 0f
            });
        }
    }

    protected override void ResetPassif()
    {
        if (!isKingAuraActive && !isPassifActivate && activeKingBuffs.Count == 0)
            return;

        ClearKingBuffs();
        isKingAuraActive = false;
        isPassifActivate = false;

        if (GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog("King reset 'Passif'");
        }
    }

    protected override void ResetCapacite()
    {
        if (activeKingBuffs.Count == 0)
            return;

        ClearKingBuffs();

        if (GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog("King reset 'Capacity'");
        }
    }
}
