using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FiringTower : TargetingTower
{
    [Tooltip("Can the tower attack flying enemies?")]
    public bool canAttackFlying = true;

    [Tooltip("Quick reference to the root Transform of the tower.")]
    public Transform trans;

    [Tooltip("Reference to the Transform that the projectile should be positioned and rotated with initially.")]
    public Transform projectileSpawnPoint;

    [Tooltip("Reference to the Transform that should point towards the enemy.")]
    public Transform aimer;

    [Tooltip("Seconds between each projectile being fired.")]
    public float fireInterval = .5f;

    [Tooltip("Reference to the projectile prefab that should be fired.")]
    public Projectile projectilePrefab;

    [Tooltip("Damage dealt by each projectile.")]
    public float damage = 4;

    [Tooltip("Units per second travel speed for projectiles.")]
    public float projectileSpeed = 60;

    private Enemy targetedEnemy;
    private float lastFireTime = Mathf.NegativeInfinity;

    //Methods:
    private void AimAtTarget()
    {
        if (aimer)
        {
            Vector3 to = targetedEnemy.trans.position;
            to.y = 0;

            Vector3 from = aimer.position;
            from.y = 0;

            Quaternion desiredRotation = Quaternion.LookRotation((to - from).normalized, Vector3.up);
            aimer.rotation = Quaternion.Slerp(aimer.rotation, desiredRotation, .08f);
        }
    }

    private void GetNextTarget()
    {
        targetedEnemy = targeter.GetClosestEnemy(trans.position);
    }

    private void Fire()
    {
        lastFireTime = Time.time;
        var proj = Instantiate<Projectile>(projectilePrefab, projectileSpawnPoint.position, projectileSpawnPoint.rotation);
        proj.Setup(damage, projectileSpeed, targetedEnemy);
    }

    //Unity events:
    void Update()
    {
        if (targetedEnemy != null)
        {
            if (!targetedEnemy.alive || Vector3.Distance(trans.position, targetedEnemy.trans.position) > range)
            {
                GetNextTarget();
            }
            else
            {
                if (canAttackFlying || targetedEnemy is GroundEnemy)
                {
                    AimAtTarget();

                    if (Time.time > lastFireTime + fireInterval)
                    {
                        Fire();
                    }
                }
            }
        }
        else if (targeter.TargetsAreAvailable)
        {
            GetNextTarget();
        }
    }
}
