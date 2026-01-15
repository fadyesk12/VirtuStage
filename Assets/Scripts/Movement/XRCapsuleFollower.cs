using UnityEngine;
using Unity.XR.CoreUtils;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(XROrigin))]
public class XRCapsuleFollower : MonoBehaviour
{
    CharacterController cc;
    XROrigin origin;

    public float lerp = 0.5f;   // 0..1 how fast to match height

    void Awake() { cc = GetComponent<CharacterController>(); origin = GetComponent<XROrigin>(); }

    void LateUpdate()
    {
        // Use the camera height reported in origin space
        var camH = Mathf.Clamp(origin.CameraInOriginSpaceHeight, 0.9f, 2.0f);
        cc.height = Mathf.Lerp(cc.height, camH, lerp);
        cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
    }
}
