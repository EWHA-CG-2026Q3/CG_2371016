using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public sealed class S25_ClickEffects : MonoBehaviour
{
    [SerializeField] Camera effectCamera;
    [SerializeField] S25_ShieldRipple shield;
    [SerializeField] Material puddleDecalMaterial;
    [SerializeField] float puddleWidth = 1.7f;
    [SerializeField] float puddleHeight = 0.85f;
    [SerializeField] float dragSpacing = 1.1f;
    [SerializeField] int maximumPuddles = 18;

    readonly List<GameObject> placedPuddles = new List<GameObject>();
    Vector3 lastPuddlePoint;
    bool hasLastPuddle;

    void Update()
    {
        if (Mouse.current == null || effectCamera == null) return;
        bool pressed = Mouse.current.leftButton.wasPressedThisFrame;
        bool held = Mouse.current.leftButton.isPressed;
        if (!pressed && !held) return;

        Vector2 screen = Mouse.current.position.ReadValue();
        Ray ray = effectCamera.ScreenPointToRay(screen);
        if (!Physics.Raycast(ray, out RaycastHit hit, 200f)) return;

        S25_ShieldRipple hitShield = hit.collider.GetComponentInParent<S25_ShieldRipple>();
        if (hitShield != null)
        {
            if (pressed) hitShield.AddRipple(hit.point);
            hasLastPuddle = false;
            return;
        }

        if (hit.collider.gameObject.name != "Courtyard stone ground") return;
        if (!pressed && hasLastPuddle && Vector3.Distance(hit.point, lastPuddlePoint) < dragSpacing) return;
        PlacePuddle(hit.point, hit.normal);
        lastPuddlePoint = hit.point;
        hasLastPuddle = true;
    }

    void PlacePuddle(Vector3 point, Vector3 normal)
    {
        if (puddleDecalMaterial == null) return;
        var go = new GameObject("Painted puddle decal");
        go.transform.position = point + normal * 0.04f;
        go.transform.rotation = Quaternion.LookRotation(-normal);
        var projector = go.AddComponent<DecalProjector>();
        projector.material = puddleDecalMaterial;
        projector.drawDistance = 40f;
        projector.fadeScale = 0.88f;
        projector.size = new Vector3(puddleWidth, puddleHeight, 0.38f);
        placedPuddles.Add(go);
        if (placedPuddles.Count > maximumPuddles)
        {
            Destroy(placedPuddles[0]);
            placedPuddles.RemoveAt(0);
        }
    }
}
