using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Mage : Dwarf
{
    public override UnitsClass unitsClass => UnitsClass.Support;

    private enum RandomBuffType
    {
        BonusAttack,
        BonusDefense,
        RegenHpPerSecond,
        BonusAttackSpeed
    }

    private struct AppliedAllyBuff
    {
        public Units unit;
        public RandomBuffType buffType;
        public float appliedValue;
    }

    [Header("Mage Passive")]
    [SerializeField] private float passiveAttackSpeedBonus = 0.5f;
    [SerializeField] private bool allowDiagonalTile = false;

    [Header("Mage Capacity")]
    [SerializeField] private float capacityDuration = 15f;
    [SerializeField] private float bonusDamage = 3f;
    [SerializeField] private float bonusDefense = 3f;
    [SerializeField] private float healPerSecond = 3f;
    [SerializeField] private float bonusAttackRate = 1.5f;

    [Header("Retour visuel et sonore")]
    [SerializeField] GameObject fireballEffect, buffEffect;
    [SerializeField] AudioClip fireballSound, buffSound;
    [SerializeField] UnityEngine.Audio.AudioMixerGroup sfxMixer;

    public int GetBuffIcons(Units ally)
    {
        int icons = buffedDwarves.Contains(ally) ? 1 << (int)RandomBuffType.BonusAttackSpeed : 0;
        foreach (var buff in activeCapacityBuffs)
            if (buff.unit == ally) icons |= 1 << (int)buff.buffType;
        return icons;
    }

    private readonly List<Units> buffedDwarves = new List<Units>();
    private readonly List<AppliedAllyBuff> activeCapacityBuffs = new List<AppliedAllyBuff>();
    private Coroutine capacityRoutine;
    private bool isCapacityActive = false;

    protected override void Start()
    {
        speed = 1f;
        attackRate = 1f;
        totalHealth = 7 * multiplierTotalHp;
        damagePerAttack = 3;
        defense = 4;
        attackRange = 3;

        manaCost = 5;
        team = UnitsTeam.Player;
        entityType = EntityType.Basic;
        EntityHasCapacity = true;
        base.Start();
    }

    public override void Attack()
    {
        if (target)
        {
            PlayMagicSound(fireballSound);
            if (fireballEffect)
            {
                Vector3 destination = target.transform.position + Vector3.up;
                Vector3 origin = transform.position + Vector3.up;
                Vector3 towardTarget = Vector3.ProjectOnPlane(destination - origin, Vector3.up);
                float forwardOffset = Mathf.Min(.65f, towardTarget.magnitude * .5f);
                origin += towardTarget.normalized * forwardOffset;
                StartCoroutine(FlyFireball(origin, destination));
            }
        }
        base.Attack();
    }

    IEnumerator FlyFireball(Vector3 origin, Vector3 destination)
    {
        const float duration = .25f;
        var effect = Instantiate(fireballEffect, origin, Quaternion.identity);
        Destroy(effect, duration);
        for (float elapsed = 0f; effect && elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;
            effect.transform.position = Vector3.Lerp(origin, destination, progress)
                + Vector3.up * (.5f * Mathf.Sin(progress * Mathf.PI));
            yield return null;
        }
    }

    void PlayMagicSound(AudioClip clip)
    {
        if (!clip) return;
        if (!audioSource)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.outputAudioMixerGroup = sfxMixer;
        }
        audioSource.PlayOneShot(clip, .45f);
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

    private void ClearPassiveBuffs()
    {
        foreach (Units unit in buffedDwarves) {
            if (unit != null) {
                unit.attackRate -= passiveAttackSpeedBonus;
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

        ClearPassiveBuffs();

        Dwarf[] allDwarves = FindObjectsByType<Dwarf>(FindObjectsSortMode.None);

        if (!isPassifActivate && GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog("Mage activate 'Passif'");
        }

        foreach (Dwarf dwarf in allDwarves) {
            if (dwarf == null)
                continue;

            Units unit = dwarf.GetComponentInParent<Units>();
            if (unit == null || unit == this || !unit.isAlive || unit.team != team)
                continue;

            if ((unit.CompareTag("Champion") || dwarf.CompareTag("Champion")) && IsWithinOneTile(unit)) {
                unit.attackRate += passiveAttackSpeedBonus;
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
            GameLogManager.Instance.AddLog("Mage reset 'Passif'");

        ClearPassiveBuffs();
        isPassifActivate = false;
    }

    private List<Units> GetAdjacentAllies()
    {
        List<Units> allies = new List<Units>();
        Units[] allUnits = FindObjectsByType<Units>(FindObjectsSortMode.None);

        foreach (Units unit in allUnits) {
            if (unit == null || unit == this || !unit.isAlive || unit.team != team)
                continue;

            if (IsWithinOneTile(unit)) {
                allies.Add(unit);
            }
        }

        return allies;
    }

    private string GetBuffDescription(RandomBuffType buffType)
    {
        switch (buffType) {
            case RandomBuffType.BonusAttack:
                return $"+{bonusDamage} attaque";
            case RandomBuffType.BonusDefense:
                return $"+{bonusDefense} défense";
            case RandomBuffType.RegenHpPerSecond:
                return $"régénération {healPerSecond} PV/s";
            case RandomBuffType.BonusAttackSpeed:
                return $"+{bonusAttackRate} vitesse d'attaque";
            default:
                return buffType.ToString();
        }
    }

    protected override void Capacite()
    {
        ResetCapacite();

        RandomBuffType chosenBuff = (RandomBuffType)Random.Range(0, System.Enum.GetValues(typeof(RandomBuffType)).Length);
        List<Units> adjacentAllies = GetAdjacentAllies();

        if (GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog($"Mage lance sa capacité ({GetBuffDescription(chosenBuff)}) pendant {capacityDuration}s !");
        }

        foreach (Units ally in adjacentAllies) {
            if (ally == null || !ally.isAlive)
                continue;

            AppliedAllyBuff record = new AppliedAllyBuff {
                unit = ally,
                buffType = chosenBuff,
                appliedValue = 0f
            };

            switch (chosenBuff) {
                case RandomBuffType.BonusAttack:
                    ally.damagePerAttack += bonusDamage;
                    record.appliedValue = bonusDamage;
                    break;

                case RandomBuffType.BonusDefense:
                    ally.defense += bonusDefense;
                    record.appliedValue = bonusDefense;
                    break;

                case RandomBuffType.BonusAttackSpeed:
                    ally.attackRate += bonusAttackRate;
                    record.appliedValue = bonusAttackRate;
                    break;

                case RandomBuffType.RegenHpPerSecond:
                    record.appliedValue = healPerSecond;
                    break;
            }

            activeCapacityBuffs.Add(record);
            if (buffEffect && SpawnParticuleManager.instance)
                SpawnParticuleManager.instance.Init(buffEffect, ally.transform, 1.25f);
        }

        if (activeCapacityBuffs.Count > 0) PlayMagicSound(buffSound);
        isCapacityActive = true;
        capacityRoutine = StartCoroutine(CapacityRoutine(chosenBuff, capacityDuration));
    }

    private IEnumerator CapacityRoutine(RandomBuffType chosenBuff, float duration)
    {
        float elapsed = 0f;
        float tickInterval = 1f;

        while (elapsed < duration) {
            float waitTime = Mathf.Min(tickInterval, duration - elapsed);
            yield return new WaitForSeconds(waitTime);
            elapsed += waitTime;

            if (chosenBuff == RandomBuffType.RegenHpPerSecond) {
                foreach (AppliedAllyBuff entry in activeCapacityBuffs) {
                    if (entry.unit != null && entry.unit.isAlive) {
                        entry.unit.Heal(entry.appliedValue * (waitTime / tickInterval));
                    }
                }
            }
        }

        capacityRoutine = null;
        ResetCapacite();
    }

    protected override void ResetCapacite()
    {
        if (!isCapacityActive && capacityRoutine == null && activeCapacityBuffs.Count == 0)
            return;

        if (capacityRoutine != null) {
            StopCoroutine(capacityRoutine);
            capacityRoutine = null;
        }

        foreach (AppliedAllyBuff entry in activeCapacityBuffs) {
            if (entry.unit == null)
                continue;

            switch (entry.buffType) {
                case RandomBuffType.BonusAttack:
                    entry.unit.damagePerAttack -= entry.appliedValue;
                    break;

                case RandomBuffType.BonusDefense:
                    entry.unit.defense -= entry.appliedValue;
                    break;

                case RandomBuffType.BonusAttackSpeed:
                    entry.unit.attackRate -= entry.appliedValue;
                    break;

                case RandomBuffType.RegenHpPerSecond:
                    // Le soin déjà appliqué reste acquis
                    break;
            }
        }

        activeCapacityBuffs.Clear();
        isCapacityActive = false;

        if (GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog("Mage reset 'Capacity'");
        }
    }
}
