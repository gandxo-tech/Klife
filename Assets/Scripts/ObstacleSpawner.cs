using UnityEngine;

/// <summary>
/// Génère les obstacles sur trois couloirs, avec une difficulté croissante.
/// Obstacles bas : sautables. Obstacles hauts : à esquiver en changeant de couloir.
/// </summary>
public class ObstacleSpawner : MonoBehaviour
{
    public float laneDistance = 2.4f;
    public float spawnZ = 34f;
    public float startInterval = 1.7f;
    public float minInterval = 0.7f;
    public float speed = 9f;
    public float speedGain = 0.08f;

    private float timer;
    private float interval;
    private Material obstacleMaterial;

    void Start()
    {
        interval = startInterval;
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver) return;

        speed += speedGain * Time.deltaTime;
        interval = Mathf.Max(minInterval, interval - 0.012f * Time.deltaTime);

        timer += Time.deltaTime;
        if (timer >= interval)
        {
            timer = 0f;
            Spawn();
        }
    }

    private void Spawn()
    {
        int blockedLane = Random.Range(0, 3);
        CreateObstacle(blockedLane, Random.value < 0.35f);

        // Parfois un deuxième couloir est bloqué, jamais les trois.
        if (Random.value < 0.22f)
        {
            int secondLane;
            do
            {
                secondLane = Random.Range(0, 3);
            } while (secondLane == blockedLane);

            CreateObstacle(secondLane, false);
        }
    }

    private void CreateObstacle(int lane, bool tall)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = tall ? "ObstacleTall" : "ObstacleLow";
        box.transform.SetParent(transform);

        // Pas de collider : la détection se fait par test de boîtes dans Obstacle.Overlaps.
        Collider collider = box.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        Obstacle obstacle = box.AddComponent<Obstacle>();
        obstacle.speed = speed;

        if (tall)
        {
            box.transform.position = new Vector3((lane - 1) * laneDistance, 1.4f, spawnZ);
            box.transform.localScale = new Vector3(1.6f, 2.8f, 1.2f);
            obstacle.halfExtents = new Vector3(0.8f, 1.4f, 0.6f);
        }
        else
        {
            box.transform.position = new Vector3((lane - 1) * laneDistance, 0.5f, spawnZ);
            box.transform.localScale = new Vector3(1.6f, 1f, 1.2f);
            obstacle.halfExtents = new Vector3(0.8f, 0.5f, 0.6f);
        }

        if (obstacleMaterial == null)
            obstacleMaterial = GameBootstrap.Tinted(new Color(0.85f, 0.22f, 0.2f));

        Renderer renderer = box.GetComponent<Renderer>();
        if (renderer != null && obstacleMaterial != null) renderer.sharedMaterial = obstacleMaterial;
    }
}
