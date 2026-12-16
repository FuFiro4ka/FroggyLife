using UnityEngine;

/// <summary>Periodically spawns clickable leaf UI prefabs at the top of a Canvas area.</summary>
public class FallingLeafSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform spawnArea;
    [SerializeField] private FallingLeafPickup leafPrefab;
    [SerializeField] private FrogShopManager wallet;

    [Header("Spawn")]
    [SerializeField, Min(0.1f)] private float minimumInterval = 3f;
    [SerializeField, Min(0.1f)] private float maximumInterval = 7f;
    [SerializeField, Min(1)] private int maximumLeavesAtOnce = 3;
    [SerializeField, Min(0f)] private float horizontalPadding = 40f;
    [SerializeField, Min(1)] private int leavesPerPickup = 1;

    [Header("Fall Speed (Canvas units per second)")]
    [SerializeField, Min(0f)] private float minimumFallSpeed = 140f;
    [SerializeField, Min(0f)] private float maximumFallSpeed = 220f;

    private float spawnTimer;

    private void Start()
    {
        // Spawn the first leaf immediately; later leaves use the random interval.
        spawnTimer = 0f;
    }

    private void Update()
    {
        if (spawnArea == null || leafPrefab == null || wallet == null) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        if (CountActiveLeaves() < maximumLeavesAtOnce)
            SpawnLeaf();

        ScheduleNextLeaf();
    }

    private void SpawnLeaf()
    {
        FallingLeafPickup leaf = Instantiate(leafPrefab, spawnArea, false);
        RectTransform leafRect = leaf.transform as RectTransform;
        if (leafRect == null)
        {
            Destroy(leaf.gameObject);
            return;
        }

        leafRect.anchorMin = new Vector2(0.5f, 0.5f);
        leafRect.anchorMax = new Vector2(0.5f, 0.5f);
        leafRect.pivot = new Vector2(0.5f, 0.5f);

        float halfWidth = leafRect.rect.width * 0.5f;
        float left = spawnArea.rect.xMin + horizontalPadding + halfWidth;
        float right = spawnArea.rect.xMax - horizontalPadding - halfWidth;
        if (right < left)
        {
            left = spawnArea.rect.xMin + halfWidth;
            right = spawnArea.rect.xMax - halfWidth;
        }

        float x = Random.Range(left, Mathf.Max(left, right));
        // Start fully above the game area. The pickup removes itself after it
        // has passed below the bottom edge of this same full-screen area.
        float y = spawnArea.rect.yMax + leafRect.rect.height * 0.5f;
        leafRect.anchoredPosition = new Vector2(x, y);
        leaf.Initialize(wallet, spawnArea, Random.Range(minimumFallSpeed, maximumFallSpeed), leavesPerPickup);
    }

    private int CountActiveLeaves()
    {
        int count = 0;
        for (int i = 0; i < spawnArea.childCount; i++)
        {
            if (spawnArea.GetChild(i).GetComponent<FallingLeafPickup>() != null)
                count++;
        }

        return count;
    }

    private void ScheduleNextLeaf()
    {
        float min = Mathf.Max(0.1f, Mathf.Min(minimumInterval, maximumInterval));
        float max = Mathf.Max(min, maximumInterval);
        spawnTimer = Random.Range(min, max);
    }
}