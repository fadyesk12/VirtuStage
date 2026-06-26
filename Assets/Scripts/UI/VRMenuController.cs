using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Android;
#if UNITY_EDITOR
using UnityEditor;
#endif
public class VRMenuController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject interviewMenuPanel;

    [Header("Job Menu")]
    public TMP_Dropdown jobDropdown;
    public List<string> jobTitles;


    [Header("Scene Settings")]
//#if UNITY_EDITOR
//    public SceneAsset stageSceneAsset;
//    public SceneAsset interviewSceneAsset;
//#endif
    public string StageSceneName;
    public string interviewSceneName;
    public string MainMenuSceneName;
    public static string SelectedJob = "";

//    private void Awake()
//    {
//#if UNITY_EDITOR
//        if (stageSceneAsset != null)
//            StageSceneName = stageSceneAsset.name;
//        if (interviewSceneAsset != null)
//            interviewSceneName = interviewSceneAsset.name;
//#endif
//    }
        
    private void Start()
    {
        if (jobDropdown != null && jobTitles.Count > 0)
        {
            jobDropdown.ClearOptions();
            jobDropdown.AddOptions(jobTitles);
        }

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (interviewMenuPanel != null) interviewMenuPanel.SetActive(false);
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }
    }

    public void QuitApp()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
        Debug.Log("Quit button pressed");
    }

    public void LoadStageScene()
    {
        if (!string.IsNullOrEmpty(StageSceneName))
        {
            Debug.Log("Loading scene: " + StageSceneName);
            SceneManager.LoadScene(StageSceneName);
        }
    }

    public void LoadMainMenuScene()
    {
        if (!string.IsNullOrEmpty(MainMenuSceneName))
        {
            Debug.Log("Loading scene: " + MainMenuSceneName);
            SceneManager.LoadScene(MainMenuSceneName);
        }
    }
    public void OpenJobMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (interviewMenuPanel != null) interviewMenuPanel.SetActive(true);
    }

    public void ConfirmJobSelection()
    {
        if (jobDropdown == null || jobTitles.Count == 0)
        {
            Debug.LogWarning("No dropdown or job titles assigned!");
            return;
        }

        int index = jobDropdown.value;
        if (index < 0 || index >= jobTitles.Count)
        {
            Debug.LogWarning("Invalid dropdown selection");
            return;
        }

        SelectedJob = jobTitles[index];
        Debug.Log("Job selected: " + SelectedJob);

        if (!string.IsNullOrEmpty(interviewSceneName))
        {
            SceneManager.LoadScene(interviewSceneName);
        }
    }

    public void BackToMainMenu()
    {
        if (interviewMenuPanel != null) interviewMenuPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }
}
