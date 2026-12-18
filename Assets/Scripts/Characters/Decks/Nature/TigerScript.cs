using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tiger : Nature
{
    public override UnitsClass unitsClass => UnitsClass.Dps;

    [Header("Tiger Passive - Bleed")]
    [SerializeField] private int attacksPerBleed = 3;
    [SerializeField] private float bleedDamagePerSecond = 1f;
    [SerializeField] private float bleedDuration = 4f;

    private int attackCounter = 0;
    private readonly Dictionary<Units, Coroutine> activeBleeds = new Dictionary<Units, Coroutine>();

    protected override void Start()
    {
        speed = 1f;
        attackRate = 1.5f;
        totalHealth = 7 * multiplierTotalHp;
        damagePerAttack = 6;
        defense = 5;

        manaCost = 6;
        entityType = EntityType.Basic;
        EntityHasCapacity = false;

        base.Start();
    }

    protected override void Passif()
    {
        if (!isAlive) {
            ResetPassif();
            return;
        }

        if (!isPassifActivate && GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog("Tiger activate 'Passif' (Bleed every 3 attacks)");
        }

        isPassifActivate = true;
    }

    protected override void OnAfterAttack()
    {
        if (!isAlive)
            return;

        if (targetUnitsComponent == null && target != null) {
            targetUnitsComponent = target.GetComponent<Units>();
        }

        Units currentTarget = targetUnitsComponent;
        if (currentTarget == null || !currentTarget.isAlive || currentTarget.team == team)
            return;

        attackCounter++;
        int triggerCount = Mathf.Max(1, attacksPerBleed);

        if (attackCounter >= triggerCount) {
            attackCounter = 0;
            ApplyBleed(currentTarget, bleedDamagePerSecond, bleedDuration);
        }
    }

    private void ApplyBleed(Units targetUnit, float dps, float duration)
    {
        if (targetUnit == null || !targetUnit.isAlive)
            return;

        if (activeBleeds.TryGetValue(targetUnit, out Coroutine existingRoutine) && existingRoutine != null) {
            StopCoroutine(existingRoutine);
        }

        Coroutine routine = StartCoroutine(BleedRoutine(targetUnit, dps, duration));
        activeBleeds[targetUnit] = routine;

        if (GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog($"Tiger applied Bleed ({dps} HP/s for {duration}s) on {targetUnit.name}.");
        }
    }

    private IEnumerator BleedRoutine(Units targetUnit, float dps, float duration)
    {
        float elapsed = 0f;
        float tickInterval = 1f;

        while (elapsed < duration) {
            yield return new WaitForSeconds(tickInterval);
            elapsed += tickInterval;

            if (targetUnit == null || !targetUnit.isAlive)
                break;

            targetUnit.TakeTrueDMG(dps);
        }

        activeBleeds.Remove(targetUnit);
    }

    protected override void ResetPassif()
    {
        attackCounter = 0;
        isPassifActivate = false;

        foreach (Coroutine routine in activeBleeds.Values) {
            if (routine != null) {
                StopCoroutine(routine);
            }
        }
        activeBleeds.Clear();
    }
}
