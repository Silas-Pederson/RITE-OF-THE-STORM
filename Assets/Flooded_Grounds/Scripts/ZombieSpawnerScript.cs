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
        currentRound = startingRound; //sets first round number
        StartRound(currentRound); //starts the first round
    }

    [ContextMenu("Test Next Round")] //adds a right-click test button in the inspector
    public void TestNextRound()
    {
        currentRound++; //goes up 1 round
        StartRound(currentRound); //starts that round
    }

    public void TriggerStormReset()
    {
        StartCoroutine(StormResetRoutine()); //starts the reset sequence
    }

    private IEnumerator StormResetRoutine()
    {
        isPaused = true; //pauses spawning
        if (activeRoutine != null) StopCoroutine(activeRoutine); //stops current spawning

        activeZombies.RemoveAll(z => z == null); //cleans up dead/missing entries
        foreach (GameObject z in activeZombies) Destroy(z); //deletes all living zombies
        activeZombies.Clear(); //empties the list

        yield return new WaitForSeconds(pauseDuration); //waits before starting next round

        isPaused = false; //unpauses spawning
        currentRound++; //goes up 1 round
        StartRound(currentRound); //starts the next round
    }

    public void StartRound(int roundNumber)
    {
        if (isPaused) return; //exits if paused
        if (zombiePrefabs == null || zombiePrefabs.Length == 0) return; //exits if no zombie prefabs assigned

        currentRound = roundNumber; //updates round number
        int targetCount = baseZombiesPerRound + (Mathf.Max(0, roundNumber - 1) * zombiesPerRoundIncrease); //calculates how many zombies to spawn

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine); //stops any old spawn loop
        }
        activeRoutine = StartCoroutine(SpawnRoundRoutine(targetCount)); //starts spawning the new round
    }

    private IEnumerator SpawnRoundRoutine(int countToSpawn)
    {
        for (int i = 0; i < countToSpawn; i++) //loops for each zombie to spawn
        {
            if (isPaused) yield break; //stops early if paused

            activeZombies.RemoveAll(z => z == null); //cleans up dead zombies from list
            if (activeZombies.Count >= maxActiveZombies) //checks if max zombie limit is reached
            {
                yield break; //stops spawning more
            }

            SpawnSingleZombie(); //spawns 1 zombie

            if (spawnStaggerDelay > 0f)
            {
                yield return new WaitForSeconds(spawnStaggerDelay); //waits a bit before spawning the next one
            }
        }

        activeRoutine = null; //marks spawning as finished
    }

    private void SpawnSingleZombie()
    {
        int randomIndex = Random.Range(0, zombiePrefabs.Length); //picks a random zombie type
        GameObject selectedZombie = zombiePrefabs[randomIndex]; //grabs that zombie prefab
        if (selectedZombie == null) return; //exits if slot is empty

        float randomX = Random.Range(-width / 2f, width / 2f); //random x offset
        float randomZ = Random.Range(-depth / 2f, depth / 2f); //random z offset

        Vector3 randomPoint = new Vector3(
            transform.position.x + randomX,
            transform.position.y,
            transform.position.z + randomZ
        ); //combines into a spawn spot

        if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 50f, NavMesh.AllAreas)) //checks if spot is on navmesh
        {
            GameObject newZombie = Instantiate(selectedZombie, hit.position, Quaternion.identity); //spawns the zombie
            activeZombies.Add(newZombie); //adds zombie to active list
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green; //green color
        Gizmos.DrawWireCube(transform.position, new Vector3(width, 1f, depth)); //draws spawn area box when selected
    }
}
