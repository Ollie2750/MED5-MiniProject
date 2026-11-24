using UnityEngine;

public class ArrowImpactParticle : MonoBehaviour
{
    [SerializeField] private float Duration = 4f;

    private void FixedUpdate()
    {
        Duration -= Time.deltaTime;

        if(Duration < 0) { Destroy(gameObject); };
    }
}
