using JUTPS;
using UnityEngine;
using UnityEngine.AI;

public class StormZoneController : MonoBehaviour
{
    [Header("References")]
    public ZombieSpawnerScript zombieSpawner; // Drag your ZombieSpawnerScript object here
    public Transform stormVisual;             // Drag your storm cylinder here

    [Header("Timing (Seconds)")]
    public float resetInterval = 120f;        // Resets every 2 minutes
    public float shrinkDuration = 90f;        // Shrinks over 90s, holds for final 30s

    [Header("Zone Size & Bounds")]
    public float startRadius = 60f;
    public float endRadius = 15f;
    public Vector2 mapBoundsMin = new Vector2(-100f, -100f);
    public Vector2 mapBoundsMax = new Vector2(100f, 100f);

    [Header("Storm Damage")]
    public float damagePerSecond = 5f;
    public string playerTag = "Player";

    private float cycleTimer;
    private float currentRadius;
    private Vector3 currentCenter;
    private Transform playerTransform;
    private JUHealth playerHealth;
    private float maxPlayerHealth;
    private float damageTickTimer;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
        {
            playerTransform = player.transform;
            playerHealth = player.GetComponentInChildren<JUHealth>();
            if (playerHealth != null)
            {
                maxPlayerHealth = playerHealth.MaxHealth;
            }
        }

        cycleTimer = 0f;
        currentRadius = startRadius;
        currentCenter = zombieSpawner != null ? zombieSpawner.transform.position : transform.position;
        transform.position = currentCenter;
        UpdateStormVisual();
    }

    void Update()
    {
        cycleTimer += Time.deltaTime;

        if (cycleTimer >= resetInterval)
        {
            StartNewStormCycle();
            return;
        }

        float shrinkProgress = Mathf.Clamp01(cycleTimer / shrinkDuration);
        currentRadius = Mathf.Lerp(startRadius, endRadius, shrinkProgress);

        UpdateStormVisual();
        ApplyStormDamage();
    }

    public void StartNewStormCycle()
    {
        cycleTimer = 0f;
        damageTickTimer = 0f;
        currentRadius = startRadius;
        currentCenter = PickRandomNavMeshPoint();
        transform.position = currentCenter;

        UpdateStormVisual();
        ResetPlayerHealth();

        if (zombieSpawner != null)
        {
            zombieSpawner.TriggerStormReset();
        }
    }

    private void ResetPlayerHealth()
    {
        if (playerHealth == null) return;

        // Restore player health back to max on each storm reset
        playerHealth.Health = maxPlayerHealth;
    }

    private Vector3 PickRandomNavMeshPoint()
    {
        for (int i = 0; i < 15; i++)
        {
            float randX = Random.Range(mapBoundsMin.x, mapBoundsMax.x);
            float randZ = Random.Range(mapBoundsMin.y, mapBoundsMax.y);
            Vector3 candidate = new Vector3(randX, transform.position.y, randZ);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 50f, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }
        return transform.position;
    }

    private void UpdateStormVisual()
    {
        if (stormVisual == null) return;

        stormVisual.position = currentCenter;
        float diameter = currentRadius * 2f;
        stormVisual.localScale = new Vector3(diameter, stormVisual.localScale.y, diameter);
    }

    private void ApplyStormDamage()
    {
        if (playerTransform == null || playerHealth == null) return;

        Vector2 playerXZ = new Vector2(playerTransform.position.x, playerTransform.position.z);
        Vector2 centerXZ = new Vector2(currentCenter.x, currentCenter.z);

        if (Vector2.Distance(playerXZ, centerXZ) > currentRadius)
        {
            damageTickTimer += Time.deltaTime;
            if (damageTickTimer >= 1f)
            {
                damageTickTimer = 0f;
                playerHealth.DoDamage(damagePerSecond);
            }
        }
        else
        {
            damageTickTimer = 0f;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.6f, 0.1f, 0.9f, 0.8f);
        float radiusToDraw = Application.isPlaying ? currentRadius : startRadius;
        Vector3 centerToDraw = Application.isPlaying ? currentCenter : transform.position;
        Gizmos.DrawWireSphere(centerToDraw, radiusToDraw);
    }
}