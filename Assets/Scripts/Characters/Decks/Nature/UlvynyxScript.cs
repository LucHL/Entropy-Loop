using System.Collections.Generic;
using UnityEngine;

public class Ulvynyx : Nature
{
    public override UnitsClass unitsClass => UnitsClass.Dps;

    [Header("Ulvynyx Capacity - Mirror Clones")]
    [SerializeField] private int cloneCount = 2;
    [SerializeField] private float cloneStatMultiplier = 0.5f;
    [SerializeField] private float spawnSearchRadiusTiles = 2.5f;
    [SerializeField] private float minSeparationDistance = 0.85f;
    [SerializeField] private float spawnHeightY = 2f;
    [SerializeField] private LayerMask obstacleLayers = ~0;
    [SerializeField] private bool destroyClonesOnReset = true;

    private bool isClone = false;
    private readonly List<Units> spawnedClones = new List<Units>();

    protected override void Start()
    {
        if (!isClone) {
            speed = 1f;
            attackRate = 1.5f;
            totalHealth = 6 * multiplierTotalHp;
            damagePerAttack = 3;
            defense = 3;

            manaCost = 3;
            entityType = EntityType.Basic;
            EntityHasCapacity = true;
        }

        base.Start();
    }

    protected override void Capacite()
    {
        if (!isAlive || isClone)
            return;

        CleanupDeadClones();

        EntityTeam sourceTeam = GetComponentInChildren<EntityTeam>();
        bool isPlayerUnit = sourceTeam != null && sourceTeam.GetTeam() == UnitsTeam.Player;

        int spawned = 0;
        for (int i = 0; i < cloneCount; i++) {
            Physics.SyncTransforms();

            if (!TryFindFreeSpawnPosition(out Vector3 spawnPos)) {
                BugTracker.Info($"[Ulvynyx] No free spot found for clone #{i + 1}.");
                continue;
            }

            GameObject cloneObj = Instantiate(gameObject, spawnPos, transform.rotation);
            cloneObj.name = $"{gameObject.name}_Clone_{i + 1}";

            Ulvynyx cloneComp = cloneObj.GetComponentInChildren<Ulvynyx>();
            if (cloneComp == null) {
                Destroy(cloneObj);
                continue;
            }

            cloneComp.isClone = true;
            cloneComp.EntityHasCapacity = false;
            cloneComp.ConfigureCloneStats(this, cloneStatMultiplier);

            EntityTeam cloneTeam = cloneObj.GetComponentInChildren<EntityTeam>();
            if (sourceTeam != null && cloneTeam != null) {
                cloneTeam.ChangeTeam(sourceTeam.GetTeam());
            }

            if (GameLoopManager.instance != null) {
                GameLoopManager.instance.RegisterUnit(cloneObj, isPlayerUnit);
            }

            // Sécurité si RegisterUnit réinitialise les PV
            cloneComp.hp = cloneComp.totalHealth;

            spawnedClones.Add(cloneComp);
            spawned++;
        }

        if (GameLogManager.Instance != null && spawned > 0) {
            GameLogManager.Instance.AddLog($"Ulvynyx summoned {spawned} clone(s) at {cloneStatMultiplier * 100f}% stats!");
        }
    }

    private void ConfigureCloneStats(Ulvynyx source, float multiplier)
    {
        team = source.team;
        enemyTag = source.enemyTag;
        multiplierTotalHp = source.multiplierTotalHp;

        speed = source.speed * multiplier;
        attackRate = source.attackRate;
        totalHealth = Mathf.Max(1f, source.totalHealth * multiplier);
        hp = totalHealth;
        damagePerAttack = Mathf.Max(1f, source.damagePerAttack * multiplier);
        defense = source.defense * multiplier;
        manaCost = 0;
        rewardValue = 0;
    }

    private bool TryFindFreeSpawnPosition(out Vector3 result)
    {
        float tileSize = VoidMapGeneratorGPU.instance != null ? VoidMapGeneratorGPU.instance.chessTile : 1f;
        float radius = Mathf.Max(tileSize, minSeparationDistance);

        Vector2[] candidateOffsets = {
            new Vector2(tileSize, 0f),
            new Vector2(-tileSize, 0f),
            new Vector2(0f, tileSize),
            new Vector2(0f, -tileSize),
            new Vector2(tileSize, tileSize),
            new Vector2(-tileSize, tileSize),
            new Vector2(tileSize, -tileSize),
            new Vector2(-tileSize, -tileSize)
        };

        foreach (Vector2 offset in candidateOffsets) {
            Vector3 candidate = new Vector3(transform.position.x + offset.x, spawnHeightY, transform.position.z + offset.y);
            if (IsPositionClear(candidate, radius)) {
                result = candidate;
                return true;
            }
        }

        int maxSamples = 24;
        float maxDist = Mathf.Max(tileSize, spawnSearchRadiusTiles * tileSize);

        for (int s = 0; s < maxSamples; s++) {
            float angle = (s / (float)maxSamples) * Mathf.PI * 2f;
            float dist = Mathf.Lerp(tileSize, maxDist, (s % 3) / 2f);
            Vector3 candidate = new Vector3(
                transform.position.x + Mathf.Cos(angle) * dist,
                spawnHeightY,
                transform.position.z + Mathf.Sin(angle) * dist
            );

            if (IsPositionClear(candidate, radius)) {
                result = candidate;
                return true;
            }
        }

        result = transform.position;
        return false;
    }

    private bool IsPositionClear(Vector3 position, float radius)
    {
        Collider[] hits = Physics.OverlapSphere(position, radius * 0.5f, obstacleLayers, QueryTriggerInteraction.Ignore);
        foreach (Collider col in hits) {
            if (col == null)
                continue;

            if (col.transform == transform || col.transform.IsChildOf(transform))
                continue;

            if (col.GetComponentInParent<Units>() != null)
                return false;
        }

        Units[] allUnits = FindObjectsByType<Units>(FindObjectsSortMode.None);
        float minSqr = radius * radius;
        foreach (Units u in allUnits) {
            if (u == null || !u.isAlive || u == this)
                continue;

            Vector3 diff = u.transform.position - position;
            diff.y = 0f;
            if (diff.sqrMagnitude < minSqr)
                return false;
        }

        return true;
    }

    private void CleanupDeadClones()
    {
        for (int i = spawnedClones.Count - 1; i >= 0; i--) {
            Units clone = spawnedClones[i];
            if (clone == null || !clone.isAlive) {
                spawnedClones.RemoveAt(i);
            }
        }
    }

    protected override void ResetCapacite()
    {
        if (!destroyClonesOnReset) {
            spawnedClones.Clear();
            return;
        }

        foreach (Units clone in spawnedClones) {
            if (clone != null) {
                Destroy(clone.gameObject);
            }
        }
        spawnedClones.Clear();
    }
}
