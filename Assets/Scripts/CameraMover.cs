using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CameraMover : MonoBehaviour
{
    [Header("이동 및 시점 설정")]
    public float moveSpeed = 5f;
    public float fastMultiplier = 2f;
    public float lookSensitivity = 0.2f;

    [Header("거리 걷기 높이 고정")]
    [Tooltip("체크하면 지정한 walkHeight(Y)로 걷는 높이를 고정합니다.")]
    public bool lockWalkHeight = true;
    public float walkHeight = 1.7f;

    private float yaw;
    private float pitch;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
        if (pitch > 180f) pitch -= 360f;

        if (lockWalkHeight)
        {
            Vector3 pos = transform.position;
            pos.y = walkHeight;
            transform.position = pos;
        }
    }

    void Update()
    {
        float forward = 0f;
        float right = 0f;
        bool isFast = false;
        bool isRotating = false;
        Vector2 mouseDelta = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) forward += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) forward -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) right += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) right -= 1f;
            isFast = kb.leftShiftKey.isPressed;
        }
        if (mouse != null && mouse.rightButton.isPressed)
        {
            isRotating = true;
            mouseDelta = mouse.delta.ReadValue();
        }
#else
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) forward += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) forward -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) right += 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) right -= 1f;
        isFast = Input.GetKey(KeyCode.LeftShift);

        if (Input.GetMouseButton(1))
        {
            isRotating = true;
            mouseDelta = new Vector2(Input.GetAxis("Mouse X") * 15f, Input.GetAxis("Mouse Y") * 15f);
        }
#endif

        if (isRotating)
        {
            yaw += mouseDelta.x * lookSensitivity;
            pitch -= mouseDelta.y * lookSensitivity;
            pitch = Mathf.Clamp(pitch, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        // 시선을 위아래로 돌려도 하늘로 날아가지 않도록 수평(XZ) 방향만 사용
        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude > 0.0001f) flatForward.Normalize();

        Vector3 flatRight = transform.right;
        flatRight.y = 0f;
        if (flatRight.sqrMagnitude > 0.0001f) flatRight.Normalize();

        Vector3 move = flatForward * forward + flatRight * right;
        if (move.sqrMagnitude > 1f) move.Normalize();

        float speed = moveSpeed * (isFast ? fastMultiplier : 1f);
        transform.position += move * speed * Time.deltaTime;

        if (lockWalkHeight)
        {
            Vector3 pos = transform.position;
            pos.y = walkHeight;
            transform.position = pos;
        }
    }
}