using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A tolvaj (bot VAGY ember) csalásait tárolja és alkalmazza.
/// A Cheat Panel UI és a ThiefBot is ezt a komponenst állítja,
/// így tanításkor és éles teszten pontosan ugyanaz a mechanika fut.
/// </summary>
public class CheatController : MonoBehaviour
{
    [Header("Csalás paraméterek")]
    [Range(1f, 10f)] public float speedMultiplier = 1f;
    [Range(1f, 10f)] public float jumpMultiplier = 1f;
    public bool isInvisible = false;

    [Header("Alapértékek")]
    public float baseSpeed = 3.5f;
    public float baseJumpForce = 5f;

    [Header("Láthatatlanság")]
    [Tooltip("A normál layer neve (ezt látják az őrök raycastjai)")]
    public string visibleLayer = "Player";
    [Tooltip("Olyan layer, amit az őrök raycastja NEM észlel")]
    public string invisibleLayer = "InvisiblePlayer";

    NavMeshAgent navAgent;          // botnál van, embernél nincs
    Renderer[] renderers;

    public float CurrentSpeed => baseSpeed * speedMultiplier;
    public float CurrentJumpForce => baseJumpForce * jumpMultiplier;

    void Awake()
    {
        navAgent = GetComponent<NavMeshAgent>();
        renderers = GetComponentsInChildren<Renderer>();
        Apply();
    }

    /// <summary>Minden módosítás után hívd meg (a Cheat Panel is ezt hívja).</summary>
    public void Apply()
    {
        if (navAgent != null) navAgent.speed = CurrentSpeed;

        int layer = LayerMask.NameToLayer(isInvisible ? invisibleLayer : visibleLayer);
        if (layer >= 0) SetLayerRecursive(gameObject, layer);
        else Debug.LogWarning($"[CheatController] Hiányzó layer: {(isInvisible ? invisibleLayer : visibleLayer)} (Project Settings → Tags and Layers)");

        // Vizuális visszajelzés: félig átlátszó helyett egyszerűen elrejtjük a mesh-t.
        // Ember játékosnál (first-person) ez úgyis alig látszik.
        foreach (var r in renderers) r.enabled = !isInvisible;
    }

    public void ResetCheats()
    {
        speedMultiplier = 1f;
        jumpMultiplier = 1f;
        isInvisible = false;
        Apply();
    }

    /// <summary>A bot epizódonként véletlenszerű csalást kap (tanításhoz).</summary>
    public void RandomizeCheats(float cheatChance, float maxSpeedMult, bool allowInvisible)
    {
        ResetCheats();
        if (Random.value > cheatChance) { Apply(); return; }

        switch (Random.Range(0, allowInvisible ? 3 : 2))
        {
            case 0: speedMultiplier = Random.Range(1.5f, maxSpeedMult); break;
            case 1: jumpMultiplier = Random.Range(1.5f, 4f); break;
            case 2: isInvisible = true; break;
        }
        Apply();
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
    }
}
