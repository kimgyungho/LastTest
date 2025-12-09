using UnityEngine;

/// <summary>
/// 총알 동작 스크립트
/// - 일정 시간 후 자동 제거
/// - 적과 충돌 시 데미지 및 총알 제거
/// - 벽/장애물과 충돌 시 총알 제거
/// </summary>
public class Bullet : MonoBehaviour
{
    [Header("=== 총알 설정 (Bullet Settings) ===")]
    [Tooltip("총알이 주는 데미지")]
    public int damage = 10;
    
    [Tooltip("총알의 수명 (초 단위, 자동 제거)")]
    public float lifetime = 3f;
    
    [Tooltip("충돌 시 생성할 이펙트 (선택 사항)")]
    public GameObject hitEffect;

    /// <summary>
    /// 초기화: 일정 시간 후 자동 제거
    /// </summary>
    private void Start()
    {
        // lifetime 초 후 자동으로 총알 제거
        Destroy(gameObject, lifetime);
    }

    /// <summary>
    /// 충돌 처리
    /// - 적과 충돌 시 데미지 주고 총알 제거
    /// - 벽/장애물과 충돌 시 총알 제거
    /// </summary>
    private void OnCollisionEnter(Collision collision)
    {
        // 적과 충돌 시
        if (collision.gameObject.CompareTag("Enemy"))
        {
            // 적에게 데미지 전달
            EnemyController enemy = collision.gameObject.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                Debug.Log($"[Bullet] 적 {collision.gameObject.name}에게 {damage} 데미지!");
            }
        }

        // 충돌 이펙트 생성 (선택 사항)
        if (hitEffect != null)
        {
            Instantiate(hitEffect, transform.position, Quaternion.identity);
        }

        // 총알 제거 (어떤 물체와 충돌해도 제거)
        Destroy(gameObject);
    }
}
