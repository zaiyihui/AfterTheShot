using System.Collections;
using UnityEngine;

public class ZombieSpawner : MonoBehaviour
{
    private const int InitialSpawnCount = 5;
    private const int MaxSpawnPositionAttempts = 10;

    public GameObject zombiePrefab;
    public Transform player;

    [SerializeField] private LayerMask wallLayers = 1 << 0;
    [SerializeField, Min(0f)] private float spawnCheckRadius = 0.75f;

    private static readonly float[] WaveTimes = { 67f, 405f, 675f };
    private static readonly int[] WaveCounts = { 6, 12, 17 };

    private void Start()
    {
        StartCoroutine(SpawnWaves());
    }

    private IEnumerator SpawnWaves()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("ZombieSpawner requires a GameManager.", this);
            yield break;
        }

        SpawnWave(InitialSpawnCount);

        for (int waveIndex = 0; waveIndex < WaveTimes.Length; waveIndex++)
        {
            float waveTime = WaveTimes[waveIndex];
            yield return new WaitUntil(() =>
                gameManager.State != GameState.Playing || gameManager.ElapsedTime >= waveTime);

            if (gameManager.State != GameState.Playing)
            {
                yield break;
            }

            SpawnWave(WaveCounts[waveIndex]);
        }
    }

    private void SpawnWave(int count)
    {
        if (zombiePrefab == null)
        {
            Debug.LogError("ZombieSpawner has no zombie prefab assigned.", this);
            return;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        if (player == null)
        {
            Debug.LogError("ZombieSpawner could not find the player to spawn a wave around.", this);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            if (!TryFindSpawnPosition(out Vector3 spawnPosition))
            {
                Debug.LogWarning(
                    $"Skipping zombie spawn because no clear position was found after {MaxSpawnPositionAttempts} attempts.",
                    this);
                continue;
            }

            Instantiate(zombiePrefab, spawnPosition, Quaternion.identity);
        }
    }

    private bool TryFindSpawnPosition(out Vector3 spawnPosition)
    {
        for (int attempt = 0; attempt < MaxSpawnPositionAttempts; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(8f, 12f);
            Vector2 candidate = (Vector2)player.position +
                new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            if (Physics2D.OverlapCircle(candidate, spawnCheckRadius, wallLayers) == null)
            {
                spawnPosition = candidate;
                return true;
            }
        }

        spawnPosition = default;
        return false;
    }
}
