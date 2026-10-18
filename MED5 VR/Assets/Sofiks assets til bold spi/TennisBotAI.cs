using System.Collections;
using UnityEngine;

public class TennisBotAI : MonoBehaviour
{
    [Header("Referencer")]
    [Tooltip("Træk dit Main Camera (under XR Origin) herind")]
    public Transform playerTransform;

    [Header("Bottens Bevægelse & Sværhedsgrad")]
    [Range(1.5f, 12.0f)]
    public float botMoveSpeed = 5.0f;

    [Range(1.0f, 8.0f)]
    public float recoverySpeed = 3.0f;

    [Range(1.0f, 8.0f)]
    public float maxCourtWidth = 3.5f;

    [Range(0.5f, 2.5f)]
    public float hitReach = 1.25f;

    [Header("Feltet omkring spilleren (Donut-Zone)")]
    [Range(0.2f, 1.0f)]
    public float innerSafeRadius = 0.45f;

    [Range(0.5f, 3.0f)]
    public float outerZoneRadius = 1.3f;

    [Range(0.0f, 3.0f)]
    public float forwardOffset = 0.8f;

    [Range(0.1f, 1.8f)]
    public float targetHeight = 0.9f;

    [Header("Tempo på bottens returslag")]
    [Range(0.6f, 2.0f)]
    public float returnFlightTime = 1.15f;

    [Range(0.0f, 0.3f)]
    public float timeVariation = 0.15f;

    private Vector3 baselineCenter;
    private Vector3 courtRightDir = Vector3.right;
    private Vector3 dirFromPlayerToBot = Vector3.forward;
    private float lastHitTime;
    private float hitCooldown = 0.4f;
    private Vector3 originalScale;

    // Quest-optimering: Vi gemmer den aktuelle bold og søger kun 10 gange i sekundet i stedet for hvert frame
    private Rigidbody trackedBall;
    private float nextSearchTime;

    void Start()
    {
        baselineCenter = transform.position;
        originalScale = transform.localScale;

        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }
    }

    void Update()
    {
        // Sikkerhedstjek så scriptet ALDRIG kan crashe på Quest under opstart
        if (playerTransform == null)
        {
            if (Camera.main != null) playerTransform = Camera.main.transform;
            return;
        }

        UpdateCourtDirections();

        // Søg kun efter nye bolde hvert 0.1 sekund (sparer 90% CPU på Quest 2)
        if (Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + 0.1f;
            trackedBall = FindIncomingBall();
        }

        if (trackedBall != null && trackedBall.gameObject.activeInHierarchy)
        {
            Vector3 offsetFromCenter = trackedBall.transform.position - baselineCenter;
            float lateralOffset = Vector3.Dot(offsetFromCenter, courtRightDir);
            lateralOffset = Mathf.Clamp(lateralOffset, -maxCourtWidth, maxCourtWidth);

            float targetY = Mathf.Clamp(trackedBall.transform.position.y, baselineCenter.y - 0.3f, baselineCenter.y + 0.8f);

            Vector3 targetBotPos = baselineCenter + (courtRightDir * lateralOffset);
            targetBotPos.y = targetY;

            transform.position = Vector3.MoveTowards(transform.position, targetBotPos, botMoveSpeed * Time.deltaTime);

            float distanceToBall = Vector3.Distance(transform.position, trackedBall.transform.position);
            if (distanceToBall <= hitReach && Time.time - lastHitTime > hitCooldown)
            {
                HitBallBack(trackedBall);
                trackedBall = null;
            }
        }
        else
        {
            // Løb tilbage mod midten
            transform.position = Vector3.MoveTowards(transform.position, baselineCenter, recoverySpeed * Time.deltaTime);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastHitTime <= hitCooldown) return;
        if (collision.rigidbody != null && collision.rigidbody.GetComponent<ArcadeRacket>() == null)
        {
            HitBallBack(collision.rigidbody);
        }
    }

    private void UpdateCourtDirections()
    {
        if (playerTransform == null) return;

        Vector3 toBot = baselineCenter - playerTransform.position;
        toBot.y = 0;

        if (toBot.sqrMagnitude > 0.01f)
        {
            dirFromPlayerToBot = toBot.normalized;
            courtRightDir = Vector3.Cross(Vector3.up, dirFromPlayerToBot).normalized;
        }
    }

    private Rigidbody FindIncomingBall()
    {
        Rigidbody[] allBodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        Rigidbody closestBall = null;
        float closestDist = Mathf.Infinity;

        foreach (Rigidbody rb in allBodies)
        {
            if (rb == null || !rb.gameObject.activeInHierarchy) continue;
            if (rb.GetComponent<ArcadeRacket>() != null) continue;

            float speedTowardsBot = Vector3.Dot(rb.linearVelocity, dirFromPlayerToBot);
            if (speedTowardsBot > 1.0f)
            {
                Vector3 toBall = rb.transform.position - baselineCenter;
                if (Vector3.Dot(toBall, dirFromPlayerToBot) < 1.5f)
                {
                    float dist = Vector3.Distance(transform.position, rb.transform.position);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        closestBall = rb;
                    }
                }
            }
        }

        return closestBall;
    }

    public void HitBallBack(Rigidbody ballRb)
    {
        if (playerTransform == null || ballRb == null) return;

        lastHitTime = Time.time;

        Vector3 targetPoint = GetRandomPointInPlayerZone();
        float flightTime = Mathf.Max(0.4f, returnFlightTime + Random.Range(-timeVariation, timeVariation));
        
        ballRb.linearVelocity = CalculateBallisticVelocity(ballRb.transform.position, targetPoint, flightTime);

        StopAllCoroutines();
        StartCoroutine(BotSwingFeedback());
    }

    private IEnumerator BotSwingFeedback()
    {
        transform.localScale = originalScale * 1.25f;
        yield return new WaitForSeconds(0.12f);
        transform.localScale = originalScale;
    }

    private Vector3 GetRandomPointInPlayerZone()
    {
        Vector3 zoneCenter = new Vector3(playerTransform.position.x, targetHeight, playerTransform.position.z) 
                             + (dirFromPlayerToBot * forwardOffset);

        float randomAngle = Random.Range(0f, Mathf.PI * 2f);
        float randomDistance = Random.Range(innerSafeRadius, outerZoneRadius);

        Vector3 offset = (courtRightDir * Mathf.Cos(randomAngle) + dirFromPlayerToBot * Mathf.Sin(randomAngle)) * randomDistance;
        return zoneCenter + offset;
    }

    private Vector3 CalculateBallisticVelocity(Vector3 startPoint, Vector3 endPoint, float time)
    {
        Vector3 distance = endPoint - startPoint;
        Vector3 distanceXZ = new Vector3(distance.x, 0f, distance.z);

        Vector3 velocityXZ = distanceXZ / time;
        float gravity = Mathf.Abs(Physics.gravity.y);
        float velocityY = (distance.y / time) + (0.5f * gravity * time);

        return velocityXZ + (Vector3.up * velocityY);
    }
}