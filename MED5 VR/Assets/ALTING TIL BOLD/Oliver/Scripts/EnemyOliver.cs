using TMPro;
using UnityEngine;

public class EnemyOliver : MonoBehaviour
{
    public int health = 3;
    public float speed = .01f;
    private Vector3 moveDir;
    [SerializeField] TMP_Text myHealthBar;

    public void SetHealth(int value)
    {
        health = value;
        myHealthBar.text = health.ToString();
    }

    public void SetSpeed(int value)
    {
        speed = value;
    }

    public void SetDir(Transform playerRoom)
    {
        moveDir = (playerRoom.position - transform.position).normalized;
    }

    private void Start()
    {
       
        myHealthBar.text = health.ToString();
    }

    void FixedUpdate()
    {
        if(health <= 0)
        {
            Destroy(gameObject);
        }

        transform.position += moveDir * speed;
    }

    public void OnTriggerEnter(Collider other)
    {
        Destroy(other.gameObject);
        health -= 1;
        myHealthBar.text = health.ToString();
    }
}
