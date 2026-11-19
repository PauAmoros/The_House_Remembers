using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class CrearPanelesMenu
{
    static FontStyles negrita = FontStyles.Bold;

    [MenuItem("Tools/The House Remembers/Crear pantallas del menu")]
    static void Crear()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (escena.name != "MenuPrincipal" || !canvas || canvas.gameObject.scene != escena)
        {
            EditorUtility.DisplayDialog("Menú", "Abre MenuPrincipal y comprueba que tiene un Canvas activo.", "Aceptar");
            return;
        }
        if (!TMP_Settings.defaultFontAsset)
        {
            EditorUtility.DisplayDialog("Fuente", "Importa Window > TextMeshPro > Import TMP Essential Resources y vuelve a ejecutar esta opción.", "Aceptar");
            return;
        }
        foreach (var n in new[]{"PanelSplash","PanelMenu","PanelCreditos"})
            if (canvas.transform.Find(n))
            {
                EditorUtility.DisplayDialog("Menú", "Ya existe " + n + " en el Canvas. No se han duplicado los paneles.", "Aceptar");
                return;
            }
        var gestor = Object.FindFirstObjectByType<MenuPrincipal>();
        if (!gestor)
        {
            var obj = new GameObject("GestorMenu");
            Undo.RegisterCreatedObjectUndo(obj,"Crear gestor");
            gestor = Undo.AddComponent<MenuPrincipal>(obj);
        }
        Undo.RecordObject(gestor,"Conectar pantallas");
        var splash = Panel(canvas,"PanelSplash");
        var menu = Panel(canvas,"PanelMenu");
        var creditos = Panel(canvas,"PanelCreditos");
        gestor.panelSplash = splash.gameObject;
        gestor.panelMenu = menu.gameObject;
        gestor.panelCreditos = creditos.gameObject;
        Texto(splash,"Título","THE HOUSE REMEMBERS",.10f,.45f,.90f,.62f,96,true);
        Texto(splash,"Indicación","Pulsa cualquier tecla para continuar",.10f,.32f,.90f,.42f,32,true);
        Texto(menu,"Título","THE HOUSE\nREMEMBERS",.10f,.52f,.68f,.90f,110,false);
        Boton(menu,"Jugar",.41f,gestor.Jugar);
        Boton(menu,"Créditos",.31f,gestor.MostrarCreditos);
        Boton(menu,"Salir",.21f,gestor.Salir);
        Texto(creditos,"Título","CRÉDITOS",.10f,.62f,.85f,.82f,90,false);
        Texto(creditos,"Desarrolladores","Martín Juan Pilapanta Coral\nPau Amorós Córdoba",.10f,.38f,.92f,.60f,48,false);
        Boton(creditos,"Volver",.20f,gestor.MostrarMenu);
        splash.gameObject.SetActive(false);
        creditos.gameObject.SetActive(false);
        EditorUtility.SetDirty(gestor);
        EditorSceneManager.MarkSceneDirty(escena);
        Selection.activeGameObject = menu.gameObject;
    }

    static RectTransform Caja(Transform padre,string nombre,float x,float y,float derecha,float arriba)
    {
        var go = new GameObject(nombre,typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(padre,false);
        r.anchorMin = new Vector2(x,y);
        r.anchorMax = new Vector2(derecha,arriba);
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    static RectTransform Panel(Canvas canvas,string nombre)
    {
        var p = Caja(canvas.transform,nombre,0,0,1,1);
        Undo.RegisterCreatedObjectUndo(p.gameObject,"Crear panel");
        p.gameObject.AddComponent<Image>().color = new Color(.045f,.075f,.09f);
        return p;
    }

    static void Texto(Transform padre,string nombre,string contenido,float x,float y,float derecha,float arriba,int tam,bool centro)
    {
        var r = Caja(padre,nombre,x,y,derecha,arriba);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = contenido;
        t.font = TMP_Settings.defaultFontAsset;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12;
        t.fontSizeMax = tam;
        if(nombre == "Título") t.fontStyle = negrita;
        t.color = new Color(.93f,.90f,.82f);
        t.alignment = centro ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        t.raycastTarget = false;
    }

    static void Boton(Transform padre,string nombre,float y,UnityEngine.Events.UnityAction accion)
    {
        var r = Caja(padre,"Boton"+nombre,.10f,y,.40f,y+.075f);
        var imagen = r.gameObject.AddComponent<Image>();
        imagen.color = new Color(.25f,.30f,.31f);
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = imagen;
        UnityEventTools.AddPersistentListener(b.onClick,accion);
        Texto(r,"Texto",nombre.ToUpperInvariant(),0,0,1,1,42,true);
    }
}
