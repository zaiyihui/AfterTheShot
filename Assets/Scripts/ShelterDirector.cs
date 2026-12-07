using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShelterDirector : MonoBehaviour
{
    private const float TemporaryShelterSpawnTime = 270f;
    private const float TemporaryShelterRemovalTime = 360f;
    private const float FirstDestructionTime = 675f;
    private const float DestructionInterval = 135f;
    private const float MinimumShelterSpacing = 2f;

    [SerializeField] private PlayerController player;

    private readonly List<ShelterZone> fixedShelters = new List<ShelterZone>();
    private readonly List<ShelterZone> temporaryShelters = new List<ShelterZone>();
    private static Sprite shelterSprite;

    private void Start()
    {
        StartCoroutine(RunShelterSchedule());
    }

    private IEnumerator RunShelterSchedule()
    {
        yield return new WaitUntil(() => GameManager.Instance != null);
        GameManager gameManager = GameManager.Instance;

        while (player == null && gameManager.State == GameState.Playing)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<PlayerController>();
            }

            if (player == null)
            {
                yield return null;
            }
        }

        if (gameManager.State != GameState.Playing || player == null)
        {
            yield break;
        }

        SpawnFixedShelters();
        yield return WaitForTime(gameManager, TemporaryShelterSpawnTime);
        if (gameManager.State != GameState.Playing)
        {
            yield break;
        }

        SpawnTemporaryShelters();
        yield return WaitForTime(gameManager, TemporaryShelterRemovalTime);
        if (gameManager.State != GameState.Playing)
        {
            yield break;
        }

        RemoveTemporaryShelters();

        float destructionTime = FirstDestructionTime;
        while (gameManager.State == GameState.Playing)
        {
            yield return WaitForTime(gameManager, destructionTime);
            if (gameManager.State != GameState.Playing)
            {
                yield break;
            }

            DestroyRandomFixedShelter();
            if (GetRemainingFixedShelterCount() == 0)
            {
                gameManager.LoseGame();
                yield break;
            }

            destructionTime += DestructionInterval;
        }
    }

    private IEnumerator WaitForTime(GameManager gameManager, float targetTime)
    {
        yield return new WaitUntil(() =>
            gameManager.State != GameState.Playing || gameManager.ElapsedTime >= targetTime);
    }

    private void SpawnFixedShelters()
    {
        int shelterCount = Random.Range(2, 4);
        float angleOffset = Random.Range(0f, 360f);

        for (int i = 0; i < shelterCount; i++)
        {
            float angle = angleOffset + 360f * i / shelterCount;
            if (TryFindPosition(player.transform.position, angle, 10f, 14f, out Vector2 position))
            {
                ShelterZone shelter = CreateShelter(position, false);
                fixedShelters.Add(shelter);
            }
            else
            {
                Debug.LogWarning($"Could not place fixed shelter {i + 1} of {shelterCount}.", this);
            }
        }

        if (fixedShelters.Count == 0)
        {
            Debug.LogError("ShelterDirector could not place any fixed shelters.", this);
        }
    }

    private void SpawnTemporaryShelters()
    {
        int shelterCount = Random.Range(1, 3);
        for (int i = 0; i < shelterCount; i++)
        {
            float angle = Random.Range(0f, 360f);
            if (TryFindPosition(player.transform.position, angle, 8f, 12f, out Vector2 position))
            {
                temporaryShelters.Add(CreateShelter(position, true));
            }
            else
            {
                Debug.LogWarning($"Could not place temporary shelter {i + 1} of {shelterCount}.", this);
            }
        }
    }

    private bool TryFindPosition(
        Vector2 center,
        float baseAngle,
        float minimumDistance,
        float maximumDistance,
        out Vector2 position)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            float angle = (baseAngle + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
            float distance = Random.Range(minimumDistance, maximumDistance);
            Vector2 candidate = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

            if (IsPositionClear(candidate))
            {
                position = candidate;
                return true;
            }
        }

        position = default;
        return false;
    }

    private bool IsPositionClear(Vector2 position)
    {
        Collider2D[] nearbyColliders = Physics2D.OverlapCircleAll(position, 0.75f);
        for (int i = 0; i < nearbyColliders.Length; i++)
        {
            Collider2D nearbyCollider = nearbyColliders[i];
            if (!nearbyCollider.isTrigger || nearbyCollider.transform.root == player.transform.root)
            {
                return false;
            }
        }

        for (int i = 0; i < fixedShelters.Count; i++)
        {
            if (fixedShelters[i] != null &&
                Vector2.Distance(position, fixedShelters[i].transform.position) < MinimumShelterSpacing)
            {
                return false;
            }
        }

        for (int i = 0; i < temporaryShelters.Count; i++)
        {
            if (temporaryShelters[i] != null &&
                Vector2.Distance(position, temporaryShelters[i].transform.position) < MinimumShelterSpacing)
            {
                return false;
            }
        }

        return true;
    }

    private ShelterZone CreateShelter(Vector2 position, bool isTemporary)
    {
        GameObject shelterObject = new GameObject(isTemporary ? "TemporaryShelter" : "FixedShelter");
        shelterObject.transform.position = position;
        ShelterZone shelter = shelterObject.AddComponent<ShelterZone>();
        shelter.Initialize(isTemporary, GetShelterSprite());
        return shelter;
    }

    private void RemoveTemporaryShelters()
    {
        for (int i = 0; i < temporaryShelters.Count; i++)
        {
            if (temporaryShelters[i] != null)
            {
                Destroy(temporaryShelters[i].gameObject);
            }
        }

        temporaryShelters.Clear();
    }

    private void DestroyRandomFixedShelter()
    {
        List<ShelterZone> availableShelters = new List<ShelterZone>();
        for (int i = 0; i < fixedShelters.Count; i++)
        {
            ShelterZone shelter = fixedShelters[i];
            if (shelter != null && !shelter.IsDestroyed)
            {
                availableShelters.Add(shelter);
            }
        }

        if (availableShelters.Count == 0)
        {
            return;
        }

        availableShelters[Random.Range(0, availableShelters.Count)].DestroyShelter();
    }

    private int GetRemainingFixedShelterCount()
    {
        int count = 0;
        for (int i = 0; i < fixedShelters.Count; i++)
        {
            if (fixedShelters[i] != null && !fixedShelters[i].IsDestroyed)
            {
                count++;
            }
        }

        return count;
    }

    private static Sprite GetShelterSprite()
    {
        if (shelterSprite == null)
        {
            shelterSprite = Sprite.Create(
                Texture2D.whiteTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f);
        }

        return shelterSprite;
    }
}
