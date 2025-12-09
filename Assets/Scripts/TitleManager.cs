using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleManager : MonoBehaviour
{
    [Header("Scene Settings")]
    [Tooltip("Name of the Main Game Scene.")]
    public string mainSceneName = "MainScene";

    private void Start()
    {
        // Initialization logic if needed
    }

    /// <summary>
    /// Called by 'Start Game' Button.
    /// </summary>
    public void OnStartButtonClicked()
    {
        SceneManager.LoadScene(mainSceneName);
    }

    /// <summary>
    /// Called by 'Quit Game' Button.
    /// </summary>
    public void OnQuitButtonClicked()
    {
        Debug.Log("Quit Game");
        Application.Quit();
    }
}
