using System.Collections.Generic;
using UnityEngine;

public class FirstBoss : Boss
{
    private int attackStep = 0;

    protected override void Start()
    {
        speed = 0.8f;
        attackRate = 0.3f;
        totalHealth = 30f * multiplierTotalHp;
        damagePerAttack = 5f;
        defense = 5f;

        manaCost = 10;
        targetsPerAttack = 2;
        numberOfAttackTypes = 2;
        EntityHasCapacity = true;
        team = UnitsTeam.Enemy;

        base.Start();
    }

    protected override int SelectAttackIndex()
    {
        int index = attackStep % Mathf.Max(1, numberOfAttackTypes);
        attackStep++;
        return index;
    }

    protected override void Capacite()
    {
        base.Capacite();

        if (GameLogManager.Instance != null) {
            GameLogManager.Instance.AddLog("FirstBoss capacity triggered!");
        }
    }
}
