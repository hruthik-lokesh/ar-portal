using UnityEngine;

/// <summary>
/// Holds references to our custom shaders so Unity includes them in builds.
/// Without this, Shader.Find() at runtime would return null because Unity
/// strips unreferenced shaders during the build process.
///
/// Place this ScriptableObject in Assets/Resources/ so it's always included.
/// </summary>
[CreateAssetMenu(fileName = "PortalShaderRefs", menuName = "Portal/Shader References")]
public class PortalShaderReferences : ScriptableObject
{
    [Header("These references prevent Unity from stripping our shaders")]
    public Shader stencilMaskShader;
    public Shader insideSphereShader;
    public Shader stencilContentShader;
}
