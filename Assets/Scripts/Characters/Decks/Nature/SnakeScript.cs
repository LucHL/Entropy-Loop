using UnityEngine;

public class Snake : Nature
{
    public override UnitsClass unitsClass => UnitsClass.Dps;

    protected override void Start()
    {
        speed = 1f;
        attackRate = 1f;
        totalHealth = 3 * multiplierTotalHp;
        damagePerAttack = 1;
        defense = 2;

        manaCost = 1;
        entityType = EntityType.Basic;
        //EntityHasCapacity = true;
        base.Start();
    }
}
