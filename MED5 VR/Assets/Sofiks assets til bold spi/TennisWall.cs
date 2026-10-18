using UnityEngine;

public class TennisWall : MonoBehaviour
{
    [Header("Spiller Reference")]
    [Tooltip("Træk dit Main Camera (under XR Origin) herind")]
    public Transform playerTransform;

    [Header("Feltet omkring spilleren (Donut-Zone)")]
    [Tooltip("Indre frizone: Bolden rammer ALDRIG tættere på dig end dette (undgår at ramme dig direkte i kroppen)")]
    [Range(0.2f, 1.0f)]
    public float innerSafeRadius = 0.45f;

    [Tooltip("Ydre grænse: Hvor langt ud til siderne bolden maks må lande (din rækkevidde)")]
    [Range(0.5f, 3.0f)]
    public float outerZoneRadius = 1.3f;

    [Tooltip("Hvor langt FORAN dig feltet ligger (så du rammer bolden foran kroppen eller efter ét hop i gulvet)")]
    [Range(0.0f, 3.0f)]
    public float forwardOffset = 0.8f;

    [Tooltip("Højden over gulvet som bolden sigter efter (fx 0.9 = hoftehøjde, 0.1 = hop på gulvet foran dig)")]
    [Range(0.1f, 1.8f)]
    public float targetHeight = 0.9f;

    [Header("Tempo på returslaget")]
    [Tooltip("Hvor mange sekunder bolden er om at flyve fra væggen og tilbage til dit felt (Højere tal = blødere og højere bue)")]
    [Range(0.6f, 2.0f)]
    public float returnFlightTime = 1.15f;

    [Tooltip("Lidt tilfældig variation i tiden, så ikke alle bolde har præcis samme fart")]
    [Range(0.0f, 0.3f)]
    public float timeVariation = 0.15f;

    void Start()
    {
        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        Rigidbody ballRb = collision.rigidbody;
        if (ballRb == null || playerTransform == null) return;

        // 1. Find det punkt i "Donut-feltet" omkring spilleren, hvor bolden skal sendes hen
        Vector3 targetPoint = GetRandomPointInPlayerZone();

        // 2. Vælg flyvetiden (med en lille smule variation så det føles levende)
        float flightTime = returnFlightTime + Random.Range(-timeVariation, timeVariation);
        flightTime = Mathf.Max(0.4f, flightTime);

        // 3. Beregn den præcise fart og vinkel (inkl. tyngdekraft), så bolden rammer præcis i feltet
        Vector3 returnVelocity = CalculateBallisticVelocity(collision.transform.position, targetPoint, flightTime);

        // 4. Send bolden afsted mod feltet
        ballRb.linearVelocity = returnVelocity;
    }

    private Vector3 GetRandomPointInPlayerZone()
    {
        // Find spillerens retning mod væggen (kun vandret langs gulvet)
        Vector3 toWall = (transform.position - playerTransform.position);
        toWall.y = 0;
        Vector3 forwardDir = toWall.normalized;
        Vector3 rightDir = Vector3.Cross(Vector3.up, forwardDir).normalized;

        // Find centrum for slag-feltet (lidt foran spilleren)
        // Vi bruger y = 0 som gulvhøjde + targetHeight
        Vector3 zoneCenter = new Vector3(playerTransform.position.x, targetHeight, playerTransform.position.z) 
                             + (forwardDir * forwardOffset);

        // Vælg en tilfældig vinkel hele vejen rundt i feltet (eller mest ud til højre/venstre)
        float randomAngle = Random.Range(0f, Mathf.PI * 2f);
        
        // Vælg en afstand mellem innerSafeRadius (ikke direkte på spilleren) og outerZoneRadius (inden for rækkevidde)
        float randomDistance = Random.Range(innerSafeRadius, outerZoneRadius);

        // Udregn det endelige punkt i feltet
        Vector3 offset = (rightDir * Mathf.Cos(randomAngle) + forwardDir * Mathf.Sin(randomAngle)) * randomDistance;
        
        return zoneCenter + offset;
    }

    // Matematisk formel der regner den præcise kastebue ud, så tyngdekraften trækker bolden lige ned i målet
    private Vector3 CalculateBallisticVelocity(Vector3 startPoint, Vector3 endPoint, float time)
    {
        Vector3 distance = endPoint - startPoint;
        Vector3 distanceXZ = new Vector3(distance.x, 0f, distance.z);

        // Vandret fart
        Vector3 velocityXZ = distanceXZ / time;

        // Lodret fart (kompenserer præcist for Unitys tyngdekraft over 'time' sekunder)
        float gravity = Mathf.Abs(Physics.gravity.y);
        float velocityY = (distance.y / time) + (0.5f * gravity * time);

        return velocityXZ + (Vector3.up * velocityY);
    }

    // Tegner feltet i Scene-view, så du kan se og justere det visuelt!
    private void OnDrawGizmos()
    {
        if (playerTransform == null) return;

        Vector3 toWall = (transform.position - playerTransform.position);
        toWall.y = 0;
        Vector3 forwardDir = toWall.normalized;

        Vector3 zoneCenter = new Vector3(playerTransform.position.x, targetHeight, playerTransform.position.z) 
                             + (forwardDir * forwardOffset);

        // Rød kugle i midten = "Safe Zone" (her rammer bolden IKKE, så du undgår den lige i hovedet)
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(zoneCenter, innerSafeRadius);

        // Grøn kugle udenom = Selve feltet hvor bolden altid lander
        Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(zoneCenter, outerZoneRadius);
    }
}
