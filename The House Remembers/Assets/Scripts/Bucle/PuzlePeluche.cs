using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Recuerdo III (fase 3): la hermana y el peluche. Va en el peluche (teddy_bear), que necesita un Collider.
///
/// Secuencia:
///  1. Hay que encontrar los juguetes en orden con E (cubos del salón, peonza de los padres, cubo de Rubik).
///     Solo el siguiente juguete se puede usar; mientras tanto pueden sonar golpes desde él para guiar al jugador.
///  2. Después aparece la nota de Lucía y hay que leerla.
///  3. Por último, con E se gira el peluche hacia la puerta y el recuerdo queda resuelto.
///
/// En la escena, el peluche tiene que estar colocado en su posición CORRECTA (mirando a la puerta del dormitorio).
/// Al empezar la fase 3, el script lo gira para que mire a la pared.
/// </summary>
public class PuzlePeluche : MonoBehaviour
{
    [System.Serializable]
    public class Juguete
    {
        [Tooltip("El juguete (necesita un Collider)")]
        public GameObject objeto;

        [Tooltip("Opcional: golpes que suenan desde este juguete mientras es el siguiente que hay que encontrar")]
        public AudioClip golpes;
    }

    [Tooltip("Fase en la que está este puzle")]
    [Range(1, 3)] public int fase = 3;

    [Header("1. Rastro de juguetes (en orden)")]
    [Tooltip("Juguetes que hay que encontrar con E, en este orden")]
    public Juguete[] juguetesEnOrden;
    public string textoJuguete = "[E] Examinar";
    [Tooltip("Segundos entre golpes del siguiente juguete (si tiene sonido)")]
    public float segundosEntreGolpes = 8f;
    [Tooltip("Cada vez que se encuentra un juguete (sonido, risa...)")]
    public UnityEvent alEncontrarJuguete;

    [Header("2. Nota")]
    [Tooltip("Nota que hay que leer después de los juguetes (la de Lucía). Vacío = no hace falta nota")]
    public Observable notaRequerida;
    [Tooltip("Si está marcado, la nota está oculta hasta encontrar el último juguete")]
    public bool notaApareceTrasLosJuguetes = true;

    [Header("3. Giro del peluche")]
    [Tooltip("Grados que se gira el peluche (en horizontal) para mirar a la pared durante la fase")]
    public float giroMirandoPared = 180f;

    [Tooltip("Segundos que tarda en girarse hacia la puerta")]
    public float duracionGiro = 1.2f;

    public string textoInteraccion = "[E] Girar el peluche";
    public float distanciaInteraccion = 3f;

    [Header("Al resolverlo")]
    [Tooltip("Opcional: texto en pantalla al girarlo")]
    [TextArea] public string mensaje = "";
    public float duracionMensaje = 4f;

    [Tooltip("Opcional: suspiro de alivio (por ejemplo Resources/THR/Suspiro)")]
    public AudioClip suspiro;

    [Tooltip("Al resolver el recuerdo (la casa recupera la luz del prólogo...)")]
    public UnityEvent alResolver;

    /// <summary>Cuántos juguetes se han encontrado en esta vuelta.</summary>
    public int JuguetesEncontrados { get; private set; }

    public bool JuguetesCompletos => juguetesEnOrden == null || JuguetesEncontrados >= juguetesEnOrden.Length;

    public bool NotaLeida { get; private set; }

    /// <summary>True si en esta vuelta ya se puede girar el peluche.</summary>
    public bool Activo { get; private set; }

    public bool Resuelto { get; private set; }

    Quaternion rotacionCorrecta;
    AlObservar observadorNota;
    float proximoGolpe;
    bool girando;
    bool suscrito;

    bool EnSuFase => GestorBucle.Instancia != null && GestorBucle.Instancia.FaseActual == fase;

    void Awake()
    {
        // La rotación que tiene en la escena es la correcta (mirando a la puerta)
        rotacionCorrecta = transform.rotation;
    }

    void Start()
    {
        // Avisos de configuración: sin juguetes asignados, el peluche se podría resolver directamente
        if (juguetesEnOrden == null || juguetesEnOrden.Length == 0)
        {
            Debug.LogWarning("PuzlePeluche: la lista 'Juguetes En Orden' está vacía, así que no hace falta encontrar ningún juguete.");
        }
        else
        {
            for (int i = 0; i < juguetesEnOrden.Length; i++)
            {
                if (juguetesEnOrden[i] == null || juguetesEnOrden[i].objeto == null)
                    Debug.LogWarning("PuzlePeluche: el elemento " + i + " de 'Juguetes En Orden' no tiene Objeto asignado y se saltará.");
            }
        }
        if (notaRequerida == null)
        {
            Debug.LogWarning("PuzlePeluche: no hay Nota Requerida, así que después de los juguetes se puede girar el peluche sin leer nada.");
        }

        if (notaRequerida != null)
        {
            observadorNota = UtilBucle.Observador(notaRequerida);
            observadorNota.AlCerrarse += AlLeerNota;
        }

        if (GestorBucle.Instancia != null)
        {
            GestorBucle.Instancia.AlEmpezarFase += Reiniciar;
            suscrito = true;
            Reiniciar(GestorBucle.Instancia.FaseActual);
        }
    }

    void OnDestroy()
    {
        if (suscrito && GestorBucle.Instancia != null) GestorBucle.Instancia.AlEmpezarFase -= Reiniciar;
        if (observadorNota != null) observadorNota.AlCerrarse -= AlLeerNota;
    }

    void Reiniciar(int faseActual)
    {
        StopAllCoroutines();
        girando = false;
        Resuelto = false;
        Activo = false;
        JuguetesEncontrados = 0;
        NotaLeida = notaRequerida == null;
        proximoGolpe = Time.time + 2f;

        bool enSuFase = faseActual == fase;

        // Peluche: mirando a la pared en su fase, bien colocado en las demás
        transform.rotation = enSuFase
            ? Quaternion.AngleAxis(giroMirandoPared, Vector3.up) * rotacionCorrecta
            : rotacionCorrecta;

        // Juguetes: en su fase, solo el primero es interactuable
        if (juguetesEnOrden != null)
        {
            for (int i = 0; i < juguetesEnOrden.Length; i++)
            {
                GameObject objeto = juguetesEnOrden[i] != null ? juguetesEnOrden[i].objeto : null;
                UtilBucle.PonerInteractuable(objeto, enSuFase && i == 0, textoJuguete);
            }
        }

        // Nota: oculta hasta encontrar los juguetes (solo en su fase)
        if (notaRequerida != null)
        {
            bool ocultarNota = enSuFase && notaApareceTrasLosJuguetes && !JuguetesCompletos;
            notaRequerida.gameObject.SetActive(!ocultarNota);
        }

        if (enSuFase && JuguetesCompletos && NotaLeida) ActivarPeluche();
        else UtilBucle.PonerInteractuable(gameObject, false, null);
    }

    void Update()
    {
        if (!EnSuFase || Resuelto || girando) return;

        if (!JuguetesCompletos)
        {
            Juguete siguiente = juguetesEnOrden[JuguetesEncontrados];
            if (siguiente == null || siguiente.objeto == null)
            {
                EncontrarJuguete(); // hueco vacío en la lista: se salta
                return;
            }

            if (UtilBucle.PulsadoE(siguiente.objeto.transform, distanciaInteraccion))
            {
                EncontrarJuguete();
            }
            else if (Time.timeScale > 0f && !VisorObservable.Abierto &&
                     !GestorBucle.Instancia.EnTransicion && Time.time >= proximoGolpe)
            {
                // Golpes desde el siguiente juguete, para que el jugador los siga
                if (AudioRecuerdos.Actual)
                    AudioRecuerdos.Actual.Golpear(JuguetesEncontrados, siguiente.objeto, siguiente.golpes);
                else if (siguiente.golpes)
                    AudioSource.PlayClipAtPoint(siguiente.golpes, siguiente.objeto.transform.position);
                proximoGolpe = Time.time + segundosEntreGolpes;
            }
            return;
        }

        if (Activo && UtilBucle.PulsadoE(transform, distanciaInteraccion)) StartCoroutine(Girar());
    }

    void EncontrarJuguete()
    {
        Juguete actual = juguetesEnOrden[JuguetesEncontrados];
        if (actual != null) UtilBucle.PonerInteractuable(actual.objeto, false, null);

        JuguetesEncontrados++;
        alEncontrarJuguete?.Invoke();
        proximoGolpe = Time.time + 3.65f; // Deja terminar la risa antes de la siguiente pista.

        if (!JuguetesCompletos)
        {
            // Pasa a ser interactuable el siguiente
            Juguete siguiente = juguetesEnOrden[JuguetesEncontrados];
            if (siguiente != null) UtilBucle.PonerInteractuable(siguiente.objeto, true, textoJuguete);
            return;
        }

        // Último juguete encontrado: aparece la nota (o, si no hay, ya se puede girar el peluche)
        if (notaRequerida != null) notaRequerida.gameObject.SetActive(true);
        if (NotaLeida) ActivarPeluche();
    }

    void AlLeerNota(AlObservar nota)
    {
        // La nota solo cuenta si se lee después de los juguetes
        if (!EnSuFase || !JuguetesCompletos || NotaLeida || Resuelto) return;

        NotaLeida = true;
        ActivarPeluche();
    }

    void ActivarPeluche()
    {
        Activo = true;
        UtilBucle.PonerInteractuable(gameObject, true, textoInteraccion);
    }

    IEnumerator Girar()
    {
        girando = true;
        UtilBucle.PonerInteractuable(gameObject, false, null);

        Quaternion inicio = transform.rotation;
        for (float t = 0f; t < duracionGiro; t += Time.deltaTime)
        {
            transform.rotation = Quaternion.Slerp(inicio, rotacionCorrecta, Mathf.SmoothStep(0f, 1f, t / duracionGiro));
            yield return null;
        }
        transform.rotation = rotacionCorrecta;

        girando = false;
        Resuelto = true;

        if (AudioRecuerdos.Actual)
        {
            AudioRecuerdos.Actual.Narrar(3);
            AudioRecuerdos.Actual.Breve("Suspiro", .115f);
        }
        else UtilBucle.Reproducir(suspiro);
        UtilBucle.Subtitulo(string.IsNullOrWhiteSpace(mensaje) ? AudioRecuerdos.FraseLucia : mensaje, duracionMensaje);
        GestorBucle.Instancia.MarcarRecuerdoResuelto();
        alResolver?.Invoke();
    }
}
