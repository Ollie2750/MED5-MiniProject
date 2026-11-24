using UnityEngine;

public class Target : MonoBehaviour
{
    [SerializeField] private GameplayManager gameplayManager;
    [SerializeField] private int ringNumber;

    private void OnCollisionEnter(Collision collision)
    {
        gameplayManager.TargetHit(ringNumber);
    }
}
