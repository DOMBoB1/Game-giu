using System.Collections.Generic;
using UnityEngine;

public class WeaponDamage : MonoBehaviour
{
    [Header("Damage")]
    public float damage = 25f;
    public bool canDealDamage = true;

    [Header("Owner")]
    public Transform ownerRoot;
    public bool ignoreOwner = true;

    [Header("Hit Speed")]
    public bool useMinimumHitSpeed = false;
    public float minimumHitSpeed = 1.5f;

    [Header("Debug")]
    public bool debugLogs = true;

    private readonly HashSet<HealthDamageReceiver> targetsInside = new HashSet<HealthDamageReceiver>();

    private Vector3 lastPosition;
    private float currentSpeed;

    private void Awake()
    {
        lastPosition = transform.position;
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        if (dt > 0f)
            currentSpeed = Vector3.Distance(transform.position, lastPosition) / dt;

        lastPosition = transform.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!canDealDamage)
            return;

        if (useMinimumHitSpeed && currentSpeed < minimumHitSpeed)
            return;

        HealthDamageReceiver target = other.GetComponentInParent<HealthDamageReceiver>();

        if (target == null)
            return;

        if (target.isDead)
            return;

        if (ignoreOwner && IsSameOwner(target.ownerRoot))
            return;

        if (targetsInside.Contains(target))
            return;

        targetsInside.Add(target);

        target.TakeDamage(damage, gameObject);

        if (debugLogs)
            Debug.Log(gameObject.name + " hit " + target.gameObject.name + " for " + damage + " damage.");
    }

    private void OnTriggerExit(Collider other)
    {
        HealthDamageReceiver target = other.GetComponentInParent<HealthDamageReceiver>();

        if (target == null)
            return;

        if (targetsInside.Contains(target))
            targetsInside.Remove(target);
    }

    private bool IsSameOwner(Transform targetRoot)
    {
        if (ownerRoot == null || targetRoot == null)
            return false;

        if (ownerRoot == targetRoot)
            return true;

        if (ownerRoot.IsChildOf(targetRoot))
            return true;

        if (targetRoot.IsChildOf(ownerRoot))
            return true;

        return false;
    }

    private void OnDisable()
    {
        targetsInside.Clear();
    }

    private void OnValidate()
    {
        if (damage < 0f)
            damage = 0f;

        if (minimumHitSpeed < 0f)
            minimumHitSpeed = 0f;
    }
}