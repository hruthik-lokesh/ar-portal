using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Manages 360° video playback for the AR portal.
///
/// BULLETPROOF MATERIAL CREATION: Uses [SerializeField] Shader references
/// instead of Shader.Find() to guarantee the shader is included in builds.
/// Drag the InsideSphere.shader file into the Inspector field.
///
/// AUDIO: Starts MUTED. PortalController unmutes when inside.
/// </summary>
public class PortalVideoPlayer : MonoBehaviour
{
    [Header("Video")]
    [Tooltip("Drag your 360° .mp4 VideoClip here")]
    [SerializeField] private VideoClip videoClip;

    [Header("Render Texture Settings")]
    [Tooltip("If enabled, RenderTexture resolution follows the video clip dimensions (recommended for best quality)")]
    [SerializeField] private bool matchClipResolution = true;

    [SerializeField] private int textureWidth = 3840;
    [SerializeField] private int textureHeight = 1920;

    [Tooltip("Upper cap to avoid allocating extremely large textures on weaker devices")]
    [SerializeField] private int maxTextureWidth = 4096;

    [Tooltip("Upper cap to avoid allocating extremely large textures on weaker devices")]
    [SerializeField] private int maxTextureHeight = 4096;

    [Header("Shader Reference (REQUIRED)")]
    [Tooltip("Drag Assets/Shaders/InsideSphere.shader here")]
    [SerializeField] private Shader insideSphereShader;

    [Header("Renderers")]
    [Tooltip("The inverted sphere showing the 360° video")]
    [SerializeField] private Renderer arenaSphereRenderer;

    [Header("Audio")]
    [SerializeField] [Range(0f, 1f)] private float audioVolume = 0.8f;

    private VideoPlayer videoPlayer;
    private RenderTexture videoRenderTexture;

    public RenderTexture VideoRenderTexture => videoRenderTexture;

    public void Initialize()
    {
        CreateRenderTexture();
        SetupVideoPlayer();
        CreateSphereMaterial();
        PrepareAndPlay();
    }

    public void SetSphereRenderer(Renderer renderer)
    {
        arenaSphereRenderer = renderer;
    }

    public void SetAudioMuted(bool muted)
    {
        if (videoPlayer != null && videoPlayer.audioOutputMode == VideoAudioOutputMode.Direct)
        {
            videoPlayer.SetDirectAudioVolume(0, muted ? 0f : audioVolume);
            Debug.Log($"[VideoPlayer] Audio {(muted ? "MUTED" : "UNMUTED")}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────

    private void CreateRenderTexture()
    {
        int targetWidth = textureWidth;
        int targetHeight = textureHeight;

        if (matchClipResolution && videoClip != null && videoClip.width > 0 && videoClip.height > 0)
        {
            targetWidth = Mathf.Min((int)videoClip.width, maxTextureWidth);
            targetHeight = Mathf.Min((int)videoClip.height, maxTextureHeight);
        }

        targetWidth = Mathf.Max(256, targetWidth);
        targetHeight = Mathf.Max(256, targetHeight);

        videoRenderTexture = new RenderTexture(targetWidth, targetHeight, 0, RenderTextureFormat.ARGB32);
        videoRenderTexture.name = "Portal360VideoRT";
        videoRenderTexture.wrapMode = TextureWrapMode.Clamp;
        videoRenderTexture.filterMode = FilterMode.Trilinear;
        videoRenderTexture.anisoLevel = 8;
        videoRenderTexture.Create();
        Debug.Log($"[VideoPlayer] RenderTexture created: {targetWidth}x{targetHeight}");
    }

    private void SetupVideoPlayer()
    {
        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = videoRenderTexture;
        videoPlayer.isLooping = true;
        videoPlayer.skipOnDrop = false;
        videoPlayer.waitForFirstFrame = true;

        // Start MUTED — PortalController unmutes when inside
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.SetDirectAudioVolume(0, 0f);

        if (videoClip != null)
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = videoClip;
            Debug.Log($"[VideoPlayer] Clip: '{videoClip.name}' ({videoClip.length:F1}s)");
            WarnIfClipIsNotEquirect360(videoClip);
        }
        else
        {
            Debug.LogError("[VideoPlayer] ❌ No VideoClip assigned!");
        }
    }

    /// <summary>
    /// Creates the sphere material using the SERIALIZED shader reference.
    /// Falls back to Shader.Find() if the field isn't assigned.
    /// </summary>
    private void CreateSphereMaterial()
    {
        if (arenaSphereRenderer == null)
        {
            Debug.LogError("[VideoPlayer] ❌ ArenaSphere renderer is NULL!");
            return;
        }

        // Try: Serialized reference → Shader.Find → Error
        Shader shader = insideSphereShader;

        if (shader == null)
        {
            Debug.LogWarning("[VideoPlayer] insideSphereShader not assigned in Inspector, trying Shader.Find...");
            shader = Shader.Find("Custom/InsideSphere");
        }

        if (shader == null)
        {
            Debug.LogError("[VideoPlayer] ❌ Cannot find InsideSphere shader! " +
                           "Drag Assets/Shaders/InsideSphere.shader into the " +
                           "'Inside Sphere Shader' field on PortalVideoPlayer.");
            return;
        }

        // Create material with the correct shader
        Material mat = new Material(shader);
        mat.name = "InsideSphere_Runtime";
        mat.SetTexture("_MainTex", videoRenderTexture);
        mat.SetColor("_Color", Color.white);
        mat.SetFloat("_StencilRef", 1f);
        mat.SetFloat("_StencilComp", 3f); // Equal

        arenaSphereRenderer.material = mat;

        Debug.Log($"[VideoPlayer] ✅ Sphere material created: shader={shader.name}, " +
                  $"RT={videoRenderTexture.name}");
    }

    private void PrepareAndPlay()
    {
        if (videoClip == null) return;

        videoPlayer.prepareCompleted += (src) =>
        {
            src.SetDirectAudioVolume(0, 0f); // Ensure muted
            src.Play();
            Debug.Log($"[VideoPlayer] ▶ Playing (muted until enter portal). Decoded={src.width}x{src.height}, RT={videoRenderTexture.width}x{videoRenderTexture.height}");
        };

        videoPlayer.errorReceived += (src, msg) =>
        {
            Debug.LogError($"[VideoPlayer] ❌ Error: {msg}");
        };

        videoPlayer.Prepare();
    }

    private void OnDestroy()
    {
        if (videoRenderTexture != null)
        {
            videoRenderTexture.Release();
            Destroy(videoRenderTexture);
        }
    }

    private void WarnIfClipIsNotEquirect360(VideoClip clip)
    {
        if (clip == null || clip.width == 0 || clip.height == 0) return;

        float aspect = (float)clip.width / clip.height;
        bool nearTwoToOne = Mathf.Abs(aspect - 2f) <= 0.05f;

        if (!nearTwoToOne)
        {
            Debug.LogWarning($"[VideoPlayer] ⚠ Clip aspect is {clip.width}x{clip.height} ({aspect:F2}:1), not ~2:1 equirectangular. " +
                             "This often causes black/warped regions on 360 sphere (especially near floor/ceiling).");
        }
    }
}
