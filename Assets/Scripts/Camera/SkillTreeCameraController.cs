using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Camera))]
public class SkillTreeCameraController : MonoBehaviour
{
    private Camera cam;

    [Header("Keyboard Movement")]
    [Min(0f)] public float keyboardMoveSpeed = 10f;

    [Header("Edge Scroll")]
    public float edgeSpeed = 5f;
    public float edgeSize = 20f;

    [Header("Zoom")]
    public float zoomSpeed = 5f;
    public float minZoom = 3f;
    public float maxZoom = 15f;
    public LayerMask zoomBlockLayers;
    

    [Header("Bounds")] 
    public Vector2 minBounds; // left bottom
    public Vector2 maxBounds; // right top

    [Header("Drag Block")]
    public LayerMask dragBlockLayers;

    private bool dragging;
    private Vector3 dragStartWorldPos;
    private Tween focusTween;

    public bool TryFocusOn(Vector3 worldPosition)
    {
        if (!isActiveAndEnabled || cam == null || !cam.isActiveAndEnabled)
            return false;

        CancelFocus();
        dragging = false;
        worldPosition.z = transform.position.z;
        focusTween = transform.DOMove(ClampedPosition(worldPosition), 0.32f)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .OnKill(() => focusTween = null);
        return true;
    }

    public void CancelFocus() => focusTween?.Kill();

    void OnDisable() => CancelFocus();

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Update()
    {
        HandleKeyboardMovement();
        HandleDrag();
        //HandleEdgeScroll();
        HandleZoom();
    }

    void HandleKeyboardMovement()
    {
        if (!Application.isFocused || !cam.isActiveAndEnabled || dragging)
            return;

        GameObject selected = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;
        if (selected != null &&
            (selected.GetComponentInParent<TMP_InputField>() != null ||
             selected.GetComponentInParent<InputField>() != null))
            return;

        Vector2 direction = Vector2.zero;
        if (Input.GetKey(KeyCode.W)) direction.y += 1f;
        if (Input.GetKey(KeyCode.S)) direction.y -= 1f;
        if (Input.GetKey(KeyCode.A)) direction.x -= 1f;
        if (Input.GetKey(KeyCode.D)) direction.x += 1f;

        if (direction.sqrMagnitude > 0f)
        {
            CancelFocus();
            Move((Vector3)direction.normalized * keyboardMoveSpeed * Time.deltaTime);
        }
    }
    
    void HandleDrag()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (!IsMouseOverThisCamera())
                return;
            
            // Tree dragging can start over a node.
            int dragBlockingMask = dragBlockLayers.value & ~LayerMask.GetMask("Node");
            if (IsPointerBlocked(dragBlockingMask))
                return;

            CancelFocus();
            dragging = true;
            dragStartWorldPos = GetMouseWorldPosition();
        }

        if (Input.GetMouseButton(0) && dragging)
        {
            Vector3 currentWorldPos = GetMouseWorldPosition();
            Vector3 delta = dragStartWorldPos - currentWorldPos;
            Move(delta);
        }

        if (Input.GetMouseButtonUp(0))
        {
            dragging = false;
        }
    }
    
    void HandleZoom()
    {
        float scroll = Input.mouseScrollDelta.y;

        if (Mathf.Abs(scroll) < 0.01f)
            return;

        if (!IsMouseOverThisCamera())
            return;

        if (!cam.orthographic)
            return;
        
        if (IsPointerBlocked(zoomBlockLayers))
            return;

        CancelFocus();
        Vector3 mouseWorldBeforeZoom = GetMouseWorldPosition();

        float targetSize = cam.orthographicSize - scroll * zoomSpeed;
        cam.orthographicSize = Mathf.Clamp(targetSize, minZoom, maxZoom);

        Vector3 mouseWorldAfterZoom = GetMouseWorldPosition();
        Vector3 compensationDelta = mouseWorldBeforeZoom - mouseWorldAfterZoom;
        Move(compensationDelta);
    }
    
    void Move(Vector3 delta)
    {
        transform.position = ClampedPosition(transform.position + delta);
    }
    
    Vector3 ClampedPosition(Vector3 pos)
    {
        float camHeight = cam.orthographicSize;
        float camWidth = camHeight * cam.aspect;

        pos.x = Mathf.Clamp(pos.x, minBounds.x + camWidth, maxBounds.x - camWidth);
        pos.y = Mathf.Clamp(pos.y, minBounds.y + camHeight, maxBounds.y - camHeight);

        return pos;
    }
    
    bool IsMouseOverThisCamera()
    {
        Vector3 vp = cam.ScreenToViewportPoint(Input.mousePosition);

        return vp.x >= 0 && vp.x <= 1 &&
               vp.y >= 0 && vp.y <= 1;
    }

    bool IsPointerBlocked(LayerMask layerMask)
    {
        if (EventSystem.current.IsPointerOverGameObject())
        {
            return true;
        }
        Vector2 worldPos = cam.ScreenToWorldPoint(Input.mousePosition);
        Collider2D hit = Physics2D.OverlapPoint(worldPos, layerMask);
        if (hit != null)
            return true;
        
        

        return false;
    }

    Vector3 GetMouseWorldPosition()
    {
        Vector3 mouse = Input.mousePosition;
        mouse.z = -cam.transform.position.z;

        Vector3 world = cam.ScreenToWorldPoint(mouse);
        world.z = transform.position.z;

        return world;
    }
}
