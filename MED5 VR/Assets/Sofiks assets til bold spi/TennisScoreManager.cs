using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class TennisScoreManager : MonoBehaviour
{
    [Header("Referencer")]
    [Tooltip("Træk dit Main Camera (under XR Origin) herind")]
    public Transform playerTransform;

    [Tooltip("Træk din TennisBot herind")]
    public TennisBotAI tennisBot;

    [Tooltip("VIGTIGT: Træk din kasse (med BallSpawner) herind, så bolde kan forsvinde ved point")]
    public BallSpawner ballSpawner;

    [Tooltip("Valgfrit: Træk dit Tennisnet herind (ellers regner scriptet selv midten af banen ud)")]
    public Transform netTransform;

    [Tooltip("Valgfrit: Træk din Væg herind")]
    public TennisWall smartWall;

    [Tooltip("Træk dit 3D TextMeshPro objekt (Måltavlen) herind")]
    public TMP_Text scoreboardText;

    [Header("Kamp- & Serve-indstillinger")]
    public int pointsToWin = 7;

    [Tooltip("Antal forsøg spilleren har til at få bolden over nettet")]
    public int maxServeAttempts = 3;

    [Tooltip("Hvis du ikke har trukket et net ind, bestemmer denne hvor langt nettet er foran spilleren (i procent af banen, 0.5 = præcis midten)")]
    [Range(0.2f, 0.8f)]
    public float netPositionRatio = 0.5f;

    [Tooltip("Hvor langt bag botten bolden skal passere, før DU får point (i meter)")]
    [Range(0.5f, 4.0f)]
    public float botGoalLineOffset = 1.2f;

    [Tooltip("Hvor langt bag dig bolden skal passere, før BOTTEN får point (i meter)")]
    [Range(0.5f, 4.0f)]
    public float playerGoalLineOffset = 1.0f;

    private enum BallState
    {
        Idle,
        PlayerServeAttempt, // Bolden er slået af spilleren, men er IKKE kommet over nettet endnu
        OverTheNet,         // Bolden er kommet over nettet mod botten
        ReturnedByBot,      // Botten har slået eller servet bolden mod spilleren
        PointScored
    }

    private Dictionary<Rigidbody, BallState> ballStates = new Dictionary<Rigidbody, BallState>();
    private Dictionary<Rigidbody, float> serveStartTimes = new Dictionary<Rigidbody, float>();
    private Rigidbody[] cachedBalls = new Rigidbody[0];
    private float nextBallScanTime;

    private int playerScore = 0;
    private int botScore = 0;
    private int failedServes = 0;

    private int wallRallyCount = 0;
    private int wallBestRally = 0;
    private bool isResettingMatch = false;
    private bool isBotServing = false;

    private Vector3 botBaselinePos;

    void Start()
    {
        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        if (ballSpawner == null)
        {
            ballSpawner = FindFirstObjectByType<BallSpawner>();
        }

        if (tennisBot != null)
        {
            botBaselinePos = tennisBot.transform.position;
        }

        UpdateScoreboardUI("SERV FOR AT STARTE!");
    }

    void Update()
    {
        if (playerTransform == null)
        {
            if (Camera.main != null) playerTransform = Camera.main.transform;
            return;
        }

        if (Time.time >= nextBallScanTime)
        {
            nextBallScanTime = Time.time + 0.1f;
            cachedBalls = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        }

        bool isBotMode = (tennisBot != null && tennisBot.gameObject.activeInHierarchy);

        if (isBotMode)
        {
            TrackBotMatch();
        }
        else if (smartWall != null && smartWall.gameObject.activeInHierarchy)
        {
            TrackWallRally();
        }
    }

    private float GetNetDistanceFromPlayer(Vector3 forwardDir)
    {
        if (netTransform != null)
        {
            return Vector3.Dot(netTransform.position - playerTransform.position, forwardDir);
        }
        float totalCourtDist = Vector3.Dot(botBaselinePos - playerTransform.position, forwardDir);
        return totalCourtDist * netPositionRatio;
    }

    private void TrackBotMatch()
    {
        if (isResettingMatch || isBotServing) return;

        Vector3 toBot = botBaselinePos - playerTransform.position;
        toBot.y = 0;
        if (toBot.sqrMagnitude < 0.01f) return;
        Vector3 forwardDir = toBot.normalized;

        float netDist = GetNetDistanceFromPlayer(forwardDir);

        foreach (Rigidbody rb in cachedBalls)
        {
            if (rb == null || !rb.gameObject.activeInHierarchy) continue;
            if (rb.GetComponent<ArcadeRacket>() != null) continue;

            if (!ballStates.ContainsKey(rb))
            {
                ballStates[rb] = BallState.Idle;
            }

            // Hvis bolden stadig svæver over kassen, er den Idle
            if (!rb.useGravity)
            {
                ballStates[rb] = BallState.Idle;
                continue;
            }

            float speedTowardsBot = Vector3.Dot(rb.linearVelocity, forwardDir);
            float distFromPlayer = Vector3.Dot(rb.transform.position - playerTransform.position, forwardDir);
            float distPastBot = Vector3.Dot(rb.transform.position - botBaselinePos, forwardDir);

            BallState currentState = ballStates[rb];

            // 1. Spilleren slår til en ny bold (Starter et forsøg på at komme over nettet)
            if (currentState == BallState.Idle)
            {
                if (speedTowardsBot > 2.0f && distFromPlayer < netDist)
                {
                    ballStates[rb] = BallState.PlayerServeAttempt;
                    serveStartTimes[rb] = Time.time;
                }
            }
            // 2. Bolden er på vej mod nettet -> Tjek om den kommer OVER nettet eller FEJLER!
            else if (currentState == BallState.PlayerServeAttempt)
            {
                // SUCCES: Bolden krydsede nettet!
                if (distFromPlayer >= netDist && speedTowardsBot > 0.5f)
                {
                    ballStates[rb] = BallState.OverTheNet;
                    failedServes = 0; // Nulstil fejlforsøg, nu kører duellen!
                    UpdateScoreboardUI("DUEL I GANG!");
                }
                else
                {
                    // Tjek om forsøget fejlede (ramte nettet og røg tilbage, døde på egen banehalvdel, eller brugte > 1.8 sek)
                    float timeSinceHit = Time.time - (serveStartTimes.ContainsKey(rb) ? serveStartTimes[rb] : Time.time);
                    bool bouncedBack = (speedTowardsBot < -0.5f);
                    bool stoppedShort = (timeSinceHit > 0.35f && rb.linearVelocity.magnitude < 1.5f);
                    bool timedOut = (timeSinceHit > 1.8f);

                    if (bouncedBack || stoppedShort || timedOut)
                    {
                        HandleFailedServeAttempt(rb);
                    }
                }
            }
            // 3. Bolden ER kommet over nettet -> Tjek om botten slår den tilbage, eller om spilleren scorer!
            else if (currentState == BallState.OverTheNet)
            {
                // Botten slog bolden retur!
                if (speedTowardsBot < -2.0f)
                {
                    ballStates[rb] = BallState.ReturnedByBot;
                }
                // Bolden røg forbi botten ELLER døde på bottens banehalvdel -> POINT TIL SPILLEREN!
                else if (distPastBot > botGoalLineOffset || rb.linearVelocity.magnitude < 1.0f)
                {
                    ballStates[rb] = BallState.PointScored;
                    DisappearBall(rb);
                    AwardPoint(playerWonPoint: true, botServesNext: false);
                }
            }
            // 4. Botten har slået/servet bolden mod spilleren -> Tjek om spilleren rammer eller misser!
            else if (currentState == BallState.ReturnedByBot)
            {
                // Spilleren slog bolden fremad igen -> Tjek at den kommer over nettet!
                if (speedTowardsBot > 2.0f)
                {
                    // Under en igangværende duel starter vi også et tjek mod nettet (eller direkte OverTheNet hvis den krydser)
                    if (distFromPlayer >= netDist)
                    {
                        ballStates[rb] = BallState.OverTheNet;
                    }
                    else
                    {
                        ballStates[rb] = BallState.PlayerServeAttempt;
                        serveStartTimes[rb] = Time.time;
                    }
                }
                // Bolden røg forbi spilleren ELLER døde på gulvet -> POINT TIL BOTTEN!
                else if (distFromPlayer < -playerGoalLineOffset || (distFromPlayer < netDist && rb.linearVelocity.magnitude < 1.0f))
                {
                    ballStates[rb] = BallState.PointScored;
                    DisappearBall(rb);
                    AwardPoint(playerWonPoint: false, botServesNext: false);
                }
            }
        }
    }

    private void HandleFailedServeAttempt(Rigidbody rb)
    {
        ballStates[rb] = BallState.PointScored;
        
        // Fjern bolden med det samme, så spilleren skal tage en ny
        DisappearBall(rb);

        failedServes++;

        if (failedServes < maxServeAttempts)
        {
            UpdateScoreboardUI($"IKKE OVER NETTET! ({failedServes}/{maxServeAttempts} forsøg) - Tag ny bold");
        }
        else
        {
            // 3 fejlforsøg brugt -> Botten får pointet OG botten server næste bold!
            failedServes = 0;
            AwardPoint(playerWonPoint: false, botServesNext: true);
        }
    }

    private void DisappearBall(Rigidbody rb)
    {
        if (rb == null) return;
        ballStates[rb] = BallState.Idle;

        if (ballSpawner != null)
        {
            ballSpawner.RecycleBall(rb.gameObject);
        }
        else
        {
            rb.gameObject.SetActive(false);
        }
    }

    private void AwardPoint(bool playerWonPoint, bool botServesNext)
    {
        failedServes = 0;

        if (playerWonPoint)
        {
            playerScore++;
            UpdateScoreboardUI("POINT TIL DIG! - Tag en ny bold");
        }
        else
        {
            botScore++;
            if (botServesNext)
            {
                UpdateScoreboardUI("3 FEJLFORSØG! POINT TIL BOT - Botten server...");
            }
            else
            {
                UpdateScoreboardUI("POINT TIL BOTTEN! - Tag en ny bold");
            }
        }

        // Tjek om hele kampen er vundet
        if (playerScore >= pointsToWin || botScore >= pointsToWin)
        {
            bool playerWonMatch = (playerScore >= pointsToWin);
            StartCoroutine(HandleMatchOver(playerWonMatch));
        }
        else if (botServesNext)
        {
            // Botten starter næste bold!
            StartCoroutine(BotServeRoutine());
        }
    }

    private IEnumerator BotServeRoutine()
    {
        isBotServing = true;
        yield return new WaitForSeconds(2.0f);

        if (!isResettingMatch && tennisBot != null && ballSpawner != null)
        {
            UpdateScoreboardUI("BOTTEN SERVER NU!");

            // Spawn en bold lige ved botten og lad botten skyde den til spillerens felt
            Vector3 servePos = tennisBot.transform.position + Vector3.up * 0.5f;
            Rigidbody servedBall = ballSpawner.SpawnBallForBotServe(servePos);

            if (servedBall != null)
            {
                ballStates[servedBall] = BallState.ReturnedByBot;
                tennisBot.HitBallBack(servedBall);
            }
        }

        isBotServing = false;
    }

    private void TrackWallRally()
    {
        Vector3 toWall = smartWall.transform.position - playerTransform.position;
        toWall.y = 0;
        if (toWall.sqrMagnitude < 0.01f) return;
        Vector3 forwardDir = toWall.normalized;

        foreach (Rigidbody rb in cachedBalls)
        {
            if (rb == null || !rb.gameObject.activeInHierarchy || !rb.useGravity) continue;
            if (rb.GetComponent<ArcadeRacket>() != null) continue;

            if (!ballStates.ContainsKey(rb)) ballStates[rb] = BallState.Idle;

            float speedTowardsWall = Vector3.Dot(rb.linearVelocity, forwardDir);
            float distFromPlayer = Vector3.Dot(rb.transform.position - playerTransform.position, forwardDir);

            if (speedTowardsWall > 2.5f && ballStates[rb] != BallState.OverTheNet)
            {
                ballStates[rb] = BallState.OverTheNet;
            }
            else if (speedTowardsWall < -2.0f && ballStates[rb] == BallState.OverTheNet)
            {
                ballStates[rb] = BallState.ReturnedByBot;
                wallRallyCount++;
                if (wallRallyCount > wallBestRally) wallBestRally = wallRallyCount;
                UpdateScoreboardUI("RALLY MOD VÆG!");
            }
            else if (ballStates[rb] == BallState.ReturnedByBot && (distFromPlayer < -playerGoalLineOffset || rb.linearVelocity.magnitude < 0.8f))
            {
                ballStates[rb] = BallState.PointScored;
                DisappearBall(rb);
                wallRallyCount = 0;
                UpdateScoreboardUI("TABT BOLD - Tag en ny!");
            }
        }
    }

    private IEnumerator HandleMatchOver(bool playerWonMatch)
    {
        isResettingMatch = true;

        if (scoreboardText != null)
        {
            if (playerWonMatch)
            {
                scoreboardText.color = Color.green;
                scoreboardText.text = $"DU VANDT KAMPEN!\n{playerScore} - {botScore}\n<size=60%>Ny kamp om 3 sek...</size>";
            }
            else
            {
                scoreboardText.color = new Color(1f, 0.35f, 0.35f);
                scoreboardText.text = $"BOTTEN VANDT!\n{playerScore} - {botScore}\n<size=60%>Ny kamp om 3 sek...</size>";
            }
        }

        yield return new WaitForSeconds(3.5f);

        playerScore = 0;
        botScore = 0;
        failedServes = 0;
        if (scoreboardText != null) scoreboardText.color = Color.white;
        isResettingMatch = false;
        UpdateScoreboardUI("NY KAMP STARTET!");
    }

    private void UpdateScoreboardUI(string statusSubtext)
    {
        if (scoreboardText == null) return;

        bool isBotMode = (tennisBot != null && tennisBot.gameObject.activeInHierarchy);

        if (isBotMode)
        {
            scoreboardText.text = $"DIG: {playerScore}   -   BOT: {botScore}\n<size=55%>{statusSubtext}</size>";
        }
        else
        {
            scoreboardText.text = $"RALLY: {wallRallyCount}   |   REKORD: {wallBestRally}\n<size=55%>{statusSubtext}</size>";
        }
    }

    // Tegner Net-linjen (Blå) og Mållinjerne (Grøn/Rød) i Scene-view
    private void OnDrawGizmos()
    {
        if (playerTransform == null || tennisBot == null) return;

        Vector3 botCenter = Application.isPlaying ? botBaselinePos : tennisBot.transform.position;
        Vector3 toBot = botCenter - playerTransform.position;
        toBot.y = 0;
        if (toBot.sqrMagnitude < 0.01f) return;

        Vector3 forwardDir = toBot.normalized;
        Vector3 rightDir = Vector3.Cross(Vector3.up, forwardDir).normalized;

        // 1. BLÅ LINJE = Nettet (Her skal bolden over på højst 3 forsøg!)
        float netDist = (netTransform != null)
            ? Vector3.Dot(netTransform.position - playerTransform.position, forwardDir)
            : toBot.magnitude * netPositionRatio;

        Vector3 netCenter = playerTransform.position + (forwardDir * netDist);
        netCenter.y = botCenter.y;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(netCenter - rightDir * 4f, netCenter + rightDir * 4f);

        // 2. GRØN LINJE bag botten = Her scorer DU point!
        Vector3 botGoalCenter = botCenter + (forwardDir * botGoalLineOffset);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(botGoalCenter - rightDir * 4f, botGoalCenter + rightDir * 4f);

        // 3. RØD LINJE bag spilleren = Her scorer BOTTEN point!
        Vector3 playerGoalCenter = playerTransform.position - (forwardDir * playerGoalLineOffset);
        playerGoalCenter.y = botCenter.y;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(playerGoalCenter - rightDir * 4f, playerGoalCenter + rightDir * 4f);
    }
}