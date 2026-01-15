using UnityEngine;
using Unity.XR.CoreUtils;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(XROrigin))]
public class XRCapsuleGroundSnap : MonoBehaviour
{
    CharacterController cc;
    XROrigin origin;

    [Tooltip("How fast to match camera height (0..1).")]
    public float heightLerp = 0.6f;

    [Tooltip("Extra down offset when probing for ground.")]
    public float groundProbeExtra = 0.05f; // meters

    [Tooltip("Layers considered ground.")]
    public LayerMask groundMask = ~0;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        origin = GetComponent<XROrigin>();
    }

    void LateUpdate()
    {
        // 1) Resize capsule to camera height (clamped)
        var camH = Mathf.Clamp(origin.CameraInOriginSpaceHeight, 0.9f, 2.0f);
        cc.height = Mathf.Lerp(cc.height, camH, heightLerp);
        cc.center = new Vector3(0f, cc.height * 0.5f, 0f);

        // 2) Snap capsule onto ground so bottom never sinks below floor
        // Compute capsule ends in world space
        var bottom = transform.position + cc.center + Vector3.down * (cc.height * 0.5f - cc.radius);
        var top = transform.position + cc.center + Vector3.up * (cc.height * 0.5f - cc.radius);

        // Cast slightly downward to find ground
        if (Physics.CapsuleCast(top, bottom, cc.radius, Vector3.down, out var hit, cc.skinWidth + groundProbeExtra, groundMask, QueryTriggerInteraction.Ignore))
        {
            // Move up by the penetration amount so capsule rests on ground
            var pushUp = (cc.skinWidth + groundProbeExtra) - hit.distance;
            if (pushUp > 0f) cc.Move(Vector3.up * pushUp);
        }
        else
        {
            // If no ground immediately below, nudge down a tiny bit (lets gravity from locomotion providers take over if used)
            cc.Move(Vector3.down * 0.001f);
        }
    }
}
