using UnityEngine;

public class GameModeSwitcher : MonoBehaviour
{
    public enum TennisMode
    {
        WallMode,
        BotMode
    }

    [Header("Vælg Spil-Type")]
    public TennisMode currentMode = TennisMode.BotMode;

    [Header("Referencer til Væg, Bot og Ketcher")]
    public GameObject smartWallObject;
    public TennisBotAI tennisBot;
    public GameObject tennisNetObject;
    public ArcadeRacket playerRacket;

    private TennisMode lastAppliedMode;
    private float lastSwitchTime;

    void Start()
    {
        ApplyMode(currentMode);
    }

    void Update()
    {
        if (currentMode != lastAppliedMode)
        {
            ApplyMode(currentMode);
        }
    }

    public void ApplyMode(TennisMode mode)
    {
        currentMode = mode;
        lastAppliedMode = mode;

        bool isWall = (mode == TennisMode.WallMode);

        // Sikkerhed: Sluk ALDRIG et objekt, hvis spillerens kamera ligger inde i det!
        if (smartWallObject != null && !ContainsMainCamera(smartWallObject))
        {
            smartWallObject.SetActive(isWall);
        }

        if (tennisBot != null && !ContainsMainCamera(tennisBot.gameObject))
        {
            tennisBot.gameObject.SetActive(!isWall);
        }

        if (tennisNetObject != null && !ContainsMainCamera(tennisNetObject))
        {
            tennisNetObject.SetActive(!isWall);
        }

        if (playerRacket != null)
        {
            if (isWall && smartWallObject != null)
            {
                playerRacket.targetWall = smartWallObject.transform;
            }
            else if (!isWall && tennisBot != null)
            {
                playerRacket.targetWall = tennisBot.transform;
            }
        }
    }

    // Forhindrer at dit VR-kamera ved et uheld bliver slukket (hvilket giver "Made with Unity" flimmer)
    private bool ContainsMainCamera(GameObject obj)
    {
        if (Camera.main != null && Camera.main.transform.IsChildOf(obj.transform))
        {
            Debug.LogWarning("PAS PÅ: Dit Main Camera ligger inde under " + obj.name + "! Flyt XR Origin ud for sig selv i Hierarchy.");
            return true;
        }
        return false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastSwitchTime < 0.8f) return;

        if (collision.gameObject.GetComponent<ArcadeRacket>() != null)
        {
            lastSwitchTime = Time.time;
            TennisMode nextMode = (currentMode == TennisMode.WallMode) ? TennisMode.BotMode : TennisMode.WallMode;
            ApplyMode(nextMode);
        }
    }
}