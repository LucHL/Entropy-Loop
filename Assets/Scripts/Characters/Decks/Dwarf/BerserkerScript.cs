using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Berserker : Dwarf
{
    public override UnitsClass unitsClass => UnitsClass.Support;

    [SerializeField] private float capacityDuration = 8f;
    [SerializeField] private float attackSpeedMultiplier = 2f;
    [SerializeField] private bool allowDiagonalTile = false;

    private Coroutine attackSpeedRoutine;
    private float baseAttackRate;
    private bool isCapacityActive = false;
    private readonly List<Units> buffedDwarves = new List<Units>();

    protected override void Start()
    {
        speed = 1f;
        attackRate = 1.5f;
        totalHealth = 4 * multiplierTotalHp;
        damagePerAttack = 3;
        defense = 2;

        manaCost = 2;
        team = UnitsTeam.Player;
        entityType = EntityType.Basic;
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

    private void ClearCurrentBuffs()
    {
        foreach (Units unit in buffedDwarves) {
            if (unit != null) {
                unit.damagePerAttack -= 1;
            }
        }
        buffedDwarves.Clear();
    }

    protected override void Passif()
    {
        if (!isAlive) {
            ResetPassif();
            return;
        }

        ClearCurrentBuffs();

        Dwarf[] allDwarves = FindObjectsByType<Dwarf>(FindObjectsSortMode.None);

        if (!isPassifActivate && GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog("Berserker activate 'Passif'");
        }

        foreach (Dwarf dwarf in allDwarves) {
            if (dwarf == null)
                continue;

            Units unit = dwarf.GetComponentInParent<Units>();
            if (unit == null || unit == this || !unit.isAlive || unit.team != team)
                continue;

            if ((unit.CompareTag("Champion") || dwarf.CompareTag("Champion")) && IsWithinOneTile(unit)) {
                unit.damagePerAttack += 1;
                buffedDwarves.Add(unit);
            }
        }

        isPassifActivate = true;
    }

    protected override void ResetPassif()
    {
        if (!isPassifActivate && buffedDwarves.Count == 0)
            return;

        if (GameLogManager.Instance != null)
            GameLogManager.Instance.AddLog("Berserker reset 'Passif'");

        ClearCurrentBuffs();
        isPassifActivate = false;
    }

    protected override void Capacite()
    {
        if (GameLogManager.Instance != null)
            GameLogManager.Instance.AddLog("Berserker activate 'Capacity'");

        if (!isCapacityActive) {
            baseAttackRate = attackRate;
        }

        if (attackSpeedRoutine != null) {
            StopCoroutine(attackSpeedRoutine);
        }

        attackSpeedRoutine = StartCoroutine(AttackSpeedBuffRoutine());
    }

    protected override void ResetCapacite()
    {
        if (!isCapacityActive && attackSpeedRoutine == null)
            return;

        if (attackSpeedRoutine != null) {
            StopCoroutine(attackSpeedRoutine);
            attackSpeedRoutine = null;
        }

        attackRate = baseAttackRate;
        isCapacityActive = false;

        if (GameLogManager.Instance != null)
            GameLogManager.Instance.AddLog("Berserker reset 'Capacity'");
    }

    private IEnumerator AttackSpeedBuffRoutine()
    {
        isCapacityActive = true;
        attackRate = baseAttackRate * attackSpeedMultiplier;

        yield return new WaitForSeconds(capacityDuration);

        attackSpeedRoutine = null;
        ResetCapacite();
    }
}
