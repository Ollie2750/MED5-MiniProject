using UnityEngine;

public class GunManager : MonoBehaviour
{
    [SerializeField] private Transform muzzleTransform;
    [SerializeField] private GameObject bullet;
    [SerializeField] private float bulletSpeed;

    public void Shoot()
    {
        GameObject newBullet = Instantiate(bullet);
        newBullet.transform.position = muzzleTransform.position;
        newBullet.transform.rotation = muzzleTransform.rotation;
        newBullet.GetComponent<Rigidbody>().AddForce(newBullet.transform.forward * bulletSpeed);
    }
}
