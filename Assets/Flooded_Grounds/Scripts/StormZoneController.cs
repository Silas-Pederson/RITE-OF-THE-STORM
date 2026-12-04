using JUTPS;
using UnityEngine;
using UnityEngine.AI;

public class StormZoneController : MonoBehaviour
{
    [Header("References")]
    public ZombieSpawnerScript zombieSpawner;
    public Transform stormVisual;             // Location for the cylinder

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

    //find player and reset health to max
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
        cycleTimer += Time.deltaTime; //counts time passed

        if (cycleTimer >= resetInterval) //checks if 120s passed
        {
            StartNewStormCycle(); //resets storm
            return;
        }

        float shrinkProgress = Mathf.Clamp01(cycleTimer / shrinkDuration); //shrink progress from 0 to 1
        currentRadius = Mathf.Lerp(startRadius, endRadius, shrinkProgress); //shrinks the safe radius

        UpdateStormVisual(); //resizes and moves cylinder
        ApplyStormDamage(); //damages player if outside
    }

    public void StartNewStormCycle()
    {
        cycleTimer = 0f; //resets storm timer
        damageTickTimer = 0f; //resets damage timer
        currentRadius = startRadius; //resets size
        currentCenter = PickRandomNavMeshPoint(); //picks new random spot
        transform.position = currentCenter; //moves object to new spot

        UpdateStormVisual(); //updates cylinder
        ResetPlayerHealth(); //heals player

        if (zombieSpawner != null)
        {
            zombieSpawner.TriggerStormReset(); //resets zombies
        }
    }

    private void ResetPlayerHealth()
    {
        if (playerHealth == null) return; //exits if no health script

        playerHealth.Health = maxPlayerHealth; //sets health to max
    }

    private Vector3 PickRandomNavMeshPoint()
    {
        for (int i = 0; i < 15; i++) //tries 15 times to find a spot
        {
            float randX = Random.Range(mapBoundsMin.x, mapBoundsMax.x); //random x
            float randZ = Random.Range(mapBoundsMin.y, mapBoundsMax.y); //random z
            Vector3 candidate = new Vector3(randX, transform.position.y, randZ); //test spot

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 50f, NavMesh.AllAreas)) //checks if spot is on navmesh
            {
                return hit.position; //returns valid spot
            }
        }
        return transform.position; //fallback to current spot
    }

    private void UpdateStormVisual()
    {
        if (stormVisual == null) return; //exits if no cylinder assigned

        stormVisual.position = currentCenter; //moves cylinder
        float diameter = currentRadius * 2f; //gets full width
        stormVisual.localScale = new Vector3(diameter, stormVisual.localScale.y, diameter); //scales cylinder width
    }

    private void ApplyStormDamage()
    {
        if (playerTransform == null || playerHealth == null) return; //exits if player missing

        Vector2 playerXZ = new Vector2(playerTransform.position.x, playerTransform.position.z); //player flat position
        Vector2 centerXZ = new Vector2(currentCenter.x, currentCenter.z); //storm flat position

        if (Vector2.Distance(playerXZ, centerXZ) > currentRadius) //if player is outside circle
        {
            damageTickTimer += Time.deltaTime; //counts time outside
            if (damageTickTimer >= 1f) //every 1 second
            {
                damageTickTimer = 0f; //resets 1s timer
                playerHealth.DoDamage(damagePerSecond); //hurts player
            }
        }
        else
        {
            damageTickTimer = 0f; //resets timer when safe
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.6f, 0.1f, 0.9f, 0.8f); //purple color
        float radiusToDraw = Application.isPlaying ? currentRadius : startRadius; //picks radius to show
        Vector3 centerToDraw = Application.isPlaying ? currentCenter : transform.position; //picks center to show
        Gizmos.DrawWireSphere(centerToDraw, radiusToDraw); //draws preview circle in editor
    }
}