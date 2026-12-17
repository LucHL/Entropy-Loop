using UnityEngine;

public class Crocodile : Nature
{
    public override UnitsClass unitsClass => UnitsClass.Dps;

    protected override void Start()
    {
        speed = 1f;
        attackRate = 1f;
        totalHealth = 4 * multiplierTotalHp;
        damagePerAttack = 3;
        defense = 5;

        manaCost = 4;
        entityType = EntityType.Basic;
        //EntityHasCapacity = true;
        base.Start();
    }
}
