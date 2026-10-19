using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class GameModeSwitcher : MonoBehaviour
{
    public enum TennisMode
    {
        WallMode,
        BotMode
    }

    [Header("Start-Indstillinger")]
    public TennisMode selectedMode = TennisMode.BotMode;
    public TennisBotAI.BotDifficulty selectedDifficulty = TennisBotAI.BotDifficulty.Hard;

    [Header("Referencer til Væg, Bot og Ketcher")]
    public GameObject smartWallObject;
    public TennisBotAI tennisBot;
    public GameObject tennisNetObject;
    public ArcadeRacket playerRacket;

    [Header("Knap-Størrelse & Afstand")]
    public Vector3 buttonSize = new Vector3(0.48f, 0.32f, 0.12f);
    public float buttonSpacing = 0.58f;

    [Header("Valgfri Klik-Lyd på Menuen")]
    public AudioClip buttonClickSound;
    private AudioSource audioSource;

    private GameObject activeMenuGroup;
    private TextMeshPro modeButtonText;
    private TextMeshPro diffButtonText;
    private Renderer diffButtonRenderer;
    private float lastInteractionTime;

    [HideInInspector]
    public List<Transform> interactorTransforms = new List<Transform>();

    void Awake()
    {
        // VIGTIGT: Hvis dette script ligger på en Cube i scenen, slår vi Cubens egen Collider 
        // og MeshRenderer fra med det samme, så den ALDRIG kan fungere som en mur midt på banen!
        if (TryGetComponent<Collider>(out Collider ownCol))
        {
            ownCol.enabled = false;
        }
        if (TryGetComponent<Renderer>(out Renderer ownRend))
        {
            ownRend.enabled = false;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.2f;
    }

    void Start()
    {
        FindVRControllersAndRacket();
        BuildVRMenuAtMyTransform();
        OpenStartMenu();
    }

    private void FindVRControllersAndRacket()
    {
        interactorTransforms.Clear();

        if (playerRacket != null)
        {
            interactorTransforms.Add(playerRacket.transform);
        }

        if (Camera.main != null && Camera.main.transform.root != null)
        {
            Transform xrRoot = Camera.main.transform.root;
            foreach (Transform child in xrRoot.GetComponentsInChildren<Transform>(true))
            {
                string n = child.name.ToLower();
                if (n.Contains("left") || n.Contains("right") || n.Contains("controller") || n.Contains("hand") || n.Contains("poke"))
                {
                    if (!interactorTransforms.Contains(child))
                    {
                        interactorTransforms.Add(child);
                    }
                }
            }
        }
    }

    public void OpenStartMenu()
    {
        // Sluk Væg, Bot og Net mens vi er i Start-Menuen
        if (smartWallObject != null && !ContainsMainCamera(smartWallObject))
            smartWallObject.SetActive(false);

        if (tennisBot != null && !ContainsMainCamera(tennisBot.gameObject))
            tennisBot.gameObject.SetActive(false);

        if (tennisNetObject != null && !ContainsMainCamera(tennisNetObject))
            tennisNetObject.SetActive(false);

        if (activeMenuGroup != null)
            activeMenuGroup.SetActive(true);

        RefreshMenuVisuals();
    }

    public void StartGameWithCurrentSettings()
    {
        // FJERN MENUEN HELT FRA BANEN, så hverken bold eller bot kan ramme den!
        if (activeMenuGroup != null)
        {
            activeMenuGroup.SetActive(false);
        }

        if (tennisBot != null)
        {
            tennisBot.ApplyDifficultyPreset(selectedDifficulty);
        }

        bool isWall = (selectedMode == TennisMode.WallMode);

        if (smartWallObject != null && !ContainsMainCamera(smartWallObject))
            smartWallObject.SetActive(isWall);

        if (tennisBot != null && !ContainsMainCamera(tennisBot.gameObject))
            tennisBot.gameObject.SetActive(!isWall);

        if (tennisNetObject != null && !ContainsMainCamera(tennisNetObject))
            tennisNetObject.SetActive(!isWall);

        if (playerRacket != null)
        {
            if (isWall && smartWallObject != null)
                playerRacket.targetWall = smartWallObject.transform;
            else if (!isWall && tennisBot != null)
                playerRacket.targetWall = tennisBot.transform;
        }
    }

    public void ToggleMode()
    {
        selectedMode = (selectedMode == TennisMode.BotMode) ? TennisMode.WallMode : TennisMode.BotMode;
        RefreshMenuVisuals();
    }

    public void CycleDifficulty()
    {
        int next = ((int)selectedDifficulty + 1) % 4;
        selectedDifficulty = (TennisBotAI.BotDifficulty)next;
        RefreshMenuVisuals();
    }

    private void RefreshMenuVisuals()
    {
        if (modeButtonText != null)
        {
            string modeName = (selectedMode == TennisMode.BotMode) ? "BOT KAMP" : "LEVENDE VÆG";
            modeButtonText.text = $"SPIL-MODE:\n<b>{modeName}</b>\n<size=55%>(Tryk for at skifte)</size>";
        }

        if (diffButtonText != null)
        {
            string diffName = selectedDifficulty switch
            {
                TennisBotAI.BotDifficulty.Easy => "EASY",
                TennisBotAI.BotDifficulty.Medium => "MEDIUM",
                TennisBotAI.BotDifficulty.Hard => "HARD",
                TennisBotAI.BotDifficulty.Crazy => "CRAZY",
                _ => "MEDIUM"
            };

            diffButtonText.text = $"DIFFICULTY:\n<b>{diffName}</b>\n<size=55%>(Tryk for at skifte)</size>";

            if (diffButtonRenderer != null)
            {
                Color c = selectedDifficulty switch
                {
                    TennisBotAI.BotDifficulty.Easy => new Color(0.2f, 0.7f, 0.3f),
                    TennisBotAI.BotDifficulty.Medium => new Color(0.85f, 0.65f, 0.1f),
                    TennisBotAI.BotDifficulty.Hard => new Color(0.9f, 0.35f, 0.1f),
                    TennisBotAI.BotDifficulty.Crazy => new Color(0.8f, 0.1f, 0.2f),
                    _ => Color.yellow
                };
                diffButtonRenderer.material.color = c;
            }
        }
    }

    private void BuildVRMenuAtMyTransform()
    {
        TMP_FontAsset sceneFont = null;
        TMP_Text existingTmp = FindFirstObjectByType<TMP_Text>();
        if (existingTmp != null) sceneFont = existingTmp.font;

        activeMenuGroup = new GameObject("MenuButtons_Group");
        activeMenuGroup.transform.SetParent(this.transform, false);
        activeMenuGroup.transform.localPosition = Vector3.zero;
        activeMenuGroup.transform.localRotation = Quaternion.identity;

        // 1. Venstre knap: Mode
        CreateMenuButton(
            "Btn_Mode",
            activeMenuGroup.transform,
            new Vector3(-buttonSpacing, 0f, 0f),
            buttonSize,
            new Color(0.15f, 0.45f, 0.85f),
            "",
            sceneFont,
            VRMenuButtonResponder.ButtonAction.ToggleMode,
            out modeButtonText,
            out _
        );

        // 2. Midter knap: Difficulty
        CreateMenuButton(
            "Btn_Difficulty",
            activeMenuGroup.transform,
            new Vector3(0f, 0f, 0f),
            buttonSize,
            new Color(0.9f, 0.35f, 0.1f),
            "",
            sceneFont,
            VRMenuButtonResponder.ButtonAction.CycleDifficulty,
            out diffButtonText,
            out diffButtonRenderer
        );

        // 3. Højre knap: Start Spil
        CreateMenuButton(
            "Btn_StartGame",
            activeMenuGroup.transform,
            new Vector3(buttonSpacing, 0f, 0f),
            buttonSize,
            new Color(0.15f, 0.75f, 0.25f),
            "<b>START SPIL!</b>\n<size=55%>(Tryk her)</size>",
            sceneFont,
            VRMenuButtonResponder.ButtonAction.StartGame,
            out _,
            out _
        );
    }

    private GameObject CreateMenuButton(
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 scale,
        Color color,
        string initialText,
        TMP_FontAsset font,
        VRMenuButtonResponder.ButtonAction action,
        out TextMeshPro tmpOut,
        out Renderer rendOut)
    {
        GameObject btn = GameObject.CreatePrimitive(PrimitiveType.Cube);
        btn.name = name;
        btn.transform.SetParent(parent, false);
        btn.transform.localPosition = localPos;
        btn.transform.localRotation = Quaternion.identity;
        btn.transform.localScale = scale;

        BoxCollider boxCol = btn.GetComponent<BoxCollider>();
        if (boxCol != null)
        {
            boxCol.isTrigger = true;
            boxCol.size = new Vector3(1.15f, 1.15f, 1.8f);
        }

        Rigidbody rb = btn.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;

        rendOut = btn.GetComponent<Renderer>();
        if (rendOut != null)
        {
            rendOut.material.color = color;
        }

        VRMenuButtonResponder responder = btn.AddComponent<VRMenuButtonResponder>();
        responder.menuManager = this;
        responder.action = action;

        GameObject txtObj = new GameObject("Label_Front");
        txtObj.transform.SetParent(btn.transform, false);
        txtObj.transform.localPosition = new Vector3(0f, 0f, -0.55f);
        txtObj.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);

        tmpOut = txtObj.AddComponent<TextMeshPro>();
        if (font != null) tmpOut.font = font;
        tmpOut.text = initialText;
        tmpOut.fontSize = 0.5f;
        tmpOut.alignment = TextAlignmentOptions.Center;
        tmpOut.color = Color.white;
        tmpOut.rectTransform.sizeDelta = new Vector2(scale.x * 0.92f, scale.y * 0.92f);

        return btn;
    }

    public bool TryTriggerMenuAction(VRMenuButtonResponder.ButtonAction action)
    {
        if (Time.time - lastInteractionTime < 0.45f) return false;
        lastInteractionTime = Time.time;

        if (buttonClickSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(buttonClickSound, 0.9f);
        }

        switch (action)
        {
            case VRMenuButtonResponder.ButtonAction.ToggleMode:
                ToggleMode();
                break;
            case VRMenuButtonResponder.ButtonAction.CycleDifficulty:
                CycleDifficulty();
                break;
            case VRMenuButtonResponder.ButtonAction.StartGame:
                StartGameWithCurrentSettings();
                break;
        }
        return true;
    }

    private bool ContainsMainCamera(GameObject obj)
    {
        return Camera.main != null && Camera.main.transform.IsChildOf(obj.transform);
    }

    private void OnDrawGizmos()
    {
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.color = new Color(0.15f, 0.45f, 0.85f, 0.8f);
        Gizmos.DrawWireCube(new Vector3(-buttonSpacing, 0f, 0f), buttonSize);

        Gizmos.color = new Color(0.9f, 0.35f, 0.1f, 0.8f);
        Gizmos.DrawWireCube(Vector3.zero, buttonSize);

        Gizmos.color = new Color(0.15f, 0.75f, 0.25f, 0.8f);
        Gizmos.DrawWireCube(new Vector3(buttonSpacing, 0f, 0f), buttonSize);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(Vector3.zero, new Vector3(0f, 0f, -0.4f));
    }
}

public class VRMenuButtonResponder : MonoBehaviour
{
    public enum ButtonAction
    {
        ToggleMode,
        CycleDifficulty,
        StartGame
    }

    public GameModeSwitcher menuManager;
    public ButtonAction action;

    private Vector3 initialScale;
    private Collider myCollider;
    private bool isAnimating;

    void Start()
    {
        initialScale = transform.localScale;
        myCollider = GetComponent<Collider>();
    }

    void Update()
    {
        if (menuManager == null || myCollider == null) return;

        for (int i = 0; i < menuManager.interactorTransforms.Count; i++)
        {
            Transform t = menuManager.interactorTransforms[i];
            if (t != null && t.gameObject.activeInHierarchy)
            {
                if (myCollider.bounds.Contains(t.position))
                {
                    PressButton();
                    return;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (menuManager == null) return;

        if (other.GetComponentInParent<ArcadeRacket>() != null || 
            other.attachedRigidbody != null || 
            other.name.ToLower().Contains("hand") || 
            other.name.ToLower().Contains("controller"))
        {
            PressButton();
        }
    }

    private void PressButton()
    {
        if (menuManager.TryTriggerMenuAction(action))
        {
            if (!isAnimating && gameObject.activeInHierarchy)
            {
                StartCoroutine(ClickAnimation());
            }
        }
    }

    private IEnumerator ClickAnimation()
    {
        isAnimating = true;
        transform.localScale = new Vector3(initialScale.x * 0.9f, initialScale.y * 0.9f, initialScale.z * 0.4f);
        yield return new WaitForSeconds(0.15f);
        transform.localScale = initialScale;
        isAnimating = false;
    }
}