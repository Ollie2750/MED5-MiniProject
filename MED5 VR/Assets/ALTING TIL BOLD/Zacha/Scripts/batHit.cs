
using UnityEngine;

public class BaseballBatHit : MonoBehaviour
{
    [Header("Swing Damage")]
    [SerializeField] private float minimumHitSpeed = 1.5f;
    [SerializeField] private float speedForMaxDamage = 8f;
    [SerializeField] private float minimumDamage = 2f;
    [SerializeField] private float maximumDamage = 30f;

    [Header("Hit Cooldown")]
    [SerializeField] private float hitCooldown = 0.25f;

    private Vector3 previousPosition;
    private Vector3 batVelocity;
    private float nextHitTime;

    private void Start()
    {
        previousPosition = transform.position;
    }

    private void FixedUpdate()
    {
        // Calculate bat velocity from its movement.
        batVelocity =
            (transform.position - previousPosition)
            / Time.fixedDeltaTime;

        previousPosition = transform.position;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Prevent hits from registering too frequently.
        if (Time.time < nextHitTime)
            return;

        // Find the damageable sphere.
        DamageableSphere target =
            collision.collider.GetComponentInParent<DamageableSphere>();

        if (target == null)
            return;

        // Calculate swing speed.
        float swingSpeed = batVelocity.magnitude;

        // Ignore slow contacts.
        if (swingSpeed < minimumHitSpeed)
            return;

        // Convert swing speed into damage.
        float speedRatio = Mathf.InverseLerp(
            minimumHitSpeed,
            speedForMaxDamage,
            swingSpeed
        );

        float damage = Mathf.Lerp(
            minimumDamage,
            maximumDamage,
            speedRatio
        );

        // Get the collision point.
        ContactPoint contact = collision.GetContact(0);

        // Use the bat's swing direction.
        Vector3 hitDirection = batVelocity.normalized;

        // Start the cooldown.
        nextHitTime = Time.time + hitCooldown;

        // Apply damage and knockback.
        target.TakeHit(
            contact.point,
            hitDirection,
            damage
        );

        Debug.Log(
            $"Swing speed: {swingSpeed:F1} m/s | " +
            $"Damage dealt: {damage:F1}"
        );
    }
}
