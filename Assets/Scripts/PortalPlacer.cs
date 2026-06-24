using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Handles AR plane detection and portal placement.
/// Raycasts from screen center onto detected planes and instantiates the portal prefab.
/// </summary>
public class PortalPlacer : MonoBehaviour
{
    [Header("AR References")]
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private ARPlaneManager arPlaneManager;
    [SerializeField] private ARAnchorManager arAnchorManager;

    [Header("Portal")]
    [SerializeField] private GameObject portalPrefab;
    [SerializeField] private GameObject placementIndicator;

    [Header("UI")]
    [SerializeField] private UIManager uiManager;

    [Header("Settings")]
    [SerializeField] private float portalSpawnHeight = 0f; // Offset from floor
    [SerializeField] private bool allowRepositioning = false;

    private GameObject spawnedPortal;
    private bool portalPlaced = false;
    private bool placementEnabled = false;
    private List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();
    private Pose currentPlacementPose;
    private bool poseIsValid = false;

    private void Start()
    {
        if (placementIndicator != null)
            placementIndicator.SetActive(false);

        // Auto-create a placement indicator if none assigned
        if (placementIndicator == null)
        {
            placementIndicator = CreateDefaultIndicator();
            placementIndicator.SetActive(false);
        }
    }

    private void Update()
    {
        // Poll for plane detection (AR Foundation 6.x compatible)
        if (!placementEnabled && arPlaneManager != null && arPlaneManager.trackables.count > 0)
        {
            placementEnabled = true;
            if (uiManager != null)
                uiManager.OnPlaneDetected();
        }

        if (portalPlaced && !allowRepositioning)
            return;

        UpdatePlacementPose();
        UpdatePlacementIndicator();
    }

    /// <summary>
    /// Raycasts from the center of the screen to find a valid placement surface.
    /// </summary>
    private void UpdatePlacementPose()
    {
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

        poseIsValid = arRaycastManager != null &&
                      arRaycastManager.Raycast(screenCenter, raycastHits, TrackableType.PlaneWithinPolygon);

        if (poseIsValid)
        {
            currentPlacementPose = raycastHits[0].pose;

            // Make the portal face TOWARD the camera (not away!)
            Vector3 cameraForward = Camera.main.transform.forward;
            Vector3 cameraBearing = new Vector3(cameraForward.x, 0, cameraForward.z).normalized;
            currentPlacementPose.rotation = Quaternion.LookRotation(-cameraBearing);
        }
    }

    /// <summary>
    /// Shows/hides the placement reticle at the valid pose.
    /// </summary>
    private void UpdatePlacementIndicator()
    {
        if (placementIndicator == null)
            return;

        if (poseIsValid && placementEnabled && !portalPlaced)
        {
            placementIndicator.SetActive(true);
            placementIndicator.transform.SetPositionAndRotation(
                currentPlacementPose.position,
                currentPlacementPose.rotation
            );
        }
        else
        {
            placementIndicator.SetActive(false);
        }
    }

    /// <summary>
    /// Called by UIManager when user taps "Place Portal" button.
    /// Spawns the portal at the current valid placement pose.
    /// </summary>
    public void TryPlacePortal()
    {
        if (!poseIsValid)
        {
            Debug.LogWarning("PortalPlacer: No valid placement pose found. Aim at a detected floor plane.");
            return;
        }

        if (portalPlaced && !allowRepositioning)
        {
            Debug.Log("PortalPlacer: Portal already placed.");
            return;
        }

        // Destroy existing portal if repositioning
        if (spawnedPortal != null)
            Destroy(spawnedPortal);

        Vector3 spawnPosition = currentPlacementPose.position + Vector3.up * portalSpawnHeight;
        Quaternion spawnRotation = currentPlacementPose.rotation;

        // Instantiate the portal
        spawnedPortal = Instantiate(portalPrefab, spawnPosition, spawnRotation);

        // Start with spawn animation
        PortalController portalController = spawnedPortal.GetComponent<PortalController>();
        if (portalController != null)
        {
            portalController.Initialize(Camera.main.transform);
        }

        portalPlaced = true;

        // Hide placement indicator
        if (placementIndicator != null)
            placementIndicator.SetActive(false);

        // Hide detected planes for cleaner visuals
        SetPlanesActive(false);

        // Notify UI
        if (uiManager != null)
            uiManager.OnPortalPlaced();

        Debug.Log($"PortalPlacer: Portal placed at {spawnPosition}");
    }

    /// <summary>
    /// Removes the currently placed portal and returns to scanning mode.
    /// </summary>
    public void ResetPlacement()
    {
        if (spawnedPortal != null)
        {
            Destroy(spawnedPortal);
            spawnedPortal = null;
        }

        portalPlaced = false;
        placementEnabled = false;
        poseIsValid = false;

        SetPlanesActive(true);

        if (placementIndicator != null)
            placementIndicator.SetActive(false);

        Debug.Log("PortalPlacer: Portal reset. Back to scanning.");
    }

    /// <summary>
    /// Hides or shows all detected AR planes.
    /// </summary>
    private void SetPlanesActive(bool active)
    {
        if (arPlaneManager == null) return;

        foreach (var plane in arPlaneManager.trackables)
        {
            plane.gameObject.SetActive(active);
        }

        // Optionally stop detecting new planes
        arPlaneManager.enabled = active;
    }

    /// <summary>
    /// Creates a simple ring indicator to show where the portal will be placed.
    /// Uses Sprites/Default shader which is always available on all platforms.
    /// </summary>
    private GameObject CreateDefaultIndicator()
    {
        GameObject indicator = new GameObject("PlacementIndicator");

        // Outer ring using a flattened cylinder
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Ring";
        ring.transform.SetParent(indicator.transform, false);
        ring.transform.localScale = new Vector3(0.8f, 0.003f, 0.8f);
        ring.transform.localPosition = Vector3.zero;

        // Use Sprites/Default — guaranteed to be available on mobile
        Renderer rend = ring.GetComponent<Renderer>();
        Material indicatorMat = new Material(Shader.Find("Sprites/Default"));
        indicatorMat.color = new Color(0f, 1f, 0.5f, 0.5f);
        indicatorMat.renderQueue = 3000;
        rend.material = indicatorMat;

        // Remove collider
        Destroy(ring.GetComponent<Collider>());

        // Arrow indicator (flattened cube pointing forward)
        GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arrow.name = "Arrow";
        arrow.transform.SetParent(indicator.transform, false);
        arrow.transform.localScale = new Vector3(0.05f, 0.005f, 0.2f);
        arrow.transform.localPosition = new Vector3(0f, 0.005f, 0.3f);

        Renderer arrowRend = arrow.GetComponent<Renderer>();
        Material arrowMat = new Material(Shader.Find("Sprites/Default"));
        arrowMat.color = new Color(1f, 0.4f, 0f, 0.8f);
        arrowMat.renderQueue = 3000;
        arrowRend.material = arrowMat;

        Destroy(arrow.GetComponent<Collider>());

        return indicator;
    }
}
