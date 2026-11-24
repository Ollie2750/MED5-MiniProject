using UnityEngine;

public class Target : MonoBehaviour
{
    [SerializeField] private Target[] rings;
    [SerializeField] private GameplayManager gameplayManager;
    [SerializeField] private int ringNumber;
    private bool hit = false;
    [SerializeField] private bool StartTarget = false;
    [SerializeField] private GameObject particals;

    private void Awake()
    {
        particals.SetActive(false);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hit) return;
        
        gameplayManager.TargetHit(ringNumber);
        foreach(Target target in rings)
        {
            target.MarkAsHit();
        }
        if (StartTarget)
        {
            gameplayManager.StartGame();
        }
    }

    public void MarkAsHit()
    {
        hit = true;
        particals.SetActive(true);
    }
}
