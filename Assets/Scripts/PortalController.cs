using UnityEngine;
using System.Collections;

/// <summary>
/// Controls the 360° Video Portal using the Stencil Buffer.
///
/// BULLETPROOF APPROACH: Uses [SerializeField] Shader references instead of
/// Shader.Find() to guarantee shaders are included in device builds.
/// Drag shader files into the Inspector fields.
///
/// OUTSIDE: Mask writes stencil=1, sphere Comp=Equal → video only through window
/// INSIDE:  Mask disabled, sphere Comp=Always → full 360° immersion
/// </summary>
public class PortalController : MonoBehaviour
{
    [Header("Shader References (REQUIRED — drag .shader files here)")]
    [Tooltip("Drag Assets/Shaders/StencilMask.shader here")]
    [SerializeField] private Shader stencilMaskShader;

    [Tooltip("Drag Assets/Shaders/StencilContent.shader here")]
    [SerializeField] private Shader stencilContentShader;

    [Header("Portal Components")]
    [Tooltip("The quad that acts as the stencil mask (portal window)")]
    [SerializeField] private Renderer portalMaskRenderer;

    [Tooltip("The inverted sphere showing the 360° video")]
    [SerializeField] private Renderer arenaSphereRenderer;

    [Tooltip("Optional: additional objects gated by stencil (floor, props)")]
    [SerializeField] private Renderer[] additionalStencilContent;

    [Tooltip("The visible door frame geometry")]
    [SerializeField] private GameObject portalFrame;

    [Tooltip("Detects when camera crosses the portal plane")]
    [SerializeField] private PortalTrigger portalTrigger;

    [Tooltip("Manages video playback on the sphere")]
    [SerializeField] private PortalVideoPlayer videoPlayer;

    [Header("Spawn Animation")]
    [SerializeField] private float spawnDuration = 0.8f;
    [SerializeField] private AnimationCurve spawnCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Audio")]
    [SerializeField] private AudioSource ambientAudio;
    [SerializeField] private float audioFadeSpeed = 2f;
    [SerializeField] private float maxVolume = 0.8f;
    [SerializeField] private float audibleDistance = 5f;

    private const int StencilComp_Equal  = 3;
    private const int StencilComp_NotEqual = 6;
    private const int StencilComp_Always = 8;

    private Transform cameraTransform;
    private bool isInside = false;
    private bool isInitialized = false;
    private Material sphereMaterialInstance;
    private Material[] contentMaterialInstances;

    // ─────────────────────────────────────────────────────────────────────

    public void Initialize(Transform camera)
    {
        cameraTransform = camera;
        isInitialized = true;

        // Step 1: Find renderers
        AutoFindRenderers();

        // Step 2: Find video player if not assigned
        if (videoPlayer == null)
            videoPlayer = GetComponent<PortalVideoPlayer>();
        if (videoPlayer == null)
            videoPlayer = GetComponentInChildren<PortalVideoPlayer>();

        // Step 3: Create mask material with correct shader
        CreateMaskMaterial();

        // Step 4: Init video player — creates sphere material + starts video
        if (videoPlayer != null)
        {
            if (arenaSphereRenderer != null)
                videoPlayer.SetSphereRenderer(arenaSphereRenderer);

            videoPlayer.Initialize();
        }
        else
        {
            Debug.LogError("[Portal] ❌ No PortalVideoPlayer found!");
        }

        // Step 5: Fix content materials
        CreateContentMaterials();

        // Step 6: Cache material instances (AFTER video player set them up)
        CacheMaterials();

        // Step 7: Start in OUTSIDE mode
        SetInsideState(false);

        // Step 8: Spawn animation
        StartCoroutine(SpawnAnimation());

        // Step 9: Wire trigger
        if (portalTrigger != null)
        {
            portalTrigger.OnPortalCrossed += HandlePortalCrossed;
        }
        else
        {
            Debug.LogError("[Portal] ❌ No PortalTrigger — inside/outside won't work!");
        }

        // Step 10: Start audio muted
        if (ambientAudio != null)
        {
            ambientAudio.volume = 0f;
            ambientAudio.Play();
        }

        // Diagnostic summary
        Debug.Log($"[Portal] ✅ INITIALIZED\n" +
                  $"  Mask: {(portalMaskRenderer != null ? portalMaskRenderer.material.shader.name : "NULL")}\n" +
                  $"  Sphere: {(sphereMaterialInstance != null ? sphereMaterialInstance.shader.name : "NULL")}\n" +
                  $"  SphereTex: {(sphereMaterialInstance?.GetTexture("_MainTex") != null ? "YES" : "NO")}\n" +
                  $"  VideoPlayer: {(videoPlayer != null ? "YES" : "NO")}\n" +
                  $"  Trigger: {(portalTrigger != null ? "YES" : "NO")}");
    }

    // ─────────────────────────────────────────────────────────────────────
    // MATERIAL CREATION
    // ─────────────────────────────────────────────────────────────────────

    private void CreateMaskMaterial()
    {
        if (portalMaskRenderer == null)
        {
            Debug.LogError("[Portal] ❌ PortalMask renderer is NULL!");
            return;
        }

        Shader shader = ResolveShader(stencilMaskShader, "Custom/StencilMask", "StencilMask");
        if (shader == null) return;

        Material mat = new Material(shader);
        mat.name = "PortalMask_Runtime";
        mat.SetFloat("_StencilRef", 1f);
        portalMaskRenderer.material = mat;

        Debug.Log($"[Portal] ✅ Mask material: {shader.name}");
    }

    private void CreateContentMaterials()
    {
        if (additionalStencilContent == null || additionalStencilContent.Length == 0) return;

        Shader shader = ResolveShader(stencilContentShader, "Custom/StencilContent", "StencilContent");
        if (shader == null) return;

        foreach (var rend in additionalStencilContent)
        {
            if (rend == null) continue;

            // Preserve existing texture and color
            Material oldMat = rend.sharedMaterial;
            Texture oldTex = null;
            Color oldColor = Color.white;
            if (oldMat != null)
            {
                if (oldMat.HasTexture("_MainTex")) oldTex = oldMat.GetTexture("_MainTex");
                if (oldMat.HasColor("_Color")) oldColor = oldMat.color;
            }

            Material mat = new Material(shader);
            mat.name = $"{rend.gameObject.name}_Runtime";
            mat.SetFloat("_StencilRef", 1f);
            mat.SetFloat("_StencilComp", 3f); // Equal
            mat.SetFloat("_ZTestMode", 4f);   // LEqual
            if (oldTex != null) mat.SetTexture("_MainTex", oldTex);
            mat.SetColor("_Color", oldColor);

            rend.material = mat;
            Debug.Log($"[Portal] ✅ Content material for {rend.gameObject.name}: {shader.name}");
        }
    }

    /// <summary>
    /// Resolves shader: tries serialized reference first, then Shader.Find() fallback.
    /// </summary>
    private Shader ResolveShader(Shader serializedRef, string shaderName, string label)
    {
        if (serializedRef != null) return serializedRef;

        Debug.LogWarning($"[Portal] {label} shader not assigned, trying Shader.Find(\"{shaderName}\")...");
        Shader found = Shader.Find(shaderName);

        if (found == null)
        {
            Debug.LogError($"[Portal] ❌ Cannot find {label} shader! " +
                           $"Drag Assets/Shaders/{label}.shader into the Inspector field on PortalController.");
        }

        return found;
    }

    // ─────────────────────────────────────────────────────────────────────
    // STATE MANAGEMENT
    // ─────────────────────────────────────────────────────────────────────

    public void SetInsideState(bool inside)
    {
        isInside = inside;

        if (inside)
        {
            // INSIDE MODE
            if (portalMaskRenderer != null)
                portalMaskRenderer.enabled = true;
            if (portalFrame != null)
                portalFrame.SetActive(true);
            if (arenaSphereRenderer != null)
                arenaSphereRenderer.enabled = true;

            // Inverse portal when INSIDE:
            // show real world THROUGH portal (stencil==1),
            // show video outside portal (stencil!=1).
            SetStencilComp(sphereMaterialInstance, StencilComp_NotEqual);
            SetStencilCompArray(contentMaterialInstances, StencilComp_NotEqual);

            if (videoPlayer != null) videoPlayer.SetAudioMuted(false);

            Debug.Log("[Portal] → INSIDE (Comp=Always, audio ON)");
        }
        else
        {
            // OUTSIDE MODE
            if (portalMaskRenderer != null)
                portalMaskRenderer.enabled = true;
            if (portalFrame != null)
                portalFrame.SetActive(true);
            if (arenaSphereRenderer != null)
                arenaSphereRenderer.enabled = true;

            SetStencilComp(sphereMaterialInstance, StencilComp_Equal);
            SetStencilCompArray(contentMaterialInstances, StencilComp_Equal);

            if (videoPlayer != null) videoPlayer.SetAudioMuted(true);

            Debug.Log("[Portal] → OUTSIDE (Comp=Equal, audio OFF)");
        }
    }

    private void SetStencilComp(Material mat, int compValue)
    {
        if (mat == null) return;
        mat.SetFloat("_StencilComp", (float)compValue);
    }

    private void SetStencilCompArray(Material[] mats, int compValue)
    {
        if (mats == null) return;
        foreach (var mat in mats)
            SetStencilComp(mat, compValue);
    }

    // ─────────────────────────────────────────────────────────────────────
    // HELPERS
    // ─────────────────────────────────────────────────────────────────────

    private void CacheMaterials()
    {
        if (arenaSphereRenderer != null)
            sphereMaterialInstance = arenaSphereRenderer.material;

        if (additionalStencilContent != null)
        {
            contentMaterialInstances = new Material[additionalStencilContent.Length];
            for (int i = 0; i < additionalStencilContent.Length; i++)
            {
                if (additionalStencilContent[i] != null)
                    contentMaterialInstances[i] = additionalStencilContent[i].material;
            }
        }
    }

    private void AutoFindRenderers()
    {
        if (portalMaskRenderer == null)
        {
            var t = transform.Find("PortalMask");
            if (t != null) portalMaskRenderer = t.GetComponent<Renderer>();
        }

        if (arenaSphereRenderer == null)
        {
            var t = transform.Find("InsideWorld/ArenaSphere");
            if (t == null) t = transform.Find("ArenaSphere");
            if (t != null) arenaSphereRenderer = t.GetComponent<Renderer>();
        }
    }

    private void Update()
    {
        if (!isInitialized || cameraTransform == null) return;
        if (ambientAudio != null)
        {
            float target = isInside ? maxVolume : 0f;
            ambientAudio.volume = Mathf.Lerp(ambientAudio.volume, target,
                Time.deltaTime * audioFadeSpeed);
        }
    }

    private void HandlePortalCrossed(bool isNowInside)
    {
        Debug.Log($"[Portal] Crossed → {(isNowInside ? "INSIDE" : "OUTSIDE")}");
        SetInsideState(isNowInside);
    }

    private IEnumerator SpawnAnimation()
    {
        Vector3 targetScale = transform.localScale;
        transform.localScale = Vector3.zero;
        float elapsed = 0f;

        while (elapsed < spawnDuration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = targetScale * spawnCurve.Evaluate(elapsed / spawnDuration);
            yield return null;
        }

        transform.localScale = targetScale;
    }

    private void OnDestroy()
    {
        if (portalTrigger != null)
            portalTrigger.OnPortalCrossed -= HandlePortalCrossed;
    }
}
