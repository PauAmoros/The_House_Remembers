using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MenuPrincipal : MonoBehaviour
{
    [Header("Pantallas")]
    public GameObject panelSplash;
    public GameObject panelMenu;
    public GameObject panelCreditos;

    [Header("Presentación")]
    [Min(0.1f)]
    public float segundosSplash = 3f;

    private float finSplash;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        MostrarPanel(panelSplash);
        finSplash = Time.unscaledTime + segundosSplash;
    }

    private void Update()
    {
        if (!panelSplash.activeSelf)
            return;

        bool teclaPulsada = Keyboard.current != null
            && Keyboard.current.anyKey.wasPressedThisFrame;

        if (teclaPulsada || Time.unscaledTime >= finSplash)
            MostrarMenu();
    }

    public void Jugar()
    {
        SceneManager.LoadScene("escenario");
    }

    public void MostrarCreditos()
    {
        MostrarPanel(panelCreditos);
    }

    public void MostrarMenu()
    {
        MostrarPanel(panelMenu);
    }

    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void MostrarPanel(GameObject panelVisible)
    {
        panelSplash.SetActive(panelVisible == panelSplash);
        panelMenu.SetActive(panelVisible == panelMenu);
        panelCreditos.SetActive(panelVisible == panelCreditos);
    }
}