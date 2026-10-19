using System.Collections;
using UnityEngine;

public class TennisBotAI : MonoBehaviour
{
    public enum BotDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
        Crazy = 3
    }

    [Header("Sværhedsgrad (Preset)")]
    public BotDifficulty difficulty = BotDifficulty.Hard;
    public bool usePresetValues = true;

    [Header("Udseende pr. Sværhedsgrad (3D Materials)")]
    [Tooltip("Valgfrit: Træk bottens MeshRenderer herind (finder den selv hvis tom)")]
    public Renderer botRenderer;
    public Material easyMaterial;
    public Material mediumMaterial;
    public Material hardMaterial;
    public Material crazyMaterial;

    [Header("Udseende pr. Sværhedsgrad (2D Sprites - Valgfrit)")]
    [Tooltip("Valgfrit: Hvis din bot har en SpriteRenderer (fx et ansigt eller 2D-figur)")]
    public SpriteRenderer botSpriteRenderer;
    public Sprite easySprite;
    public Sprite mediumSprite;
    public Sprite hardSprite;
    public Sprite crazySprite;

    [Header("Lyd når botten rammer bolden")]
    [Tooltip("Træk din lydfil (fx tennis-plop) herind")]
    public AudioClip botHitSound;
    [Range(0.1f, 1.0f)]
    public float hitSoundVolume = 0.85f;
    private AudioSource audioSource;

    [Header("Referencer")]
    public Transform playerTransform;

    [Header("Bottens Fysik & Intelligens (Styres af Preset)")]
    [Range(1.5f, 18.0f)]
    public float botMoveSpeed = 10.5f;

    [Range(1.0f, 12.0f)]
    public float recoverySpeed = 6.5f;

    [Range(1.0f, 8.0f)]
    public float maxCourtWidth = 4.0f;

    [Range(0.5f, 3.0f)]
    public float hitReach = 1.75f;

    [Range(0.0f, 1.0f)]
    public float predictionAccuracy = 0.9f;

    [Range(0.0f, 1.0f)]
    public float cornerShotChance = 0.75f;

    [Header("Feltet omkring spilleren (Donut-Zone)")]
    [Range(0.2f, 1.0f)]
    public float innerSafeRadius = 0.45f;

    [Range(0.5f, 3.0f)]
    public float outerZoneRadius = 1.35f;

    [Range(0.0f, 3.0f)]
    public float forwardOffset = 0.8f;

    [Range(0.1f, 1.8f)]
    public float targetHeight = 0.9f;

    [Header("Tempo på bottens returslag")]
    [Range(0.5f, 2.0f)]
    public float returnFlightTime = 0.85f;

    [Range(0.0f, 0.3f)]
    public float timeVariation = 0.1f;

    private Vector3 baselineCenter;
    private Vector3 courtRightDir = Vector3.right;
    private Vector3 dirFromPlayerToBot = Vector3.forward;
    private float lastHitTime;
    private float hitCooldown = 0.35f;
    private Vector3 originalScale;

    private Rigidbody trackedBall;
    private float nextSearchTime;
    private int nextCornerSide = 1;
    private BotDifficulty lastAppliedDifficulty;

    void Awake()
    {
        // Find Renderer og SpriteRenderer automatisk, hvis de ikke er trukket ind
        if (botRenderer == null) botRenderer = GetComponentInChildren<Renderer>();
        if (botSpriteRenderer == null) botSpriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Opret eller find 3D AudioSource på botten
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1.0f; // 1.0 = Ægte 3D-lyd i VR (kommer nede fra bottens ende af banen)
    }

    void Start()
    {
        baselineCenter = transform.position;
        originalScale = transform.localScale;

        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        if (usePresetValues)
        {
            ApplyDifficultyPreset(difficulty);
        }
    }

    public void ApplyDifficultyPreset(BotDifficulty newDifficulty)
    {
        difficulty = newDifficulty;
        lastAppliedDifficulty = newDifficulty;

        switch (difficulty)
        {
            case BotDifficulty.Easy:
                botMoveSpeed = 4.2f;
                recoverySpeed = 2.5f;
                hitReach = 1.2f;
                returnFlightTime = 1.35f;
                predictionAccuracy = 0.15f;
                cornerShotChance = 0.0f;
                ApplyBotVisuals(easyMaterial, easySprite, new Color(0.2f, 0.8f, 0.3f));
                break;

            case BotDifficulty.Medium:
                botMoveSpeed = 7.0f;
                recoverySpeed = 4.5f;
                hitReach = 1.45f;
                returnFlightTime = 1.05f;
                predictionAccuracy = 0.55f;
                cornerShotChance = 0.35f;
                ApplyBotVisuals(mediumMaterial, mediumSprite, new Color(0.95f, 0.75f, 0.1f));
                break;

            case BotDifficulty.Hard:
                botMoveSpeed = 10.8f;
                recoverySpeed = 7.0f;
                hitReach = 1.75f;
                returnFlightTime = 0.85f;
                predictionAccuracy = 0.90f;
                cornerShotChance = 0.75f;
                ApplyBotVisuals(hardMaterial, hardSprite, new Color(0.95f, 0.35f, 0.1f));
                break;

            case BotDifficulty.Crazy:
                botMoveSpeed = 16.0f;
                recoverySpeed = 10.5f;
                hitReach = 2.15f;
                returnFlightTime = 0.68f;
                predictionAccuracy = 1.0f;
                cornerShotChance = 1.0f;
                ApplyBotVisuals(crazyMaterial, crazySprite, new Color(0.85f, 0.1f, 0.35f));
                break;
        }
    }

    private void ApplyBotVisuals(Material targetMat, Sprite targetSprite, Color fallbackColor)
    {
        // 1. Opdatér 3D Material (eller skift farve hvis intet Material er sat endnu)
        if (botRenderer != null && !(botRenderer is SpriteRenderer))
        {
            if (targetMat != null)
            {
                botRenderer.material = targetMat;
            }
            else
            {
                botRenderer.material.color = fallbackColor;
            }
        }

        // 2. Opdatér 2D Sprite (hvis botten bruger en SpriteRenderer)
        if (botSpriteRenderer != null && targetSprite != null)
        {
            botSpriteRenderer.sprite = targetSprite;
        }
    }

    void Update()
    {
        if (usePresetValues && difficulty != lastAppliedDifficulty)
        {
            ApplyDifficultyPreset(difficulty);
        }

        if (playerTransform == null)
        {
            if (Camera.main != null) playerTransform = Camera.main.transform;
            return;
        }

        UpdateCourtDirections();

        if (Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + 0.08f;
            trackedBall = FindIncomingBall();
        }

        if (trackedBall != null && trackedBall.gameObject.activeInHierarchy)
        {
            Vector3 targetBallPos = GetPredictedBallPosition(trackedBall);

            Vector3 offsetFromCenter = targetBallPos - baselineCenter;
            float lateralOffset = Vector3.Dot(offsetFromCenter, courtRightDir);
            lateralOffset = Mathf.Clamp(lateralOffset, -maxCourtWidth, maxCourtWidth);

            float targetY = Mathf.Clamp(trackedBall.transform.position.y, baselineCenter.y - 0.3f, baselineCenter.y + 1.0f);

            Vector3 targetBotPos = baselineCenter + (courtRightDir * lateralOffset);
            targetBotPos.y = targetY;

            transform.position = Vector3.MoveTowards(transform.position, targetBotPos, botMoveSpeed * Time.deltaTime);

            Vector2 botXZ = new Vector2(transform.position.x, transform.position.z);
            Vector2 ballXZ = new Vector2(trackedBall.transform.position.x, trackedBall.transform.position.z);
            float horizontalDist = Vector2.Distance(botXZ, ballXZ);
            float verticalDist = Mathf.Abs(transform.position.y - trackedBall.transform.position.y);

            if (horizontalDist <= hitReach && verticalDist <= (hitReach * 1.4f) && Time.time - lastHitTime > hitCooldown)
            {
                HitBallBack(trackedBall);
                trackedBall = null;
            }
        }
        else
        {
            transform.position = Vector3.MoveTowards(transform.position, baselineCenter, recoverySpeed * Time.deltaTime);
        }
    }

    private Vector3 GetPredictedBallPosition(Rigidbody ballRb)
    {
        float speedTowardsBot = Vector3.Dot(ballRb.linearVelocity, dirFromPlayerToBot);
        if (speedTowardsBot <= 0.5f) return ballRb.transform.position;

        float distToBaseline = Vector3.Dot(baselineCenter - ballRb.transform.position, dirFromPlayerToBot);
        float timeToBaseline = Mathf.Clamp(distToBaseline / speedTowardsBot, 0f, 2.0f);

        Vector3 predictedIntersection = ballRb.transform.position + (ballRb.linearVelocity * timeToBaseline);
        return Vector3.Lerp(ballRb.transform.position, predictedIntersection, predictionAccuracy);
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

        // Afspil lyd når botten slår til bolden (med lidt tone-variation så det lyder ægte)
        if (botHitSound != null && audioSource != null)
        {
            audioSource.pitch = Random.Range(0.92f, 1.08f);
            audioSource.PlayOneShot(botHitSound, hitSoundVolume);
        }

        Vector3 targetPoint = GetSmartPointInPlayerZone();
        float flightTime = Mathf.Max(0.45f, returnFlightTime + Random.Range(-timeVariation, timeVariation));
        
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

    private Vector3 GetSmartPointInPlayerZone()
    {
        Vector3 zoneCenter = new Vector3(playerTransform.position.x, targetHeight, playerTransform.position.z) 
                             + (dirFromPlayerToBot * forwardOffset);

        if (Random.value < cornerShotChance)
        {
            nextCornerSide = -nextCornerSide;
            float edgeDistance = Mathf.Lerp(innerSafeRadius, outerZoneRadius, Random.Range(0.82f, 1.0f));
            float forwardJitter = Random.Range(-0.25f, 0.25f);

            Vector3 aggressiveOffset = (courtRightDir * (nextCornerSide * edgeDistance)) + (dirFromPlayerToBot * forwardJitter);
            return zoneCenter + aggressiveOffset;
        }
        else
        {
            float randomAngle = Random.Range(0f, Mathf.PI * 2f);
            float randomDistance = Random.Range(innerSafeRadius, outerZoneRadius);

            Vector3 offset = (courtRightDir * Mathf.Cos(randomAngle) + dirFromPlayerToBot * Mathf.Sin(randomAngle)) * randomDistance;
            return zoneCenter + offset;
        }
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