using UnityEngine;
using UnityEngine.InputSystem; // Obligatorio para el nuevo Input System

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movimiento")]
    [Tooltip("Velocidad de movimiento del personaje (unidades/segundo)")]
    public float moveSpeed = 3.5f;

    [Header("Cámara y Ratón")]
    [Tooltip("Sensibilidad de rotación del ratón")]
    public float mouseSensitivity = 1.5f;
    [Tooltip("Límite vertical para mirar hacia arriba/abajo (grados)")]
    public float clampAngle = 80.0f;

    [Header("Gravedad")]
    public float gravity = -9.81f;

    // Referencias internas
    private Camera playerCamera;
    private CharacterController characterController;

    // Variables de control de rotación y movimiento
    private float verticalRotation = 0.0f;
    private Vector3 velocity;

    /// <summary>
    /// Si es true, el jugador no puede moverse ni girar la cámara.
    /// Lo usa el GestorBucle mientras la pantalla está en negro.
    /// </summary>
    public bool ControlBloqueado { get; set; }

    void Start()
    {
        // 1. Obtener componentes
        characterController = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera == null)
        {
            Debug.LogError("FirstPersonController: No se ha encontrado ninguna Main Camera como hija de este GameObject.");
        }

        // 2. Bloquear y ocultar el cursor en el centro de la pantalla
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (ControlBloqueado) return;

        HandleMouseLook();
        HandleMovement();
    }

    /// <summary>
    /// Rotación de la cámara mediante el movimiento del ratón (Nuevo Input System)
    /// </summary>
    private void HandleMouseLook()
    {
        if (playerCamera == null || Mouse.current == null) return;

        // Lectura del movimiento del ratón con el nuevo Input System
        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * (mouseSensitivity * 0.1f);

        // Rotación vertical (mirar arriba / abajo)
        verticalRotation -= mouseDelta.y;
        verticalRotation = Mathf.Clamp(verticalRotation, -clampAngle, clampAngle);

        // Aplicar rotación vertical a la cámara local
        playerCamera.transform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);

        // Rotación horizontal (girar el cuerpo completo del jugador hacia los lados)
        transform.Rotate(Vector3.up * mouseDelta.x);
    }

    /// <summary>
    /// Movimiento W, A, S, D (Nuevo Input System)
    /// </summary>
    private void HandleMovement()
    {
        if (Keyboard.current == null) return;

        // Lectura de teclado directa
        float horizontalInput = 0f;
        float verticalInput = 0f;

        if (Keyboard.current.dKey.isPressed) horizontalInput += 1f;
        if (Keyboard.current.aKey.isPressed) horizontalInput -= 1f;
        if (Keyboard.current.wKey.isPressed) verticalInput += 1f;
        if (Keyboard.current.sKey.isPressed) verticalInput -= 1f;

        // Dirección de movimiento relativa a la vista del jugador
        Vector3 moveDirection = transform.right * horizontalInput + transform.forward * verticalInput;

        if (moveDirection.magnitude > 1f)
        {
            moveDirection.Normalize();
        }

        // Mover CharacterController
        characterController.Move(moveDirection * moveSpeed * Time.deltaTime);

        // Control de gravedad
        if (characterController.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * Time.deltaTime;
        characterController.Move(velocity * Time.deltaTime);
    }

    /// <summary>
    /// Mueve al jugador al instante a otra posición y orientación (lo usa el GestorBucle al reiniciar el bucle).
    /// El CharacterController se desactiva un momento porque, si no, Unity devuelve al jugador a donde estaba.
    /// </summary>
    public void Teletransportar(Vector3 posicion, Quaternion rotacion)
    {
        if (characterController == null) characterController = GetComponent<CharacterController>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();

        characterController.enabled = false;
        transform.SetPositionAndRotation(posicion, rotacion);
        characterController.enabled = true;

        // La cámara vuelve a mirar recta y se pierde la velocidad de caída acumulada
        verticalRotation = 0f;
        velocity = Vector3.zero;
        if (playerCamera != null) playerCamera.transform.localRotation = Quaternion.identity;
    }
}