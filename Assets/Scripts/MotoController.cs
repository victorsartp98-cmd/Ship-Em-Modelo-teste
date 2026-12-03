using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class MotoController : MonoBehaviour
{
    [Header("Referências de Pivôs Limpos (Scale 1, Rot 0)")]
    public Transform bodyPivot;          // Pivot_Body (ou deixe vazio se não quiser inclinar o Body)
    public Transform guidaoPivot;        // guidon_scoot (ou Pivot_Guidao)
    public Transform wheelFPivot;        // Pivot_Roda_F (pai de Wheel_F)
    public Transform wheelRPivot;        // Pivot_Roda_R (pai de Wheel_R)

    [Header("Wheel Colliders")]
    public WheelCollider colliderF;      // Collider_F
    public WheelCollider colliderR;      // Collider_R

    [Header("Motor e Freios")]
    public float motorForce = 750f;
    public float brakeForce = 2500f;
    public float maxSpeedKmh = 65f;

    [Header("Direção Suave")]
    public float maxSteerAngle = 26f;        // Reduzido de 50 para não virar no próprio eixo
    public float highSpeedSteerAngle = 8f;
    public float steerSmoothSpeed = 5f;      // Transição suave do guidão

    [Header("Inclinação Visual")]
    public float maxLeanAngle = 14f;
    public float leanSmoothSpeed = 5f;

    [Header("Estabilidade Física")]
    public Vector3 centerOfMassOffset = new Vector3(0f, -0.45f, 0f);
    public float antiRollStrength = 1500f;   // Mantém a moto em pé fisicamente sem travar o giro

    private Rigidbody rb;
    private bool controleAtivo = false;
    private float inputAcelerar;
    private float inputVirar;
    private bool inputFreio;

    private float anguloDirecaoAtual;
    private float anguloInclinacaoAtual;
    private float rotacaoGiroRodaF;
    private float rotacaoGiroRodaR;

    private Quaternion rotInicialBody;
    private Quaternion rotInicialGuidao;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;
        rb.useGravity = true;
        rb.isKinematic = false;

        if (bodyPivot != null) rotInicialBody = bodyPivot.localRotation;
        if (guidaoPivot != null) rotInicialGuidao = guidaoPivot.localRotation;

        ConfigurarFriccaoPneus();
    }

    private void ConfigurarFriccaoPneus()
    {
        // Ajusta a aderência lateral para curvas progressivas sem "chicotear"
        if (colliderF != null)
        {
            WheelFrictionCurve sideF = colliderF.sidewaysFriction;
            sideF.stiffness = 1.1f;
            colliderF.sidewaysFriction = sideF;
        }
        if (colliderR != null)
        {
            WheelFrictionCurve sideR = colliderR.sidewaysFriction;
            sideR.stiffness = 1.15f;
            colliderR.sidewaysFriction = sideR;
        }
    }

    public void DefinirControleAtivo(bool ativo)
    {
        controleAtivo = ativo;
        this.enabled = true;

        if (!ativo)
        {
            inputAcelerar = 0f;
            inputVirar = 0f;
            inputFreio = true;
            AplicarFreioEstacionamento();
        }
        else
        {
            if (colliderF != null) colliderF.brakeTorque = 0f;
            if (colliderR != null) colliderR.brakeTorque = 0f;
            rb.WakeUp();
        }
    }

    private void Update()
    {
        LerInputs();
        AtualizarVisuais();
    }

    private void FixedUpdate()
    {
        rb.centerOfMass = centerOfMassOffset;
        EstabilizarMotoEmPe();

        if (!controleAtivo)
        {
            AplicarFreioEstacionamento();
            return;
        }

        Movimentar();
        Virar();
    }

    private void LerInputs()
    {
        if (!controleAtivo || Keyboard.current == null)
        {
            inputAcelerar = 0f;
            inputVirar = 0f;
            return;
        }

        float frente = (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) ? 1f : 0f;
        float tras = (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) ? 1f : 0f;
        inputAcelerar = frente - tras;

        float direita = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) ? 1f : 0f;
        float esquerda = (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) ? 1f : 0f;
        inputVirar = direita - esquerda;

        inputFreio = Keyboard.current.spaceKey.isPressed;
    }

    private void Movimentar()
    {
        if (colliderF == null || colliderR == null) return;

        float velocidadeKmh = rb.linearVelocity.magnitude * 3.6f;

        if (inputFreio)
        {
            colliderR.motorTorque = 0f;
            colliderF.brakeTorque = brakeForce;
            colliderR.brakeTorque = brakeForce;
        }
        else
        {
            colliderF.brakeTorque = 0f;
            colliderR.brakeTorque = 0f;

            if (velocidadeKmh < maxSpeedKmh)
                colliderR.motorTorque = inputAcelerar * motorForce;
            else
                colliderR.motorTorque = 0f;
        }
    }

    private void Virar()
    {
        if (colliderF == null) return;

        float velocidadeKmh = rb.linearVelocity.magnitude * 3.6f;
        float fatorVelocidade = Mathf.Clamp01(velocidadeKmh / maxSpeedKmh);
        float limiteAngulo = Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, fatorVelocidade);

        float alvoDirecao = inputVirar * limiteAngulo;
        anguloDirecaoAtual = Mathf.Lerp(anguloDirecaoAtual, alvoDirecao, Time.fixedDeltaTime * steerSmoothSpeed);

        colliderF.steerAngle = anguloDirecaoAtual;
    }

    private void EstabilizarMotoEmPe()
    {
        // Aplica torque corretivo suave apenas no eixo Z local para a moto não tombar,
        // permitindo que o eixo Y (curvas) e X (rampas) funcionem 100% pela física
        float anguloZ = transform.localEulerAngles.z;
        if (anguloZ > 180f) anguloZ -= 360f;

        float torqueCorrecao = -anguloZ * antiRollStrength - rb.angularVelocity.z * (antiRollStrength * 0.1f);
        rb.AddRelativeTorque(0f, 0f, torqueCorrecao * Time.fixedDeltaTime, ForceMode.VelocityChange);
    }

    private void AplicarFreioEstacionamento()
    {
        if (colliderF == null || colliderR == null) return;
        colliderR.motorTorque = 0f;
        colliderF.brakeTorque = brakeForce;
        colliderR.brakeTorque = brakeForce;
        colliderF.steerAngle = 0f;
    }

    private void AtualizarVisuais()
    {
        // 1. Gira e esterça o pneu dianteiro no pivô limpo (eixo Y = esterçar, eixo X = rolar)
        if (wheelFPivot != null && colliderF != null)
        {
            rotacaoGiroRodaF += (colliderF.rpm * 6f) * Time.deltaTime;
            wheelFPivot.localRotation = Quaternion.Euler(rotacaoGiroRodaF, anguloDirecaoAtual, 0f);
        }

        // 2. Gira o pneu traseiro no pivô limpo (eixo X = rolar)
        if (wheelRPivot != null && colliderR != null)
        {
            rotacaoGiroRodaR += (colliderR.rpm * 6f) * Time.deltaTime;
            wheelRPivot.localRotation = Quaternion.Euler(rotacaoGiroRodaR, 0f, 0f);
        }

        // 3. Gira o guidão sincronizado com o pneu dianteiro
        if (guidaoPivot != null)
        {
            guidaoPivot.localRotation = rotInicialGuidao * Quaternion.Euler(0f, anguloDirecaoAtual, 0f);
        }

        // 4. Inclina suavemente apenas no eixo Z do Pivot_Body (sem deslocar para cima/baixo)
        if (bodyPivot != null)
        {
            float velocidadeKmh = rb.linearVelocity.magnitude * 3.6f;
            float fatorInclinacao = Mathf.Clamp01(velocidadeKmh / 20f);
            float alvoLean = -inputVirar * maxLeanAngle * fatorInclinacao;

            anguloInclinacaoAtual = Mathf.Lerp(anguloInclinacaoAtual, alvoLean, Time.deltaTime * leanSmoothSpeed);
            bodyPivot.localRotation = rotInicialBody * Quaternion.Euler(0f, 0f, anguloInclinacaoAtual);
        }
    }
}