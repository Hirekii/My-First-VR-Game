using UnityEngine;
using UnityEngine.InputSystem;

public class MapController : MonoBehaviour
{
    [Header("Связи")]
    public TargetManager targetManager;
    public RectTransform mapRect;
    public RectTransform targetMarker;

    [Header("Визуал карты и открытие")]
    public GameObject mapVisualRoot;
    public bool startOpen = false;
    public InputActionProperty toggleMapAction;
    public Key fallbackKey = Key.M;

    [Header("Границы карты в мире (X, Z)")]
    public Vector2 worldMin = new Vector2(-74.24f, -74.79f);
    public Vector2 worldMax = new Vector2(75.76f, 75.21f);

    [Header("Режим ориентирования")]
    public bool showTargetMarker = true;
    public bool invertX = false;
    public bool invertZ = false;
    public bool clampToMap = true;

    private bool isMapOpen;
    private bool subscribedToAction;

    private void Awake()
    {
        isMapOpen = startOpen;
        ApplyMapVisibility();
        UpdateMarkerPosition();
    }

    private void OnEnable()
    {
        SubscribeToggleAction();
        ApplyMapVisibility();
        UpdateMarkerPosition();
    }

    private void OnDisable()
    {
        UnsubscribeToggleAction();
    }

    private void SubscribeToggleAction()
    {
        if (subscribedToAction || toggleMapAction.action == null) return;

        toggleMapAction.action.Enable();
        toggleMapAction.action.performed += OnToggleMapPerformed;
        subscribedToAction = true;
    }

    private void UnsubscribeToggleAction()
    {
        if (!subscribedToAction) return;

        if (toggleMapAction.action != null)
        {
            toggleMapAction.action.performed -= OnToggleMapPerformed;
            toggleMapAction.action.Disable();
        }

        subscribedToAction = false;
    }

    private void OnToggleMapPerformed(InputAction.CallbackContext ctx)
    {
        ToggleMap();
    }

    public void ToggleMap()
    {
        SetMapOpen(!isMapOpen);
    }

    public void SetMapOpen(bool open)
    {
        isMapOpen = open;
        ApplyMapVisibility();
        UpdateMarkerPosition();
    }

    private void ApplyMapVisibility()
    {
        if (mapVisualRoot != null && mapVisualRoot.activeSelf != isMapOpen)
            mapVisualRoot.SetActive(isMapOpen);
    }

    private void Update()
    {
        if (!subscribedToAction && toggleMapAction.action != null)
            SubscribeToggleAction();

        if (Keyboard.current != null && Keyboard.current[fallbackKey].wasPressedThisFrame)
            ToggleMap();

        UpdateMarkerPosition();
    }

    private void UpdateMarkerPosition()
    {
        if (targetMarker == null || mapRect == null) return;

        bool hasTarget =
            showTargetMarker &&
            targetManager != null &&
            !targetManager.IsRoundFinished &&
            targetManager.CurrentTarget != null;

        if (targetMarker.gameObject.activeSelf != hasTarget)
            targetMarker.gameObject.SetActive(hasTarget);

        if (!hasTarget) return;

        if (isMapOpen)
            Canvas.ForceUpdateCanvases();

        targetMarker.anchoredPosition = WorldToMap(targetManager.CurrentTarget.position);
    }

    private Vector2 WorldToMap(Vector3 worldPos)
    {
        float ny = Mathf.InverseLerp(worldMin.x, worldMax.x, worldPos.x);
        if (invertX) ny = 1f - ny;

        float nz = Mathf.InverseLerp(worldMin.y, worldMax.y, worldPos.z);
        float nx = 1f - nz;
        if (invertZ) nx = 1f - nx;

        if (clampToMap)
        {
            nx = Mathf.Clamp01(nx);
            ny = Mathf.Clamp01(ny);
        }

        float width = mapRect.rect.width;
        float height = mapRect.rect.height;

        return new Vector2((nx - 0.5f) * width, (ny - 0.5f) * height);
    }
}