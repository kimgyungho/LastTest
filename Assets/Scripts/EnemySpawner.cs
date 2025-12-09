using UnityEngine;

/// <summary>
/// 적 스포너 (Enemy Spawner)
/// - 일정 시간마다 적을 생성
/// - 랜덤 위치에서 스폰
/// - 웨이브 시스템 (선택 사항)
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("=== 스폰 설정 (Spawn Settings) ===")]
    [Tooltip("생성할 적 Prefab (Sphere)")]
    public GameObject enemyPrefab;
    
    [Tooltip("스폰 간격 (초)")]
    public float spawnInterval = 3f;
    
    [Tooltip("스폰 반경 (플레이어로부터 거리)")]
    public float spawnRadius = 15f;
    
    [Tooltip("최대 동시 스폰 적 수")]
    public int maxEnemies = 10;
    
    [Tooltip("게임 시작 시 자동 스폰 시작")]
    public bool autoStart = true;

    private Transform player;        // 플레이어 Transform
    private float nextSpawnTime = 0f; // 다음 스폰 시간
    private int currentEnemyCount = 0; // 현재 살아있는 적 수
    private bool isSpawning = false;  // 스폰 활성화 여부

    /// <summary>
    /// 초기화
    /// </summary>
    private void Start()
    {
        // 플레이어 찾기
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else
        {
            Debug.LogError("[EnemySpawner] 플레이어를 찾을 수 없습니다!");
        }

        // 자동 시작
        if (autoStart)
        {
            StartSpawning();
        }
    }

    /// <summary>
    /// 매 프레임 업데이트
    /// - 스폰 타이머 체크
    /// </summary>
    private void Update()
    {
        if (!isSpawning || player == null) return;

        // 스폰 간격마다 적 생성
        if (Time.time >= nextSpawnTime && currentEnemyCount < maxEnemies)
        {
            SpawnEnemy();
            nextSpawnTime = Time.time + spawnInterval;
        }
    }

    /// <summary>
    /// 적 생성
    /// - 플레이어 주변 랜덤 위치에 스폰
    /// </summary>
    private void SpawnEnemy()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning("[EnemySpawner] Enemy Prefab이 할당되지 않았습니다!");
            return;
        }

        // 랜덤 위치 계산 (플레이어 주변 원형 범위)
        Vector2 randomCircle = Random.insideUnitCircle * spawnRadius;
        Vector3 spawnPosition = player.position + new Vector3(randomCircle.x, 0.5f, randomCircle.y);

        // 적 생성
        GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        currentEnemyCount++;

        // 적이 파괴될 때 카운트 감소
        EnemyController enemyController = enemy.GetComponent<EnemyController>();
        if (enemyController != null)
        {
            // 적이 죽으면 카운트 감소 (EnemyController의 Die에서 호출)
            enemy.GetComponent<EnemyController>().enabled = true;
        }

        Debug.Log($"[EnemySpawner] 적 생성! 현재 적 수: {currentEnemyCount}");
    }

    /// <summary>
    /// 스폰 시작
    /// </summary>
    public void StartSpawning()
    {
        isSpawning = true;
        nextSpawnTime = Time.time + spawnInterval;
        Debug.Log("[EnemySpawner] 스폰 시작!");
    }

    /// <summary>
    /// 스폰 중지
    /// </summary>
    public void StopSpawning()
    {
        isSpawning = false;
        Debug.Log("[EnemySpawner] 스폰 중지!");
    }

    /// <summary>
    /// 적이 죽을 때 호출 (카운트 감소)
    /// </summary>
    public void OnEnemyDestroyed()
    {
        currentEnemyCount--;
        if (currentEnemyCount < 0) currentEnemyCount = 0;
    }

    /// <summary>
    /// Gizmo로 스폰 반경 표시 (에디터에서 시각화)
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        if (player != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(player.position, spawnRadius);
        }
    }
}
