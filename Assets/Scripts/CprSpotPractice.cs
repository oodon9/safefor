using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class CprSpotPractice : MonoBehaviour
{
    [Header("쓰러진 환자 & E키 진입 설정")]
    public Transform playerTransform;         // 1인칭 플레이어 Transform (비워두면 Camera.main 자동 탐색)
    public Transform patientTransform;        // 쓰러진 환자 Transform (비워두면 이 스크립트가 붙은 오브젝트 기준)
    public float interactDistance = 3.5f;     // 환자 근처 E키 상호작용 가능 거리(미터)
    public bool requirePressEToOpen = true;   // true: 환자 근처에서 E키로 열기 / false: 캔버스 활성화 시 바로 시작
    public TextMeshProUGUI promptText;        // 환자 근처에 갔을 때 띄울 "[E] 심폐소생술(CPR) 시작" 안내 문구(선택)

    [Header("119 신고 & 전기충격기 요청 선택지(1, 2, 3)")]
    public GameObject choicePanel;            // CPR 인트로 전에 띄울 메시지 선택 패널
    public TextMeshProUGUI choicePromptText;  // 선택 상황 안내 문구(예: "주변 사람에게 어떤 요청을 할까요?")
    public Button choice1Button;              // 선택지 1 버튼
    public Button choice2Button;              // 선택지 2 버튼
    public Button choice3Button;              // 선택지 3 버튼
    public TextMeshProUGUI choice1Label;      // 선택지 1 텍스트
    public TextMeshProUGUI choice2Label;      // 선택지 2 텍스트
    public TextMeshProUGUI choice3Label;      // 선택지 3 텍스트
    public bool enableNumberKeys123 = true;   // 키보드 1, 2, 3 키로도 선택 가능하게 할지 여부

    [TextArea(2, 3)]
    public string choice1Text = "1. 주변 분, 119에 신고하고 근처 자동심장충격기(AED)를 가져다주세요!";
    [TextArea(2, 3)]
    public string choice2Text = "2. 일단 제가 먼저 지켜보다가 숨을 안 쉬면 그때 천천히 신고할게요.";
    [TextArea(2, 3)]
    public string choice3Text = "3. 주변 분은 그냥 가던 길 가시고 저 혼자 다 처리하겠습니다.";

    [Tooltip("각 선택지 고른 뒤 구급차가 도착하기까지 걸리는 시간(초)")]
    public float choice1AmbulanceSeconds = 20f;
    public float choice2AmbulanceSeconds = 30f;
    public float choice3AmbulanceSeconds = 40f;

    [TextArea(1, 2)]
    public string choice1Feedback = "빠르고 정확한 지시! 구급차가 20초 뒤 도착합니다.";
    [TextArea(1, 2)]
    public string choice2Feedback = "신고가 늦어졌습니다. 구급차가 30초 뒤 도착합니다.";
    [TextArea(1, 2)]
    public string choice3Feedback = "도움 요청이 없어 구급차 도착이 40초 걸립니다.";

    [Header("구급차 도착 타이머 & 상태바 연결")]
    public TextMeshProUGUI ambulanceTimerText; // 예: "구급차 도착까지 18초"
    public Image ambulanceProgressBar;        // 구급차 도착까지 줄어드는 상태바(Image Type = Filled)
    public float postChoiceDelay = 1.0f;      // 선택 후 인트로로 넘어가기 전 짧은 안내 대기 시간(초)

    [Header("기본 UI 연결")]
    public GameObject cprCanvas;              // E키로 열거나 닫을 CprPracticeCanvas
    public GameObject cprPanel;               // 본 게임 패널(CprPanel) - 인트로 3초 동안 끄고 시작 시 켜기
    public RectTransform chestAreaRect;         // 가슴 영역(ChestArea) - 스크립트가 Canvas에 있을 때 연결
    public RectTransform targetZone;          // 명치 타겟 기준 위치
    public RectTransform shrinkRing;          // 시간이 갈수록 작아지는 링/원
    public RectTransform handCursor;          // 마우스를 따라다닐 루트
    public TextMeshProUGUI guideText;         // 상단/중앙 안내 문구

    [Header("시작 전 3초 안내 화면 연결")]
    public GameObject introPanel;             // CPR 시작 전 띄울 안내 화면(ChestArea 사진 + TargetZone + GuideText)
    public TextMeshProUGUI introGuideText;    // 인트로 화면에 띄울 조작 안내 문구
    public TextMeshProUGUI countdownText;     // 3, 2, 1 카운트다운 표시 텍스트(선택, 없으면 introGuideText에 함께 표시)
    public float introCountdownSeconds = 3f;  // 시작 전 대기 시간(기본 3초)

    [Header("실시간 HUD 연결")]
    public TextMeshProUGUI countText;         // 왼쪽 위: 누적 압박 횟수 표시
    public TextMeshProUGUI liveScoreText;     // 오른쪽 위: Good / Miss / 잘못된위치 횟수

    [Header("결과 화면 연결")]
    public GameObject resultPanel;            // 구급차 도착 후 띄울 결과 패널
    public TextMeshProUGUI resultText;        // 결과 요약 문구

    [Header("연출 UI & 사운드 연결 (선택)")]
    public RectTransform pulseRing;           // 클릭 성공 시 퍼져나가는 파동 이미지
    public TextMeshProUGUI feedbackText;      // 클릭/놓침 시 띄울 짧은 피드백 문구
    public Image progressFill;                // 구급차 도착 진행률 게이지 바(선택)
    public AudioSource audioSource;           // 효과음 재생용 AudioSource
    public AudioClip hitClip;                 // 명치 클릭 성공 효과음
    public AudioClip missClip;                // 잘못된 위치 또는 시간 초과 효과음
    public AudioClip clearClip;               // 구급차 도착 완료 효과음

    [Header("심장박동선(ECG) 연출")]
    public RectTransform ecgPulseContainer;   // ChestArea 뒤에 둘 심전도 펄스 영역
    public float ecgWidth = 1920f;            // 화면 전체 가로 기준 기준값(컨테이너 폭 자동 반영)
    public float ecgPulseSpan = 360f;         // 한 번 뛸 때 그려지는 심전도 파형 자체의 가로 길이
    public float ecgHeight = 75f;             // QRS 피크 높이
    public float ecgThickness = 4f;           // 심전도 선 두께
    public float ecgDuration = 0.75f;         // 화면 왼쪽 끝에서 오른쪽 끝까지 지나가는 시간(초)

    [Header("게임 규칙")]
    public float shrinkDuration = 2.0f;       // 1회 축소 시간(초)
    public float startScale = 1.5f;           // 시작 크기 배율
    public float minScale = 0.35f;            // 최소 크기 배율
    public float clickRadius = 120f;          // 명치 기준 클릭 인정 반경(픽셀)

    [Header("피드백 색상 및 모션 연출")]
    public Color safeColor = new Color(0.25f, 0.9f, 0.55f, 1f);
    public Color wrongSpotColor = new Color(1f, 0.8f, 0.2f, 1f);
    public Color dangerColor = new Color(1f, 0.3f, 0.3f, 1f);
    public float pressPunchScale = 0.65f;
    public float chestBumpScale = 1.12f;      // 클릭 시 가슴 영역이 커지는 배율
    public float chestBumpDuration = 0.14f;   // 가슴 들썩임 전체 시간(초)
    public float pulseStartScale = 0.75f;
    public float pulseEndScale = 2.6f;
    public float pulseDuration = 0.35f;

    private RectTransform chestRect;
    private Canvas rootCanvas;
    private Image pulseRingImage;
    private Vector3 baseHandScale = Vector3.one;
    private Vector3 baseChestScale = Vector3.one;
    private Vector3 baseFeedbackScale = Vector3.one;

    private int goodCount = 0;                // 정확 압박 횟수
    private int wrongSpotCount = 0;           // 잘못된 위치 클릭 횟수
    private int missCount = 0;                // 시간 초과 횟수
    private int selectedChoiceIndex = 0;      // 1, 2, 3 중 선택한 번호

    private int TotalClicks => goodCount + wrongSpotCount;

    private float elapsed = 0f;
    private float ambulanceTotalDuration = 30f;
    private float ambulanceRemaining = 30f;

    private bool isChoiceActive = false;
    private bool isChoiceTransitioning = false;
    private bool isIntroActive = false;
    private bool isResultShown = false;

    private Coroutine choiceTransitionRoutine;
    private Coroutine introRoutine;
    private Coroutine handPressRoutine;
    private Coroutine chestBumpRoutine;
    private Coroutine pulseRoutine;
    private Coroutine feedbackRoutine;
    private readonly List<GameObject> activeEcgObjects = new List<GameObject>();

    private bool IsCanvasOpen => cprCanvas == null || cprCanvas.activeInHierarchy;

    void Awake()
    {
        chestRect = chestAreaRect != null ? chestAreaRect : GetComponent<RectTransform>();
        rootCanvas = chestRect != null ? chestRect.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();

        if (patientTransform == null)
            patientTransform = transform;

        if (playerTransform == null && Camera.main != null)
            playerTransform = Camera.main.transform;

        if (chestRect != null)
            baseChestScale = chestRect.localScale;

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

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (introPanel != null)
            introPanel.SetActive(false);

        if (choicePanel != null)
            choicePanel.SetActive(false);

        if (promptText != null)
            promptText.gameObject.SetActive(false);

        BindChoiceButtons();
    }

    private void BindChoiceButtons()
    {
        if (choice1Button != null)
        {
            choice1Button.onClick.RemoveAllListeners();
            choice1Button.onClick.AddListener(() => SelectChoice(1));
        }

        if (choice2Button != null)
        {
            choice2Button.onClick.RemoveAllListeners();
            choice2Button.onClick.AddListener(() => SelectChoice(2));
        }

        if (choice3Button != null)
        {
            choice3Button.onClick.RemoveAllListeners();
            choice3Button.onClick.AddListener(() => SelectChoice(3));
        }
    }

    void OnEnable()
    {
        if (requirePressEToOpen && !IsCanvasOpen)
            return;

        StartCprSession();
    }

    void OnDisable()
    {
        StopAllCoroutines();
        ClearEcgObjects();
        ResetVisualStates();
    }

    public void StartCprSession()
    {
        if (cprCanvas != null && !cprCanvas.activeSelf)
            cprCanvas.SetActive(true);

        if (promptText != null)
            promptText.gameObject.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ResetMiniGame();
    }

    private void ClearEcgObjects()
    {
        for (int i = activeEcgObjects.Count - 1; i >= 0; i--)
        {
            if (activeEcgObjects[i] != null)
                Destroy(activeEcgObjects[i]);
        }
        activeEcgObjects.Clear();
    }

    private void ResetVisualStates()
    {
        if (chestRect != null)
            chestRect.localScale = baseChestScale;
        if (handCursor != null)
            handCursor.localScale = baseHandScale;
        if (pulseRing != null)
            pulseRing.gameObject.SetActive(false);
        if (feedbackText != null)
        {
            feedbackText.rectTransform.localScale = baseFeedbackScale;
            feedbackText.gameObject.SetActive(false);
        }
        if (resultPanel != null)
            resultPanel.SetActive(false);
        if (introPanel != null)
            introPanel.SetActive(false);
        if (choicePanel != null)
            choicePanel.SetActive(false);
    }

    public void ResetMiniGame()
    {
        StopAllCoroutines();
        ClearEcgObjects();
        ResetVisualStates();

        goodCount = 0;
        wrongSpotCount = 0;
        missCount = 0;
        selectedChoiceIndex = 0;
        elapsed = 0f;

        ambulanceTotalDuration = choice2AmbulanceSeconds;
        ambulanceRemaining = ambulanceTotalDuration;

        isResultShown = false;
        isIntroActive = false;
        isChoiceTransitioning = false;
        isChoiceActive = false;

        ApplyShrinkScale(startScale);
        UpdateAmbulanceUI();
        UpdateHudUI();

        if (cprPanel != null)
            cprPanel.SetActive(false);

        if (choicePanel != null)
        {
            OpenChoiceStage();
        }
        else
        {
            StartIntroStage();
        }
    }

    private void OpenChoiceStage()
    {
        isChoiceActive = true;
        isChoiceTransitioning = false;
        isIntroActive = false;

        if (choicePanel != null)
            choicePanel.SetActive(true);

        if (introPanel != null)
            introPanel.SetActive(false);

        if (cprPanel != null)
            cprPanel.SetActive(false);

        if (choicePromptText != null)
            choicePromptText.text = "쓰러진 환자를 발견했습니다! 가장 알맞은 대응을 선택하세요.";

        if (choice1Label != null)
            choice1Label.text = choice1Text;

        if (choice2Label != null)
            choice2Label.text = choice2Text;

        if (choice3Label != null)
            choice3Label.text = choice3Text;

        SetChoiceButtonsInteractable(true);
        UpdateGuideText("119 신고 및 전기충격기 요청 메시지를 선택하세요.");
    }

    private void SetChoiceButtonsInteractable(bool interactable)
    {
        if (choice1Button != null) choice1Button.interactable = interactable;
        if (choice2Button != null) choice2Button.interactable = interactable;
        if (choice3Button != null) choice3Button.interactable = interactable;
    }

    public void SelectChoice(int optionIndex)
    {
        if (!isChoiceActive || isChoiceTransitioning)
            return;

        selectedChoiceIndex = optionIndex;
        isChoiceTransitioning = true;
        SetChoiceButtonsInteractable(false);

        float arrivalSec;
        string feedbackMsg;

        switch (optionIndex)
        {
            case 1:
                arrivalSec = Mathf.Max(3f, choice1AmbulanceSeconds);
                feedbackMsg = choice1Feedback;
                break;
            case 2:
                arrivalSec = Mathf.Max(3f, choice2AmbulanceSeconds);
                feedbackMsg = choice2Feedback;
                break;
            case 3:
            default:
                arrivalSec = Mathf.Max(3f, choice3AmbulanceSeconds);
                feedbackMsg = choice3Feedback;
                break;
        }

        ambulanceTotalDuration = arrivalSec;
        ambulanceRemaining = arrivalSec;
        UpdateAmbulanceUI();

        if (choicePromptText != null)
            choicePromptText.text = feedbackMsg;

        UpdateGuideText(feedbackMsg);

        if (choiceTransitionRoutine != null)
            StopCoroutine(choiceTransitionRoutine);

        choiceTransitionRoutine = StartCoroutine(TransitionToIntroAfterChoice());
    }

    private IEnumerator TransitionToIntroAfterChoice()
    {
        float waitTime = Mathf.Max(0.2f, postChoiceDelay);
        float timer = 0f;

        while (timer < waitTime)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        isChoiceActive = false;
        isChoiceTransitioning = false;
        choiceTransitionRoutine = null;

        if (choicePanel != null)
            choicePanel.SetActive(false);

        StartIntroStage();
    }

    private void StartIntroStage()
    {
        if (introPanel != null && introCountdownSeconds > 0f)
        {
            isIntroActive = true;
            introPanel.SetActive(true);

            if (cprPanel != null)
                cprPanel.SetActive(false);

            UpdateGuideText("안내를 확인하세요. 잠시 후 CPR 실습이 시작됩니다.");
            introRoutine = StartCoroutine(IntroCountdownRoutine());
        }
        else
        {
            EnterGameplayPanel();
        }
    }

    private IEnumerator IntroCountdownRoutine()
    {
        float remaining = Mathf.Max(0.1f, introCountdownSeconds);
        string guideMessage = "가슴 중앙(명치)을 클릭 해 CPR을 시행하세요";

        if (introGuideText != null)
            introGuideText.text = guideMessage;

        while (remaining > 0f)
        {
            int sec = Mathf.Max(1, Mathf.CeilToInt(remaining));

            if (countdownText != null)
            {
                countdownText.text = $"{sec}";
            }
            else if (introGuideText != null)
            {
                introGuideText.text = $"{guideMessage}\n\n<size=140%><color=#22C55E>{sec}초 뒤 시작</color></size>";
            }

            yield return null;
            remaining -= Time.deltaTime;
        }

        if (countdownText != null)
            countdownText.text = "";

        EnterGameplayPanel();
    }

    private void EnterGameplayPanel()
    {
        if (choicePanel != null)
            choicePanel.SetActive(false);

        if (introPanel != null)
            introPanel.SetActive(false);

        if (cprPanel != null)
            cprPanel.SetActive(true);

        elapsed = 0f;
        ApplyShrinkScale(startScale);
        isIntroActive = false;
        introRoutine = null;
        UpdateAmbulanceUI();
        UpdateGuideText("구급차가 도착할 때까지 링이 줄어들기 전에 가슴 중앙(명치)을 클릭하세요!");
    }

    void Update()
    {
        if (playerTransform == null && Camera.main != null)
            playerTransform = Camera.main.transform;

        bool ePressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        if (!IsCanvasOpen)
        {
            bool nearPatient = false;
            if (playerTransform != null && patientTransform != null)
            {
                float dist = Vector3.Distance(playerTransform.position, patientTransform.position);
                nearPatient = dist <= interactDistance;
            }

            if (promptText != null)
            {
                promptText.gameObject.SetActive(nearPatient);
                if (nearPatient)
                    promptText.text = "[E] 키를 눌러 CPR 응급처치 시작";
            }

            if (requirePressEToOpen && nearPatient && ePressed)
            {
                StartCprSession();
            }
            return;
        }

        if (promptText != null)
            promptText.gameObject.SetActive(false);

        // 1. 119 신고 / 전기충격기 요청 선택 단계(1, 2, 3)
        if (isChoiceActive)
        {
            if (enableNumberKeys123 && !isChoiceTransitioning && Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
                    SelectChoice(1);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
                    SelectChoice(2);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
                    SelectChoice(3);
            }
            return;
        }

        Vector2 mousePos = Vector2.zero;
        bool clickedThisFrame = false;

        if (Mouse.current != null)
        {
            mousePos = Mouse.current.position.ReadValue();
            clickedThisFrame = Mouse.current.leftButton.wasPressedThisFrame;
        }

        if (handCursor != null)
        {
            handCursor.position = mousePos;
        }

        // 2. 구급차 도착 후 결과 화면
        if (isResultShown)
        {
            if (ePressed)
            {
                if (cprCanvas != null)
                    cprCanvas.SetActive(false);
            }
            return;
        }

        // 3. 시작 전 3초 인트로 카운트다운 중에는 본 게임 진행 대기
        if (isIntroActive)
            return;

        // 4. 구급차 도착 타이머 및 상태바 감소(도착할 때까지 CPR 계속 진행)
        ambulanceRemaining = Mathf.Max(0f, ambulanceRemaining - Time.deltaTime);
        UpdateAmbulanceUI();

        if (ambulanceRemaining <= 0f)
        {
            FinishByAmbulanceArrival();
            return;
        }

        // 5. 클릭 판정 (구급차가 도착할 때까지 횟수 제한 없이 계속 진행)
        if (clickedThisFrame && targetZone != null)
        {
            HandleDirectClick(mousePos);
        }

        // 6. 링 축소 진행
        elapsed += Time.deltaTime;
        float t = shrinkDuration > 0f ? Mathf.Clamp01(elapsed / shrinkDuration) : 1f;
        float currentScale = Mathf.Lerp(startScale, minScale, t);
        ApplyShrinkScale(currentScale);

        // 7. 시간 초과 시 Miss 증가
        if (t >= 1f)
        {
            missCount++;
            elapsed = 0f;
            ApplyShrinkScale(startScale);
            UpdateHudUI();
            PlayClip(missClip);
            ShowFeedback("MISS!", dangerColor);
            UpdateGuideText("시간 안에 누르지 못해 MISS! 구급차 도착까지 계속 압박하세요.");
        }
    }

    private void FinishByAmbulanceArrival()
    {
        if (isResultShown) return;

        isResultShown = true;
        ApplyShrinkScale(startScale);
        PlayClip(clearClip != null ? clearClip : hitClip);
        ShowFeedback("구급차 도착!", safeColor);
        UpdateGuideText("구급차가 도착했습니다! [E] 키를 눌러 결과 화면을 닫으세요.");
        ShowResultScreen();
    }

    private void HandleDirectClick(Vector2 clickScreenPos)
    {
        Camera uiCam = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? rootCanvas.worldCamera
            : null;

        if (chestRect != null && !RectTransformUtility.RectangleContainsScreenPoint(chestRect, clickScreenPos, uiCam))
        {
            return;
        }

        elapsed = 0f;
        ApplyShrinkScale(startScale);
        PlayHandPress();
        PlayChestBump();

        Vector2 targetScreenPos = RectTransformUtility.WorldToScreenPoint(uiCam, targetZone.position);
        float dist = Vector2.Distance(clickScreenPos, targetScreenPos);

        bool isGood = dist <= clickRadius;
        if (isGood)
        {
            goodCount++;
            PlayPulseEffect();
            PlayEcgBeat();
            PlayClip(hitClip);
            ShowFeedback("GOOD!", safeColor);
            UpdateGuideText("정확한 위치입니다! 구급차 도착까지 리듬에 맞춰 계속 누르세요.");
        }
        else
        {
            wrongSpotCount++;
            PlayClip(missClip);
            ShowFeedback("잘못된 위치!", wrongSpotColor);
            UpdateGuideText("잘못된 위치입니다! 가슴 중앙을 클릭하세요.");
        }

        UpdateHudUI();
    }

    private void UpdateAmbulanceUI()
    {
        float ratio = ambulanceTotalDuration > 0f
            ? Mathf.Clamp01(ambulanceRemaining / ambulanceTotalDuration)
            : 0f;

        int secondsLeft = Mathf.CeilToInt(ambulanceRemaining);

        if (ambulanceTimerText != null)
        {
            ambulanceTimerText.text = $"구급차 도착까지 {secondsLeft}초";
        }

        if (ambulanceProgressBar != null)
        {
            ambulanceProgressBar.fillAmount = ratio;
        }

        if (progressFill != null)
        {
            progressFill.fillAmount = ratio;
        }
    }

    private void PlayEcgBeat()
    {
        if (ecgPulseContainer == null) return;
        StartCoroutine(EcgBeatCoroutine());
    }

    private IEnumerator EcgBeatCoroutine()
    {
        GameObject beatObj = new GameObject("EcgBeatPulse", typeof(RectTransform), typeof(CanvasGroup));
        beatObj.transform.SetParent(ecgPulseContainer, false);
        activeEcgObjects.Add(beatObj);

        float containerWidth = (ecgPulseContainer != null && ecgPulseContainer.rect.width > 10f)
            ? ecgPulseContainer.rect.width
            : ecgWidth;

        float waveWidth = Mathf.Max(80f, ecgPulseSpan);

        RectTransform rt = beatObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(waveWidth, ecgHeight * 2.5f);

        CanvasGroup cg = beatObj.GetComponent<CanvasGroup>();
        cg.alpha = 1f;

        Vector2[] normPoints =
        {
            new Vector2(0.00f,  0.00f),
            new Vector2(0.15f,  0.00f),
            new Vector2(0.24f,  0.20f),
            new Vector2(0.32f,  0.00f),
            new Vector2(0.38f, -0.25f),
            new Vector2(0.46f,  1.00f),
            new Vector2(0.54f, -0.45f),
            new Vector2(0.62f,  0.00f),
            new Vector2(0.72f,  0.30f),
            new Vector2(0.82f,  0.00f),
            new Vector2(1.00f,  0.00f)
        };

        Color mainWhite = new Color(1f, 1f, 1f, 0.96f);
        Color softGlow = new Color(0.85f, 0.95f, 1f, 0.30f);

        for (int i = 0; i < normPoints.Length - 1; i++)
        {
            Vector2 p1 = new Vector2((normPoints[i].x - 0.5f) * waveWidth, normPoints[i].y * ecgHeight);
            Vector2 p2 = new Vector2((normPoints[i + 1].x - 0.5f) * waveWidth, normPoints[i + 1].y * ecgHeight);

            CreateSegment(rt, p1, p2, ecgThickness * 2.8f, softGlow, "GlowSeg");
            CreateSegment(rt, p1, p2, ecgThickness, mainWhite, "CoreSeg");
        }

        float startX = -(containerWidth * 0.5f + waveWidth * 0.5f);
        float endX = (containerWidth * 0.5f + waveWidth * 0.5f);
        rt.anchoredPosition = new Vector2(startX, 0f);

        float timer = 0f;
        while (timer < ecgDuration)
        {
            timer += Time.deltaTime;
            float p = Mathf.Clamp01(timer / ecgDuration);
            rt.anchoredPosition = new Vector2(Mathf.Lerp(startX, endX, p), 0f);
            cg.alpha = p < 0.85f ? 1f : Mathf.Lerp(1f, 0f, (p - 0.85f) / 0.15f);
            yield return null;
        }

        activeEcgObjects.Remove(beatObj);
        Destroy(beatObj);
    }

    private void CreateSegment(RectTransform parent, Vector2 a, Vector2 b, float thickness, Color color, string objName = "Seg")
    {
        GameObject seg = new GameObject(objName, typeof(RectTransform), typeof(Image));
        seg.transform.SetParent(parent, false);

        RectTransform segRt = seg.GetComponent<RectTransform>();
        Image img = seg.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        Vector2 diff = b - a;
        float length = diff.magnitude;
        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

        segRt.anchoredPosition = (a + b) * 0.5f;
        segRt.sizeDelta = new Vector2(length + thickness * 0.4f, thickness);
        segRt.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void UpdateHudUI()
    {
        if (countText != null)
        {
            countText.text = $"총 압박 횟수: {TotalClicks}회";
        }

        if (liveScoreText != null)
        {
            liveScoreText.text =
                $"Good : {goodCount}\n" +
                $"Miss : {missCount}\n" +
                $"잘못된위치 : {wrongSpotCount}";
        }
    }

    private void ShowResultScreen()
    {
        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (resultText != null)
        {
            resultText.richText = true;

            resultText.text =
                $"<size=135%><color=#22C55E>구급차 도착! CPR 실습 결과 (총 {TotalClicks}회)</color></size>\n" +
                $"<size=85%><color=#FFFFFF>선택한 대응: {selectedChoiceIndex}번 (도착 소요 {ambulanceTotalDuration:0}초)\n" +
                $"정확 압박(Good): {goodCount}회\n" +
                $"잘못된 위치: {wrongSpotCount}회\n" +
                $"Miss: {missCount}회</color>\n" +
                $"<color=#9CA3AF>[E] 키를 눌러 닫기</color></size>";
        }
    }

    private void ApplyShrinkScale(float scaleValue)
    {
        if (shrinkRing != null)
            shrinkRing.localScale = Vector3.one * scaleValue;
        else if (targetZone != null)
            targetZone.localScale = Vector3.one * scaleValue;
    }

    private void PlayChestBump()
    {
        if (chestRect == null) return;
        if (chestBumpRoutine != null) StopCoroutine(chestBumpRoutine);
        chestBumpRoutine = StartCoroutine(ChestBumpCoroutine());
    }

    private IEnumerator ChestBumpCoroutine()
    {
        Vector3 peakScale = baseChestScale * chestBumpScale;
        float halfTime = Mathf.Max(0.02f, chestBumpDuration * 0.5f);
        float timer = 0f;

        while (timer < halfTime)
        {
            timer += Time.deltaTime;
            chestRect.localScale = Vector3.Lerp(baseChestScale, peakScale, timer / halfTime);
            yield return null;
        }

        timer = 0f;
        while (timer < halfTime)
        {
            timer += Time.deltaTime;
            chestRect.localScale = Vector3.Lerp(peakScale, baseChestScale, timer / halfTime);
            yield return null;
        }

        chestRect.localScale = baseChestScale;
        chestBumpRoutine = null;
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
            audioSource.PlayOneShot(clip);
    }

    private void UpdateGuideText(string message)
    {
        if (guideText != null)
            guideText.text = message;
    }
}