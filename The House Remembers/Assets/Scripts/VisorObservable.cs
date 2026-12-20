using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Pantalla que muestra una nota o una foto (un Observable).
/// No hace falta ponerlo en la escena: se crea solo la primera vez que se abre.
/// Mientras está abierto el jugador no puede moverse ni girar la cámara.
/// Se cierra con la misma tecla de observar (G por defecto) o Esc.
/// </summary>
[AddComponentMenu("")] // Oculto en "Add Component": no se pone en objetos, se crea solo
public class VisorObservable : MonoBehaviour
{
    private static VisorObservable instancia;

    /// <summary>True mientras el visor está abierto.</summary>
    public static bool Abierto => instancia != null && instancia.actual != null;

    /// <summary>True si el visor se abrió o se cerró en este frame (para no reaccionar dos veces a la misma tecla).</summary>
    public static bool CambioEsteFrame => instancia != null &&
        (instancia.frameApertura == Time.frameCount || instancia.frameCierre == Time.frameCount);

    public static Observable Actual => instancia ? instancia.actual : null;
    private Observable actual;
    private Key teclaCerrar = Key.G;
    private int frameApertura = -1;
    private int frameCierre = -1;
    private FirstPersonController jugador;
    private bool bloqueoPrevio;

    private GUIStyle estiloTitulo;
    private GUIStyle estiloTexto;
    private GUIStyle estiloAyuda;

    private float angulo;          // rotación actual de la imagen (grados)
    private float desplazamiento, maxDesplazamiento, pasoDesplazamiento = 20f; // notas desplazables (px)
    private GUIStyle estiloFlecha;
    private Texture2D texturaLuz;  // halo de luz detrás de la imagen

    // ---- Inspección 3D ----
    // Una cámara "overlay" (encima de la principal) que solo ve la capa 31, donde se pone
    // una copia del objeto, una luz propia y un panel oscuro que tapa la escena.
    private const int capaInspeccion = 31;
    // Rendering Layer "Light Layer 1": solo la luz del visor ilumina la copia (los focos y la linterna están en "Default")
    private const uint capaLuzInspeccion = 1u << 1;
    private const float distancia3D = 0.5f;
    private const float velocidadGiro3D = 0.25f;
    private Camera camaraInspeccion;
    private Transform pivote;        // centro de giro, delante de la cámara
    private GameObject copia;        // copia del objeto que se está mirando
    private GameObject panelOscuro;
    private Light luzInspeccion;
    private int mascaraPrevia;
    private float zoom = 1f;
    private bool modo3D;

    private const float velocidadGiro = 0.4f;
    private static readonly Color colorFondo = new Color(0.05f, 0.04f, 0.03f, 0.7f);
    private static readonly Color colorLuz = new Color(1f, 0.85f, 0.6f, 0.45f);
    private static readonly Color colorPapel = new Color(0.93f, 0.89f, 0.8f, 1f);
    private static readonly Color colorTinta = new Color(0.15f, 0.12f, 0.1f, 1f);

    public static void Abrir(Observable obs, Key tecla)
    {
        if (obs == null || AudioRecuerdos.Terminando) return;

        if (instancia == null)
        {
            GameObject go = new GameObject("VisorObservable");
            instancia = go.AddComponent<VisorObservable>();
        }
        instancia.teclaCerrar = tecla;
        instancia.AbrirInterno(obs);
        if (AudioRecuerdos.Actual) AudioRecuerdos.Actual.AbrirVisor(obs);
    }

    public static void Cerrar()
    {
        if (instancia != null) instancia.CerrarInterno();
    }

    private void AbrirInterno(Observable obs)
    {
        actual = obs;
        angulo = 0f;
        desplazamiento = 0f;
        maxDesplazamiento = 0f;
        frameApertura = Time.frameCount;

        jugador = FindFirstObjectByType<FirstPersonController>();
        if (jugador != null)
        {
            bloqueoPrevio = jugador.ControlBloqueado;
            jugador.ControlBloqueado = true;
        }

        modo3D = obs.inspeccion3D && Empezar3D(obs);
    }

    private void CerrarInterno()
    {
        if (actual == null) return;
        actual = null;
        frameCierre = Time.frameCount;

        if (modo3D) Terminar3D();
        modo3D = false;

        if (jugador != null) jugador.ControlBloqueado = bloqueoPrevio;
    }

    // ================= Inspección 3D =================

    private bool Empezar3D(Observable obs)
    {
        Camera principal = Camera.main;
        if (principal == null) return false;

        mascaraPrevia = principal.cullingMask;
        PrepararCamara(principal);

        // Copia del objeto. Se crea dentro de un padre desactivado para que sus scripts no se ejecuten.
        GameObject origen = obs.modelo3D != null ? obs.modelo3D : obs.gameObject;
        GameObject contenedor = new GameObject("ContenedorCopia");
        contenedor.SetActive(false);
        copia = Instantiate(origen, contenedor.transform);
        LimpiarCopia(copia);

        // Centra la copia en el pivote y la escala para que ocupe el tamaño pedido en pantalla
        pivote.localPosition = new Vector3(0f, 0f, distancia3D);
        pivote.localRotation = Quaternion.identity;
        pivote.localScale = Vector3.one;
        zoom = 1f;

        copia.transform.SetParent(pivote, false);
        copia.transform.localPosition = Vector3.zero;
        copia.transform.localRotation = Quaternion.Inverse(pivote.rotation) * origen.transform.rotation;
        copia.transform.localScale = origen.transform.lossyScale;
        Destroy(contenedor);
        PonerCapa(copia, capaInspeccion);
        copia.SetActive(true);

        Bounds limites;
        if (!CalcularLimites(copia, out limites))
        {
            Terminar3D();
            return false;
        }

        float altoVisible = 2f * distancia3D * Mathf.Tan(camaraInspeccion.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float escala = (altoVisible * obs.tamano3D) / Mathf.Max(limites.size.magnitude, 0.0001f);
        copia.transform.localScale *= escala;

        // Recalcula y mueve la copia para que su centro quede justo en el pivote
        CalcularLimites(copia, out limites);
        copia.transform.position += pivote.position - limites.center;

        // La cámara principal deja de ver la capa de inspección mientras tanto
        principal.cullingMask &= ~(1 << capaInspeccion);

        var datosPrincipal = principal.GetUniversalAdditionalCameraData();
        if (!datosPrincipal.cameraStack.Contains(camaraInspeccion))
            datosPrincipal.cameraStack.Add(camaraInspeccion);

        return true;
    }

    private void Terminar3D()
    {
        if (copia != null) Destroy(copia);
        copia = null;

        Camera principal = Camera.main;
        if (principal != null)
        {
            principal.cullingMask = mascaraPrevia;
            if (camaraInspeccion != null)
                principal.GetUniversalAdditionalCameraData().cameraStack.Remove(camaraInspeccion);
        }
        if (camaraInspeccion != null) camaraInspeccion.gameObject.SetActive(false);
    }

    // Crea (una vez) la cámara overlay, el pivote, la luz y el panel oscuro, colgados de la cámara principal
    private void PrepararCamara(Camera principal)
    {
        if (camaraInspeccion == null)
        {
            GameObject goCam = new GameObject("CamaraInspeccion");
            camaraInspeccion = goCam.AddComponent<Camera>();
            camaraInspeccion.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
            camaraInspeccion.cullingMask = 1 << capaInspeccion;

            pivote = new GameObject("PivoteInspeccion").transform;
            pivote.SetParent(goCam.transform, false);

            // Luz cálida que ilumina el objeto desde arriba a la izquierda de la cámara
            GameObject goLuz = new GameObject("LuzInspeccion");
            goLuz.transform.SetParent(goCam.transform, false);
            goLuz.transform.localPosition = new Vector3(-0.3f, 0.35f, 0.1f);
            luzInspeccion = goLuz.AddComponent<Light>();
            luzInspeccion.type = LightType.Point;
            luzInspeccion.range = 2f;
            luzInspeccion.intensity = 4f;
            luzInspeccion.color = new Color(1f, 0.88f, 0.7f);
            luzInspeccion.shadows = LightShadows.None;
            luzInspeccion.cullingMask = 1 << capaInspeccion;
            luzInspeccion.GetUniversalAdditionalLightData().renderingLayers = capaLuzInspeccion;

            // Panel semitransparente que oscurece la escena detrás del objeto
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                panelOscuro = GameObject.CreatePrimitive(PrimitiveType.Quad);
                panelOscuro.name = "PanelOscuro";
                Destroy(panelOscuro.GetComponent<Collider>());
                panelOscuro.transform.SetParent(goCam.transform, false);
                panelOscuro.transform.localPosition = new Vector3(0f, 0f, 1.5f);
                panelOscuro.transform.localScale = new Vector3(10f, 10f, 1f);
                Material m = new Material(sh) { color = colorFondo };
                Renderer r = panelOscuro.GetComponent<Renderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                panelOscuro.layer = capaInspeccion;
            }
        }

        // Activa ya (si no, Unity no calcula el tamaño de la copia) y siempre pegada a la cámara principal
        camaraInspeccion.gameObject.SetActive(true);
        camaraInspeccion.transform.SetParent(principal.transform, false);
        camaraInspeccion.transform.localPosition = Vector3.zero;
        camaraInspeccion.transform.localRotation = Quaternion.identity;
        camaraInspeccion.fieldOfView = principal.fieldOfView;
        camaraInspeccion.nearClipPlane = 0.01f;
        camaraInspeccion.farClipPlane = 5f;
    }

    // Quita de la copia todo lo que no sea visual (scripts, físicas, sonidos, luces)
    private static void LimpiarCopia(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(c);
        foreach (var c in go.GetComponentsInChildren<Light>(true)) DestroyImmediate(c);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.lightmapIndex = -1; // que la ilumine la luz del visor, no el lightmap de la escena
            r.renderingLayerMask = capaLuzInspeccion; // y que no le afecten los focos ni la linterna
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static void PonerCapa(GameObject go, int capa)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capa;
    }

    private static bool CalcularLimites(GameObject go, out Bounds limites)
    {
        limites = new Bounds();
        bool hay = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!hay) { limites = r.bounds; hay = true; }
            else limites.Encapsulate(r.bounds);
        }
        return hay;
    }

    private void Actualizar3D()
    {
        if (Mouse.current == null || pivote == null) return;

        // Arrastrar con el botón izquierdo: gira en todas direcciones
        if (Mouse.current.leftButton.isPressed)
        {
            Vector2 d = Mouse.current.delta.ReadValue() * velocidadGiro3D;
            Transform cam = camaraInspeccion.transform;
            pivote.Rotate(cam.up, -d.x, Space.World);
            pivote.Rotate(cam.right, d.y, Space.World);
        }

        // Rueda del ratón: zoom
        float rueda = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(rueda) > 0.01f)
        {
            zoom = Mathf.Clamp(zoom + Mathf.Sign(rueda) * 0.1f, 0.5f, 2f);
            pivote.localScale = Vector3.one * zoom;
        }
    }

    void Update()
    {
        if (actual == null) return;

        // Si el objeto desaparece (cambio de fase), se cierra
        if (!actual.isActiveAndEnabled)
        {
            CerrarInterno();
            return;
        }

        // Evita que la misma pulsación que abrió el visor lo cierre
        if (Time.frameCount == frameApertura) return;

        bool cerrar = Keyboard.current != null &&
                      (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current[teclaCerrar].wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame);

        if (cerrar)
        {
            CerrarInterno();
            return;
        }

        if (modo3D)
        {
            Actualizar3D();
            return;
        }

        // Bajar/subir el texto de una nota desplazable
        if (actual.desplazable && maxDesplazamiento > 0f)
        {
            float d = 0f;
            if (Mouse.current != null)
            {
                float rueda = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(rueda) > 0.01f) d -= Mathf.Sign(rueda) * pasoDesplazamiento * 2f;
            }
            if (Keyboard.current != null)
            {
                float velocidad = pasoDesplazamiento * 8f * Time.unscaledDeltaTime;
                if (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed) d += velocidad;
                if (Keyboard.current.upArrowKey.isPressed || Keyboard.current.wKey.isPressed) d -= velocidad;
            }
            desplazamiento = Mathf.Clamp(desplazamiento + d, 0f, maxDesplazamiento);
        }

        // Girar la imagen arrastrando con el botón izquierdo
        if (actual.sePuedeGirar && Mouse.current != null && Mouse.current.leftButton.isPressed)
            angulo += Mouse.current.delta.ReadValue().x * velocidadGiro;
    }

    void OnGUI()
    {
        if (actual == null) return;
        CrearEstilos();

        float w = Screen.width;
        float h = Screen.height;
        float margen = h * 0.06f;

        // En modo 3D el objeto lo dibuja la cámara de inspección: aquí solo el título y la ayuda
        if (modo3D)
        {
            if (!string.IsNullOrEmpty(actual.titulo))
                GUI.Label(new Rect(0, margen, w, 40), actual.titulo, estiloTitulo);
            GUI.Label(new Rect(0, h - margen - 20f, w, 30f),
                      $"Arrastra para girar · Rueda para acercar     [E] / [Esc] Cerrar", estiloAyuda);
            return;
        }

        // Fondo oscuro
        Color anterior = GUI.color;
        GUI.color = colorFondo;
        GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        GUI.color = anterior;

        float y = margen;

        // Título
        if (!string.IsNullOrEmpty(actual.titulo))
        {
            GUI.Label(new Rect(0, y, w, 40), actual.titulo, estiloTitulo);
            y += 50;
        }

        float altoAyuda = 30f;
        float altoDisponible = h - y - margen - altoAyuda;
        bool hayTexto = !string.IsNullOrEmpty(actual.contenido);
        bool hayImagen = actual.imagen != null;
        bool textoEncima = hayImagen && hayTexto && actual.textoSobreImagen;

        // Imagen: ocupa todo el espacio, salvo que el texto vaya debajo (entonces el 60%)
        if (hayImagen)
        {
            float altoImagen = (hayTexto && !textoEncima) ? altoDisponible * 0.6f : altoDisponible;
            Rect zona = new Rect(margen, y, w - margen * 2f, altoImagen);
            Rect rectImagen = AjustarAspecto(zona, actual.imagen);

            // Halo de luz cálida detrás de la imagen
            if (texturaLuz == null) texturaLuz = CrearHalo(128);
            float ladoLuz = Mathf.Max(rectImagen.width, rectImagen.height) * 1.8f;
            GUI.color = colorLuz;
            GUI.DrawTexture(new Rect(rectImagen.center.x - ladoLuz / 2f, rectImagen.center.y - ladoLuz / 2f, ladoLuz, ladoLuz),
                            texturaLuz, ScaleMode.StretchToFill, true);
            GUI.color = anterior;

            // Rotación (y reducción para que la imagen girada siga cabiendo en pantalla)
            Matrix4x4 matrizAnterior = GUI.matrix;
            if (angulo != 0f)
            {
                float rad = angulo * Mathf.Deg2Rad;
                float c = Mathf.Abs(Mathf.Cos(rad)), s = Mathf.Abs(Mathf.Sin(rad));
                float anchoGirado = rectImagen.width * c + rectImagen.height * s;
                float altoGirado = rectImagen.width * s + rectImagen.height * c;
                float escala = Mathf.Min(1f, zona.width / anchoGirado, zona.height / altoGirado);

                GUIUtility.ScaleAroundPivot(Vector2.one * escala, rectImagen.center);
                GUIUtility.RotateAroundPivot(angulo, rectImagen.center);
            }

            GUI.DrawTexture(rectImagen, actual.imagen, ScaleMode.StretchToFill, true);

            if (textoEncima)
            {
                // Texto escrito directamente sobre la nota, con un margen proporcional al tamaño de la imagen
                float mx = rectImagen.width * actual.margenTexto;
                float my = rectImagen.height * actual.margenTexto;
                Rect zonaTexto = new Rect(rectImagen.x + mx, rectImagen.y + my,
                                          rectImagen.width - mx * 2f, rectImagen.height - my * 2f);
                DibujarTexto(zonaTexto, rectImagen.height);
            }

            GUI.matrix = matrizAnterior;

            y += altoImagen + 15f;
            altoDisponible -= altoImagen + 15f;
        }

        // Texto sobre una hoja de papel (si no hay imagen o si no va encima)
        if (hayTexto && !textoEncima)
        {
            float anchoPapel = Mathf.Min(w * 0.6f, 800f);
            Rect papel = new Rect((w - anchoPapel) / 2f, y, anchoPapel, altoDisponible);

            GUI.color = colorPapel;
            GUI.DrawTexture(papel, Texture2D.whiteTexture);
            GUI.color = anterior;

            Rect zonaTexto = new Rect(papel.x + 30f, papel.y + 25f, papel.width - 60f, papel.height - 50f);
            DibujarTexto(zonaTexto, h * 0.5f);
        }

        // Ayuda para cerrar
        string ayuda = $"[E] / [Esc] Cerrar";
        if (actual.sePuedeGirar && hayImagen) ayuda = "Arrastra con el ratón para girar     " + ayuda;
        if (actual.desplazable && maxDesplazamiento > 0f) ayuda = "Rueda del ratón o ↑ ↓ para leer     " + ayuda;
        GUI.Label(new Rect(0, h - margen - altoAyuda + 10f, w, altoAyuda), ayuda, estiloAyuda);
    }

    // Dibuja el contenido con la fuente, tamaño y color elegidos en el Observable
    private void DibujarTexto(Rect zona, float altoReferencia)
    {
        estiloTexto.font = actual.fuente; // null = fuente por defecto
        estiloTexto.fontSize = actual.tamanoFuente > 0
            ? actual.tamanoFuente
            : Mathf.Max(10, Mathf.RoundToInt(altoReferencia * 0.06f));
        estiloTexto.normal.textColor = actual.colorTexto;
        estiloTexto.alignment = actual.alineacion;

        var contenidoGUI = new GUIContent(actual.contenido);

        // Nota desplazable: el texto se dibuja entero, recortado a la zona, y se baja con la rueda o las flechas
        if (actual.desplazable)
        {
            float alto = estiloTexto.CalcHeight(contenidoGUI, zona.width);
            maxDesplazamiento = Mathf.Max(0f, alto - zona.height);
            pasoDesplazamiento = estiloTexto.lineHeight;
            desplazamiento = Mathf.Clamp(desplazamiento, 0f, maxDesplazamiento);

            GUI.BeginGroup(zona);
            GUI.Label(new Rect(0f, -desplazamiento, zona.width, Mathf.Max(alto, zona.height)), contenidoGUI, estiloTexto);
            GUI.EndGroup();

            if (estiloFlecha == null)
                estiloFlecha = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            estiloFlecha.fontSize = Mathf.RoundToInt(Mathf.Max(20f, altoReferencia * 0.05f));
            estiloFlecha.normal.textColor = actual.colorTexto;
            float altoFlecha = estiloFlecha.fontSize * 1.4f;
            if (desplazamiento < maxDesplazamiento - 1f)
                GUI.Label(new Rect(zona.x, zona.yMax, zona.width, altoFlecha), "▼", estiloFlecha);
            if (desplazamiento > 1f)
                GUI.Label(new Rect(zona.x, zona.y - altoFlecha, zona.width, altoFlecha), "▲", estiloFlecha);
            return;
        }

        // En tamaño automático, si el texto no cabe se reduce la letra hasta que quepa entero
        if (actual.tamanoFuente <= 0)
        {
            while (estiloTexto.fontSize > 10 && estiloTexto.CalcHeight(contenidoGUI, zona.width) > zona.height)
                estiloTexto.fontSize--;
        }
        GUI.Label(zona, contenidoGUI, estiloTexto);
    }

    // Textura de halo: blanco en el centro que se desvanece hacia los bordes
    private static Texture2D CrearHalo(int res)
    {
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float radio = res / 2f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radio, radio)) / radio;
                float alfa = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa * alfa));
            }
        }
        tex.Apply();
        return tex;
    }

    // Calcula el rectángulo donde cabe la imagen sin deformarse, centrado en la zona
    private static Rect AjustarAspecto(Rect zona, Texture tex)
    {
        float aspecto = (float)tex.width / tex.height;
        float ancho = zona.width;
        float alto = ancho / aspecto;
        if (alto > zona.height)
        {
            alto = zona.height;
            ancho = alto * aspecto;
        }
        return new Rect(zona.x + (zona.width - ancho) / 2f, zona.y + (zona.height - alto) / 2f, ancho, alto);
    }

    private void CrearEstilos()
    {
        if (estiloTitulo != null) return;

        estiloTitulo = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(Screen.height * 0.035f),
            fontStyle = FontStyle.Bold
        };
        estiloTitulo.normal.textColor = colorPapel;

        estiloTexto = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = Mathf.RoundToInt(Screen.height * 0.024f),
            wordWrap = true,
            richText = true
        };
        estiloTexto.normal.textColor = colorTinta;

        estiloAyuda = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(Screen.height * 0.02f)
        };
        estiloAyuda.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }
}
