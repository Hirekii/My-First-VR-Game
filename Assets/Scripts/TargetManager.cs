using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using TMPro;

public class TargetManager : MonoBehaviour
{
    [Header("Точки и визуал")]
    public Transform[] targetPoints;
    public GameObject debugTargetMarker;
    public GameObject flagPrefab;
    public GameObject heldFlagVisual;

    [Header("UI")]
    public TMP_Text hintText;
    public ResultsHudController resultsHud;

    [Header("Возврат на старт")]
    public Transform playerRoot;
    public Transform startSpawnPoint;

    [Header("Раунд и точность")]
    public int checkpointsPerRound = 5;
    public float goodDistanceMeters = 5f;

    [Header("VR Ввод (Гарнитура)")]
    public InputActionProperty placeFlagAction;

    [Header("Постановка и тест (ПК)")]
    public Transform testOrigin;
    public Transform flagPlacementOrigin;
    public LayerMask groundMask = ~0;
    public float raycastHeight = 2f;
    public float raycastDistance = 15f;
    public KeyCode testPlaceFlagKey = KeyCode.F;

    private readonly List<int> remainingIndices = new List<int>();
    private Transform currentTarget;
    private GameObject spawnedFlag;

    private Vector3 initialPlayerPos;
    private Quaternion initialPlayerRot;
    private bool hasInitialPose;

    public int CompletedCount { get; private set; }
    public float LastErrorMeters { get; private set; } = -1f;
    public bool IsRoundFinished { get; private set; }
    public Transform CurrentTarget => currentTarget;

    void OnEnable()
    {
        if (placeFlagAction.action != null)
        {
            placeFlagAction.action.Enable();
            placeFlagAction.action.performed += OnPlaceFlagPerformed;
        }
    }

    void OnDisable()
    {
        if (placeFlagAction.action != null)
        {
            placeFlagAction.action.performed -= OnPlaceFlagPerformed;
            placeFlagAction.action.Disable();
        }
    }

    void Start()
    {
        if (playerRoot != null)
        {
            initialPlayerPos = playerRoot.position;
            initialPlayerRot = playerRoot.rotation;
            hasInitialPose = true;
        }

        StartNewRound();
    }

    void Update()
    {
        if (!IsRoundFinished && Input.GetKeyDown(testPlaceFlagKey))
        {
            TryPlaceFlag();
        }
    }

    private void OnPlaceFlagPerformed(InputAction.CallbackContext context)
    {
        TryPlaceFlag();
    }

    public void TryPlaceFlag()
    {
        if (IsRoundFinished) return;

        Vector3 originPos = GetPlacementOriginPosition();
        if (originPos != Vector3.zero)
        {
            Vector3 groundedPos = SnapToGround(originPos);
            PlaceFlag(groundedPos);
        }
    }

    private Vector3 GetPlacementOriginPosition()
    {
        if (flagPlacementOrigin != null)
            return flagPlacementOrigin.position;
        if (testOrigin != null)
            return testOrigin.position;
        return Vector3.zero;
    }

    private Vector3 SnapToGround(Vector3 origin)
    {
        Vector3 rayStart = origin + Vector3.up * raycastHeight;
        Transform playerIgnoreRoot = playerRoot != null ? playerRoot : (testOrigin != null ? testOrigin.root : null);

        RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, raycastDistance, groundMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (playerIgnoreRoot != null && hit.transform.root == playerIgnoreRoot)
                continue;

            Debug.Log($"Raycast попал в: {hit.collider.name} (y={hit.point.y:F2})");
            return hit.point;
        }

        if (Terrain.activeTerrain != null)
        {
            float terrainY = Terrain.activeTerrain.SampleHeight(origin) + Terrain.activeTerrain.transform.position.y;
            return new Vector3(origin.x, terrainY, origin.z);
        }

        return new Vector3(origin.x, 0f, origin.z);
    }

    public void StartNewRound()
    {
        CompletedCount = 0;
        LastErrorMeters = -1f;
        IsRoundFinished = false;

        TeleportPlayerToStart();

        remainingIndices.Clear();
        for (int i = 0; i < targetPoints.Length; i++)
        {
            if (targetPoints[i] != null)
                remainingIndices.Add(i);
        }

        int availableCount = Mathf.Min(checkpointsPerRound, remainingIndices.Count);
        if (resultsHud != null)
            resultsHud.InitRound(availableCount);

        if (spawnedFlag != null)
            spawnedFlag.SetActive(false);

        if (heldFlagVisual != null)
            heldFlagVisual.SetActive(true);

        PickNextTarget();
    }

    private void TeleportPlayerToStart()
    {
        if (playerRoot == null) return;
        if (startSpawnPoint == null && !hasInitialPose) return;

        Vector3 targetPos = startSpawnPoint != null ? startSpawnPoint.position : initialPlayerPos;
        Quaternion targetRot = startSpawnPoint != null ? startSpawnPoint.rotation : initialPlayerRot;

        CharacterController cc = playerRoot.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        Rigidbody rb = playerRoot.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        playerRoot.SetPositionAndRotation(targetPos, targetRot);

        if (cc != null) cc.enabled = true;
    }

    public void PickNextTarget()
    {
        if (targetPoints == null || targetPoints.Length == 0) return;

        int targetCount = Mathf.Min(checkpointsPerRound, targetPoints.Length);
        if (CompletedCount >= targetCount || remainingIndices.Count == 0)
        {
            IsRoundFinished = true;
            if (debugTargetMarker != null) debugTargetMarker.SetActive(false);
            if (heldFlagVisual != null) heldFlagVisual.SetActive(false);
            UpdateHint($"Раунд завершён! КП: {CompletedCount}/{targetCount}");
            Debug.Log($"Раунд завершён! Отмечено КП: {CompletedCount}/{targetCount}");
            return;
        }

        int listPos = Random.Range(0, remainingIndices.Count);
        int pointIndex = remainingIndices[listPos];
        remainingIndices.RemoveAt(listPos);

        currentTarget = targetPoints[pointIndex];

        if (heldFlagVisual != null)
            heldFlagVisual.SetActive(true);

        if (debugTargetMarker != null)
        {
            debugTargetMarker.transform.position = currentTarget.position;
            debugTargetMarker.SetActive(true);
        }

        UpdateHint($"КП {CompletedCount + 1}/{targetCount} — курок / {testPlaceFlagKey}, чтобы поставить флажок");
        Debug.Log($"КП {CompletedCount + 1}/{targetCount}. Цель выбрана: {currentTarget.name}");
    }

    public float PlaceFlag(Vector3 flagWorldPosition)
    {
        if (IsRoundFinished || currentTarget == null) return -1f;

        if (flagPrefab != null)
        {
            if (spawnedFlag == null)
                spawnedFlag = Instantiate(flagPrefab, flagWorldPosition, Quaternion.identity);
            else
            {
                spawnedFlag.transform.position = flagWorldPosition;
                spawnedFlag.SetActive(true);
            }
        }

        if (heldFlagVisual != null)
            heldFlagVisual.SetActive(false);

        Vector2 flagXZ = new Vector2(flagWorldPosition.x, flagWorldPosition.z);
        Vector2 targetXZ = new Vector2(currentTarget.position.x, currentTarget.position.z);
        LastErrorMeters = Vector2.Distance(flagXZ, targetXZ);

        int stepIndex = CompletedCount;
        CompletedCount++;

        int targetCount = Mathf.Min(checkpointsPerRound, targetPoints.Length);
        string verdict = LastErrorMeters <= goodDistanceMeters ? "Точно" : "Мимовато";

        UpdateHint($"Промах: {LastErrorMeters:F2} м ({verdict}) | {CompletedCount}/{targetCount}");
        Debug.Log($"Флажок поставлен! Промах до {currentTarget.name}: {LastErrorMeters:F2} м ({verdict}). Прогресс: {CompletedCount}/{targetCount}");

        if (resultsHud != null)
            resultsHud.RecordPointResult(stepIndex, currentTarget.name, LastErrorMeters, verdict, CompletedCount, targetCount);

        PickNextTarget();
        return LastErrorMeters;
    }

    private void UpdateHint(string text)
    {
        if (hintText != null)
            hintText.text = text;
    }

    public void PlaceFlagFromSelect(SelectEnterEventArgs args)
    {
        if (IsRoundFinished) return;

        if (args.interactorObject is XRRayInteractor rayInteractor &&
            rayInteractor.TryGetCurrent3DRaycastHit(out RaycastHit hit))
        {
            Vector3 groundedPos = SnapToGround(hit.point);
            PlaceFlag(groundedPos);
        }
    }
}