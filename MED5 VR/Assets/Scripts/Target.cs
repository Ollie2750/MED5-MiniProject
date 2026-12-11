using UnityEngine;
using UnityEngine.SceneManagement;

public class Target : MonoBehaviour
{
    [SerializeField] private Target[] rings;
    [SerializeField] private GameplayManager gameplayManager;
    [SerializeField] private int ringNumber;
    private bool hit = false;
    [SerializeField] private bool StartTarget = false;
    [SerializeField] private GameObject particals;

    [SerializeField] private AudioSource targetAudioSource;

    private bool gameOngoing = false;

    private void Awake()
    {
        particals.SetActive(false);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hit) return;

        if (gameOngoing)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        gameplayManager.TargetHit(ringNumber);
        foreach(Target target in rings)
        {
            target.MarkAsHit();
        }
        if (StartTarget)
        {
            gameplayManager.StartGame();
            gameOngoing = true;
        }

        targetAudioSource.Play();
    }

    public void MarkAsHit()
    {
        hit = true;
        particals.SetActive(true);
    }

    public void Reset()
    {
        hit = false;
    }
}
