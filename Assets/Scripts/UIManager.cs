using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the instructional UI flow for the AR Portal experience.
/// States: Welcome → Scanning → ReadyToPlace → Exploring
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject welcomePanel;
    [SerializeField] private GameObject scanningPanel;
    [SerializeField] private GameObject placePanel;
    [SerializeField] private GameObject explorePanel;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button placePortalButton;
    [SerializeField] private Button exitButton;

    [Header("Scanning Feedback")]
    [SerializeField] private TextMeshProUGUI scanningText;
    [SerializeField] private Image scanningProgressFill;

    [Header("References")]
    [SerializeField] private PortalPlacer portalPlacer;

    public enum UIState
    {
        Welcome,
        Scanning,
        ReadyToPlace,
        Exploring
    }

    private UIState currentState = UIState.Welcome;
    private float scanProgress = 0f;
    private bool planeDetected = false;

    private void Start()
    {
        // Wire up button listeners
        if (startButton != null)
            startButton.onClick.AddListener(OnStartButtonClicked);

        if (placePortalButton != null)
            placePortalButton.onClick.AddListener(OnPlacePortalClicked);

        if (exitButton != null)
            exitButton.onClick.AddListener(OnExitButtonClicked);

        SetState(UIState.Welcome);
    }

    /// <summary>
    /// Transitions the UI to a new state.
    /// </summary>
    public void SetState(UIState newState)
    {
        currentState = newState;

        // Hide all panels
        if (welcomePanel != null) welcomePanel.SetActive(false);
        if (scanningPanel != null) scanningPanel.SetActive(false);
        if (placePanel != null) placePanel.SetActive(false);
        if (explorePanel != null) explorePanel.SetActive(false);

        // Show the active panel
        switch (currentState)
        {
            case UIState.Welcome:
                if (welcomePanel != null) welcomePanel.SetActive(true);
                break;

            case UIState.Scanning:
                if (scanningPanel != null) scanningPanel.SetActive(true);
                scanProgress = 0f;
                UpdateScanningText("Move your phone slowly to scan the floor...");
                break;

            case UIState.ReadyToPlace:
                if (placePanel != null) placePanel.SetActive(true);
                break;

            case UIState.Exploring:
                if (explorePanel != null) explorePanel.SetActive(true);
                break;
        }
    }

    /// <summary>
    /// Called when a plane is first detected by the AR system.
    /// Transitions from Scanning → ReadyToPlace.
    /// </summary>
    public void OnPlaneDetected()
    {
        if (!planeDetected && currentState == UIState.Scanning)
        {
            planeDetected = true;
            SetState(UIState.ReadyToPlace);
        }
    }

    /// <summary>
    /// Called after the portal has been successfully placed.
    /// </summary>
    public void OnPortalPlaced()
    {
        SetState(UIState.Exploring);
    }

    private void OnStartButtonClicked()
    {
        SetState(UIState.Scanning);
    }

    private void OnPlacePortalClicked()
    {
        if (portalPlacer != null)
        {
            portalPlacer.TryPlacePortal();
        }
    }

    private void OnExitButtonClicked()
    {
        if (portalPlacer != null)
            portalPlacer.ResetPlacement();

        planeDetected = false;
        SetState(UIState.Scanning);
    }

    private void UpdateScanningText(string message)
    {
        if (scanningText != null)
            scanningText.text = message;
    }

    private void Update()
    {
        // Animate scanning progress bar while in scanning state
        if (currentState == UIState.Scanning && scanningProgressFill != null)
        {
            scanProgress = Mathf.PingPong(Time.time * 0.5f, 1f);
            scanningProgressFill.fillAmount = scanProgress;
        }
    }
}
