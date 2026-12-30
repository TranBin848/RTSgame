using UnityEngine;

// Placement samples the pointer in GameManager.LateUpdate after camera motion.
[DefaultExecutionOrder(-10)]
public class CameraController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float m_PanSpeed = 20f;
    [SerializeField] private float m_EdgeSize = 30f;
    [SerializeField] private float m_Smoothing = 10f;

    [Header("Zoom Settings")]
    [SerializeField] private float m_ZoomSpeed = 5f;
    [SerializeField] private float m_MinZoom = 3f;
    [SerializeField] private float m_MaxZoom = 15f;

    private Camera m_MainCamera;
    private Vector3 m_DragOrigin;
    private bool m_IsDragging;
    private Vector3 m_CurrentVelocity;
    private bool m_PanFromWorld;

    public bool LockCamera { get; set; }
    internal float ClampGuideZoom(float size) => Mathf.Clamp(size, m_MinZoom, m_MaxZoom);
    public Camera ViewCamera => m_MainCamera;
    public void RestoreLoadedView(RTS.SaveLoad.ViewSaveData view)
    {
        if (view.Zoom < m_MinZoom || view.Zoom > m_MaxZoom) throw new System.ArgumentException("Saved camera zoom exceeds scene bounds.");
        transform.position = new Vector3(view.Camera.X, view.Camera.Y, transform.position.z);
        m_MainCamera.orthographicSize = view.Zoom; m_CurrentVelocity = Vector3.zero; m_IsDragging = false;
    }

    public void Initialize(Camera camera)
    {
        if (camera == null || camera.gameObject.scene != gameObject.scene) throw new System.ArgumentException("Camera controller requires its scene camera.");
        if (m_MainCamera != null && m_MainCamera != camera) throw new System.InvalidOperationException("Camera controller already has a camera.");
        m_MainCamera = camera;
    }

    private void Start()
    {
        if (m_MainCamera == null) m_MainCamera = GetComponent<Camera>();
    }

    SpriteRenderer m_Ocean;
    Bounds m_Coast;

    internal void SetCoast(Bounds coast, SpriteRenderer ocean)
    {
        m_Coast = coast;
        m_Ocean = ocean;
        FitOcean();
    }

    void FitOcean()
    {
        if (!m_Ocean || !m_MainCamera) return;
        var cameraTransform = m_MainCamera.transform;
        var position = cameraTransform.position;
        position.x = Mathf.Clamp(position.x, m_Coast.min.x, m_Coast.max.x);
        position.y = Mathf.Clamp(position.y, m_Coast.min.y, m_Coast.max.y);
        cameraTransform.position = position;
        float height = 2 * m_MainCamera.orthographicSize;
        Vector2 size = m_Ocean.sprite.bounds.size;
        m_Ocean.transform.localScale = new Vector3((m_Coast.size.x + height * m_MainCamera.aspect + 4) / size.x,
            (m_Coast.size.y + height + 4) / size.y, 1);
    }

    private void LateUpdate()
    {
        if (KingdomLoading.Active || LockCamera || m_MainCamera == null)
        {
            return;
        }

        HandleTouchPanning();
        HandleMouseAndKeyboardPanning();
        HandleZoom();
        FitOcean();
    }

    private void HandleTouchPanning()
    {
        if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began)
            m_PanFromWorld = !GameUtils.IsTouchOverUI(Input.GetTouch(0));
        else if (Input.touchCount != 1)
            m_PanFromWorld = false;

        if (m_PanFromWorld && Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Moved)
        {
            Vector2 touchDeltaPosition = Input.GetTouch(0).deltaPosition;
            Vector2 normalizedDelta = touchDeltaPosition / new Vector2(Screen.width, Screen.height);
            m_MainCamera.transform.Translate(-normalizedDelta.x * m_PanSpeed, -normalizedDelta.y * m_PanSpeed, 0);
        }
    }

    private void HandleMouseAndKeyboardPanning()
    {
        if (!Application.isFocused) { m_CurrentVelocity = Vector3.zero; return; }
        if (Input.touchCount > 0) return;

        Vector3 moveDirection = Vector3.zero;

        // Bàn phím (WASD / Arrows)
        moveDirection.x = Input.GetAxisRaw("Horizontal");
        moveDirection.y = Input.GetAxisRaw("Vertical");

        // Edge Scrolling (Di chuyển khi chuột ở rìa màn hình)
        Vector3 mousePos = Input.mousePosition;
        if (mousePos.x >= 0 && mousePos.x <= Screen.width && mousePos.y >= 0 && mousePos.y <= Screen.height)
        {
            if (mousePos.x >= Screen.width - m_EdgeSize) moveDirection.x += 1f;
            else if (mousePos.x <= m_EdgeSize) moveDirection.x -= 1f;

            if (mousePos.y >= Screen.height - m_EdgeSize) moveDirection.y += 1f;
            else if (mousePos.y <= m_EdgeSize) moveDirection.y -= 1f;
        }

        // Kéo thả bằng chuột giữa (Middle Mouse Button)
        if (Input.GetMouseButtonDown(2))
        {
            m_DragOrigin = m_MainCamera.ScreenToWorldPoint(Input.mousePosition);
            m_IsDragging = true;
            m_CurrentVelocity = Vector3.zero; // Reset velocity khi bắt đầu kéo
        }

        if (Input.GetMouseButton(2))
        {
            Vector3 difference = m_DragOrigin - m_MainCamera.ScreenToWorldPoint(Input.mousePosition);
            m_MainCamera.transform.position += difference;
        }
        else
        {
            m_IsDragging = false;
        }

        // Áp dụng mượt mà (Smoothing) cho Edge Scroll và Keyboard
        if (!m_IsDragging)
        {
            Vector3 targetVelocity = moveDirection.normalized * m_PanSpeed;
            m_CurrentVelocity = Vector3.Lerp(m_CurrentVelocity, targetVelocity, Time.deltaTime * m_Smoothing);
            m_MainCamera.transform.Translate(m_CurrentVelocity * Time.deltaTime, Space.World);
        }
    }

    private void HandleZoom()
    {
        if (Input.touchCount == 2)
        {
            Touch touchZero = Input.GetTouch(0);
            Touch touchOne = Input.GetTouch(1);

            Vector2 touchZeroPrevPos = touchZero.position - touchZero.deltaPosition;
            Vector2 touchOnePrevPos = touchOne.position - touchOne.deltaPosition;

            float prevMagnitude = (touchZeroPrevPos - touchOnePrevPos).magnitude;
            float currentMagnitude = (touchZero.position - touchOne.position).magnitude;

            float difference = currentMagnitude - prevMagnitude;
            Zoom(difference * 0.01f);
        }
        else if (Input.touchCount == 0)
        {
            float scrollData = Input.GetAxis("Mouse ScrollWheel");
            if (scrollData != 0.0f)
            {
                Zoom(scrollData * m_ZoomSpeed);
            }
        }
    }

    private void Zoom(float increment)
    {
        if (m_MainCamera.orthographic)
        {
            m_MainCamera.orthographicSize -= increment;
            m_MainCamera.orthographicSize = Mathf.Clamp(m_MainCamera.orthographicSize, m_MinZoom, m_MaxZoom);
        }
        else
        {
            Vector3 pos = m_MainCamera.transform.position;
            pos += m_MainCamera.transform.forward * increment;
            m_MainCamera.transform.position = pos;
        }
    }

    public void FocusWorldPosition(Vector3 worldPosition)
    {
        if (m_MainCamera == null)
        {
            m_MainCamera = GetComponent<Camera>();
        }

        if (m_MainCamera == null)
        {
            return;
        }

        Vector3 currentPosition = m_MainCamera.transform.position;
        m_MainCamera.transform.position = new Vector3(worldPosition.x, worldPosition.y, currentPosition.z);
        m_CurrentVelocity = Vector3.zero;
    }
}
