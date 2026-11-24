using UnityEngine;

public class EnemyManagerOliver : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform spawnRangeStart;
    [SerializeField] private Transform spawnRangeEnd;

    [SerializeField] private Transform playerRoom;

    private float timer;
    [SerializeField] private int spawnSpeed;

    [SerializeField] private int enemyHealth;
    [SerializeField] private float enemySpeed;

    private void FixedUpdate()
    {
        if(timer <= 0)
        {
            timer = spawnSpeed;
            Vector3 spawnLocation = new Vector3(Random.Range(spawnRangeStart.position.x, spawnRangeEnd.position.x), 1, spawnRangeStart.position.z);
            GameObject newEnemy = Instantiate(enemyPrefab);
            newEnemy.transform.position = spawnLocation;
            EnemyOliver enemy = newEnemy.GetComponent<EnemyOliver>();
            enemy.SetDir(playerRoom);
            enemy.SetHealth(enemyHealth);
            enemy.SetSpeed(spawnSpeed);

        }
    }

}
