using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public static class VerificarAudioTHR
{
    static readonly string[] archivos = {
        "AmbienteCasa",
        "Bucle",
        "Cajon",
        "CajonCerrar",
        "Click",
        "Confirmacion",
        "Crujido",
        "Crujido2",
        "Crujido3",
        "DialRadio",
        "Final",
        "Fotografia",
        "GolpesInfantil",
        "GolpesPadres",
        "GolpesSalon",
        "Linterna",
        "LinternaOff",
        "Lluvia",
        "Menu",
        "Papel",
        "Parpadeo",
        "PasosInfantiles",
        "Radio",
        "RecuerdoMadre",
        "RecuerdoPadre",
        "Reloj",
        "RisaInfantil",
        "Sollozo1",
        "Sollozo2",
        "Sollozo3",
        "Suspiro",
        "Susurro",
        "Techo",
        "VocesRadio",
        "VozFinal",
        "VozLucia",
        "VozMadre",
        "VozPadre"
    };

    static T Unico<T>(Scene escena, List<string> errores) where T : Component
    {
        T resultado = null;
        int n = 0;
        foreach (T c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.gameObject.scene == escena) { n++; resultado = c; }
        if (n != 1) errores.Add(typeof(T).Name + " · se esperaba 1 y se encontraron " + n);
        return resultado;
    }

    [MenuItem("Tools/The House Remembers/Probar/Fase 1 - Radio")]
    static void Radio() => Probar(1);
    [MenuItem("Tools/The House Remembers/Probar/Fase 2 - Fotos")]
    static void Fotos() => Probar(2);
    [MenuItem("Tools/The House Remembers/Probar/Fase 3 - Juguetes")]
    static void Juguetes() => Probar(3);
    [MenuItem("Tools/The House Remembers/Probar/Fase 4 - Salida")]
    static void Salida() => Probar(4);

    static void Probar(int fase)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().name != "escenario" ||
            UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene != null ||
            EditorSettings.enterPlayModeOptionsEnabled &&
            (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableSceneReload) != 0)
        {
            EditorUtility.DisplayDialog("The House Remembers",
                "Abre solo escenario fuera de Play, activa la recarga de escena y usa la escena actual como inicio.", "Aceptar");
            return;
        }
        SessionState.SetInt("THR.PruebaAudio.Fase",fase);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void LimpiarPruebas()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado == PlayModeStateChange.EnteredEditMode)
                SessionState.EraseInt("THR.PruebaAudio.Fase");
        };
    }

    [MenuItem("Tools/The House Remembers/Verificar audio")]
    static void Verificar()
    {
        const string titulo = "The House Remembers";
        var escena = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || escena.name != "escenario")
        {
            EditorUtility.DisplayDialog(titulo,"Abre la escena escenario fuera de Play y repite la verificación.","Aceptar");
            return;
        }
        var errores = new List<string>();
        foreach (string nombre in archivos)
        {
            var clip = Resources.Load<AudioClip>("THR/" + nombre);
            if (!clip || clip.samples <= 0) errores.Add("Revisa Resources/THR/" + nombre + ".wav y Git LFS.");
        }
        var contorno = Resources.Load<Shader>("THR/ContornoTHR");
        if (!contorno || !contorno.isSupported) errores.Add("Revisa el shader ContornoTHR y el perfil URP.");
        Unico<GestorBucle>(escena, errores);
        Unico<PuzleRadio>(escena, errores);
        Unico<RevelarConLinterna>(escena, errores);
        Unico<ZonaEvento>(escena, errores);
        var fotos = Unico<PuzleFotografia>(escena, errores);
        if (fotos && (!fotos.fotoFinal || !fotos.notaRequerida || fotos.fotosQueAparecen == null ||
            fotos.fotosQueAparecen.Length != 4 || System.Array.Exists(fotos.fotosQueAparecen, f => !f)))
            errores.Add("Fase 2 · revisa la nota, la lista de cuatro fotos y la referencia final.");
        var oso = Unico<PuzlePeluche>(escena, errores);
        if (oso)
        {
            string[] orden = { "Cubos", "Peonza", "Cubo_rubic" };
            if (!oso.notaRequerida) errores.Add("Fase 3 · falta la nota de Lucía.");
            if (oso.juguetesEnOrden == null || oso.juguetesEnOrden.Length != 3)
                errores.Add("Fase 3 · se esperaban tres juguetes antes del oso.");
            else for (int i=0; i<3; i++)
            {
                GameObject juguete = oso.juguetesEnOrden[i]?.objeto;
                if (!juguete || juguete.name != orden[i]) errores.Add("Juguete " + (i+1) + " · se esperaba " + orden[i]);
            }
        }
        string informe = errores.Count == 0
            ? archivos.Length + " clips y referencias básicas correctos. Prueba las fases en Play con auriculares."
            : string.Join("\n", errores);
        if (errores.Count == 0) Debug.Log(informe); else Debug.LogWarning(informe);
        EditorUtility.DisplayDialog(titulo,informe,"Aceptar");
    }
}
