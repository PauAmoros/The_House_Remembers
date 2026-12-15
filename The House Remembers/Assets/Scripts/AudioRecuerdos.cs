using System.Collections.Generic;
using UnityEngine;

// Se crea al cargar escenario. Los puzles deciden el progreso y el orden.
[DisallowMultipleComponent]
public sealed class AudioRecuerdos : MonoBehaviour
{
    public static AudioRecuerdos Actual { get; private set; }
    public static bool Terminando => Actual && Actual.final;
    public const string FraseLucia = "Daniel, solo quería que te quedaras conmigo.";

    [Range(0,1)] public float ambiente = .17f;
    [Range(0,1)] public float lluvia = .055f;
    [Range(0,1)] public float reloj = .09f;
    [Range(0,1)] public float golpes = .66f;
    [Range(0,1)] public float voces = .91f;
    [Range(0,1)] public float reacciones = .33f;
    public bool efectosLuz = true;

    readonly Dictionary<string, AudioClip> clips = new();
    readonly List<AudioSource> canales = new();
    readonly string[] nombresGolpes = { "GolpesSalon", "GolpesPadres", "GolpesInfantil" };
    readonly string[] sitios = { "el salón", "el dormitorio de los padres", "el dormitorio infantil" };
    readonly string[] crujidos = { "Crujido", "Crujido2", "Crujido3" };
    readonly string[] llantos = { "Sollozo1", "Sollozo2", "Sollozo3" };
    AudioSource casa, agua, tic, estatica, charla, guia, reaccion, pasos, voz, fondo, objetos, madera, chispa, cajon;
    GestorBucle gestor;
    PuzleRadio radio;
    PuzleFotografia fotos;
    PuzlePeluche peluche;
    RevelarConLinterna revelar;
    ZonaEvento entrada;
    Luces[] luces;
    Transform salon, padres;
    int fase = -1, foto, anterior = -1;
    float siguienteMadera, siguienteChispa, finVoces, refuerzo, aviso, finPista, inicioFinal;
    bool final, apagon;
    string pista;
    GUIStyle estilo;

    T Buscar<T>() where T : Component
    {
        foreach (T c in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.gameObject.scene == gameObject.scene) return c;
        return null;
    }

    void Awake()
    {
        Actual = this;
        gestor = GestorBucle.Instancia;
        radio = Buscar<PuzleRadio>();
        fotos = Buscar<PuzleFotografia>();
        peluche = Buscar<PuzlePeluche>();
        revelar = Buscar<RevelarConLinterna>();
        entrada = Buscar<ZonaEvento>();
        luces = FindObjectsByType<Luces>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        salon = GameObject.Find("salon")?.transform;
        padres = GameObject.Find("dormitorio_padres")?.transform;
        casa = Canal("Casa"); agua = Canal("Lluvia"); tic = Canal("Reloj", 11);
        estatica = Canal("Radio", 36); charla = Canal("Discusión", 36);
        guia = Canal("Golpes", 50); reaccion = Canal("Reacciones", 17);
        pasos = Canal("Pasos infantiles", 26); voz = Canal("Voz");
        voz.priority = 12; guia.priority = 25;
        fondo = Canal("Música"); objetos = Canal("Objetos");
        madera = Canal("Madera", 32); chispa = Canal("Parpadeo", 10); cajon = Canal("Cajón", 9);
        if (revelar) revelar.alRevelarse?.AddListener(Dial);
        if (radio) radio.alActivarse?.AddListener(LeerPadre);
        if (fotos)
        {
            fotos.alLeerNota?.AddListener(LeerMadre);
            fotos.alEncontrarFoto?.AddListener(FotoNueva);
        }
        if (peluche) peluche.alEncontrarJuguete?.AddListener(JugueteNuevo);
        if (entrada) entrada.alEntrar?.AddListener(EntrarPadres);
        if (gestor)
        {
            gestor.AlEmpezarFase += Empezar;
            gestor.AlResolverRecuerdo += Resolver;
        }
        Empezar(gestor ? gestor.FaseActual : 0);
    }

    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        if (gestor)
        {
            gestor.AlEmpezarFase -= Empezar;
            gestor.AlResolverRecuerdo -= Resolver;
        }
        if (revelar) revelar.alRevelarse?.RemoveListener(Dial);
        if (radio) radio.alActivarse?.RemoveListener(LeerPadre);
        if (fotos)
        {
            fotos.alLeerNota?.RemoveListener(LeerMadre);
            fotos.alEncontrarFoto?.RemoveListener(FotoNueva);
        }
        if (peluche) peluche.alEncontrarJuguete?.RemoveListener(JugueteNuevo);
        if (entrada) entrada.alEntrar?.RemoveListener(EntrarPadres);
    }

    AudioSource Canal(string nombre, float distancia = 0)
    {
        var go = new GameObject("THR · " + nombre);
        go.transform.SetParent(transform, false);
        var a = go.AddComponent<AudioSource>();
        a.playOnAwake = false;
        if (distancia > 0)
        {
            a.spatialBlend = 1;
            a.dopplerLevel = 0;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 2;
            a.maxDistance = distancia;
        }
        canales.Add(a);
        return a;
    }

    AudioClip Clip(string nombre)
    {
        if (!clips.TryGetValue(nombre, out var c))
        {
            c = Resources.Load<AudioClip>("THR/" + nombre);
            clips[nombre] = c;
            if (!c) Debug.LogWarning("[THR] Falta Resources/THR/" + nombre);
        }
        return c;
    }

    void Tocar(AudioSource a, string nombre, float nivel, bool repetir = false, AudioClip asignado = null)
    {
        a.Stop();
        a.pitch = 1;
        a.volume = nivel;
        a.clip = asignado ? asignado : Clip(nombre);
        a.loop = repetir;
        if (a.clip) a.Play();
    }

    public void Breve(string nombre, float nivel)
    {
        if (final || AudioListener.pause) return;
        var c = Clip(nombre);
        if (c) objetos.PlayOneShot(c,nivel);
    }

    void Empezar(int nueva)
    {
        foreach (var a in canales)
            if (a != casa && a != agua && a != tic) a.Stop();
        if (fase < 0)
        {
            Tocar(casa,"AmbienteCasa",ambiente,true);
            Tocar(agua,"Lluvia",lluvia,true);
            var relojCasa = GameObject.Find("clock_wall");
            if (relojCasa)
            {
                tic.transform.position = relojCasa.transform.position;
                Tocar(tic,"Reloj",reloj,true);
            }
        }
        else if (nueva > fase) Breve("Bucle",.48f);
        fase = nueva;
        foto = 0;
        apagon = final = false;
        finVoces = aviso = refuerzo = finPista = 0;
        siguienteMadera = Time.time + Random.Range(9f,16f);
        if (fase == 2) aviso = Time.time + 3.2f;
        if (fase == 1 && radio)
        {
            estatica.transform.position = charla.transform.position = radio.transform.position;
            Tocar(estatica,"Radio",.30f,true);
            Tocar(charla,"VocesRadio",.21f,true);
            aviso = Time.time + 1.4f;
        }
    }

    void Dial()
    {
        if (fase != 1 || !radio || radio.Apagada) return;
        aviso = 0;
        guia.transform.position = radio.transform.position;
        Tocar(guia,"DialRadio",.31f);
        Pista("[La estática cambia de frecuencia.]",2);
    }

    void LeerPadre()
    {
        aviso = 0;
        refuerzo = Time.time + 4f;
        Pista("[La discusión de la radio sube de volumen.]",3);
    }

    void LeerMadre()
    {
        if (fase != 2 || !fotos.notaRequerida) return;
        aviso = 0;
        guia.Stop();
        reaccion.transform.position = fotos.notaRequerida.transform.position;
        Tocar(reaccion,"Sollozo1",reacciones * .72f);
        Pista("[Se oye un sollozo en el dormitorio.]",2.6f);
    }

    // Julen emite alEncontrarFoto únicamente la primera vez y excluye la final.
    void FotoNueva()
    {
        var actual = VisorObservable.Actual;
        if (fase != 2 || !actual || actual == fotos.fotoFinal) return;
        reaccion.transform.position = actual.transform.position;
        Tocar(reaccion,llantos[(++foto) % 3],reacciones);
        Pista("[Una mujer llora.]",2.4f);
    }

    public void AbrirVisor(Observable o)
    {
        if ((fotos && o == fotos.fotoFinal) || (fase == 3 && peluche && o == peluche.notaRequerida))
        {
            reaccion.Stop();
            finPista = 0;
        }
        Breve(o.inspeccion3D ? "Fotografia" : "Papel",.17f);
    }

    public void Golpear(int indice, GameObject objetivo, AudioClip alternativo)
    {
        if (fase != 3 || !objetivo || indice < 0 || indice >= sitios.Length) return;
        // La posición real del siguiente juguete evita pistas detrás del jugador al cambiar de habitación.
        guia.transform.position = objetivo.transform.position + Vector3.up * .45f;
        Tocar(guia,nombresGolpes[indice],golpes,false,alternativo);
        Pista("[Tres golpes en " + sitios[indice] + ".]",3.1f);
    }

    void JugueteNuevo()
    {
        int n = peluche.JuguetesEncontrados;
        if (fase != 3 || n < 1 || n > peluche.juguetesEnOrden.Length) return;
        var objeto = peluche.juguetesEnOrden[n-1]?.objeto;
        guia.Stop(); pasos.Stop();
        if (!objeto || objeto == peluche.gameObject) return;
        reaccion.transform.position = objeto.transform.position;
        Tocar(reaccion,"RisaInfantil",reacciones * .92f);
        reaccion.pitch = n == 1 ? 1f : n == 2 ? .957f : 1.06f;
        Pista("[Se ríe una niña.]",2.6f);
        if (!peluche.JuguetesCompletos)
        {
            var destino = peluche.juguetesEnOrden[n]?.objeto;
            if (destino)
            {
                pasos.transform.position = destino.transform.position;
                Tocar(pasos,"PasosInfantiles",.16f);
            }
        }
    }

    public void Narrar(int n)
    {
        guia.Stop(); reaccion.Stop(); pasos.Stop(); madera.Stop(); chispa.Stop();
        aviso = finPista = 0;
        if (n == 1) { estatica.Stop(); charla.Stop(); }
        if (n == 1 || n == 2) Tocar(fondo,n == 1 ? "RecuerdoPadre" : "RecuerdoMadre",.12f);
        Tocar(voz,n == 1 ? "VozPadre" : n == 2 ? "VozMadre" : n == 3 ? "VozLucia" : "VozFinal",voces);
        finVoces = Time.time + (voz.clip ? voz.clip.length : 3.5f);
    }

    void Resolver(int n)
    {
        if (n == 1) { estatica.Stop(); charla.Stop(); }
        guia.Stop(); pasos.Stop(); reaccion.Stop();
        Breve("Confirmacion",.105f);
        if (!efectosLuz) return;
        foreach (var l in luces)
        {
            if (!l || !l.isActiveAndEnabled) continue;
            if (n == 3 || (n == 1 && salon && l.transform.IsChildOf(salon)) ||
                (n == 2 && padres && l.transform.IsChildOf(padres)))
                l.EstabilizarRecuerdo();
        }
    }

    public void Salida(AudioClip musica)
    {
        final = true;
        inicioFinal = Time.unscaledTime;
        finPista = 0;
        foreach (var a in canales) if (a != casa && a != agua && a != tic) a.Stop();
        Tocar(fondo,"Final",.29f,false,musica);
    }

    public float ColaFinal()
    {
        if (!final || !fondo.clip) return 0;
        return Mathf.Clamp(fondo.clip.length - (Time.unscaledTime - inicioFinal),0f,2f);
    }

    public void CajonEn(Transform sitio, bool abierto, float volumen)
    {
        if (final) return;
        cajon.transform.position = sitio.position;
        Tocar(cajon,abierto ? "Cajon" : "CajonCerrar",.37f * volumen);
    }

    public void Parpadeo(Luces origen)
    {
        if (final || Time.time < siguienteChispa || AudioListener.pause || VisorObservable.Abierto ||
            Time.time < finVoces || (gestor && gestor.EnTransicion)) return;
        var f = origen.luces != null && origen.luces.Length > 0 ? origen.luces[0] : null;
        var pos = f ? f.transform.position : origen.transform.position;
        if (gestor && gestor.jugador && (gestor.jugador.transform.position - pos).sqrMagnitude > 100) return;
        chispa.transform.position = pos;
        Tocar(chispa,"Parpadeo",.15f);
        siguienteChispa = Time.time + 2.8f;
    }

    void EntrarPadres()
    {
        if (!efectosLuz || fase != 2 || !padres || (gestor && gestor.RecuerdoResuelto)) return;
        foreach (var l in luces)
            if (l && l.isActiveAndEnabled && l.transform.IsChildOf(padres) && l.name.StartsWith("light_desk"))
                l.ParpadearRecuerdo();
    }

    void LateUpdate()
    {
        if (AudioListener.pause || Time.timeScale <= 0) return;
        float mezcla = final ? 0f : (Time.time < finVoces || VisorObservable.Abierto ? .28f : 1f);
        casa.volume = Mathf.MoveTowards(casa.volume, ambiente * mezcla, .26f * Time.deltaTime);
        agua.volume = lluvia * mezcla;
        tic.volume = reloj * mezcla;
        if (final || !gestor || gestor.EnTransicion) return;
        if (fase == 2 && aviso > 0 && Time.time >= aviso && !VisorObservable.Abierto &&
            fotos && fotos.notaRequerida && !fotos.NotaLeida && !gestor.RecuerdoResuelto)
        {
            aviso = 0;
            guia.transform.position = fotos.notaRequerida.transform.position;
            Tocar(guia,"Susurro",.41f);
            Pista("[Una voz susurra «Daniel» desde el dormitorio de los padres.]",4);
        }
        if (fase == 1 && !gestor.RecuerdoResuelto)
        {
            charla.volume = Mathf.MoveTowards(charla.volume, Time.time < refuerzo ? .49f : .21f, Time.deltaTime * .56f);
            if (aviso > 0 && Time.time >= aviso)
            {
                aviso = 0;
                Pista("[Estática y voces en la radio del salón.]",3.8f);
            }
            // Límites interiores del salón de escenario, usando sus dos paredes y el lado del pasillo.
            if (efectosLuz && !apagon && salon && gestor.jugador)
            {
                var pos = gestor.jugador.transform.position;
                if (pos.x > 14.8f && pos.z > 50.57f && pos.z < 65.39f)
                {
                    apagon = true;
                    foreach (var l in luces)
                        if (l && l.isActiveAndEnabled && l.transform.IsChildOf(salon)) l.ProvocarApagon();
                }
            }
        }
        if (fase == 4 || Time.time < siguienteMadera || Time.time < finVoces ||
            VisorObservable.Abierto || guia.isPlaying || reaccion.isPlaying) return;
        siguienteMadera = Time.time + Random.Range(18f,40f);
        if (!gestor.jugador) return;
        anterior = (anterior + Random.Range(1,3)) % 3;
        Vector2 punto = Random.insideUnitCircle.normalized * Random.Range(4f,10f);
        madera.transform.position = gestor.jugador.transform.position + new Vector3(punto.x,1,punto.y);
        Tocar(madera,crujidos[anterior],.18f);
    }

    void Pista(string frase, float duracion)
    {
        pista = frase;
        finPista = Time.time + duracion;
    }

    // Banda independiente para que los avisos no borren las frases de Julen.
    void OnGUI()
    {
        if (Time.time >= finPista || final || AudioListener.pause || (gestor && gestor.EnTransicion)) return;
        if (estilo == null) estilo = new GUIStyle(GUI.skin.label)
            { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        estilo.fontSize = Mathf.Clamp(Mathf.RoundToInt(PlayerPrefs.GetInt("THR_Texto",40) * Screen.height / 1080f),14,96);
        float w = Screen.width * .86f;
        float h = estilo.CalcHeight(new GUIContent(pista),w - 24) + 12;
        var caja = new Rect((Screen.width-w)/2,VisorObservable.Abierto ? Screen.height*.11f : Screen.height*.98f-h,w,h);
        int d = GUI.depth;
        Color c = GUI.color;
        GUI.depth = -100;
        GUI.color = new Color(0,0,0,.8f);
        GUI.DrawTexture(caja,Texture2D.whiteTexture);
        GUI.color = Color.white;
        estilo.normal.textColor = new Color(1,.96f,.86f);
        GUI.Label(new Rect(caja.x+12,caja.y,w-24,h),pista,estilo);
        GUI.depth = d;
        GUI.color = c;
    }
}
