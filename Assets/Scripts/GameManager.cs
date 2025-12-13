using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro 사용
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal; // URP를 위한 네임스페이스 (VFX Graph 지원)
using Unity.Cinemachine; // Cinemachine 3.x
using UnityEngine.Audio; // Audio Mixer 사용

/// <summary>
/// 게임 전체를 관리하는 핵심 매니저 클래스
/// - 씬 관리 (Scene Management)
/// - 점수 및 체력 시스템 (Score & Health System)
/// - UI 업데이트 (UI Updates)
/// - 오디오 믹서 제어 (Audio Mixer Control)
/// - 포스트 프로세싱 제어 (Post-processing Control)
/// - 시네머신 카메라 제어 (Cinemachine Control)
/// </summary>
public class GameManager : MonoBehaviour
{
    // 싱글톤 패턴: 게임 내 하나의 인스턴스만 존재
    public static GameManager Instance;

    [Header("=== 게임 설정 (Game Settings) ===")]
    public int maxHealth = 100;          // 플레이어 최대 체력
    private int currentHealth;            // 현재 체력
    private int score = 0;                // 현재 점수

    [Header("=== UI 참조 (UI References) ===")]
    public TMP_Text scoreText;            // 점수 텍스트
    public TMP_Text healthText;           // 체력 텍스트
    public Slider healthSlider;           // 체력바 슬라이더 (추가)
    public GameObject settingsPanel;      // 설정 패널 (ESC 키로 토글)
    public GameObject gameOverPanel;      // 게임 오버 패널
    
    [Header("=== 포스트 프로세싱 (Post-processing) ===")]
    public Volume globalVolume;           // URP Global Volume 참조
    private Vignette vignette;            // Vignette 효과 (피격 시 붉은 가장자리)
    private ColorAdjustments colorAdjustments; // 색감 조정

    [Header("=== 카메라 설정 (Camera Settings) ===")]
    [Tooltip("체력이 낮을 때 전환될 CloseUp Cinemachine Camera")]
    public CinemachineCamera closeUpCamera;     // 저체력 시 클로즈업 카메라
    
    [Tooltip("충격파 효과를 위한 Impulse Source")]
    public CinemachineImpulseSource impulseSource; // 피격 시 화면 흔들림

    [Header("=== 오디오 믹서 설정 (Audio Mixer Settings) ===")]
    public AudioMixer audioMixer;         // Audio Mixer 참조
    
    [Tooltip("체력이 낮을 때 전환될 Snapshot (소리가 먹먹해짐)")]
    public AudioMixerSnapshot normalSnapshot;    // 일반 상태 스냅샷
    public AudioMixerSnapshot lowHealthSnapshot; // 저체력 상태 스냅샷 (Lowpass 적용)

    [Header("=== 설정 UI (Settings UI) ===")]
    public Slider bgmVolumeSlider;        // BGM 볼륨 조절 슬라이더
    public Slider sfxVolumeSlider;        // SFX 볼륨 조절 슬라이더
    public Toggle muteToggle;             // 음소거 토글

    private bool isGamePaused = false;    // 게임 일시정지 상태
    private bool isLowHealth = false;     // 저체력 상태 플래그

    /// <summary>
    /// 싱글톤 초기화: 게임 내 하나의 GameManager만 존재하도록 보장
    /// </summary>
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// 게임 시작 시 초기화
    /// - 체력 초기화
    /// - UI 초기화
    /// - 포스트 프로세싱 참조 가져오기
    /// - 설정 UI 리스너 등록
    /// </summary>
    private void Start()
    {
        // 체력 초기화
        currentHealth = maxHealth;
        UpdateUI();
        
        // 패널 초기 비활성화
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // BGM 볼륨 슬라이더 리스너 등록
        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.value = 0.8f; // 기본값
            bgmVolumeSlider.onValueChanged.AddListener((val) => 
            {
                // Audio Mixer의 BGMVolume 파라미터 조절 (데시벨 변환)
                float db = Mathf.Log10(Mathf.Clamp(val, 0.0001f, 1f)) * 20;
                audioMixer.SetFloat("BGMVolume", db);
            });
        }

        // SFX 볼륨 슬라이더 리스너 등록
        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.value = 0.8f; // 기본값
            sfxVolumeSlider.onValueChanged.AddListener((val) => 
            {
                // Audio Mixer의 SFXVolume 파라미터 조절
                float db = Mathf.Log10(Mathf.Clamp(val, 0.0001f, 1f)) * 20;
                audioMixer.SetFloat("SFXVolume", db);
            });
        }

        // 음소거 토글 리스너 등록
        if (muteToggle != null)
        {
            muteToggle.onValueChanged.AddListener((val) =>
            {
                AudioListener.volume = val ? 0f : 1f; // 전역 음소거
            });
        }

        // Global Volume에서 포스트 프로세싱 효과 참조 가져오기
        if (globalVolume != null)
        {
            // Vignette (비네팅) 효과 가져오기 - 피격 시 화면 가장자리 어둡게
            if (globalVolume.profile.TryGet(out Vignette v))
            {
                vignette = v;
            }
            
            // Color Adjustments 효과 가져오기 - 전체 색감 조정
            if (globalVolume.profile.TryGet(out ColorAdjustments ca))
            {
                colorAdjustments = ca;
            }
        }
        
        // 초기 스냅샷 설정 (일반 상태)
        if (normalSnapshot != null)
        {
            normalSnapshot.TransitionTo(0.1f);
        }
    }

    /// <summary>
    /// 매 프레임 업데이트
    /// - ESC 키 입력 감지 (설정 패널 토글)
    /// </summary>
    private void Update()
    {
        // ESC 키로 설정 패널 열기/닫기
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleSettings();
        }
    }

    /// <summary>
    /// 점수 추가 (적 처치 시 호출)
    /// </summary>
    /// <param name="amount">추가할 점수</param>
    public void AddScore(int amount)
    {
        score += amount;
        UpdateUI();
        
        Debug.Log($"점수 획득: +{amount}, 총 점수: {score}");
    }

    /// <summary>
    /// 플레이어가 데미지를 받을 때 호출
    /// - 체력 감소
    /// - UI 업데이트
    /// - 청각 장애 지원 시각 효과 (Accessibility)
    /// - 카메라 전환 (저체력 시)
    /// - 오디오 스냅샷 전환 (저체력 시 소리 먹먹하게)
    /// - Vignette 효과 (화면 붉은 가장자리)
    /// - 시네머신 Impulse (화면 흔들림)
    /// </summary>
    /// <param name="amount">받을 데미지 양</param>
    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            GameOver();
        }
        UpdateUI();

        // ========== [접근성] 청각 장애 지원 시각 효과 ==========
        // 피격 시 "HIT!" 텍스트 표시 및 화면 깜빡임
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.TriggerAccessibilityVisualCue();
        }

        // ========== [카메라] 저체력 시 CloseUp 카메라로 전환 ==========
        // Cinemachine Virtual Camera의 Priority를 조절하여 카메라 전환
        if (closeUpCamera != null)
        {
            // 체력이 30% 이하일 때 CloseUp 카메라 우선순위 상승
            if (currentHealth <= maxHealth * 0.3f)
            {
                closeUpCamera.Priority = 20; // 기본 카메라(10)보다 높게 설정
            }
            else
            {
                closeUpCamera.Priority = 0; // 기본 카메라가 활성화되도록 낮게 설정
            }
        }

        // ========== [오디오] 저체력 시 Audio Mixer Snapshot 전환 ==========
        // Lowpass 필터를 적용하여 소리가 먹먹하게 들리도록 함
        float healthPercent = (float)currentHealth / maxHealth;
        
        if (healthPercent <= 0.3f && !isLowHealth)
        {
            // 저체력 스냅샷으로 전환 (0.5초에 걸쳐 부드럽게)
            if (lowHealthSnapshot != null)
            {
                lowHealthSnapshot.TransitionTo(0.5f);
                isLowHealth = true;
                Debug.Log("[Audio] 저체력 스냅샷 활성화 (Lowpass 효과)");
            }
        }
        else if (healthPercent > 0.3f && isLowHealth)
        {
            // 일반 스냅샷으로 복귀
            if (normalSnapshot != null)
            {
                normalSnapshot.TransitionTo(0.5f);
                isLowHealth = false;
                Debug.Log("[Audio] 일반 스냅샷 복귀");
            }
        }

        // ========== [포스트 프로세싱] Vignette 펄스 효과 ==========
        // 피격 시 화면 가장자리가 붉게 깜빡임
        if (vignette != null)
        {
            StopAllCoroutines(); // 이전 코루틴 정지 (중복 방지)
            StartCoroutine(PulseVignette());
        }
        
        // ========== [카메라] Cinemachine Impulse (화면 흔들림) ==========
        // 피격 시 카메라가 흔들리는 효과
        if (impulseSource != null)
        {
            impulseSource.GenerateImpulse();
            Debug.Log("[Camera] 화면 흔들림 효과 발동");
        }
    }

    /// <summary>
    /// [코루틴] Vignette 펄스 효과
    /// 피격 시 화면 가장자리가 어두워졌다가 원래대로 돌아옴
    /// </summary>
    private System.Collections.IEnumerator PulseVignette()
    {
        float originalIntensity = 0.2f; // 기본 강도
        float targetIntensity = 0.6f;   // 피격 시 강도 (더 어둡게)
        float duration = 0.15f;          // 페이드 인 지속 시간

        // Vignette 색상을 붉게 변경 (피격 효과)
        if (vignette != null)
        {
            vignette.color.value = Color.red;
        }

        // 페이드 인: 서서히 어두워짐
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / duration;
            vignette.intensity.value = Mathf.Lerp(originalIntensity, targetIntensity, t);
            yield return null;
        }

        // 페이드 아웃: 원래대로 복귀
        t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / duration;
            vignette.intensity.value = Mathf.Lerp(targetIntensity, originalIntensity, t);
            yield return null;
        }
        
        // 원래 강도로 복귀
        vignette.intensity.value = originalIntensity;
    }

    /// <summary>
    /// UI 업데이트 (점수, 체력 텍스트 및 체력바)
    /// </summary>
    private void UpdateUI()
    {
        // 점수 텍스트 업데이트
        if (scoreText != null) 
            scoreText.text = "Score: " + score;
        
        // 체력 텍스트 업데이트
        if (healthText != null) 
            healthText.text = "Health: " + currentHealth + " / " + maxHealth;
        
        // 체력바 슬라이더 업데이트 (0~1 비율)
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }

    /// <summary>
    /// 설정 패널 토글 (ESC 키 또는 버튼 클릭)
    /// - 게임 일시정지/재개
    /// - Time.timeScale 조절
    /// </summary>
    public void ToggleSettings()
    {
        isGamePaused = !isGamePaused;
        if (settingsPanel != null) 
            settingsPanel.SetActive(isGamePaused);
        
        // 게임 시간 정지/재개 (0 = 정지, 1 = 정상 속도)
        Time.timeScale = isGamePaused ? 0f : 1f;
    }

    /// <summary>
    /// 게임 오버 처리
    /// - 게임 오버 패널 표시
    /// - 게임 시간 정지
    /// </summary>
    public void GameOver()
    {
        if (gameOverPanel != null) 
            gameOverPanel.SetActive(true);
        
        Time.timeScale = 0f; // 게임 정지
        Debug.Log("[Game Over] 최종 점수: " + score);
    }

    /// <summary>
    /// 게임 재시작 (버튼 클릭 시)
    /// - 현재 씬을 다시 로드
    /// </summary>
    public void RestartGame()
    {
        Time.timeScale = 1f; // 게임 시간 정상화
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoTitle()
    {
        Time.timeScale = 1f; // 게임 시간 정상화
        SceneManager.LoadScene("TitleScene");
    }

    /// <summary>
    /// 게임 종료 (버튼 클릭 시)
    /// - 빌드된 게임에서만 작동
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("게임 종료");
        Application.Quit();
    }
}
