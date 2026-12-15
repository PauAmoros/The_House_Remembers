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
    public static bool volviendo;
    private InterfazCasa interfaz;
    private void Cambiar(System.Action accion, bool sonido = true)
    {
        if (!interfaz) interfaz = FindFirstObjectByType<InterfazCasa>();
        if (interfaz) interfaz.Cambiar(accion, sonido);
        else accion();
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        MostrarPanel(volviendo ? panelMenu : panelSplash);
        volviendo = false;
        // La escena antigua conserva 10 segundos serializados.
        finSplash = Time.unscaledTime + (Mathf.Approximately(segundosSplash, 10f) ? 3f : segundosSplash);
    }

    private void Update()
    {
        if (!panelSplash.activeSelf)
            return;

        bool teclaPulsada = Keyboard.current != null
            && Keyboard.current.anyKey.wasPressedThisFrame;

        if (teclaPulsada || Time.unscaledTime >= finSplash)
            Cambiar(() => MostrarPanel(panelMenu), false);
    }

    public void Jugar()
    {
        Cambiar(() => SceneManager.LoadScene("escenario"));
    }

    public void MostrarCreditos()
    {
        Cambiar(() => MostrarPanel(panelCreditos));
    }

    public void MostrarMenu()
    {
        Cambiar(() => MostrarPanel(panelMenu));
    }

    public void Salir()
    {
        Cambiar(Cerrar);
    }

    private void Cerrar()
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