using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    [Header("Timer Settings")]
    [SerializeField] private float startingTime = 40f;

    [Header("UI")]
    [SerializeField] private TextMeshPro timerText;
    [SerializeField] private TextMeshPro scoreText;
    [SerializeField] private BoxCollider gate;
    [SerializeField] private GameObject ball;
    [SerializeField] private Rigidbody ballRB;
    private float score;
    private Vector3 ballStart;
    private Quaternion ballRotate;

    private float timeRemaining;
    private bool timerRunning = true;
    

    private void Start()
    {
        score = ball.transform.position.z;
        timeRemaining = startingTime;
        scoreText.text = "0m";
        UpdateTimerDisplay();
        ballStart = ball.transform.position;
        ballRotate = ball.transform.rotation;
    }

    private void Update()
    {
        if (!timerRunning)
        {
            score = ball.transform.position.z;
            scoreText.text = Mathf.CeilToInt(score).ToString() + "m";
        }

        else if (timeRemaining > 0f)
        {
            timeRemaining -= Time.deltaTime;
            timeRemaining = Mathf.Max(0f, timeRemaining);

            UpdateTimerDisplay();
        }
        else
        {
            timerRunning = false;
            TimerEnded();

        }
    }

    private void UpdateTimerDisplay()
    {
        timerText.text = Mathf.CeilToInt(timeRemaining).ToString()+"s";
    }

    private void TimerEnded()
    {
        timerText.text = "TIME'S UP!";
        Debug.Log("Timer finished!");
        gate.enabled = false;
        ball.transform.position = ballStart;
        ballRB.linearVelocity = new Vector3 (0, 0, 0);
        ballRotate = new Quaternion(0, 0, 0, 0);
    }
}