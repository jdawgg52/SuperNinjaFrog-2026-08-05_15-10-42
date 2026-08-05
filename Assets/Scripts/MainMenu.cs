using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
   public void PlayGame()
    {
        SceneManager.LoadSceneAsync("Level 1");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        // Stop playback in the editor
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // Close the application in a built game
        Application.Quit();
#endif
    }
}
