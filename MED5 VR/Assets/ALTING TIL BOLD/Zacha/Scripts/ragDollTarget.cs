
using UnityEngine;
using System.Collections;
using TMPro;

public class ragDollTarget : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("Damage")]
    //[SerializeField] private float damagePerHit = 10f;
    [SerializeField] private float damageForMaxKnockback = 100f;
    [SerializeField] private float baseKnockback = 4f;
    [SerializeField] private float maxKnockback = 15f;
    [SerializeField] private float upwardForce = 2f;

    [Header("Recovery")]
    [SerializeField] private float recoveryDelay = 1.5f;

    private Rigidbody[] ragdollBodies;
    private CharacterJoint[] ragdollJoints;

    private Vector3 startPosition;
    private Quaternion startRotation;

    private float totalDamage;
    private bool isRagdolled;
    private Coroutine recoveryCoroutine;
    [SerializeField] private TextMeshPro dmgText;

    public float TotalDamage => totalDamage;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        ragdollJoints = GetComponentsInChildren<CharacterJoint>();

        ragdollBodies = GetComponentsInChildren<Rigidbody>();

        startPosition = transform.position;
        startRotation = transform.rotation;

        dmgText.text = totalDamage.ToString();

        SetRagdoll(false);

        foreach (Rigidbody bodies in ragdollBodies)
        {
            bodies.solverIterations = 30;
            bodies.solverVelocityIterations = 30;
        }

        Debug.Log("All Bodies Adjusted");

        //foreach (CharacterJoint joint in ragdollJoints)
        //{
        //    joint.twistLimitSpring.damper
        //}
    }

    // Call this when the baseball bat hits the character.
    public void TakeHit(Vector3 hitPoint, Vector3 hitDirection, float damagePerHit)
    {
        Debug.Log("DMG added");
        totalDamage += damagePerHit;

        // Increase knockback with accumulated damage.
        float damageRatio = Mathf.Clamp01(
            totalDamage / damageForMaxKnockback
        );

        float knockback = Mathf.Lerp(
            baseKnockback,
            maxKnockback,
            damageRatio
        );

        // Enable ragdoll physics.
        if (!isRagdolled)
            SetRagdoll(true);

        // Find the ragdoll body part nearest to the hit.
        Rigidbody hitBody = GetNearestBody(hitPoint);

        dmgText.text = totalDamage.ToString();


        if (hitBody != null)
        {

            
            Vector3 force = hitDirection.normalized * knockback
                            + Vector3.up * upwardForce;

            foreach (Rigidbody bodies in ragdollBodies)
            {
                bodies.linearVelocity = force;
            }

            //hitBody.linearVelocity = force;

            //hitBody.AddForceAtPosition(
            //    force,
            //    hitPoint,
            //    ForceMode.Impulse
            //);
        }

        // Restart the recovery timer after every hit.
        if (recoveryCoroutine != null)
            StopCoroutine(recoveryCoroutine);

        recoveryCoroutine = StartCoroutine(RecoverAfterDelay());
    }

    private void SetRagdoll(bool active)
    {
        Debug.Log("SetRagdoll called");
        isRagdolled = active;

        if (animator != null)
            animator.enabled = !active;

        foreach (Rigidbody body in ragdollBodies)
        {
            body.isKinematic = !active;
            body.detectCollisions = active;

            if (!active)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
    }

    private Rigidbody GetNearestBody(Vector3 point)
    {
        Rigidbody nearest = null;
        float closestDistance = float.MaxValue;

        foreach (Rigidbody body in ragdollBodies)
        {
            float distance = (body.worldCenterOfMass - point).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearest = body;
            }
        }

        return nearest;
    }

    private IEnumerator RecoverAfterDelay()
    {
        yield return new WaitForSeconds(recoveryDelay);

        // Stop physics before restoring animation.
        SetRagdoll(false);

        // Restore the character's original root position.
        transform.SetPositionAndRotation(
            startPosition,
            startRotation
        );

        // Reset the animator to its default state.
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        recoveryCoroutine = null;
    }
}
