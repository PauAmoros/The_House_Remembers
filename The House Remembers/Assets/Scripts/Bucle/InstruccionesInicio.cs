using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Al empezar una partida nueva (Prólogo) abre una nota con las instrucciones y los controles,
/// en el mismo visor que las demás notas. Se cierra con la misma tecla que ellas ([E] o [Esc]).
/// No hace falta ponerlo en la escena: se crea solo al cargar "escenario".
/// </summary>
[AddComponentMenu("")]
public class InstruccionesInicio : MonoBehaviour
{
    const string Titulo = "Antes de entrar";

    const string Contenido =
        "La casa recuerda.\n\n" +
        "Cada vez que cruzas la puerta del fondo del pasillo, el bucle se reinicia y vuelves al recibidor.\n\n" +
        "En cada vuelta hay un recuerdo que resolver: busca, observa e interactúa con lo que la casa te muestre. " +
        "Solo al completarlo podrás avanzar al siguiente; si cruzas la puerta sin resolverlo, todo se repetirá.\n\n" +
        "<b>Controles</b>\n" +
        "W A S D  —  Moverse\n" +
        "Ratón  —  Mirar\n" +
        "E  —  Interactuar / leer notas\n" +
        "F  —  Linterna\n" +
        "Esc  —  Pausa\n\n" +
        "Escucha con atención: los sonidos también son pistas.";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }

    static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != "escenario") return;
        var objeto = new GameObject("Instrucciones de inicio");
        SceneManager.MoveGameObjectToScene(objeto, escena);
        objeto.AddComponent<InstruccionesInicio>();
    }

    IEnumerator Start()
    {
        // Esperar a que la escena esté lista y sin fundidos.
        yield return new WaitForSecondsRealtime(.6f);
        var bucle = GestorBucle.Instancia;
        if (!bucle || bucle.FaseActual != GestorBucle.FasePrologo)
        {
            Destroy(gameObject);
            yield break;
        }
        while (bucle.EnTransicion || Time.timeScale == 0 || VisorObservable.Abierto) yield return null;

        // Nota sin Collider: no se puede apuntar con la mira, solo existe para el visor.
        var nota = gameObject.AddComponent<Observable>();
        nota.titulo = Titulo;
        nota.contenido = Contenido;
        nota.alineacion = TextAnchor.UpperLeft;
        nota.desplazable = true; // el texto no se encoge: se baja con la rueda o las flechas
        nota.tamanoFuente = Mathf.Max(28, Mathf.RoundToInt(Screen.height * .055f)); // letra grande y legible

        // Misma letra y mismo papel que las notas de la casa
        foreach (var otra in FindObjectsByType<Observable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (otra == nota || !otra.fuente || !otra.imagen) continue;
            nota.fuente = otra.fuente;
            nota.imagen = otra.imagen;
            nota.colorTexto = otra.colorTexto;
            nota.textoSobreImagen = true;
            nota.margenTexto = .08f;
            break;
        }
        VisorObservable.Abrir(nota, Key.E);

        while (VisorObservable.Actual == nota) yield return null;
        Destroy(gameObject);
    }
}
