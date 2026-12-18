using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public enum UnitsTeam {
    Player,
    Enemy
}

public enum UnitsClass {
    // corps à corps
    Tank,
    Dps,
    Support,

    // milieu
    Assassin,
    Archer,
    Mage,

    // distance
    Buffer,
    Healer,
}

public enum EntityType {
    Champion,
    Basic
}

public enum AnimationState {
    Idle,
    Moving,
    Attacking,
    Dead
}

public class BackupUnits
{
    public Vector3 position;
    public Quaternion rotation;
}

public class Units : MonoBehaviour
{
    public Units instance;

    [Header("NavMesh")]
    [SerializeField] NavMeshAgent navMeshAgent;

    [Header("HP Bar")]
    [SerializeField] Canvas hpBarCanvas;
    [SerializeField] Slider hpSlider;
    public Transform modelPosition;

    [Header("Must be handle in each entities script")] // voir pour un UnitData
    public float damagePerAttack = 10;
    public int manaCost = 3;
    public float totalHealth;
    public float hp = 0;
    public float defense = 10;
    public float attackRate = 1f; // every seconde
    public float attackRange = 1.5f; // 1f is equal to 1 chess tile
    public float speed = 1f;
    public float attackAnimDuration = 1f;
    protected EntityType entityType = EntityType.Basic;
    protected int rewardValue = 10; // Reward System
    protected bool EntityHasCapacity = false;

    protected int protectedHits = 0;
    protected bool isPassifActivate = false;

    public virtual UnitsClass unitsClass => UnitsClass.Dps;


    /* end */
    public bool isAlive = true;
    public UnitsTeam team;
    [SerializeField] CardData defaultInspectionCard;
    CardData assignedInspectionCard;

    public CardData InspectionCard
    {
        get => assignedInspectionCard ? assignedInspectionCard : defaultInspectionCard;
        set => assignedInspectionCard = value;
    }
    public Sprite InspectionArtwork { get; set; }

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip attackSound = null;
    public AudioClip deathSound = null;
    
    [Header("Effects")]
    public GameObject attackEffect;

    [Header("Do not touch")]
    protected string enemyTag = "Champion";
    protected GameObject target = null;
    protected Units targetUnitsComponent = null;
    protected GameObject[] entities = null;
    protected Animator animator;
    protected Rigidbody unitsRigidbody;
    protected AnimationState state = AnimationState.Idle;
    protected float attackTimer = 0f;
    protected int multiplierTotalHp = 5;

    private AnimationState currentAnimationState;
    private BackupUnits backupUnits = new();
    public bool isGameRunning = false;
    private float chessTileSize = 1f;

    protected float capacityTriggerMax = 100f;
    protected float capacityPoints = 0f;

    private LineRenderer lineRenderer;
    [Header("Visual Path")]
    [SerializeField] private float pathHeightOffset = 0.05f;

    [Header("Grid Movement Rules")]
    public bool canMoveDiagonally = false;


    // hp * 5
    // 4 def = 40%
    // 100% = 10 def
    // capacité: faire un jauge (ex: 100 pts, atk recu 5pts, defense 10pts) // lucas
    // passif: c'est en permanant (sauf si temps)


    void Awake()
    {
        BugTracker.Info("New entity '" + gameObject.name + "' created.");

        animator = GetComponentInChildren<Animator>();
        unitsRigidbody = GetComponent<Rigidbody>();
        currentAnimationState = AnimationState.Idle;
        team = UnitsTeam.Enemy;
        gameObject.layer = 0;
        unitsRigidbody.isKinematic = true;

        lineRenderer = gameObject.AddComponent<LineRenderer>();
    }

    protected virtual void Start() {
        // LoadInformationsFromUnitData();

        isGameRunning = false;

        SetAnimationState(AnimationState.Idle);

        ResetHpBarQuaternion();

        hp = totalHealth;

        chessTileSize = VoidMapGeneratorGPU.instance.chessTile;

        SaveNewPosition();

        team = GetComponentInChildren<EntityTeam>().GetTeam();
        GetComponentInChildren<ChangeHealthBarColor>().ChangeColor(team);
        CombatUnitFeedback.Register(this, hpBarCanvas);
        if (team == UnitsTeam.Enemy)
            enemyTag = "Champion";
        else
            enemyTag = "Enemy";
        
        unitsRigidbody.isKinematic = false;

        attackRange *= chessTileSize;

        lineRenderer.startWidth = 0.1f;
        lineRenderer.endWidth = 0.1f;

        if (team == UnitsTeam.Enemy) {
            lineRenderer.startColor = new Color32(133, 0, 200, 255);
            lineRenderer.endColor = new Color32(133, 0, 200, 255);
        } else {
            lineRenderer.startColor = new Color32(200, 29, 0, 255);
            lineRenderer.endColor = new Color32(200, 29, 0, 255);
        }

        BugTracker.Info("Entity '" + gameObject.name + "' backup created.");

        capacityPoints = 0f;
    }

    public void ResetUnit()
    {
        StopAllCoroutines();

        gameObject.SetActive(true);
        gameObject.layer = 0;
        isAlive = true;

        hp = totalHealth;
        if (hpSlider != null) {
            hpSlider.value = totalHealth > 0f ? 1f : 0f;
        }

        gameObject.transform.SetPositionAndRotation(backupUnits.position, backupUnits.rotation);
        if (unitsRigidbody != null) {
            unitsRigidbody.isKinematic = true;
        }

        target = null;
        targetUnitsComponent = null;
        currentAnimationState = AnimationState.Idle;

        if (animator != null) {
            animator.ResetTrigger("Die");
            animator.Rebind();
            animator.Update(0f);
        }

        BugTracker.Info("Entity '" + gameObject.name + "' has been reset.");
        Start();
    }

    protected void LoadInformationsFromUnitData()
    {
        speed = 0.5f;
        attackRate = 2f;
        totalHealth = 150;
        damagePerAttack = 25;
        manaCost = 5;
        team = UnitsTeam.Enemy;
        entityType = EntityType.Champion;
    }

    private void LateUpdate() {
        ResetHpBarQuaternion();

        if (target != null) {
            Vector3 direction = target.transform.position - transform.position;
            if (direction != Vector3.zero) {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    10f * Time.deltaTime
                );
            }
        }
    }

    protected virtual void Update()
    {
        if (!isGameRunning)
            return;

        Passif();

        attackTimer -= Time.deltaTime;

        if (target != null && targetUnitsComponent != null) {
            if (!targetUnitsComponent.isAlive) {
                target = null;
                return;
            }

            float distance = Vector3.Distance(transform.position, target.transform.position);

            if (distance > (attackRange * chessTileSize)) {
                SetAnimationState(AnimationState.Moving);
                MoveTowardsTarget();
            } else {
                if (attackTimer <= 0f) {
                    SetAnimationState(AnimationState.Attacking);
                    attackTimer = attackRate;
                }
            }
        } else {
            SetAnimationState(AnimationState.Idle);
            target = FindClosestEntity();
            if (target != null)
                targetUnitsComponent = target.GetComponent<Units>();
        }

        // Debug.Log($"{name} | HasCapacity={EntityHasCapacity} | Capacity={capacityPoints}/{capacityTriggerMax}");
        if (GameManager.instance.displayLineRenderEntityPath)
            UpdatePathVisual();

        if (EntityHasCapacity && capacityPoints >= capacityTriggerMax) {
            capacityPoints = 0;

            BugTracker.Info("'"+name+"' capacity points is full, Capacity() activation.");
            //GameLogManager.Instance.AddLog("'"+name.Split("(")[0] +"' activated Capacity");

            Capacite();
        }
    }

    protected void SetAnimationState(AnimationState newState)
    {
        if (currentAnimationState == newState)
            return;

        currentAnimationState = newState;

        if (animator != null) {
            if (newState != AnimationState.Dead) {
                animator.ResetTrigger("Die");
            }

            animator.SetBool("IsIdle", newState == AnimationState.Idle);
            animator.SetBool("IsMoving", newState == AnimationState.Moving);
            animator.SetBool("IsAttacking", newState == AnimationState.Attacking);

            if (newState == AnimationState.Dead) {
                animator.SetTrigger("Die");
            }
        }
    }

    protected virtual void Capacite()
    {
        return;
    }

    protected virtual void Passif()
    {
        return;
    }

    protected virtual void ResetCapacite()
    {
        return;
    }

    protected virtual void ResetPassif()
    {
        return;
    }

    protected void ResetCapaciteAndPassif()
    {
        ResetCapacite();
        ResetPassif();
        BugTracker.Info("Capacity and Passif has been reset for '" + name +"' cause of death.");
    }

    protected GameObject FindClosestEntity()
    {
        entities = GameObject.FindGameObjectsWithTag(enemyTag);

        GameObject closest = null;
        float minDistance = Mathf.Infinity;
        Vector3 currentPosition = transform.position;

        foreach (GameObject entity in entities)
        {
            if (entity == null || entity == gameObject)
                continue;
            Units unit = entity.GetComponentInParent<Units>();

            if (unit == null || !unit.isAlive)
                continue;

            float sqrDistance = (entity.transform.position - currentPosition).sqrMagnitude;

            if (sqrDistance < minDistance)
            {
                minDistance = sqrDistance;
                closest = entity.transform.root.gameObject;
            }
            // float distance = Vector3.Distance(currentPosition, entity.transform.position);
            // if (distance < minDistance)
            // {
            //     minDistance = distance;
            //     closest = entity.transform.root.gameObject;
            // }
        }
        return closest;
    }

    protected void MoveTowardsTarget()
    {
        if (target == null) return;

        Vector2Int currentGridPos = WorldToGridPosition(transform.position);
        Vector2Int targetGridPos = WorldToGridPosition(target.transform.position);

        Vector2Int delta = targetGridPos - currentGridPos;

        if (delta == Vector2Int.zero)
            return;

        int stepX = System.Math.Sign(delta.x);
        int stepY = System.Math.Sign(delta.y);

        Vector2Int nextGridPos = currentGridPos;

        if (canMoveDiagonally && stepX != 0 && stepY != 0) {
            nextGridPos = new Vector2Int(currentGridPos.x + stepX, currentGridPos.y + stepY);
        } else {
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)) {
                nextGridPos.x += stepX;
            } else {
                nextGridPos.y += stepY;
            }
        }

        Vector3 targetWorldPos = GridToWorldPosition(nextGridPos);

        transform.position = Vector3.MoveTowards(transform.position, targetWorldPos, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetWorldPos) < 0.001f) {
            transform.position = targetWorldPos;
        }

        Vector3 direction = targetWorldPos - transform.position;
        direction.y = 0f;
        if (direction != Vector3.zero) {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                15f * Time.deltaTime
            );
        }
    }

    private void UpdatePathVisual()
    {
        if (target == null || lineRenderer == null || !isAlive) {
            if (lineRenderer != null)
                lineRenderer.positionCount = 0;
            return;
        }

        Vector2Int currentGridPos = WorldToGridPosition(transform.position);
        Vector2Int targetGridPos = WorldToGridPosition(target.transform.position);

        List<Vector3> pathPoints = new();

        Vector3 startTileCenter = GridToWorldPosition(currentGridPos) + Vector3.up * pathHeightOffset;
        pathPoints.Add(startTileCenter);

        Vector2Int tempPos = currentGridPos;
        int maxSteps = 100;
        int steps = 0;

        while (tempPos != targetGridPos && steps < maxSteps) {
            Vector2Int delta = targetGridPos - tempPos;
            int stepX = System.Math.Sign(delta.x);
            int stepY = System.Math.Sign(delta.y);

            if (canMoveDiagonally && stepX != 0 && stepY != 0) {
                tempPos = new Vector2Int(tempPos.x + stepX, tempPos.y + stepY);
            } else {
                if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)) {
                    tempPos.x += stepX;
                } else {
                    tempPos.y += stepY;
                }
            }

            Vector3 tileWorldCenter = GridToWorldPosition(tempPos) + Vector3.up * pathHeightOffset;
            pathPoints.Add(tileWorldCenter);

            steps++;
        }

        lineRenderer.positionCount = pathPoints.Count;
        for (int i = 0; i < pathPoints.Count; i++) {
            lineRenderer.SetPosition(i, pathPoints[i]);
        }
    }

    public Vector2Int WorldToGridPosition(Vector3 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / chessTileSize),
            Mathf.RoundToInt(worldPos.z / chessTileSize)
        );
    }

    public Vector3 GridToWorldPosition(Vector2Int gridPos)
    {
        return new Vector3(gridPos.x * chessTileSize, transform.position.y, gridPos.y * chessTileSize);
    }

    /// <summary>
    /// Inflicts damage on the unit.
    /// </summary>
    public void TakeDamage(float damage) {
        if (hpSlider == null)
            BugTracker.Error("'" + gameObject.name + "' has a hpSlider null !");

        if (damage < 0) {
            BugTracker.Warning("'" + name + "' receive negatif damage: " + damage);
            damage *= -1;
        }

        if (protectedHits > 0 && damage > 0) {
            protectedHits--;
            DamagePopupManager.instance.Init(transform, 0);
            BugTracker.Info("'" + name + "' blocked a hit. Remaining: " + protectedHits);
            return;
        }

        float reduction = defense * 0.05f;
        reduction = Mathf.Clamp(reduction, 0f, 1f);
        float multiplier = 1f - reduction;
        damage *= multiplier;

        DamagePopupManager.instance.Init(transform, damage);

        GainCapacityPoints(reduction * 10 / 2);
        hp -= damage;
        hpSlider.value = hp / totalHealth;

        if (hp <= 0)
            Die();
    }

    public void Heal(float amount) {
        if (hpSlider == null)
            BugTracker.Error("'" + gameObject.name + "' has a hpSlider null !");

        if (amount < 0) {
            BugTracker.Warning("'" + name + "' receive negatif heal: " + amount);
            amount *= -1;
        }

        if (amount == 0)
            return;

        float previousHp = hp;
        hp = Mathf.Min(hp + amount, totalHealth);
        float actualHeal = hp - previousHp;

        if (actualHeal > 0f && DamagePopupManager.instance != null) {
            DamagePopupManager.instance.Init(transform, actualHeal);
        }

        if (hpSlider != null && totalHealth > 0f) {
            hpSlider.value = hp / totalHealth;
        }

        BugTracker.Info("'" + name + "' healed for " + actualHeal + " (HP: " + hp + "/" + totalHealth + ")");
    }

    // TrueDmg is a term used when dmg have effect to go through DEF, reduction dmg buff or redirection dmg effect.
    // TrueDmg apply dmg directly on target attacked unit HP.
    public void TakeTrueDMG(float damage)
    {
        if (hpSlider == null)
            BugTracker.Error("'" + gameObject.name + "' has a hpSlider null !");
        
        DamagePopupManager.instance.Init(transform, damage);

        hp -= damage;
        hpSlider.value = hp / totalHealth;

        if (hp <= 0)
            Die();

    }

    public virtual void Attack()
    {
        if (!CanAttack())
            return;

        OnBeforeAttack();
        ExecuteAttackDamage();
        OnAfterAttack();
    }

    protected virtual bool CanAttack()
    {
        return target != null;
    }

    protected virtual void OnBeforeAttack()
    {
        GainCapacityPoints(damagePerAttack * 3);
        PlaySound(attackSound);
    }

    protected virtual void ExecuteAttackDamage()
    {
        Units targetUnit = targetUnitsComponent != null ? targetUnitsComponent : target.GetComponent<Units>();
        if (targetUnit == null)
            return;

        targetUnit.TakeDamage(damagePerAttack);
        BugTracker.Info($"Entity '{gameObject.name}' attack '{target.name}' and deal {damagePerAttack} damage. (hp: {targetUnit.hp}/{targetUnit.totalHealth}).");
    }

    protected virtual void OnAfterAttack()
    {
    }

    public void Die()
    {
        if (!isAlive)
            return;

        isAlive = false;
        CombatUnitFeedback.Death(this);
        SetAnimationState(AnimationState.Dead);
        gameObject.layer = 6;

        ResetCapaciteAndPassif();

        if (deathSound != null) {
            audioSource.PlayOneShot(deathSound);
            StartCoroutine(DisablePrefabAfterDeathSound());
            return;
        }

        BugTracker.Info("Entity '" + gameObject.name + "' is dead.");

        GameLoopManager.instance.CheckVictory();
    }

    IEnumerator DisablePrefabAfterDeathSound()
    {
        yield return new WaitForSeconds(deathSound.length);

        isAlive = false;

        BugTracker.Info("Entity '" + gameObject.name + "' is dead.");

        // DONNER L'OR
        if (ShopManager.instance != null)
        {
            ShopManager.instance.AddGold(rewardValue);
        }

        GameLoopManager.instance.CheckVictory();
    }

    private void ResetHpBarQuaternion()
    {
        if (hpBarCanvas != null)
            hpBarCanvas.transform.rotation = Quaternion.LookRotation(
                hpBarCanvas.transform.position - Camera.main.transform.position
            );
    }

    protected void PlaySound(AudioClip audioClip)
    {
        // Some unit prefabs intentionally have no audio assigned.
        // Unity's missing-object references must be checked before dereferencing.
        if (audioClip == null || audioSource == null)
            return;

        audioSource.PlayOneShot(audioClip);
    }

    private void GainCapacityPoints(float pts)
    {
        if (capacityPoints < 100)
        {
            capacityPoints += pts;
        }
    }

    public void SaveNewPosition()
    {
        backupUnits.position = gameObject.transform.position;
        backupUnits.rotation = gameObject.transform.rotation;
    }

    private void OnDisable()
    {
        ResetCapaciteAndPassif();
    }
}
