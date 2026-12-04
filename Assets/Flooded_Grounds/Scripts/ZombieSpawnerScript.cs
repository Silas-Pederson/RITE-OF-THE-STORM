using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ZombieSpawnerScript : MonoBehaviour
{
    [Header("Zombie Prefabs & Limits")]
    public GameObject[] zombiePrefabs;
    public Transform player;
    public int maxActiveZombies = 80;

    [Header("Round Scaling")]
    public int startingRound = 1;
    public int baseZombiesPerRound = 20;
    public int zombiesPerRoundIncrease = 10;
    public float spawnStaggerDelay = 0.08f;

    [Header("Spawn Area Size")]
    public float width = 120f;
    public float depth = 120f;

    [Header("Storm Pause Settings")]
    public float pauseDuration = 15f;

    private int currentRound;
    private bool isPaused = false;
    private Coroutine activeRoutine;
    private List<GameObject> activeZombies = new List<GameObject>();

    void Start()
    {
        currentRound = startingRound;
        StartRound(currentRound);
    }

    [ContextMenu("Test Next Round")]
    public void TestNextRound()
    {
        currentRound++;
        StartRound(currentRound);
    }

    public void TriggerStormReset()
    {
        StartCoroutine(StormResetRoutine());
    }

    private IEnumerator StormResetRoutine()
    {
        isPaused = true;
        if (activeRoutine != null) StopCoroutine(activeRoutine);

        // Clear old zombies so maxActiveZombies doesn't stay full
        activeZombies.RemoveAll(z => z == null);
        foreach (GameObject z in activeZombies) Destroy(z);
        activeZombies.Clear();

        yield return new WaitForSeconds(pauseDuration);

        isPaused = false;
        currentRound++;
        StartRound(currentRound);
    }

    public void StartRound(int roundNumber)
    {
        if (isPaused) return;
        if (zombiePrefabs == null || zombiePrefabs.Length == 0) return;

        currentRound = roundNumber;
        int targetCount = baseZombiesPerRound + (Mathf.Max(0, roundNumber - 1) * zombiesPerRoundIncrease);

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
        }
        activeRoutine = StartCoroutine(SpawnRoundRoutine(targetCount));
    }

    private IEnumerator SpawnRoundRoutine(int countToSpawn)
    {
        for (int i = 0; i < countToSpawn; i++)
        {
            if (isPaused) yield break;

            activeZombies.RemoveAll(z => z == null);
            if (activeZombies.Count >= maxActiveZombies)
            {
                yield break;
            }

            SpawnSingleZombie();

            if (spawnStaggerDelay > 0f)
            {
                yield return new WaitForSeconds(spawnStaggerDelay);
            }
        }

        activeRoutine = null;
    }

    private void SpawnSingleZombie()
    {
        int randomIndex = Random.Range(0, zombiePrefabs.Length);
        GameObject selectedZombie = zombiePrefabs[randomIndex];
        if (selectedZombie == null) return;

        float randomX = Random.Range(-width / 2f, width / 2f);
        float randomZ = Random.Range(-depth / 2f, depth / 2f);

        Vector3 randomPoint = new Vector3(
            transform.position.x + randomX,
            transform.position.y,
            transform.position.z + randomZ
        );

        if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 50f, NavMesh.AllAreas))
        {
            GameObject newZombie = Instantiate(selectedZombie, hit.position, Quaternion.identity);
            activeZombies.Add(newZombie);
        }

    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, new Vector3(width, 1f, depth));
    }


}
