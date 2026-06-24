using UnityEngine;
using System;

/// <summary>
/// Detects when the AR camera crosses through the portal plane.
/// Uses a trigger collider and dot-product to determine which side
/// the camera ends up on after passing through.
/// 
/// Event:
///   OnPortalCrossed(bool isNowInside) — camera has fully crossed the trigger
///     true  = camera is now on the INSIDE (behind the portal)
///     false = camera is now on the OUTSIDE (in front of the portal)
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class PortalTrigger : MonoBehaviour
{
    /// <summary>
    /// Fired when the camera exits the trigger after crossing through.
    /// bool = true if camera is now INSIDE the portal (behind it).
    /// </summary>
    public event Action<bool> OnPortalCrossed;

    [Header("Settings")]
    [Tooltip("Tag of the camera or its parent GameObject")]
    [SerializeField] private string cameraTag = "MainCamera";

    [Tooltip("The transform whose forward direction defines 'front' of the portal")]
    [SerializeField] private Transform portalPlane;

    private BoxCollider triggerCollider;
    private bool cameraWasInFront;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider>();
        triggerCollider.isTrigger = true;

        // If no portal plane reference, use this transform's parent (the portal root)
        if (portalPlane == null)
            portalPlane = transform.parent;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(cameraTag)) return;

        // Record which side the camera ENTERED from
        cameraWasInFront = IsCameraInFront(other.transform);
        Debug.Log($"PortalTrigger: Camera ENTERED trigger from {(cameraWasInFront ? "FRONT" : "BACK")}");
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(cameraTag)) return;

        // Check which side the camera is NOW on after exiting
        bool isNowInFront = IsCameraInFront(other.transform);
        Debug.Log($"PortalTrigger: Camera EXITED trigger, now on {(isNowInFront ? "FRONT" : "BACK")}");

        // Only fire if the camera actually CROSSED through (changed sides)
        if (cameraWasInFront != isNowInFront)
        {
            // Camera crossed through the portal!
            // If camera is now in BACK = user walked INSIDE
            // If camera is now in FRONT = user walked OUTSIDE
            bool isNowInside = !isNowInFront;
            Debug.Log($"PortalTrigger: Camera CROSSED through! Now {(isNowInside ? "INSIDE" : "OUTSIDE")}");
            OnPortalCrossed?.Invoke(isNowInside);
        }
        else
        {
            Debug.Log("PortalTrigger: Camera exited same side it entered — no crossing.");
        }
    }

    /// <summary>
    /// Determines if the camera is in front of the portal plane using dot product.
    /// Front = the side the portal is facing (positive forward direction).
    /// </summary>
    private bool IsCameraInFront(Transform cameraTransform)
    {
        if (portalPlane == null) return true;

        Vector3 toCamera = cameraTransform.position - portalPlane.position;
        float dot = Vector3.Dot(toCamera, portalPlane.forward);
        return dot > 0f;
    }
}
