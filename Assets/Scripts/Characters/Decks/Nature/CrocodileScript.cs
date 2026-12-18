using System.Collections.Generic;
using UnityEngine;

public class Crocodile : Nature
{
    public override UnitsClass unitsClass => UnitsClass.Dps;

    [Header("Crocodile Passive - Backline Snipe")]
    [SerializeField] private int farthestRowsCount = 2;
    [SerializeField] private float rowGroupingTolerance = 0.6f;

    private Units backlineTarget;

    protected override void Start()
    {
        speed = 1f;
        attackRate = 1f;
        totalHealth = 4 * multiplierTotalHp;
        damagePerAttack = 3;
        defense = 5;

        manaCost = 4;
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
            GameLogManager.Instance.AddLog("Crocodile activate 'Passif' (Can target enemies on the 2 farthest rows)");
        }

        isPassifActivate = true;
    }

    protected override bool CanAttack()
    {
        if (!isAlive)
            return false;

        backlineTarget = FindFarthestRowEnemy();
        if (backlineTarget != null) {
            target = backlineTarget.gameObject;
            targetUnitsComponent = backlineTarget;
            return true;
        }

        return base.CanAttack();
    }

    protected override void ExecuteAttackDamage()
    {
        Units unitToHit = backlineTarget != null && backlineTarget.isAlive
            ? backlineTarget
            : (targetUnitsComponent != null ? targetUnitsComponent : (target != null ? target.GetComponent<Units>() : null));

        if (unitToHit == null || !unitToHit.isAlive)
            return;

        unitToHit.TakeDamage(damagePerAttack);
        BugTracker.Info($"Entity '{gameObject.name}' sniped '{unitToHit.name}' on back rows for {damagePerAttack} damage. (hp: {unitToHit.hp}/{unitToHit.totalHealth}).");
    }

    protected override void OnAfterAttack()
    {
        backlineTarget = null;
    }

    protected override void ResetPassif()
    {
        backlineTarget = null;
        isPassifActivate = false;
    }

    public Units FindFarthestRowEnemy()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        if (enemies == null || enemies.Length == 0)
            return null;

        List<Units> validEnemies = new List<Units>();
        HashSet<Units> seen = new HashSet<Units>();

        foreach (GameObject go in enemies) {
            if (go == null)
                continue;

            Units u = go.GetComponentInParent<Units>();
            if (u == null || !u.isAlive || u.team == team || !seen.Add(u))
                continue;

            validEnemies.Add(u);
        }

        if (validEnemies.Count == 0)
            return null;

        float forwardSign = GetForwardSignForTeam();

        validEnemies.Sort((a, b) =>
        {
            float distA = (a.transform.position.z - transform.position.z) * forwardSign;
            float distB = (b.transform.position.z - transform.position.z) * forwardSign;
            return distB.CompareTo(distA);
        });

        List<float> distinctRowDistances = new List<float>();
        List<Units> backlineCandidates = new List<Units>();
        int maxRows = Mathf.Max(1, farthestRowsCount);

        foreach (Units enemy in validEnemies) {
            float dist = (enemy.transform.position.z - transform.position.z) * forwardSign;

            int matchedRow = -1;
            for (int r = 0; r < distinctRowDistances.Count; r++) {
                if (Mathf.Abs(distinctRowDistances[r] - dist) <= rowGroupingTolerance) {
                    matchedRow = r;
                    break;
                }
            }

            if (matchedRow == -1) {
                if (distinctRowDistances.Count >= maxRows)
                    break;

                distinctRowDistances.Add(dist);
                backlineCandidates.Add(enemy);
            } else {
                backlineCandidates.Add(enemy);
            }
        }

        if (backlineCandidates.Count == 0)
            return null;

        if (targetUnitsComponent != null && targetUnitsComponent.isAlive && backlineCandidates.Contains(targetUnitsComponent)) {
            return targetUnitsComponent;
        }

        return backlineCandidates[Random.Range(0, backlineCandidates.Count)];
    }

    private float GetForwardSignForTeam()
    {
        return team == UnitsTeam.Player ? 1f : -1f;
    }
}
