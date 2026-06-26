using System.Collections;
using UnityEngine;

public class DelayedEnable : MonoBehaviour
{
    [SerializeField] public Behaviour componentToEnable;
    [SerializeField] public float delay = 2f;

    private void Start()
    {
        componentToEnable.enabled = false;
        StartCoroutine(EnableAfterDelay());
    }

    private IEnumerator EnableAfterDelay()
    {
        yield return new WaitForSeconds(delay);
        componentToEnable.enabled = true;
    }
}