using System.Collections;
using UnityEngine;

public class ArcadeRacket : MonoBehaviour
{
    [Header("Mål (Væggen eller Botten)")]
    [Tooltip("Træk din væg eller bot herind (GameModeSwitcher sætter den automatisk)")]
    public Transform targetWall;

    [Header("Hvor nemt skal den ryge over nettet?")]
    [Tooltip("Jo KORTERE tid (fx 0.9 sek), jo hårdere og fladere flyver bolden. Jo LÆNGERE tid (fx 1.3 sek), jo højere en bue laver den over nettet!")]
    [Range(0.6f, 1.8f)]
    public float baseFlightTimeToTarget = 1.15f;

    [Tooltip("Hvor meget et hårdt sving gør skuddet hurtigere (fladere smash)")]
    [Range(0.0f, 0.5f)]
    public float swingSpeedBonus = 0.3f;

    [Tooltip("Hvilken højde bolden sigter efter henne ved botten/væggen (1.2 = lige over net-højde)")]
    [Range(0.3f, 2.5f)]
    public float targetHeightAtDestination = 1.2f;

    [Header("Retnings-Hjælp (Sigt mod banen)")]
    [Tooltip("Hvor meget ketcheren hjælper med at sigte mod midten af banen")]
    [Range(0.2f, 1.0f)]
    public float wallAimAssist = 0.55f;

    [Tooltip("Maks vinkel i grader bolden må afvige til højre/venstre (så den aldrig ryger ud af banen)")]
    [Range(5f, 40f)]
    public float maxSideAngle = 22f;

    private Vector3 lastPosition;
    private Vector3 calculatedVelocity;
    private Collider racketCollider;
    private float lastHitTime;
    private float hitCooldown = 0.25f;

    void Start()
    {
        lastPosition = transform.position;
        racketCollider = GetComponent<Collider>();

        if (targetWall == null)
        {
            TennisBotAI bot = FindFirstObjectByType<TennisBotAI>();
            if (bot != null && bot.gameObject.activeInHierarchy)
            {
                targetWall = bot.transform;
            }
            else
            {
                TennisWall wall = FindFirstObjectByType<TennisWall>();
                if (wall != null) targetWall = wall.transform;
            }
        }
    }

    void FixedUpdate()
    {
        calculatedVelocity = (transform.position - lastPosition) / Time.fixedDeltaTime;
        lastPosition = transform.position;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastHitTime < hitCooldown) return;

        Rigidbody ballRb = collision.rigidbody;
        if (ballRb == null) return;

        lastHitTime = Time.time;
        ballRb.useGravity = true;

        if (racketCollider != null && collision.collider != null)
        {
            StartCoroutine(TemporarilyIgnoreCollision(collision.collider, hitCooldown));
        }

        // 1. Find afstanden og retningen hele vejen ned til botten/væggen
        Vector3 forwardToTarget;
        float distanceToTarget = 10f;

        if (targetWall != null)
        {
            Vector3 toTarget = targetWall.position - collision.transform.position;
            toTarget.y = 0;
            distanceToTarget = Mathf.Max(3f, toTarget.magnitude);
            forwardToTarget = toTarget.normalized;
        }
        else
        {
            forwardToTarget = Camera.main != null ? Camera.main.transform.forward : Vector3.forward;
            forwardToTarget.y = 0;
            forwardToTarget.Normalize();
        }

        // 2. Find spillerens vandrette sving-retning (højre/venstre placering)
        Vector3 swingXZ = new Vector3(calculatedVelocity.x, 0f, calculatedVelocity.z);
        if (Vector3.Dot(swingXZ, forwardToTarget) < 0f)
        {
            swingXZ = Vector3.Reflect(swingXZ, forwardToTarget);
        }

        Vector3 desiredHorizontalDir = forwardToTarget;
        if (swingXZ.sqrMagnitude > 0.1f)
        {
            desiredHorizontalDir = Vector3.Lerp(swingXZ.normalized, forwardToTarget, wallAimAssist).normalized;
        }

        // Lås vinklen så skuddet altid bliver inde på banen
        float maxRadians = maxSideAngle * Mathf.Deg2Rad;
        Vector3 finalHorizontalDir = Vector3.RotateTowards(forwardToTarget, desiredHorizontalDir, maxRadians, 0f).normalized;

        // 3. Find det præcise mål-punkt nede hos botten/væggen
        Vector3 startPos = collision.transform.position;
        Vector3 endPos = startPos + (finalHorizontalDir * distanceToTarget);
        endPos.y = targetHeightAtDestination;

        // 4. Hvis man svinger hårdt, flyver bolden hurtigere (kortere flyvetid = hårdere skud)
        float swingPower01 = Mathf.Clamp01(calculatedVelocity.magnitude / 8f);
        float flightTime = baseFlightTimeToTarget - (swingPower01 * swingSpeedBonus);
        flightTime = Mathf.Max(0.55f, flightTime);

        // 5. Beregn den præcise kastebue (inkl. tyngdekraft), så bolden ALTID når hele vejen over nettet!
        Vector3 distance = endPos - startPos;
        Vector3 distanceXZ = new Vector3(distance.x, 0f, distance.z);

        Vector3 velocityXZ = distanceXZ / flightTime;
        float gravity = Mathf.Abs(Physics.gravity.y);
        float velocityY = (distance.y / flightTime) + (0.5f * gravity * flightTime);

        ballRb.linearVelocity = velocityXZ + (Vector3.up * velocityY);
    }

    private IEnumerator TemporarilyIgnoreCollision(Collider ballCollider, float duration)
    {
        Physics.IgnoreCollision(racketCollider, ballCollider, true);
        yield return new WaitForSeconds(duration);
        if (ballCollider != null && racketCollider != null)
        {
            Physics.IgnoreCollision(racketCollider, ballCollider, false);
        }
    }
}