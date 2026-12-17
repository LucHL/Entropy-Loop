using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Guard : Dwarf
{
    public override UnitsClass unitsClass => UnitsClass.Tank;

    [Header("Guard Passive")]
    [SerializeField] private float passiveDefenseBonus = 1f;
    [SerializeField] private bool allowDiagonalTile = false;

    [Header("Guard Capacity")]
    [SerializeField] private float shieldAmount = 15f;
    [SerializeField] private float shieldDuration = 8f;

    private Coroutine shieldRoutine;
    private bool isShieldActive = false;
    private readonly List<Units> buffedDwarves = new List<Units>();

    protected float shieldHp = 0f;

    protected override void Start()
    {
        speed = 1f;
        attackRate = 0.7f;
        totalHealth = 5 * multiplierTotalHp;
        damagePerAttack = 2;
        defense = 5;

        manaCost = 3;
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
                unit.defense -= passiveDefenseBonus;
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
            GameLogManager.Instance.AddLog("Guard activate 'Passif'");
        }

        foreach (Dwarf dwarf in allDwarves) {
            if (dwarf == null)
                continue;

            Units unit = dwarf.GetComponentInParent<Units>();
            if (unit == null || unit == this || !unit.isAlive || unit.team != team)
                continue;

            if ((unit.CompareTag("Champion") || dwarf.CompareTag("Champion")) && IsWithinOneTile(unit)) {
                unit.defense += passiveDefenseBonus;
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
            GameLogManager.Instance.AddLog("Guard reset 'Passif'");

        ClearCurrentBuffs();
        isPassifActivate = false;
    }

    protected override void Capacite()
    {
        if (GameLogManager.Instance != null)
            GameLogManager.Instance.AddLog("Guard deploy shild " + shieldAmount + "PV during " + shieldDuration + "s !");

        if (shieldRoutine != null) {
            StopCoroutine(shieldRoutine);
        }

        shieldHp = shieldAmount;
        isShieldActive = true;
        shieldRoutine = StartCoroutine(ShieldDurationRoutine());
    }

    protected override void ResetCapacite()
    {
        if (!isShieldActive && shieldRoutine == null && shieldHp <= 0f)
            return;

        if (shieldRoutine != null) {
            StopCoroutine(shieldRoutine);
            shieldRoutine = null;
        }

        shieldHp = 0f;
        isShieldActive = false;

        if (GameLogManager.Instance != null)
            GameLogManager.Instance.AddLog("Guard reset 'Capacity'");
    }

    private IEnumerator ShieldDurationRoutine()
    {
        yield return new WaitForSeconds(shieldDuration);

        shieldRoutine = null;
        ResetCapacite();
    }
}
