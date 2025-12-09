using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// 사운드 매니저
/// - Audio Mixer 제어 (BGM/SFX 그룹 관리)
/// - 3D 사운드 재생 with Pitch 변조
/// - 접근성 지원: 청각 장애인을 위한 시각적 효과
/// - 체력 낮을 때 Lowpass 필터 적용 (Audio Snapshot)
/// </summary>
public class SoundManager : MonoBehaviour
{
    // 싱글톤 패턴
    public static SoundManager Instance;

    [Header("=== Audio Mixer 설정 ===")]
    [Tooltip("Audio Mixer 참조")]
    public AudioMixer audioMixer;
    
    [Tooltip("SFX (효과음) 그룹")]
    public AudioMixerGroup sfxGroup;
    
    [Tooltip("BGM (배경음악) 그룹")]
    public AudioMixerGroup bgmGroup;

    [Header("=== 접근성 설정 (Accessibility) ===")]
    [Tooltip("피격/폭발 시 표시할 텍스트 (예: 'HIT!', 'BANG!')")]
    public TMP_Text hitText;
    
    [Tooltip("피격/폭발 시 화면에 깜빡일 이미지 (빨간 플래시)")]
    public Image hitFlashImage;

    /// <summary>
    /// 싱글톤 초기화
    /// </summary>
    private void Awake()
    {
        if (Instance == null) 
            Instance = this;
        else 
            Destroy(gameObject);
    }

    /// <summary>
    /// 3D 사운드 재생 with Pitch 변조
    /// - 특정 위치에서 사운드 재생
    /// - Pitch를 랜덤하게 변화시켜 단조로움 방지
    /// - Spatial Blend = 1.0 (완전한 3D 사운드)
    /// </summary>
    /// <param name="clip">재생할 AudioClip</param>
    /// <param name="position">재생 위치 (월드 좌표)</param>
    public void PlaySFX(AudioClip clip, Vector3 position)
    {
        if (clip == null) 
        {
            Debug.LogWarning("[SoundManager] AudioClip이 null입니다!");
            return;
        }

        // 임시 GameObject 생성 (사운드 재생용)
        GameObject tempAudio = new GameObject("TempAudio_" + clip.name);
        tempAudio.transform.position = position;
        
        // AudioSource 컴포넌트 추가 및 설정
        AudioSource source = tempAudio.AddComponent<AudioSource>();
        source.clip = clip;
        source.outputAudioMixerGroup = sfxGroup; // SFX 그룹으로 출력
        source.spatialBlend = 1.0f;              // 3D 사운드 (1.0 = 완전 3D, 0.0 = 2D)
        source.pitch = Random.Range(0.9f, 1.1f); // Pitch 랜덤 변조 (0.9 ~ 1.1)
        source.minDistance = 5f;
        source.maxDistance = 30f;
        source.rolloffMode = AudioRolloffMode.Linear;
        
        // 재생
        source.Play();
        
        // 클립 재생 완료 후 오브젝트 자동 제거
        Destroy(tempAudio, clip.length + 0.1f);
        
        Debug.Log($"[SoundManager] 3D 사운드 재생: {clip.name} at {position}");
    }

    /// <summary>
    /// Audio Mixer 볼륨 조절
    /// - 슬라이더 값(0~1)을 데시벨(-80~0)로 변환
    /// </summary>
    /// <param name="parameterName">Audio Mixer 파라미터 이름 (예: "BGMVolume", "SFXVolume")</param>
    /// <param name="volume">볼륨 값 (0.0001 ~ 1.0)</param>
    public void SetVolume(string parameterName, float volume)
    {
        // 로그 스케일로 데시벨 변환 (Log10)
        float db = Mathf.Log10(Mathf.Clamp(volume, 0.0001f, 1f)) * 20;
        audioMixer.SetFloat(parameterName, db);
        
        Debug.Log($"[SoundManager] {parameterName} 볼륨 설정: {db:F2} dB");
    }

    /// <summary>
    /// 전역 음소거 토글
    /// </summary>
    /// <param name="isMuted">음소거 여부</param>
    public void ToggleMute(bool isMuted)
    {
        AudioListener.volume = isMuted ? 0f : 1f;
        Debug.Log($"[SoundManager] 음소거: {isMuted}");
    }

    /// <summary>
    /// [접근성] 청각 장애인을 위한 시각적 효과
    /// - 피격/폭발음 발생 시 화면에 텍스트 표시
    /// - 화면 플래시 효과
    /// </summary>
    public void TriggerAccessibilityVisualCue()
    {
        if (hitText != null) 
            StartCoroutine(ShowHitText());
        
        if (hitFlashImage != null) 
            StartCoroutine(FlashScreen());
    }

    /// <summary>
    /// [코루틴] "HIT!" 텍스트 표시 (0.5초간)
    /// </summary>
    private IEnumerator ShowHitText()
    {
        hitText.gameObject.SetActive(true);
        hitText.text = "BANG!"; // 또는 "HIT!", "BOOM!" 등
        hitText.color = Color.red;
        
        yield return new WaitForSeconds(0.5f);
        
        hitText.gameObject.SetActive(false);
    }

    /// <summary>
    /// [코루틴] 화면 빨간 플래시 효과 (0.1초간)
    /// </summary>
    private IEnumerator FlashScreen()
    {
        hitFlashImage.gameObject.SetActive(true);
        Color flashColor = hitFlashImage.color;
        flashColor.a = 0.4f; // 투명도 40%
        hitFlashImage.color = flashColor;
        
        yield return new WaitForSeconds(0.15f);
        
        hitFlashImage.gameObject.SetActive(false);
    }
}
