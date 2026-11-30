using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : Singleton<EnemySpawner>
{
    public List<Transform> spawnPoints;
    public List<Enemy> lstOfEnemies;
    public int maxEnemy;
    public Transform endPoint;
    public bool infiniteEnemies;

    [Header("Bonus balloons")]
    [Tooltip("Prefab assets, one per bonus type. Each needs its own PoolableTypes asset.")]
    public List<BonusBalloon> bonusBalloons;
    [Tooltip("Seconds between bonus balloons, picked at random from this range each time.")]
    public Vector2 bonusIntervalRange = new Vector2(25f, 35f);

    [Header("Difficulty ramp")]
    [Tooltip("Seconds of active play (pause, game over and Time Freeze don't count) until full difficulty.")]
    public float rampDuration = 90f;
    [Tooltip("Seconds between balloons: x at the start of a run, y at full difficulty.")]
    public Vector2 spawnIntervalRamp = new Vector2(2f, 0.9f);
    [Tooltip("Seconds a balloon takes to rise to the end point: x at the start, y at full difficulty.")]
    public Vector2 riseTimeRamp = new Vector2(10f, 6f);
    [Tooltip("Bonus balloons rise this much slower than normal ones, so they stay an easy reward.")]
    public float bonusRiseFactor = 1.3f;
    [Tooltip("Maps run progress (0..1) to difficulty (0..1). Starts flat so the first stretch feels like a warm-up.")]
    public AnimationCurve rampCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 0f));

    /// <summary>
    /// Current difficulty, 0 at the start of a run and 1 at full. It lives on this scene
    /// object, so Restart/Home (scene reload) resets it while a rewarded revive keeps it.
    /// </summary>
    public float Difficulty => Mathf.Clamp01(rampCurve.Evaluate(rampDuration > 0f ? Mathf.Clamp01(activePlayTime / rampDuration) : 1f));
    public float CurrentSpawnInterval => Mathf.Lerp(spawnIntervalRamp.x, spawnIntervalRamp.y, Difficulty);
    public float CurrentRiseTime => Mathf.Lerp(riseTimeRamp.x, riseTimeRamp.y, Difficulty);

    private float activePlayTime;
    private int enemyCnt;
    private float bonusTimer;
    private BonusBalloon activeBonus;
    private BonusBalloon lastBonusPrefab;
    private float spawnIntervalTimer;
    private bool isFrozen;
    //private Queue<GameObject> enemyPool;

    // Start is called before the first frame update
    void Start()
    {
        spawnIntervalTimer = 0;
        //enemyPool = new Queue<GameObject>();
        RollBonusTimer();
        SignalManager.Instance.AddObserver<OnFreezeStarted>(HandleFreezeStarted);
        SignalManager.Instance.AddObserver<OnFreezeEnded>(HandleFreezeEnded);
    }

    protected override void OnDestroy()
    {
        SignalManager.Instance?.RemoveObserver<OnFreezeStarted>(HandleFreezeStarted);
        SignalManager.Instance?.RemoveObserver<OnFreezeEnded>(HandleFreezeEnded);
        base.OnDestroy();
    }

    private void HandleFreezeStarted(OnFreezeStarted signalData) => isFrozen = true;
    private void HandleFreezeEnded(OnFreezeEnded signalData) => isFrozen = false;

    // Update is called once per frame
    void Update()
    {
        // Time bonus: nothing new spawns, and both timers hold where they are.
        if (isFrozen) return;

        // Scaled time: GameManager sets timeScale 0 for pause and game over, so the ramp
        // only advances while the player is actually playing.
        activePlayTime += Time.deltaTime;

        UpdateBonus();

        if (!infiniteEnemies && (maxEnemy != 0 && enemyCnt > maxEnemy))
            return;

        if (spawnIntervalTimer <= 0)
        {
            spawnIntervalTimer = CurrentSpawnInterval;
            SpawnEnemy();
        }
        else
        {
            spawnIntervalTimer -= Time.deltaTime;
        }
    }

    private void SpawnEnemy()
    {
        // Guard the Inspector-assigned data. This component is a scene object whose references
        // are all scene objects; if a bare instance is ever auto-created by the lazy Singleton
        // getter it will have none of them, and endPoint in particular was dereferenced
        // unguarded inside Enemy.GotToTarget.
        if (spawnPoints == null || spawnPoints.Count == 0) return;
        if (lstOfEnemies == null || lstOfEnemies.Count == 0) return;
        if (endPoint == null) return;

        var spawnPoint = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Count)];

        if (spawnPoint != null)
        {
            var enemyPrefab = lstOfEnemies[Random.Range(0, lstOfEnemies.Count)];

            if (enemyPrefab == null) return;

            var spawnedEnemy = ObjectPoolManager.Instance.SpawnObject(enemyPrefab, spawnPoint.position, spawnPoint.rotation);
            if (spawnedEnemy != null)
            {
                spawnedEnemy.transform.position = spawnPoint.position;
                spawnedEnemy.transform.rotation = spawnPoint.rotation;
                spawnedEnemy.GotToTarget(endPoint, CurrentRiseTime);
                enemyCnt++;
            }
        }
    }
    
    /// <summary>
    /// Time-based rather than a per-spawn chance, so bonuses arrive at a steady pace. Only one
    /// bonus is ever alive; the countdown holds at zero until the current one is popped or has
    /// floated away. Bonuses don't count toward maxEnemy.
    /// </summary>
    private void UpdateBonus()
    {
        if (bonusBalloons == null || bonusBalloons.Count == 0) return;

        if (bonusTimer > 0f)
        {
            bonusTimer -= Time.deltaTime;
            return;
        }

        if (activeBonus != null && activeBonus.IsAlive) return;

        if (SpawnBonus())
            RollBonusTimer();
    }

    private void RollBonusTimer()
    {
        bonusTimer = Random.Range(bonusIntervalRange.x, bonusIntervalRange.y);
    }

    private bool SpawnBonus()
    {
        if (spawnPoints == null || spawnPoints.Count == 0 || endPoint == null) return false;

        var spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Count)];
        if (spawnPoint == null) return false;

        // Avoid the same bonus twice in a row when there's a choice.
        var prefab = bonusBalloons[Random.Range(0, bonusBalloons.Count)];
        if (prefab == lastBonusPrefab && bonusBalloons.Count > 1)
            prefab = bonusBalloons[(bonusBalloons.IndexOf(prefab) + Random.Range(1, bonusBalloons.Count)) % bonusBalloons.Count];
        if (prefab == null) return false;

        var bonus = ObjectPoolManager.Instance.SpawnObject(prefab, spawnPoint.position, spawnPoint.rotation);
        if (bonus == null) return false;

        bonus.GotToTarget(endPoint, CurrentRiseTime * bonusRiseFactor);
        activeBonus = bonus;
        lastBonusPrefab = prefab;
        return true;
    }

    public void ReturnEnemyToPool(Enemy enemy)
    {
        ObjectPoolManager.Instance.DespawnObject(enemy);
    }
}
