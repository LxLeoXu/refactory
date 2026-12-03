using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Settings Elements")]
    [SerializeField] private Slider volumeSlider;

    private void Start()
    {
        // Uistíme sa, že je menu na začiatku skryté
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        // Načítame uloženú hlasitosť (ak neexistuje, predvolená je 1.0)
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("MusicVolume", 1.0f));
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
    }

    void OnDestroy() { if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(SetVolume); }

    public void LoadGameScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName)) { Debug.LogError("Scene is not in build settings: " + sceneName); return; }
        Time.timeScale = 1f; 
        SceneManager.LoadScene(sceneName); 
    }

    // Opravená funkcia pre tlačidlo Settings
    public void OpenSettingsMenu()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }
    }

    // Nová funkcia pre zatvorenie nastavení
    public void CloseSettingsMenu()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    // Volá sa automaticky pri pohybe sliderom
    public void SetVolume(float value)
    {
        PlayerPrefs.SetFloat("MusicVolume", value);
        PlayerPrefs.Save();

        // Tu neskôr prepojíte váš reálny zvukový systém (AudioSource / Mixer)
        Debug.Log($"Hlasitosť hudby zmenená na: {value}"); 
    }
    public void QuitGame()
{
    Debug.Log("REFACTORY: Exiting game...");

#if UNITY_EDITOR
    UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif
}
}

