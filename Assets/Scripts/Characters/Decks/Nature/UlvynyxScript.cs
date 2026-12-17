using UnityEngine;

public class Ulvynyx : Nature
{
    public override UnitsClass unitsClass => UnitsClass.Dps;

    protected override void Start()
    {
        speed = 1f;
        attackRate = 1.5f;
        totalHealth = 6 * multiplierTotalHp;
        damagePerAttack = 3;
        defense = 3;

        manaCost = 3;
        entityType = EntityType.Basic;
        //EntityHasCapacity = true;
        base.Start();
    }
}
