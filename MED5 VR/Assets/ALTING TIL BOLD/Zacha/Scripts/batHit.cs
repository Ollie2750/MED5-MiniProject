
using UnityEngine;

public class batHit : MonoBehaviour
{
    float batVelocity = 10f;
    [SerializeField] private Rigidbody rb;
    private void OnCollisionEnter(Collision collision)
    {
        ragDollTarget target =
            collision.collider.GetComponentInParent<ragDollTarget>();

        if (target == null)
            return;

        //batVelocity = rb.linearVelocity.x+ rb.linearVelocity.y+ rb.linearVelocity.z;

        Debug.Log("Bat Hit!");

        ContactPoint contact = collision.GetContact(0);

        // Direction of the bat's movement.
        Vector3 hitDirection = transform.forward;

        target.TakeHit(contact.point, hitDirection,batVelocity);
    }
}
