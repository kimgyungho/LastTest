using UnityEngine;

/// <summary>
/// 카메라 투영 모드 전환 스크립트
/// - P 키를 눌러 Perspective(원근)/Orthographic(직교) 전환
/// - 수업 내용 반영: 실시간 카메라 투영 변경
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("=== 카메라 설정 (Camera Settings) ===")]
    [Tooltip("제어할 메인 카메라 (없으면 자동 할당)")]
    public Camera mainCamera;
    
    [Tooltip("Orthographic 모드일 때 사용할 크기")]
    public float orthoSize = 5f;
    
    [Tooltip("Perspective 모드일 때 사용할 FOV (Field of View)")]
    public float perspectiveFOV = 60f;

    private bool isOrthographic = false; // 현재 Orthographic 모드인지 여부

    /// <summary>
    /// 초기화: 카메라 참조 및 초기 투영 설정
    /// </summary>
    private void Start()
    {
        // 메인 카메라 자동 할당
        if (mainCamera == null) 
            mainCamera = Camera.main;
        
        // 카메라 초기화 (기본은 Perspective)
        UpdateProjection();
        
        Debug.Log("[Camera] 카메라 컨트롤러 초기화 완료. P 키로 투영 모드 전환 가능.");
    }

    /// <summary>
    /// 매 프레임 업데이트
    /// - P 키 입력 감지 및 투영 모드 전환
    /// </summary>
    private void Update()
    {
        // P 키를 누르면 Perspective/Orthographic 전환
        if (Input.GetKeyDown(KeyCode.P))
        {
            isOrthographic = !isOrthographic; // 토글
            UpdateProjection();
            
            string mode = isOrthographic ? "Orthographic (직교)" : "Perspective (원근)";
            Debug.Log($"[Camera] 투영 모드 전환: {mode}");
        }
    }

    /// <summary>
    /// 카메라 투영 모드 업데이트
    /// - Orthographic: 2D 게임 느낌, 원근감 없음
    /// - Perspective: 3D 게임 느낌, 원근감 있음
    /// </summary>
    private void UpdateProjection()
    {
        if (mainCamera == null) return;

        if (isOrthographic)
        {
            // Orthographic 모드로 전환
            mainCamera.orthographic = true;
            mainCamera.orthographicSize = orthoSize;
        }
        else
        {
            // Perspective 모드로 전환
            mainCamera.orthographic = false;
            mainCamera.fieldOfView = perspectiveFOV;
        }
    }
}
