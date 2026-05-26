using UnityEngine;

// Attach to a Plane/Quad that has a tiling road texture.
// The material needs "Tiling" enabled (standard or URP Lit are fine).
[RequireComponent(typeof(Renderer))]
public class RoadScroller : MonoBehaviour
{
    [Tooltip("UV units scrolled per unit of player progress")]
    public float scrollMultiplier = 0.01f;

    private Renderer  roadRenderer;
    private Material  mat;           // instance copy
    private PlayerCar playerCar;

    void Awake()
    {
        roadRenderer = GetComponent<Renderer>();
        mat          = roadRenderer.material; // creates an instance
    }

    void Start()
    {
        playerCar = FindObjectOfType<PlayerCar>();
    }

    void Update()
    {
        if (playerCar == null || mat == null) return;
        mat.mainTextureOffset = new Vector2(0f, playerCar.RaceProgress * scrollMultiplier);
    }
}
