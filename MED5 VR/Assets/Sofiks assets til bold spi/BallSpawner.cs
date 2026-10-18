using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallSpawner : MonoBehaviour
{
    [Header("Referencer")]
    public GameObject ballPrefab;
    public Transform spawnPoint;
    public Transform playerTransform;

    [Header("Placering over kassen")]
    [Range(0.1f, 2.0f)]
    public float spawnHeightOffset = 0.6f;

    [Header("Indstillinger for Pool & Afstand")]
    public int maxBalls = 10;

    [Range(5f, 500f)]
    public float maxDistanceFromPlayer = 100f;

    [Header("Kasse-logik")]
    public float takeThreshold = 0.15f;
    public float spawnDelay = 0.5f;

    private Queue<GameObject> availableBalls = new Queue<GameObject>();
    private List<GameObject> activeBalls = new List<GameObject>();
    
    private GameObject currentBallInBox;
    private bool isWaitingToSpawn = false;

    private Vector3 GetSpawnPosition()
    {
        Vector3 basePos = (spawnPoint != null) ? spawnPoint.position : transform.position;
        return basePos + Vector3.up * spawnHeightOffset;
    }

    void Start()
    {
        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        for (int i = 0; i < maxBalls; i++)
        {
            GameObject ball = Instantiate(ballPrefab, GetSpawnPosition(), Quaternion.identity);
            ball.SetActive(false);
            availableBalls.Enqueue(ball);
        }

        SpawnBallInBox();
    }

    void Update()
    {
        Vector3 targetSpawnPos = GetSpawnPosition();

        if (currentBallInBox != null && !isWaitingToSpawn)
        {
            float distanceFromSpawn = Vector3.Distance(currentBallInBox.transform.position, targetSpawnPos);
            
            if (distanceFromSpawn > takeThreshold)
            {
                if (currentBallInBox.TryGetComponent<Rigidbody>(out Rigidbody rb))
                {
                    rb.useGravity = true;
                }

                activeBalls.Add(currentBallInBox);
                currentBallInBox = null;
                StartCoroutine(SpawnNextBallAfterDelay());
            }
        }

        for (int i = activeBalls.Count - 1; i >= 0; i--)
        {
            GameObject ball = activeBalls[i];

            if (ball.TryGetComponent<Rigidbody>(out Rigidbody rb) && !rb.useGravity)
            {
                rb.useGravity = true;
            }

            if (playerTransform != null)
            {
                float distanceToPlayer = Vector3.Distance(ball.transform.position, playerTransform.position);
                if (distanceToPlayer > maxDistanceFromPlayer)
                {
                    RecycleBall(ball);
                }
            }
        }
    }

    private IEnumerator SpawnNextBallAfterDelay()
    {
        isWaitingToSpawn = true;
        yield return new WaitForSeconds(spawnDelay);
        SpawnBallInBox();
        isWaitingToSpawn = false;
    }

    private void SpawnBallInBox()
    {
        if (availableBalls.Count == 0 && activeBalls.Count > 0)
        {
            RecycleBall(activeBalls[0]);
        }

        if (availableBalls.Count > 0)
        {
            GameObject nextBall = availableBalls.Dequeue();
            ResetBallPhysics(nextBall);
            
            nextBall.transform.position = GetSpawnPosition();
            nextBall.transform.rotation = Quaternion.identity;
            
            if (nextBall.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                rb.useGravity = false;
            }

            nextBall.SetActive(true);
            currentBallInBox = nextBall;
        }
    }

    // NYT: Kaldes af ScoreManager når bolden skal forsvinde ved point eller fejlserv
    public void RecycleBall(GameObject ball)
    {
        if (ball == null) return;

        // Hvis nogen fjerner den bold der ligger over kassen, gør vi plads til en ny
        if (ball == currentBallInBox)
        {
            currentBallInBox = null;
            if (!isWaitingToSpawn) StartCoroutine(SpawnNextBallAfterDelay());
        }

        activeBalls.Remove(ball);
        ResetBallPhysics(ball);
        ball.SetActive(false);

        if (!availableBalls.Contains(ball))
        {
            availableBalls.Enqueue(ball);
        }
    }

    // NYT: Bruges når botten skal serve en bold til spilleren efter 3 fejlforsøg
    public Rigidbody SpawnBallForBotServe(Vector3 botServePosition)
    {
        if (availableBalls.Count == 0 && activeBalls.Count > 0)
        {
            RecycleBall(activeBalls[0]);
        }

        if (availableBalls.Count > 0)
        {
            GameObject botBall = availableBalls.Dequeue();
            ResetBallPhysics(botBall);

            botBall.transform.position = botServePosition;
            botBall.transform.rotation = Quaternion.identity;
            botBall.SetActive(true);

            if (botBall.TryGetComponent<Rigidbody>(out Rigidbody rb))
            {
                rb.useGravity = true;
                activeBalls.Add(botBall);
                return rb;
            }
        }
        return null;
    }

    private void ResetBallPhysics(GameObject ball)
    {
        if (ball.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(GetSpawnPosition(), 0.1f);
    }
}