using UnityEngine;
using UnityEngine.VFX; // VFX Graph 사용

/// <summary>
/// 플레이어 제어 스크립트
/// - WASD/화살표 키 이동 (Movement)
/// - 마우스 포인터 방향 회전 (Rotation)
/// - 마우스 클릭으로 총알 발사 (Shooting)
/// - 애니메이션 트리거 (Animation Trigger)
/// - VFX Graph 충격파 발동 (Shockwave VFX)
/// - 3D 사운드 재생 with Pitch 변조 (Audio)
/// - 파티클 시스템 (Muzzle Flash)
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("=== 이동 설정 (Movement Settings) ===")]
    [Tooltip("플레이어 이동 속도")]
    public float moveSpeed = 5f;

    [Header("=== 총알 발사 설정 (Shooting Settings) ===")]
    [Tooltip("총알 Prefab (Capsule)")]
    public GameObject bulletPrefab;
    
    [Tooltip("총알 발사 위치 (Transform)")]
    public Transform firePoint;
    
    [Tooltip("총알 속도")]
    public float bulletSpeed = 20f;
    
    [Tooltip("발사 간격 (초)")]
    public float fireRate = 0.2f;
    private float nextFireTime = 0f;

    [Header("=== 애니메이션 설정 (Animation Settings) ===")]
    public Animator animator;
    
    [Tooltip("이동 중인지 파라미터 (Bool)")]
    public string isMovingParam = "IsMoving";
    
    [Tooltip("발사 트리거 파라미터 (Trigger)")]
    public string shootTriggerParam = "Shoot";
    
    [Tooltip("피격 트리거 파라미터 (Trigger)")]
    public string onHitParam = "OnHit";

    [Header("=== VFX 설정 (VFX Settings) ===")]
    [Tooltip("충격파 효과 VFX Graph (Space 키로 발동)")]
    public VisualEffect shockwaveVFX;
    
    [Tooltip("충격파 범위 (적을 밀어내는 반경)")]
    public float shockwaveRadius = 10f;
    
    [Tooltip("충격파 넘어뜨리기 힘")]
    public float shockwaveForce = 500f;

    [Header("=== 파티클 시스템 (Particle System) ===")]
    [Tooltip("총구 화염 파티클 Prefab (Muzzle Flash)")]
    public GameObject muzzleFlashPrefab;

    [Header("=== 오디오 설정 (Audio Settings) ===")]
    [Tooltip("총소리 AudioClip")]
    public AudioClip shootSound;
    
    [Tooltip("충격파 소리 AudioClip")]
    public AudioClip shockwaveSound;

    // 내부 변수
    private Rigidbody rb;
    private Vector3 movement;
    private Camera mainCamera;

    /// <summary>
    /// 초기화: 컴포넌트 참조 가져오기
    /// </summary>
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        mainCamera = Camera.main;
        
        // Animator 자동 할당 (자식 오브젝트에서 찾기)
        if (animator == null) 
            animator = GetComponentInChildren<Animator>();
        
        // VFX Graph 자동 할당
        if (shockwaveVFX == null) 
            shockwaveVFX = GetComponentInChildren<VisualEffect>();
        
        // Muzzle Flash는 Prefab이므로 자동 할당 제거

        // FirePoint가 없으면 플레이어 위치 사용
        if (firePoint == null)
            firePoint = transform;
    }

    /// <summary>
    /// 매 프레임 업데이트
    /// - 키보드 이동 입력 (WASD/화살표)
    /// - 마우스 포인터 방향 회전
    /// - 마우스 클릭 총알 발사
    /// - Space 키 VFX 충격파 발동
    /// - 애니메이션 파라미터 설정
    /// </summary>
    private void Update()
    {
        // ========== 키보드 입력 처리 ==========
        float moveX = Input.GetAxisRaw("Horizontal"); // A/D 또는 좌/우 화살표
        float moveZ = Input.GetAxisRaw("Vertical");   // W/S 또는 상/하 화살표

        movement = new Vector3(moveX, 0f, moveZ).normalized; // 대각선 속도 보정

        // ========== 애니메이션 제어 ==========
        bool isMoving = movement.magnitude > 0.1f;
        if (animator != null)
        {
            animator.SetBool(isMovingParam, isMoving);
        }

        // ========== 마우스 포인터 방향으로 회전 ==========
        RotateTowardsMouse();

        // ========== 마우스 왼쪽 버튼으로 총알 발사 ==========
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime) // 연속 발사
        {
            Shoot();
            nextFireTime = Time.time + fireRate; // 발사 간격 설정
        }

        // ========== Space 키로 VFX 충격파 발동 ==========
        if (Input.GetKeyDown(KeyCode.Space))
        {
            FireShockwave();
        }

        // ========== 테스트: K 키로 자기 데미지 ==========
        if (Input.GetKeyDown(KeyCode.K))
        {
            TakeDamage(10);
        }
    }

    /// <summary>
    /// 물리 기반 이동 (FixedUpdate에서 호출)
    /// </summary>
    private void FixedUpdate()
    {
        // Rigidbody를 사용한 부드러운 이동
        rb.MovePosition(rb.position + movement * moveSpeed * Time.fixedDeltaTime);
    }

    /// <summary>
    /// 마우스 포인터 방향으로 플레이어 회전
    /// - Ray를 사용하여 마우스 위치를 3D 공간에 투영
    /// </summary>
    private void RotateTowardsMouse()
    {
        if (mainCamera == null) return;

        // 마우스 스크린 좌표에서 Ray 생성
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, transform.position);

        // Ray가 바닥 평면과 부딪하는 지점 계산
        if (groundPlane.Raycast(ray, out float distance))
        {
            Vector3 targetPoint = ray.GetPoint(distance);
            Vector3 direction = (targetPoint - transform.position).normalized;
            direction.y = 0; // Y축 회전 방지

            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 15f);
            }
        }
    }

    /// <summary>
    /// 총알 발사 메서드
    /// - Bullet Prefab 생성
    /// - 애니메이션 트리거 (Shoot)
    /// - 파티클 시스템 재생 (Muzzle Flash)
    /// - 3D 사운드 with Pitch 변조
    /// </summary>
    private void Shoot()
    {
        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogWarning("총알 Prefab 또는 FirePoint가 할당되지 않았습니다!");
            return;
        }

        // 총알 생성
        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
        Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
        
        if (bulletRb != null)
        {
            bulletRb.linearVelocity = firePoint.forward * bulletSpeed; // 앞으로 발사
        }

        // 애니메이션 트리거 발동 (Shoot 파라미터)
        if (animator != null)
        {
            animator.SetTrigger(shootTriggerParam);
        }

        // Muzzle Flash 파티클 생성 및 재생
        if (muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(muzzleFlashPrefab, firePoint.position, firePoint.rotation);
            Destroy(flash, 1f); // 1초 후 자동 제거
        }

        // 3D 사운드 재생 with Pitch 변조
        if (shootSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(shootSound, transform.position);
        }

        Debug.Log("총알 발사!");
    }

    /// <summary>
    /// VFX Graph 충격파 발동 (Space 키)
    /// - 주변 적들을 밀어내는 효과
    /// - Physics.OverlapSphere로 범위 내 적 탐지
    /// - Rigidbody.AddExplosionForce로 넘어뜨리기
    /// </summary>
    private void FireShockwave()
    {
        Debug.Log("FireShockwave 호출! (Space 키)");
        
        // VFX Graph 재생
        if (shockwaveVFX != null)
        {
            shockwaveVFX.Play();
            Debug.Log("VFX Graph 충격파 재생!");
        }
        else
        {
            Debug.LogWarning("shockwaveVFX가 할당되지 않았습니다.");
        }

        // 주변 적 탐지 및 넘어뜨리기
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, shockwaveRadius);
        foreach (Collider col in hitColliders)
        {
            // "Enemy" 태그를 가진 오브젝트 처리
            if (col.CompareTag("Enemy"))
            {
                Rigidbody enemyRb = col.GetComponent<Rigidbody>();
                if (enemyRb != null)
                {
                    // 폭발력 적용 (플레이어 위치에서 방사형으로)
                    enemyRb.AddExplosionForce(shockwaveForce, transform.position, shockwaveRadius);
                    Debug.Log($"적 {col.name}을 밀어냄!");
                }
            }
        }

        // 충격파 사운드 재생
        if (shockwaveSound != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(shockwaveSound, transform.position);
        }
    }

    /// <summary>
    /// 플레이어 피격 시 호출
    /// - 애니메이션 트리거 (OnHit)
    /// - GameManager에 데미지 전달
    /// </summary>
    /// <param name="damageAmount">받을 데미지 양</param>
    public void TakeDamage(int damageAmount)
    {
        // 피격 애니메이션 트리거
        if (animator != null)
        {
            animator.SetTrigger(onHitParam);
        }
        
        // GameManager에 데미지 전달
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TakeDamage(damageAmount);
        }
        
        Debug.Log($"플레이어 {damageAmount} 데미지 받음!");
    }
}
