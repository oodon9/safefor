using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CameraMover : MonoBehaviour
{
    public float moveSpeed = 10f;
    public float fastMultiplier = 2.5f;
    public float lookSensitivity = 0.2f;

    private float yaw;
    private float pitch;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
        if (pitch > 180f) pitch -= 360f;
    }

    void Update()
    {
        float forward = 0f;
        float right = 0f;
        float up = 0f;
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
            if (kb.eKey.isPressed || kb.spaceKey.isPressed) up += 1f;
            if (kb.qKey.isPressed || kb.leftCtrlKey.isPressed) up -= 1f;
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
        if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)) up += 1f;
        if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftControl)) up -= 1f;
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

        float speed = moveSpeed * (isFast ? fastMultiplier : 1f);
        Vector3 move = (transform.forward * forward + transform.right * right + Vector3.up * up).normalized;
        transform.position += move * speed * Time.deltaTime;
    }
}