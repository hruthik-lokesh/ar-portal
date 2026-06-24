using UnityEngine;

/// <summary>
/// Procedurally generates an NBA stadium-style tunnel entrance frame at runtime.
/// Attach to the PortalPrefab root. Creates pillars, header beam, and optional LED strips.
/// 
/// You can replace this with a custom 3D model by:
/// 1. Importing your FBX model
/// 2. Placing it as child of PortalPrefab under "PortalFrame"
/// 3. Removing this script
/// </summary>
public class PortalFrameBuilder : MonoBehaviour
{
    [Header("Frame Dimensions")]
    [SerializeField] private float width = 1.0f;    // Portal width in meters
    [SerializeField] private float height = 1.85f;  // Portal height in meters
    [SerializeField] private float depth = 0.1f;    // Frame thickness
    [SerializeField] private float pillarWidth = 0.08f;

    [Header("Materials")]
    [SerializeField] private Material frameMaterial;      // Dark metal/concrete
    [SerializeField] private Material emissiveMaterial;   // Glowing LED strips
    [SerializeField] private Material signMaterial;       // For the header sign

    [Header("Colors")]
    [SerializeField] private Color primaryColor = new Color(0.1f, 0.1f, 0.15f);  // Dark frame
    [SerializeField] private Color glowColor = new Color(1f, 0.4f, 0f);          // Orange LED glow
    [SerializeField] private Color signTextColor = Color.white;

    [Header("Options")]
    [SerializeField] private bool addLEDStrips = true;
    [SerializeField] private bool addHeaderSign = false;
    [SerializeField] private string headerText = "WELCOME TO THE ARENA";

    private Transform frameParent;

    /// <summary>
    /// Call this to generate the frame geometry.
    /// Called automatically on Awake, or manually if you need to defer.
    /// </summary>
    public void BuildFrame()
    {
        // Create parent
        frameParent = new GameObject("PortalFrame").transform;
        frameParent.SetParent(transform, false);
        frameParent.localPosition = Vector3.zero;
        frameParent.localRotation = Quaternion.identity;

        // Create the three beams of the frame
        CreatePillar("LeftPillar", new Vector3(-width / 2f - pillarWidth / 2f, height / 2f, 0f));
        CreatePillar("RightPillar", new Vector3(width / 2f + pillarWidth / 2f, height / 2f, 0f));
        CreateHeaderBeam();

        if (addLEDStrips)
        {
            CreateLEDStrip("LeftLED", new Vector3(-width / 2f, height / 2f, depth / 2f + 0.01f),
                           new Vector3(0.02f, height, 0.02f));
            CreateLEDStrip("RightLED", new Vector3(width / 2f, height / 2f, depth / 2f + 0.01f),
                           new Vector3(0.02f, height, 0.02f));
            CreateLEDStrip("TopLED", new Vector3(0f, height, depth / 2f + 0.01f),
                           new Vector3(width, 0.02f, 0.02f));
        }

        if (addHeaderSign)
        {
            CreateHeaderSignObject();
        }
    }

    private void Awake()
    {
        // Auto-build if no children exist (i.e., no pre-made model)
        if (transform.Find("PortalFrame") == null)
        {
            BuildFrame();
        }
    }

    private void CreatePillar(string name, Vector3 localPos)
    {
        GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pillar.name = name;
        pillar.transform.SetParent(frameParent, false);
        pillar.transform.localPosition = localPos;
        pillar.transform.localScale = new Vector3(pillarWidth, height, depth);

        if (frameMaterial != null)
            pillar.GetComponent<Renderer>().material = frameMaterial;
        else
        {
            Material fallback = new Material(Shader.Find("Sprites/Default"));
            fallback.color = primaryColor;
            pillar.GetComponent<Renderer>().material = fallback;
        }

        // Remove collider (we don't need physics on the frame)
        Destroy(pillar.GetComponent<Collider>());
    }

    private void CreateHeaderBeam()
    {
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beam.name = "HeaderBeam";
        beam.transform.SetParent(frameParent, false);
        beam.transform.localPosition = new Vector3(0f, height + pillarWidth / 2f, 0f);
        beam.transform.localScale = new Vector3(width + pillarWidth * 2f, pillarWidth, depth);

        if (frameMaterial != null)
            beam.GetComponent<Renderer>().material = frameMaterial;
        else
        {
            Material fallback = new Material(Shader.Find("Sprites/Default"));
            fallback.color = primaryColor;
            beam.GetComponent<Renderer>().material = fallback;
        }

        Destroy(beam.GetComponent<Collider>());
    }

    private void CreateLEDStrip(string name, Vector3 localPos, Vector3 scale)
    {
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = name;
        strip.transform.SetParent(frameParent, false);
        strip.transform.localPosition = localPos;
        strip.transform.localScale = scale;

        Renderer rend = strip.GetComponent<Renderer>();
        if (emissiveMaterial != null)
        {
            rend.material = emissiveMaterial;
        }
        else
        {
            Material fallback = new Material(Shader.Find("Sprites/Default"));
            fallback.color = glowColor;
            rend.material = fallback;
        }

        Destroy(strip.GetComponent<Collider>());
    }

    private void CreateHeaderSignObject()
    {
        // Create a sign above the header beam
        GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sign.name = "HeaderSign";
        sign.transform.SetParent(frameParent, false);
        sign.transform.localPosition = new Vector3(0f, height + pillarWidth + 0.2f, -0.01f);
        sign.transform.localScale = new Vector3(width * 0.9f, 0.25f, 1f);

        if (signMaterial != null)
            sign.GetComponent<Renderer>().material = signMaterial;
        else
        {
            Material fallback = new Material(Shader.Find("Sprites/Default"));
            fallback.color = new Color(0.1f, 0.1f, 0.15f, 1f);
            sign.GetComponent<Renderer>().material = fallback;
        }

        // Add TextMeshPro for the sign text (3D world space)
        // NOTE: You need to add a TextMeshPro - 3D text component manually
        // in the Unity Editor on this object, or use the code below:
        /*
        TMPro.TextMeshPro textMesh = sign.AddComponent<TMPro.TextMeshPro>();
        textMesh.text = headerText;
        textMesh.fontSize = 2f;
        textMesh.alignment = TMPro.TextAlignmentOptions.Center;
        textMesh.color = signTextColor;
        */
    }
}
