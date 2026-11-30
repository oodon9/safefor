using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class CprSpotPractice : MonoBehaviour, IPointerClickHandler
{
    [Header("기본 UI 연결")]
    public GameObject cprCanvas;              // 완료 후 닫을 CprPracticeCanvas
    public RectTransform targetZone;          // 명치 타겟 기준 위치
    public RectTransform shrinkRing;          // 시간이 갈수록 작아지는 링/원
    public RectTransform handCursor;          // 마우스를 따라다닐 손 이미지(Raycast Target 해제 권장)
    public TextMeshProUGUI guideText;         // 상단 안내 및 카운트 문구

    [Header("연출 UI & 사운드 연결 (선택)")]
    public RectTransform pulseRing;           // 클릭 성공 시 퍼져나가는 파동 이미지(Raycast Target 해제 권장)
    public TextMeshProUGUI feedbackText;      // 클릭/놓침 시 띄울 짧은 피드백 문구(Raycast Target 해제 권장)
    public Image progressFill;                // 30회 진행도 게이지 바(Image Type: Filled 권장)
    public AudioSource audioSource;           // 효과음 재생용 AudioSource
    public AudioClip hitClip;                 // 명치 클릭 성공 효과음
    public AudioClip missClip;                // 위치 이탈 또는 놓침 효과음
    public AudioClip clearClip;               // 30회 완료 효과음

    [Header("게임 규칙")]
    public int targetCount = 30;              // 완료 목표 횟수(기본 30회)
    public float shrinkDuration = 2.0f;       // 1회 축소 시간(초)
    public float startScale = 1.5f;           // 시작 크기 배율
    public float minScale = 0.35f;            // 최소 크기 배율
    public float clickRadius = 90f;           // 명치 기준 클릭 인정 반경(픽셀)
    public float closeDelay = 1.2f;           // 30회 완료 후 화면 닫기 대기 시간(초)

    [Header("색상 및 모션 연출")]
    public Color safeColor = new Color(0.25f, 0.9f, 0.55f, 0.9f);     // 여유 있을 때 색
    public Color warningColor = new Color(1f, 0.8f, 0.2f, 0.95f);     // 절반 이하일 때 색
    public Color dangerColor = new Color(1f, 0.3f, 0.3f, 1f);         // 마감 임박 색
    public float pressPunchScale = 0.65f;     // 클릭 시 손 커서가 눌리는 배율
    public float pulseStartScale = 0.75f;     // 파동 시작 배율
    public float pulseEndScale = 2.6f;        // 파동 끝 배율
    public float pulseDuration = 0.35f;       // 파동 재생 시간(초)

    private Image shrinkRingImage;
    private Image pulseRingImage;
    private Vector3 baseHandScale = Vector3.one;
    private Vector3 baseFeedbackScale = Vector3.one;

    private int currentCount = 0;
    private float elapsed = 0f;
    private bool isCleared = false;
    private bool isFinished = false;

    private Coroutine handPressRoutine;
    private Coroutine pulseRoutine;
    private Coroutine feedbackRoutine;
    private Coroutine finishRoutine;

    void Awake()
    {
        if (shrinkRing != null)
            shrinkRingImage = shrinkRing.GetComponent<Image>();

        if (pulseRing != null)
        {
            pulseRingImage = pulseRing.GetComponent<Image>();
            pulseRing.gameObject.SetActive(false);
        }

        if (handCursor != null)
            baseHandScale = handCursor.localScale;

        if (feedbackText != null)
        {
            baseFeedbackScale = feedbackText.rectTransform.localScale;
            feedbackText.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        ResetMiniGame();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        ResetVisualStates();
    }

    private void ResetVisualStates()
    {
        if (handCursor != null)
            handCursor.localScale = baseHandScale;
        if (pulseRing != null)
            pulseRing.gameObject.SetActive(false);
        if (feedbackText != null)
        {
            feedbackText.rectTransform.localScale = baseFeedbackScale;
            feedbackText.gameObject.SetActive(false);
        }
    }

    public void ResetMiniGame()
    {
        StopAllCoroutines();
        ResetVisualStates();

        currentCount = 0;
        isCleared = false;
        isFinished = false;
        elapsed = 0f;

        ApplyShrinkState(startScale, 0f);
        UpdateProgressUI();
        UpdateGuideText("링이 작아지기 전에 가슴 중앙(명치)을 클릭하세요!");
    }

    void Update()
    {
        if (handCursor != null && Mouse.current != null)
        {
            handCursor.position = Mouse.current.position.ReadValue();
        }

        if (isCleared || isFinished) return;

        elapsed += Time.deltaTime;
        float t = shrinkDuration > 0f ? Mathf.Clamp01(elapsed / shrinkDuration) : 1f;
        float currentScale = Mathf.Lerp(startScale, minScale, t);
        ApplyShrinkState(currentScale, t);

        if (t >= 1f)
        {
            elapsed = 0f;
            ApplyShrinkState(startScale, 0f);
            PlayClip(missClip);
            ShowFeedback("TOO SLOW!", dangerColor);
            UpdateGuideText("놓쳤어요! 링이 줄어들기 전에 다시 클릭하세요!");
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isCleared || isFinished || targetZone == null) return;

        PlayHandPress();

        float dist = Vector2.Distance(eventData.position, targetZone.position);
        if (dist <= clickRadius)
        {
            currentCount++;
            elapsed = 0f;

            PlayPulseEffect();
            ApplyShrinkState(startScale, 0f);
            UpdateProgressUI();

            if (currentCount >= targetCount)
            {
                isCleared = true;
                PlayClip(clearClip != null ? clearClip : hitClip);
                ShowFeedback("COMPLETE!", safeColor);
                UpdateGuideText("30회 압박 완료! 잠시 후 현장으로 돌아갑니다.");
                finishRoutine = StartCoroutine(FinishPracticeRoutine());
            }
            else
            {
                PlayClip(hitClip);
                ShowFeedback("GOOD!", safeColor);
                UpdateGuideText("정확한 위치입니다! 계속 리듬에 맞춰 누르세요.");
            }
        }
        else
        {
            PlayClip(missClip);
            ShowFeedback("MISS!", warningColor);
            UpdateGuideText("명치 위치에서 조금 벗어났어요! 가슴 중앙을 클릭하세요.");
        }
    }

    private void ApplyShrinkState(float scaleValue, float progressT)
    {
        if (shrinkRing != null)
        {
            shrinkRing.localScale = Vector3.one * scaleValue;
        }
        else if (targetZone != null)
        {
            targetZone.localScale = Vector3.one * scaleValue;
        }

        if (shrinkRingImage != null)
        {
            if (progressT < 0.5f)
                shrinkRingImage.color = Color.Lerp(safeColor, warningColor, progressT * 2f);
            else
                shrinkRingImage.color = Color.Lerp(warningColor, dangerColor, (progressT - 0.5f) * 2f);
        }
    }

    private void PlayHandPress()
    {
        if (handCursor == null) return;
        if (handPressRoutine != null) StopCoroutine(handPressRoutine);
        handPressRoutine = StartCoroutine(HandPressCoroutine());
    }

    private IEnumerator HandPressCoroutine()
    {
        Vector3 downScale = baseHandScale * pressPunchScale;
        float halfTime = 0.08f;
        float timer = 0f;

        while (timer < halfTime)
        {
            timer += Time.deltaTime;
            handCursor.localScale = Vector3.Lerp(baseHandScale, downScale, timer / halfTime);
            yield return null;
        }

        timer = 0f;
        while (timer < halfTime)
        {
            timer += Time.deltaTime;
            handCursor.localScale = Vector3.Lerp(downScale, baseHandScale, timer / halfTime);
            yield return null;
        }

        handCursor.localScale = baseHandScale;
        handPressRoutine = null;
    }

    private void PlayPulseEffect()
    {
        if (pulseRing == null) return;
        if (pulseRoutine != null) StopCoroutine(pulseRoutine);
        pulseRoutine = StartCoroutine(PulseCoroutine());
    }

    private IEnumerator PulseCoroutine()
    {
        pulseRing.gameObject.SetActive(true);
        pulseRing.position = targetZone != null ? targetZone.position : pulseRing.position;
        pulseRing.localScale = Vector3.one * pulseStartScale;

        Color baseColor = pulseRingImage != null ? pulseRingImage.color : Color.cyan;
        float timer = 0f;

        while (timer < pulseDuration)
        {
            timer += Time.deltaTime;
            float p = Mathf.Clamp01(timer / pulseDuration);
            pulseRing.localScale = Vector3.Lerp(Vector3.one * pulseStartScale, Vector3.one * pulseEndScale, p);

            if (pulseRingImage != null)
            {
                Color c = baseColor;
                c.a = Mathf.Lerp(0.9f, 0f, p);
                pulseRingImage.color = c;
            }
            yield return null;
        }

        pulseRing.gameObject.SetActive(false);
        pulseRoutine = null;
    }

    private void ShowFeedback(string message, Color textColor)
    {
        if (feedbackText == null) return;
        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(FeedbackCoroutine(message, textColor));
    }

    private IEnumerator FeedbackCoroutine(string message, Color textColor)
    {
        feedbackText.gameObject.SetActive(true);
        feedbackText.text = message;
        feedbackText.color = textColor;

        RectTransform rt = feedbackText.rectTransform;
        float duration = 0.45f;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float p = Mathf.Clamp01(timer / duration);
            float pop = p < 0.3f
                ? Mathf.Lerp(0.7f, 1.15f, p / 0.3f)
                : Mathf.Lerp(1.15f, 1.0f, (p - 0.3f) / 0.7f);

            rt.localScale = baseFeedbackScale * pop;
            yield return null;
        }

        rt.localScale = baseFeedbackScale;
        feedbackText.gameObject.SetActive(false);
        feedbackRoutine = null;
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private void UpdateProgressUI()
    {
        if (progressFill != null && targetCount > 0)
        {
            progressFill.fillAmount = Mathf.Clamp01((float)currentCount / targetCount);
        }
    }

    private void UpdateGuideText(string message)
    {
        if (guideText != null)
        {
            guideText.text = $"{message}  ({currentCount} / {targetCount})";
        }
    }

    private IEnumerator FinishPracticeRoutine()
    {
        yield return new WaitForSeconds(closeDelay);
        if (isFinished) yield break;
        isFinished = true;

        if (cprCanvas != null)
            cprCanvas.SetActive(false);
    }
}