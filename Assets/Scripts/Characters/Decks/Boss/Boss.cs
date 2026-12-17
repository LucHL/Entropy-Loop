using System.Collections.Generic;
using UnityEngine;

public abstract class Boss : Units
{
    public override UnitsClass unitsClass => UnitsClass.Tank;

    [Header("Boss Generic Combat")]
    [SerializeField] protected int targetsPerAttack = 2;
    [SerializeField] protected float multiHitRadiusTiles = 2.0f;
    [SerializeField] protected int numberOfAttackTypes = 2;
    [SerializeField] protected string attackIndexParam = "AttackIndex";

    [Header("Boss Generic Capacity")]
    [SerializeField] protected int capacityTargetCount = 2;
    [SerializeField] protected float capacityDamageMultiplier = 1.5f;
    [SerializeField] protected int capacityAttackIndex = 1;

    protected int currentAttackIndex = 0;
    protected readonly List<Units> currentTargets = new List<Units>();

    protected override void Start()
    {
        entityType = EntityType.Champion;
        rewardValue = Mathf.Max(rewardValue, 50);
        targetsPerAttack = Mathf.Max(2, targetsPerAttack);
        base.Start();
    }

    protected virtual int SelectAttackIndex()
    {
        int count = Mathf.Max(1, numberOfAttackTypes);
        return Random.Range(0, count);
    }

    protected virtual float GetAttackMultiplier(int attackIndex)
    {
        return 1.0f + (attackIndex * 0.25f);
    }

    protected void SetAttackAnimationIndex(int attackIndex)
    {
        currentAttackIndex = Mathf.Max(0, attackIndex);
        if (animator != null && !string.IsNullOrEmpty(attackIndexParam)) {
            animator.SetInteger(attackIndexParam, currentAttackIndex);
        }
    }

    protected List<Units> CollectTargets(int maxTargets)
    {
        List<Units> selected = new List<Units>();
        int limit = Mathf.Max(2, maxTargets);

        if (targetUnitsComponent != null && targetUnitsComponent.isAlive && targetUnitsComponent.team != team) {
            selected.Add(targetUnitsComponent);
        }

        GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        if (enemies == null || enemies.Length == 0)
            return selected;

        float tileSize = VoidMapGeneratorGPU.instance != null ? VoidMapGeneratorGPU.instance.chessTile : 1f;
        float maxRadiusWorld = Mathf.Max(attackRange, multiHitRadiusTiles * tileSize);
        float sqrMaxRadius = maxRadiusWorld * maxRadiusWorld;

        List<(Units unit, float sqrDist)> candidates = new List<(Units, float)>();

        foreach (GameObject go in enemies) {
            if (go == null)
                continue;

            Units u = go.GetComponentInParent<Units>();
            if (u == null || !u.isAlive || u.team == team || selected.Contains(u))
                continue;

            float sqrDistFromBoss = (u.transform.position - transform.position).sqrMagnitude;
            float sqrDistFromTarget = target != null
                ? (u.transform.position - target.transform.position).sqrMagnitude
                : sqrDistFromBoss;

            float bestDist = Mathf.Min(sqrDistFromBoss, sqrDistFromTarget);
            if (bestDist <= sqrMaxRadius) {
                candidates.Add((u, bestDist));
            }
        }

        candidates.Sort((a, b) => a.sqrDist.CompareTo(b.sqrDist));

        for (int i = 0; i < candidates.Count && selected.Count < limit; i++) {
            selected.Add(candidates[i].unit);
        }

        return selected;
    }

    protected void ApplyMultiTargetDamage(List<Units> targets, float multiplier)
    {
        if (targets == null || targets.Count == 0)
            return;

        float amount = damagePerAttack * multiplier;

        foreach (Units u in targets) {
            if (u == null || !u.isAlive)
                continue;

            u.TakeDamage(amount);
        }

        PlaySound(attackSound);
    }

    public override void Attack()
    {
        if (target == null && (targetUnitsComponent == null || !targetUnitsComponent.isAlive))
            return;

        int attackIndex = SelectAttackIndex();
        SetAttackAnimationIndex(attackIndex);

        currentTargets.Clear();
        currentTargets.AddRange(CollectTargets(targetsPerAttack));

        ApplyMultiTargetDamage(currentTargets, GetAttackMultiplier(attackIndex));
    }

    protected override void Capacite()
    {
        SetAttackAnimationIndex(capacityAttackIndex);
        SetAnimationState(AnimationState.Attacking);

        List<Units> abilityTargets = CollectTargets(capacityTargetCount);
        ApplyMultiTargetDamage(abilityTargets, capacityDamageMultiplier);
    }
}
