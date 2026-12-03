using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento e Sprint")]
    public float velocidade = 5f;
    public float velocidadeCorrida = 8f;
    public float velocidadeRotacao = 15f;

    [Header("Pulo e Gravidade")]
    public float alturaPulo = 1.5f;
    public float gravidade = -20f;

    [Header("Input System (Opcional - tem fallback para WASD/Shift/Space)")]
    public InputActionReference moveAction;
    public InputActionReference jumpAction;
    public InputActionReference sprintAction;

    [Header("Referências")]
    public Transform cameraTransform;
    public SergioAnimation animacao;
    public SergioHealth health;

    private CharacterController controller;
    private Vector3 velocidadeVertical;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (animacao == null)
            animacao = GetComponent<SergioAnimation>();

        if (health == null)
            health = GetComponent<SergioHealth>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void OnEnable()
    {
        if (moveAction != null) moveAction.action.Enable();
        if (jumpAction != null) jumpAction.action.Enable();
        if (sprintAction != null) sprintAction.action.Enable();

        if (health != null)
            health.aoMorrer.AddListener(OnSergioMorreu);
    }

    void OnDisable()
    {
        if (moveAction != null) moveAction.action.Disable();
        if (jumpAction != null) jumpAction.action.Disable();
        if (sprintAction != null) sprintAction.action.Disable();

        if (health != null)
            health.aoMorrer.RemoveListener(OnSergioMorreu);
    }

    void Update()
    {
        if (health != null && !health.EstaVivo)
            return;

        bool noChao = controller.isGrounded;
        if (animacao != null)
            animacao.SetGrounded(noChao);

        Movimentar();
        Pular(noChao);
        AplicarGravidade(noChao);
    }

    void Movimentar()
    {
        if (cameraTransform == null)
            return;

        Vector2 input = Vector2.zero;
        if (moveAction != null)
        {
            input = moveAction.action.ReadValue<Vector2>();
        }
        else if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
        }

        Vector3 frente = cameraTransform.forward;
        Vector3 direita = cameraTransform.right;
        frente.y = 0f;
        direita.y = 0f;
        frente.Normalize();
        direita.Normalize();

        Vector3 movimento = Vector3.ClampMagnitude(frente * input.y + direita * input.x, 1f);

        if (movimento.sqrMagnitude >= 0.01f)
        {
            // Gira o Sérgio apenas na direção em que está andando (independente de para onde a câmera olha)
            Quaternion rotacaoAlvo = Quaternion.LookRotation(movimento, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacaoAlvo, velocidadeRotacao * Time.deltaTime);

            bool correndo = (sprintAction != null && sprintAction.action.IsPressed()) ||
                            (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed);

            float velocidadeAtual = correndo ? velocidadeCorrida : velocidade;

            controller.Move(movimento * velocidadeAtual * Time.deltaTime);

            if (animacao != null)
                animacao.SetMovement(correndo ? 0.75f : 0.3f);
        }
        else
        {
            if (animacao != null)
                animacao.SetMovement(0f);
        }
    }

    void Pular(bool noChao)
    {
        bool apertouPulo = (jumpAction != null && jumpAction.action.WasPressedThisFrame()) ||
                           (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);

        if (apertouPulo && noChao)
        {
            velocidadeVertical.y = Mathf.Sqrt(alturaPulo * -2f * gravidade);

            if (animacao != null)
                animacao.PlayJump();
        }
    }

    void AplicarGravidade(bool noChao)
    {
        if (noChao && velocidadeVertical.y < 0f)
            velocidadeVertical.y = -2f;

        velocidadeVertical.y += gravidade * Time.deltaTime;
        controller.Move(velocidadeVertical * Time.deltaTime);
    }

    void OnSergioMorreu()
    {
        if (animacao != null)
            animacao.PlayDeath();

        if (controller != null)
            controller.enabled = false;

        enabled = false;
    }
}