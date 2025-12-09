using UnityEngine;

/// <summary>
/// 적 AI 컨트롤러
/// - 플레이어 추적 (Player Tracking)
/// - 충돌 시 플레이어 데미지 (Collision Damage)
/// - 사망 시 파티클 효과 (Death VFX)
/// - 3D 사운드 재생 (3D Audio)
/// - 점수 증가 (Score System)
/// </summary>
public class EnemyController : MonoBehaviour
{
    [Header("=== 이동 설정 (Movement Settings) ===")]
    [Tooltip("적 이동 속도")]
    public float speed = 3f;
    
    [Header("=== 전투 설정 (Combat Settings) ===")]
    [Tooltip("플레이어에게 주는 데미지")]
    public int damage = 10;
    
    [Tooltip("적의 체력")]
    public int health = 30;
    
    [Tooltip("처치 시 얻는 점수")]
    public int scoreValue = 10;
    
    [Header("=== VFX 설정 (VFX Settings) ===")]
    [Tooltip("사망 시 생성될 폭발 파티클 Prefab")]
    public GameObject deathVFX;
    
    [Header("=== 오디오 설정 (Audio Settings) ===")]
    [Tooltip("사망 시 재생할 사운드")]
    public AudioClip deathSound;
    
    [Tooltip("플레이어 공격 시 재생할 사운드")]
    public AudioClip attackSound;

    private Transform player;           // 플레이어 Transform 참조
    private AudioSource audioSource;    // 3D 사운드용 AudioSource

    /// <summary>
    /// 초기화: 플레이어 찾기 및 AudioSource 설정
    /// </summary>
    private void Start()
    {
        // "Player" 태그로 플레이어 찾기
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else
        {
            Debug.LogWarning("[Enemy] 플레이어를 찾을 수 없습니다! Player 태그를 확인하세요.");
        }
        
        // AudioSource 컴포넌트 추가 (3D 사운드용)
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1.0f; // 3D 사운드로 설정
        audioSource.playOnAwake = false;
        audioSource.minDistance = 5f;
        audioSource.maxDistance = 20f;
    }

    /// <summary>
    /// 매 프레임 업데이트
    /// - 플레이어 추적 및 회전
    /// </summary>
    private void Update()
    {
        if (player != null)
        {
            // 플레이어 방향으로 이동
            Vector3 direction = (player.position - transform.position).normalized;
            transform.position += direction * speed * Time.deltaTime;
            
            // 플레이어를 바라보도록 회전
            transform.LookAt(player);
        }
    }

    /// <summary>
    /// 충돌 처리
    /// - 플레이어와 충돌 시 데미지 주고 자폭
    /// - 총알과 충돌 시 데미지 받음
    /// </summary>
    private void OnCollisionEnter(Collision collision)
    {
        // 플레이어와 충돌 시
        if (collision.gameObject.CompareTag("Player"))
        {
            // 플레이어에게 데미지
            PlayerController playerController = collision.gameObject.GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.TakeDamage(damage);
                Debug.Log($"[Enemy] 플레이어에게 {damage} 데미지!");
            }

            // 공격 사운드 재생
            if (attackSound != null && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(attackSound, transform.position);
            }

            // 자폭 (적 제거)
            Die();
        }
    }

    /// <summary>
    /// 데미지 받기 (총알에 맞았을 때 호출)
    /// </summary>
    /// <param name="damageAmount">받을 데미지 양</param>
    public void TakeDamage(int damageAmount)
    {
        health -= damageAmount;
        Debug.Log($"[Enemy] {damageAmount} 데미지 받음! 남은 체력: {health}");
        
        if (health <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// 적 사망 처리
    /// - 폭발 파티클 생성
    /// - 사망 사운드 재생
    /// - 점수 증가
    /// - 오브젝트 제거
    /// </summary>
    private void Die()
    {
        // 폭발 파티클 생성
        if (deathVFX != null)
        {
            Instantiate(deathVFX, transform.position, Quaternion.identity);
        }

        // 사망 사운드 재생 (3D 사운드)
        if (deathSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(deathSound, transform.position);
            
            // 접근성: 청각 장애 지원 시각 효과
            SoundManager.Instance.TriggerAccessibilityVisualCue();
        }

        // 점수 증가
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scoreValue);
        }

        Debug.Log("[Enemy] 사망!");
        
        // 적 오브젝트 제거
        Destroy(gameObject);
    }
}
