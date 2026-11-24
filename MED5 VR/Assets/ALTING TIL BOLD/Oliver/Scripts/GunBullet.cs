using UnityEngine;

public class GunBullet : MonoBehaviour
{
    private float lifeTime = 10;

    private void FixedUpdate()
    {
        lifeTime -= Time.deltaTime;
        if(lifeTime < 0)
        {
            Destroy(gameObject);
        }
    }
}
