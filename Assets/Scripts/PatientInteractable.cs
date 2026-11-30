using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PatientInteractable : MonoBehaviour
{
    [Header("상호작용 설정")]
    [Tooltip("플레이어가 상호작용할 수 있는 최대 거리")]
    public float interactRange = 3.0f;

    [Tooltip("플레이어 오브젝트 (비워두면 Main Camera 기준으로 탐색)")]
    public Transform playerTransform;

    [Tooltip("상호작용 가능 시 띄울 월드/UI 안내 오브젝트 (선택)")]
    public GameObject promptObject;

    [Tooltip("E키를 눌렀을 때 실행할 이벤트 (CprPracticeCanvas.SetActive(true) 등 연결)")]
    public UnityEvent onInteractStarted;

    [Header("상태 제어")]
    [Tooltip("쓰러진 환자 상태일 때만 상호작용을 허용할지 여부")]
    public bool requireCollapsedState = false;

    [Tooltip("이미 처치를 마친 경우 중복 실행 방지")]
    public bool disableAfterInteract = false;

    private bool isCollapsed = true;
    private bool hasInteracted = false;

    void Start()
    {
        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }

        if (promptObject != null)
        {
            promptObject.SetActive(false);
        }
    }

    void Update()
    {
        if (disableAfterInteract && hasInteracted)
        {
            if (promptObject != null && promptObject.activeSelf)
                promptObject.SetActive(false);
            return;
        }

        if (requireCollapsedState && !isCollapsed)
        {
            if (promptObject != null && promptObject.activeSelf)
                promptObject.SetActive(false);
            return;
        }

        if (playerTransform == null)
        {
            if (Camera.main != null)
                playerTransform = Camera.main.transform;
            else
                return;
        }

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        bool inRange = distance <= interactRange;

        if (promptObject != null && promptObject.activeSelf != inRange)
        {
            promptObject.SetActive(inRange);
        }

        if (inRange && IsEPressedThisFrame())
        {
            hasInteracted = true;
            if (promptObject != null)
                promptObject.SetActive(false);

            Debug.Log("[E키 입력] 응급처치 상호작용 시작!");
            onInteractStarted?.Invoke();
        }
    }

    private bool IsEPressedThisFrame()
    {
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }

    // 외부 스크립트에서 환자 쓰러짐 상태를 켜고 끌 때 사용
    public void SetCollapsed(bool collapsed)
    {
        isCollapsed = collapsed;
    }

    // 쓰러짐 이벤트를 트리거할 때 호출
    public void TriggerCollapse()
    {
        isCollapsed = true;
        hasInteracted = false;
    }

    // 초기화가 필요할 때 호출
    public void ResetInteraction()
    {
        hasInteracted = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}