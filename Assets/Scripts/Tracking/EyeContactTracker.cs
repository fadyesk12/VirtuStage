using UnityEngine;

public class EyeContactTracker : MonoBehaviour
{
    [SerializeField] private Transform npcHead;
    [SerializeField] private float maxDistance = 100f;
    [SerializeField] private float gazeAngle = 20f;

    public float totalLookTime;

    void Update()
    {
        if (LookingAtNPC())
        {
            totalLookTime += Time.deltaTime;
        }
    }

    bool LookingAtNPC(){
        Vector3 dir = (npcHead.position - transform.position).normalized;
        if (Vector3.Angle(transform.forward, dir) > gazeAngle)
            return false;

        if (Physics.Raycast(transform.position,transform.forward,out RaycastHit hit,maxDistance))
        {
            return hit.collider.CompareTag("NPCFace");
        }

        return false;
    }
}