using UnityEngine;
using UnityEngine.SceneManagement;

// Main menu on a world-space canvas, with three pages:
//   Home   - title + PLAY / HOW TO PLAY / QUIT
//   Levels - choose a level (FOREST / JUNGLE / UNDERWATER) + BACK
//   Rules  - how to play + BACK
// Normally it lives in its own scene (MainMenu) that the game starts in; PLAY opens the
// level page (or, without one, loads gameSceneName). It can also sit inside a game scene
// as an overlay: then set "game" and PLAY just hands control back to that SizeControlPanel.
public class MainMenu : MonoBehaviour
{
    [Tooltip("Scene loaded by PLAY when there is no level page (must be in the Build Profile's scene list).")]
    public string gameSceneName = "Testing";
    [Tooltip("Only when the menu is an overlay inside the game scene: PLAY closes it and starts this game instead of loading a scene.")]
    public SizeControlPanel game;
    public GameObject homePage;
    public GameObject rulesPage;
    [Tooltip("Optional: second page of the rules (its NEXT/BACK buttons call ShowRules2 / ShowRules).")]
    public GameObject rulesPage2;
    [Tooltip("Optional: page with one button per level. Each button's On Click calls LoadLevel with the scene name.")]
    public GameObject levelsPage;
    [Tooltip("Optional: the YOUR HEIGHT page (HeightPanel).")]
    public GameObject heightPage;

    // Whenever the menu opens, start on the home page.
    void OnEnable()
    {
        ShowHome();
    }

    public void Play()
    {
        if (game != null) game.StartGame();
        else if (levelsPage != null) ShowLevels();
        else if (!string.IsNullOrEmpty(gameSceneName)) SceneManager.LoadScene(gameSceneName);
        else gameObject.SetActive(false);
    }

    // Level buttons: On Click -> MainMenu.LoadLevel("Forest") etc.
    public void LoadLevel(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName)) SceneManager.LoadScene(sceneName);
    }

    public void ShowLevels()
    {
        ShowOnly(levelsPage);
    }

    public void ShowRules()
    {
        ShowOnly(rulesPage);
    }

    public void ShowRules2()
    {
        ShowOnly(rulesPage2 != null ? rulesPage2 : rulesPage);
    }

    public void ShowHome()
    {
        ShowOnly(homePage);
    }

    public void ShowHeight()
    {
        ShowOnly(heightPage != null ? heightPage : homePage);
    }

    void ShowOnly(GameObject page)
    {
        if (homePage != null) homePage.SetActive(page == homePage);
        if (rulesPage != null) rulesPage.SetActive(page == rulesPage);
        if (rulesPage2 != null) rulesPage2.SetActive(page == rulesPage2);
        if (levelsPage != null) levelsPage.SetActive(page == levelsPage);
        if (heightPage != null) heightPage.SetActive(page == heightPage);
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
