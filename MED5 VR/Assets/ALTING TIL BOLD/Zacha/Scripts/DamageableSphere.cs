
using TMPro;
using UnityEngine;

public class DamageableSphere : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private float totalDamage = 0f;
    [SerializeField] private float damageForMaxKnockback = 100f;

    [Header("Knockback")]
    [SerializeField] private float baseKnockback = 4f;
    [SerializeField] private float maxKnockback = 15f;
    [SerializeField] private float upwardForce = 2f;

    private Rigidbody rb;
    [SerializeField] private TextMeshPro dmgText;

    public float TotalDamage => totalDamage;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError(
                "DamageableSphere requires a Rigidbody!",
                this
            );
        }
        dmgText.text = Mathf.CeilToInt(totalDamage).ToString()+"%";
    }

    public void TakeHit(
        Vector3 hitPoint,
        Vector3 hitDirection,
        float damage
    )
    {
        if (rb == null)
            return;

        // Accumulate damage from each hit.
        totalDamage += damage;

        // Calculate knockback based on accumulated damage.
        float damageRatio = Mathf.Clamp01(
            totalDamage / damageForMaxKnockback
        );

        float knockback = Mathf.Lerp(
            baseKnockback,
            maxKnockback,
            damageRatio
        );

        // Apply an impulse at the impact point.
        Vector3 force =
            hitDirection.normalized * knockback
            + Vector3.up * upwardForce;

        rb.AddForceAtPosition(
            force,
            hitPoint,
            ForceMode.Impulse
        );

        Debug.Log($"Damage: {totalDamage:F1} | Knockback: {knockback:F1}");
        dmgText.text = Mathf.CeilToInt(totalDamage).ToString() + "%";
    }
}
