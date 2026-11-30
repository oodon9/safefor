using UnityEngine;

public class CollapseOnWalk : MonoBehaviour
{
    [Header("몇 초 뒤에 쓰러질지")]
    public float collapseDelay = 10f;

    [Header("Animator 트리거 이름")]
    public string collapseTriggerName = "Collapse";

    [Header("쓰러졌을 때 띄울 Panel (또는 알림 오브젝트)")]
    public GameObject alertPopup;

    [Header("쓰러진 위치 기준 위로 띄울 높이(m)")]
    public float popupHeightOffset = 1.4f;

    [Header("알림이 플레이어 카메라를 바라보게 할지")]
    public bool faceCamera = true;

    private Animator anim;
    private CrosswalkWalker walker;
    private Transform camTransform;
    private float elapsed = 0f;
    private bool hasCollapsed = false;

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (anim == null)
            anim = GetComponentInChildren<Animator>();

        walker = GetComponent<CrosswalkWalker>();

        if (Camera.main != null)
            camTransform = Camera.main.transform;

        if (alertPopup != null)
            alertPopup.SetActive(false);
    }

    void Update()
    {
        if (!hasCollapsed)
        {
            elapsed += Time.deltaTime;
            if (elapsed >= collapseDelay)
            {
                CollapseNow();
            }
        }
        else if (faceCamera && alertPopup != null && alertPopup.activeSelf)
        {
            if (camTransform == null && Camera.main != null)
                camTransform = Camera.main.transform;

            if (camTransform != null)
            {
                Vector3 lookDir = alertPopup.transform.position - camTransform.position;
                if (lookDir.sqrMagnitude > 0.0001f)
                {
                    alertPopup.transform.rotation = Quaternion.LookRotation(lookDir);
                }
            }
        }
    }

    public void CollapseNow()
    {
        if (hasCollapsed) return;
        hasCollapsed = true;

        if (walker != null)
            walker.enabled = false;

        if (anim != null)
            anim.SetTrigger(collapseTriggerName);

        if (alertPopup != null)
        {
            // 쓰러진 현재 위치 바로 위로 알림 이동
            Vector3 targetWorldPos = transform.position + Vector3.up * popupHeightOffset;
            alertPopup.transform.position = targetWorldPos;
            alertPopup.SetActive(true);
        }

        // 쓰러진 뒤 가까이 가서 E키를 누를 수 있도록 상호작용 활성화
        GetComponent<PatientInteractable>()?.TriggerCollapse();
    }
}