using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard;

[RequireComponent(typeof(TMP_InputField))]
public class SpatialKeyboardInputField : MonoBehaviour, ISelectHandler
{
    TMP_InputField inputField;

    void Awake()
    {
        inputField = GetComponent<TMP_InputField>();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (GlobalNonNativeKeyboard.instance != null)
            GlobalNonNativeKeyboard.instance.ShowKeyboard(inputField);
    }
}