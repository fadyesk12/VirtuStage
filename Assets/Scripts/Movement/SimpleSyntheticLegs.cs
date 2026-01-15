// Put this on the same GameObject as OvrAvatarEntity / SampleAvatarEntity
using System.Collections;
using System.Linq;
using UnityEngine;

public class SimpleSyntheticLegs : MonoBehaviour
{
    [Header("XR Rig sources")]
    public Transform hmd;
    public Transform leftHand;
    public Transform rightHand;

    [Header("Grounding")]
    public LayerMask groundMask = ~0;
    public float hipOffset = 0.9f;
    public float stanceWidth = 0.18f;
    public float damp = 0.5f;

    Transform hipBone, leftFootBone, rightFootBone;
    bool jointsReady;

    readonly string[] hipNames = { "Hips", "Hip", "Pelvis", "pelvis", "hips", "root_hips" };
    readonly string[] leftNames = { "LeftFoot", "L_Foot", "foot_l", "l_foot", "LeftAnkle", "ankle_l" };
    readonly string[] rightNames = { "RightFoot", "R_Foot", "foot_r", "r_foot", "RightAnkle", "ankle_r" };

    IEnumerator Start()
    {
        // Wait for avatar to finish spawning its internal skeleton
        // (after first frame children will usually appear; give it a short grace period)
        for (float t = 0; t < 5f && !jointsReady; t += Time.deltaTime)
        {
            TryCacheJointsByName();
            if (jointsReady) break;
            yield return null;
        }

        if (!jointsReady)
            Debug.LogWarning("SyntheticLegs: could not find hip/feet under AvatarEntity. " +
                             "Make sure Active Manifestation = Full and the avatar finished loading.");
    }

    void TryCacheJointsByName()
    {
        // Search recursively under this avatar for likely bone names
        hipBone = FindChildByNames(transform, hipNames);
        leftFootBone = FindChildByNames(transform, leftNames);
        rightFootBone = FindChildByNames(transform, rightNames);

        jointsReady = hipBone && leftFootBone && rightFootBone;
    }

    Transform FindChildByNames(Transform root, string[] candidates)
    {
        // breadth-first search; case-insensitive contains() so it works across rigs
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var n = t.name;
            if (candidates.Any(c => n.IndexOf(c, System.StringComparison.OrdinalIgnoreCase) >= 0))
                return t;
        }
        return null;
    }

    void LateUpdate()
    {
        if (!jointsReady || !hmd || !hipBone || !leftFootBone || !rightFootBone) return;

        Vector3 head = hmd.position;
        Vector3 fwd = Vector3.ProjectOnPlane(hmd.forward, Vector3.up).normalized;
        if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;

        // Place hips under head
        Vector3 hipPos = head - Vector3.up * hipOffset;
        hipBone.position = Vector3.Lerp(hipBone.position, hipPos, damp);
        hipBone.rotation = Quaternion.Slerp(hipBone.rotation, Quaternion.LookRotation(fwd, Vector3.up), damp);

        // Simple mirrored foot placement with ground snap
        Vector3 leftPos = hipPos - hipBone.right * stanceWidth;
        Vector3 rightPos = hipPos + hipBone.right * stanceWidth;

        if (Physics.Raycast(leftPos + Vector3.up * 0.5f, Vector3.down, out var hitL, 1.5f, groundMask))
            leftPos = hitL.point;
        if (Physics.Raycast(rightPos + Vector3.up * 0.5f, Vector3.down, out var hitR, 1.5f, groundMask))
            rightPos = hitR.point;

        leftFootBone.position = Vector3.Lerp(leftFootBone.position, leftPos, damp);
        rightFootBone.position = Vector3.Lerp(rightFootBone.position, rightPos, damp);
    }
}
