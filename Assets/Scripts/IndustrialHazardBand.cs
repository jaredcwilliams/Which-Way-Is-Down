using UnityEngine;

// Visual overlay settings, serialized in the scene. Local projection keeps the
// stripes attached when a platform or the gravity room rotates. No Update loop.
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
[AddComponentMenu("")]
public sealed class IndustrialHazardBand : MonoBehaviour
{
    [SerializeField, HideInInspector] private Vector4 mapX = new Vector4(1, 0, 0, 0);
    [SerializeField, HideInInspector] private Vector4 mapY = new Vector4(0, 1, 0, 0);
    [SerializeField, HideInInspector] private Vector4 mapZ = new Vector4(0, 0, 1, 0);
    [SerializeField, HideInInspector] private Vector4 bandData = new Vector4(0, 0.2f, 0.13f, 0);
    [SerializeField, HideInInspector] private Vector4 radialData = new Vector4(0, 0, 1, 1);
    [SerializeField, HideInInspector] private float roundedRepeats = 1;
    [SerializeField, HideInInspector] private float wallPanels;
    private MaterialPropertyBlock properties;

    public void Configure(Vector4 x, Vector4 y, Vector4 z, Vector4 band,
        Vector4 radial, float repeats, bool panels)
    {
        mapX = x; mapY = y; mapZ = z;
        mapX.w = mapY.w = mapZ.w = 0;
        bandData = band; radialData = radial;
        roundedRepeats = repeats; wallPanels = panels ? 1 : 0;
        Apply();
    }

    private void OnEnable() { Apply(); }
    private void OnValidate() { Apply(); }

    private void Apply()
    {
        MeshRenderer target = GetComponent<MeshRenderer>();
        if (target == null) return;
        if (properties == null) properties = new MaterialPropertyBlock();
        target.GetPropertyBlock(properties);
        properties.SetVector("_MapX", mapX);
        properties.SetVector("_MapY", mapY);
        properties.SetVector("_MapZ", mapZ);
        properties.SetVector("_BandData", bandData);
        properties.SetVector("_RadialData", radialData);
        properties.SetFloat("_RoundedRepeats", roundedRepeats);
        properties.SetFloat("_WallPanels", wallPanels);
        target.SetPropertyBlock(properties);
    }
}
