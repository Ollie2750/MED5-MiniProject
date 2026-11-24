using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CanKnockdown_Controller : MonoBehaviour
{
    [Serializable]
    public class ResettableProp
    {
        public Rigidbody body;
        public Transform resetPoint;

        [NonSerialized] public Vector3 startPosition;
        [NonSerialized] public Quaternion startRotation;
        [NonSerialized] public XRGrabInteractable grab;
        [NonSerialized] public bool grabWasEnabled;
        [NonSerialized] public bool scored;
        [NonSerialized] public float fallenTime;

        public void Initialize()
        {
            if (body == null) return;

            // If no reset marker is assigned, use the starting scene pose.
            startPosition = resetPoint != null
                ? resetPoint.position : body.position;

            startRotation = resetPoint != null
                ? resetPoint.rotation : body.rotation;

            grab = body.GetComponent<XRGrabInteractable>();
        }
    }

    [Header("Scoreboard")]
    [SerializeField] private TMP_Text scoreText;

    [Header("Six cans")]
    [SerializeField]
    private ResettableProp[] cans =
        new ResettableProp[6];

    [Header("Three throwing balls")]
    [SerializeField]
    private ResettableProp[] balls =
        new ResettableProp[3];

    [Header("Scoring settings")]
    [Tooltip("Local axis running from the bottom to the top of a can.")]
    [SerializeField] private Vector3 canUprightAxis = Vector3.up;

    [Tooltip("A can counts as fallen when tilted this far from its starting pose.")]
    [Range(10f, 90f)]
    [SerializeField] private float tiltThreshold = 60f;

    [Tooltip("A can also counts if it drops this far below its starting height.")]
    [Min(0.01f)]
    [SerializeField] private float dropThreshold = 0.2f;

    [Tooltip("How long a can must stay fallen before awarding a point.")]
    [Min(0.05f)]
    [SerializeField] private float confirmationTime = 0.4f;

    [Tooltip("Delay before scoring starts, allowing the pyramid to settle.")]
    [Min(0f)]
    [SerializeField] private float settlingTime = 1f;

    public int Score { get; private set; }

    private int totalCans;
    private bool resetting;
    private float scoringStartsAt;

    private void Awake()
    {
        foreach (ResettableProp can in cans)
        {
            if (can == null || can.body == null) continue;

            can.Initialize();
            totalCans++;
        }

        foreach (ResettableProp ball in balls)
        {
            ball?.Initialize();
        }

        if (canUprightAxis.sqrMagnitude < 0.001f)
            canUprightAxis = Vector3.up;

        canUprightAxis.Normalize();

        scoringStartsAt = Time.time + settlingTime;
        UpdateScoreboard();
    }

    private void FixedUpdate()
    {
        if (resetting || Time.time < scoringStartsAt) return;

        foreach (ResettableProp can in cans)
        {
            if (can == null || can.body == null || can.scored)
                continue;

            // Holding a can does not award points.
            if (can.grab != null && can.grab.isSelected)
            {
                can.fallenTime = 0f;
                continue;
            }

            Vector3 initialUp = can.startRotation * canUprightAxis;
            Vector3 currentUp = can.body.rotation * canUprightAxis;

            float tilt = Vector3.Angle(initialUp, currentUp);

            float drop = Vector3.Dot(
                can.startPosition - can.body.position,
                Vector3.up
            );

            bool fallen =
                tilt >= tiltThreshold || drop >= dropThreshold;

            can.fallenTime = fallen
                ? can.fallenTime + Time.fixedDeltaTime
                : 0f;

            if (can.fallenTime < confirmationTime) continue;

            // Each can can award a point only once per reset.
            can.scored = true;
            Score++;
            UpdateScoreboard();
        }
    }

    private void UpdateScoreboard()
    {
        if (scoreText == null) return;

        scoreText.text = $"CANS: {Score} / {totalCans}";

        if (totalCans > 0 && Score == totalCans)
            scoreText.text += "\nALL DOWN!";
    }

    // Connect the station's reset button to this method.
    [ContextMenu("Test Reset")]
    public void ResetGame()
    {
        if (resetting || !isActiveAndEnabled) return;

        StartCoroutine(ResetRoutine());
    }


    private IEnumerator ResetRoutine()
    {
        resetting = true;

        // Temporarily disable grabbing, releasing held props.
        SuspendGrabbing(cans);
        SuspendGrabbing(balls);

        // Allow XR release and throw processing to finish.
        yield return null;
        yield return new WaitForFixedUpdate();

        RestoreProps(cans);
        RestoreProps(balls);

        Physics.SyncTransforms();

        Score = 0;
        UpdateScoreboard();

        ResumeGrabbing(cans);
        ResumeGrabbing(balls);

        scoringStartsAt = Time.time + settlingTime;
        resetting = false;
    }

    private static void SuspendGrabbing(ResettableProp[] props)
    {
        foreach (ResettableProp prop in props)
        {
            if (prop == null || prop.grab == null) continue;

            prop.grabWasEnabled = prop.grab.enabled;
            prop.grab.enabled = false;
        }
    }

    private static void ResumeGrabbing(ResettableProp[] props)
    {
        foreach (ResettableProp prop in props)
        {
            if (prop == null || prop.grab == null) continue;

            prop.grab.enabled = prop.grabWasEnabled;
        }
    }

    private static void RestoreProps(ResettableProp[] props)
    {
        foreach (ResettableProp prop in props)
        {
            if (prop == null || prop.body == null) continue;

            Rigidbody body = prop.body;

            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            body.position = prop.startPosition;
            body.rotation = prop.startRotation;

            // Update the rendered transform immediately as well.
            body.transform.SetPositionAndRotation(
                prop.startPosition,
                prop.startRotation
            );

            prop.scored = false;
            prop.fallenTime = 0f;

            if (!body.isKinematic)
                body.Sleep();
        }
    }
}