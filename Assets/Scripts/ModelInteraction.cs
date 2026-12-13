
using UnityEngine;
using UnityEngine.EventSystems;

public class ModelInteraction : MonoBehaviour
{
    [Header("Rotation")]
    public float mouseRotationSpeed = 5f;
    public float touchRotationSpeed = 0.25f;
    public bool autoRotate = false;
    public float autoRotateDegreesPerSecond = 20f;

    [Header("Zoom")]
    public float zoomSpeed = 0.15f;
    public float minZoom = 0.4f;
    public float maxZoom = 3f;

    private Vector3 baseScale;
    private float zoom = 1f;
    private bool visible = false;
    private bool configured = false;

    public void Configure(
        float targetWidth,
        float fillRatio,
        Vector3 rotationOffset)
    {
        if (configured) return;

        transform.localRotation =
            Quaternion.Euler(rotationOffset) *
            transform.localRotation;

        // Model sizing is managed by ARCatalogue.
        baseScale = transform.localScale;
        zoom = 1f;
        configured = true;
    }

    public void RefreshBaseScale()
    {
        baseScale = transform.localScale;
        zoom = 1f;
    }

    public void SetVisible(bool value)
    {
        visible = value;

        foreach (Renderer r in
            GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = value;
        }
    }

    void Update()
    {
        if (!visible || !configured)
            return;

        if (autoRotate)
        {
            transform.Rotate(
                Vector3.up,
                autoRotateDegreesPerSecond *
                Time.deltaTime,
                Space.Self);
        }

        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Moved &&
                !PointerOverUI(touch.fingerId))
            {
                Rotate(
                    touch.deltaPosition.x *
                    touchRotationSpeed,
                    -touch.deltaPosition.y *
                    touchRotationSpeed);
            }
        }
        else if (Input.touchCount >= 2)
        {
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);

            float previous = Vector2.Distance(
                a.position - a.deltaPosition,
                b.position - b.deltaPosition);

            float current = Vector2.Distance(
                a.position, b.position);

            ApplyZoom(
                (current - previous) * 0.005f);
        }
        else
        {
            if (Input.GetMouseButton(0) &&
                !PointerOverUI())
            {
                Rotate(
                    Input.GetAxis("Mouse X") *
                    mouseRotationSpeed,
                    -Input.GetAxis("Mouse Y") *
                    mouseRotationSpeed);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");

            if (Mathf.Abs(scroll) > 0.0001f)
            {
                ApplyZoom(scroll * zoomSpeed * 10f);
            }

            // Zoom avec clavier
            if (Input.GetKey(KeyCode.Equals) ||
                Input.GetKey(KeyCode.KeypadPlus))
            {
                ApplyZoom(Time.deltaTime * 1.5f);
            }

            // Zoom arrière avec plusieurs touches
            if (Input.GetKey(KeyCode.Minus) ||
                Input.GetKey(KeyCode.KeypadMinus) ||
                Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.S))
            {
                ApplyZoom(-Time.deltaTime * 1.5f);
            }
        }
    }

    bool PointerOverUI(int fingerId = -1)
    {
        if (EventSystem.current == null)
            return false;

        if (fingerId >= 0)
            return EventSystem.current
                .IsPointerOverGameObject(fingerId);

        return EventSystem.current
            .IsPointerOverGameObject();
    }

    void Rotate(float yaw, float pitch)
    {
        transform.Rotate(
            Vector3.up, yaw, Space.Self);

        transform.Rotate(
            Vector3.right, pitch, Space.Self);
    }

    void ApplyZoom(float delta)
    {
        if (Mathf.Abs(delta) < 0.00001f)
            return;

        zoom = Mathf.Clamp(
            zoom + delta,
            minZoom,
            maxZoom);

        transform.localScale = baseScale * zoom;
    }

    public void ToggleAutoRotate()
    {
        autoRotate = !autoRotate;
    }
}
