using UnityEngine;
using UnityEngine.SceneManagement;

// Main menu on a world-space canvas, with two pages:
//   Home  - title + PLAY / HOW TO PLAY / QUIT
//   Rules - how to play + BACK
// Normally it lives in its own scene (MainMenu) that the game starts in; PLAY loads the
// lab scene. It can also sit inside a game scene as an overlay: then set "game" and PLAY
// just hands control back to that SizeControlPanel.
public class MainMenu : MonoBehaviour
{
    [Tooltip("Scene loaded by PLAY (must be in the Build Profile's scene list).")]
    public string gameSceneName = "Testing";
    [Tooltip("Only when the menu is an overlay inside the game scene: PLAY closes it and starts this game instead of loading a scene.")]
    public SizeControlPanel game;
    public GameObject homePage;
    public GameObject rulesPage;

    // Whenever the menu opens, start on the home page.
    void OnEnable()
    {
        ShowHome();
    }

    public void Play()
    {
        if (game != null) game.StartGame();
        else if (!string.IsNullOrEmpty(gameSceneName)) SceneManager.LoadScene(gameSceneName);
        else gameObject.SetActive(false);
    }

    public void ShowRules()
    {
        if (homePage != null) homePage.SetActive(false);
        if (rulesPage != null) rulesPage.SetActive(true);
    }

    public void ShowHome()
    {
        if (rulesPage != null) rulesPage.SetActive(false);
        if (homePage != null) homePage.SetActive(true);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
