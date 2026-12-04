using UnityEngine;

public class TruckController : MonoBehaviour
{
    public enum Axel { Front, Rear }

    [System.Serializable]
    public struct Wheel
    {
        public WheelCollider wheelCollider;
        public GameObject wheelModel;
        public Axel axel;
    }

    [Header("Velocidade e Motor (Sem Baú)")]
    [Tooltip("Torque total do motor quando o caminhão está sem o baú.")]
    public float soloMotorTorque = 4800f;
    [Tooltip("Velocidade máxima em Km/h sem o baú.")]
    public float soloMaxSpeedKmH = 95f;

    [Header("Velocidade e Motor (Com Baú Acoplado)")]
    [Tooltip("Torque total do motor para puxar o baú carregado sem perder força.")]
    public float trailerMotorTorque = 7500f;
    [Tooltip("Velocidade máxima em Km/h com o baú engatado.")]
    public float trailerMaxSpeedKmH = 75f;

    [Header("Freios")]
    [Tooltip("Força do freio aplicada apenas nas rodas dianteiras ao pressionar S enquanto se move para frente.")]
    public float brakeTorque = 1200f;

    [Header("Animação cabine")]
    [Tooltip("Arraste aqui o GameObject da cabine ou das malhas para ser inclinado.")]
    public Transform truckModel;

    [Header("Direção")]
    [Tooltip("Ângulo máximo de esterçamento das rodas dianteiras.")]
    public float maxSteerAngle = 35f;
    [Tooltip("Velocidade de resposta da direção.")]
    public float steerSensibility = 10f;

    [Header("Estabilidade e Gravidade")]
    [Tooltip("Centro de massa baixo e levemente recuado para não mergulhar a cabine.")]
    public Vector3 centerOfMass = new Vector3(0f, -0.85f, -0.2f);
    [Tooltip("Força que evita derrapagem lateral.")]
    public float aderenciaLateral = 6.5f;
    [Tooltip("Pressão extra em velocidade.")]
    public float downforce = 35f;
    [Tooltip("Gravidade adicional constante (m/s²) para manter as rodas coladas no chão e subir calçadas.")]
    public float gravidadeExtra = 12f;

    [Header("Rodas")]
    public Wheel[] wheels;

    [Header("Kilometragem")]
    public float currentSpeedKmH;

    // Configurações ocultas do ABS Dianteiro Anti-Travamento e Desaceleração Gradual
    private bool useFrontABS = true;
    private float absSlipThreshold = 0.14f;
    private float minWheelSpeedRatio = 0.78f;
    private float brakeBuildUpSpeed = 2.2f;
    private float brakeReleaseSpeed = 6.0f;
    private float pneumaticDecelMax = 4.2f;
    private float currentBrakePressure = 0f;

    // Configurações ocultas do Freio de Emergência (Tecla Espaço - sem baú vs engatado com baú)
    private bool isHandbrakePressed = false;
    private float handbrakeTorque = 8500f;

    // Sem baú
    private float soloSlideSpeedThreshold = 15f;
    private float soloMinGripStiffness = 0.22f;
    private float soloBaseDecel = 2.8f;

    // Engatado com baú
    private float trailerSlideSpeedThreshold = 8f;
    private float trailerMinGripStiffness = 0.09f;
    private float trailerBaseDecel = 0.85f;

    private float[] originalForwardStiffness;
    private float[] originalSidewaysStiffness;

    // Configurações ocultas para animação de mergulho da cabine/carroceria no freio
    private float brakeTiltAngle = 4.5f;
    private float tiltSpeed = 4f;
    private float currentTilt = 0f;

    private Rigidbody rb;
    private float moveInput;
    private float steerInput;
    private float currentSteerAngle;
    private int rearWheelCount;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.automaticCenterOfMass = false;
            rb.centerOfMass = centerOfMass;
        }

        originalForwardStiffness = new float[wheels.Length];
        originalSidewaysStiffness = new float[wheels.Length];

        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i].axel == Axel.Rear)
            {
                rearWheelCount++;
            }

            if (wheels[i].wheelCollider != null)
            {
                originalForwardStiffness[i] = wheels[i].wheelCollider.forwardFriction.stiffness;
                originalSidewaysStiffness[i] = wheels[i].wheelCollider.sidewaysFriction.stiffness;
            }
        }

        AnimateWheels();
    }

    void Update()
    {
        moveInput = Input.GetAxis("Vertical");
        steerInput = Input.GetAxis("Horizontal");
        isHandbrakePressed = Input.GetKey(KeyCode.Space);

        AnimateWheels();
        AnimateCabinTilt();
    }

    void FixedUpdate()
    {
        if (rb == null) return;

        currentSpeedKmH = rb.linearVelocity.magnitude * 3.6f;

        ApplySteering();
        ApplyDriveAndBrake();
        ApplyStabilityAndGrip();
    }

    private void ApplyStabilityAndGrip()
    {
        // 1. Gravidade extra constante (ajuda a assentar a suspensão e dar tração na calçada)
        rb.AddForce(Vector3.down * gravidadeExtra, ForceMode.Acceleration);

        // 2. Downforce aerodinâmico em velocidade
        rb.AddForce(-transform.up * (downforce * rb.linearVelocity.magnitude), ForceMode.Force);

        // 3. Controle de derrapagem lateral
        if (!isHandbrakePressed)
        {
            Vector3 lateralVelocity = Vector3.Dot(rb.linearVelocity, transform.right) * transform.right;
            rb.AddForce(-lateralVelocity * aderenciaLateral, ForceMode.Acceleration);
        }
    }

    private bool IsTrailerAttached()
    {
        ConfigurableJoint[] joints = FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None);
        foreach (var j in joints)
        {
            if (j != null && j.connectedBody == rb)
            {
                return true;
            }
        }
        return false;
    }

    private void ApplySteering()
    {
        float targetAngle = steerInput * maxSteerAngle;
        currentSteerAngle = Mathf.MoveTowards(currentSteerAngle, targetAngle, Time.fixedDeltaTime * maxSteerAngle * steerSensibility);

        foreach (var wheel in wheels)
        {
            if (wheel.axel == Axel.Front && wheel.wheelCollider != null)
            {
                wheel.wheelCollider.steerAngle = currentSteerAngle;
            }
        }
    }

    private void ApplyDriveAndBrake()
    {
        if (isHandbrakePressed)
        {
            ApplyFourWheelLockBrake();
            return;
        }
        else
        {
            RestoreOriginalWheelFriction();
        }

        float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);

        bool isBrakingForward = (moveInput < 0 && forwardSpeed > 0.5f);
        bool isBrakingBackward = (moveInput > 0 && forwardSpeed < -0.5f);
        bool isBraking = isBrakingForward || isBrakingBackward;

        if (isBraking)
        {
            float brakeIntensity = Mathf.Abs(moveInput);
            currentBrakePressure = Mathf.MoveTowards(currentBrakePressure, brakeIntensity, Time.fixedDeltaTime * brakeBuildUpSpeed);

            float speedRatio = Mathf.Clamp01(currentSpeedKmH / 20f);
            float gradualDecel = pneumaticDecelMax * currentBrakePressure * Mathf.Lerp(0.35f, 1f, speedRatio);
            rb.AddForce(-rb.linearVelocity.normalized * gradualDecel, ForceMode.Acceleration);

        }
        else
        {
            currentBrakePressure = Mathf.MoveTowards(currentBrakePressure, 0f, Time.fixedDeltaTime * brakeReleaseSpeed);
        }

        // --- NOVAS VARIÁVEIS AQUI ---
        bool hasTrailer = IsTrailerAttached();
        float activeMotorTorque = hasTrailer ? trailerMotorTorque : soloMotorTorque;
        float activeMaxSpeed = hasTrailer ? trailerMaxSpeedKmH : soloMaxSpeedKmH;

        // Assistência direta de arranque para veículos pesados/escalados
        if (!isBraking && Mathf.Abs(moveInput) > 0.05f && currentSpeedKmH < activeMaxSpeed)
        {
            float assistenciaAceleracao = hasTrailer ? 3.5f : 5.0f;
            rb.AddForce(transform.forward * (moveInput * assistenciaAceleracao), ForceMode.Acceleration);
        }

        foreach (var wheel in wheels)
        {
            if (wheel.wheelCollider == null) continue;

            if (isBraking)
            {
                wheel.wheelCollider.motorTorque = 0f;

                if (wheel.axel == Axel.Front)
                {
                    wheel.wheelCollider.brakeTorque = CalculateZeroLockFrontBrake(wheel.wheelCollider);
                }
                else
                {
                    wheel.wheelCollider.brakeTorque = 0f;
                }
            }
            // Substituído maxSpeedKmH por activeMaxSpeed e motorTorque por activeMotorTorque
            else if (Mathf.Abs(moveInput) > 0.05f && currentSpeedKmH < activeMaxSpeed)
            {
                wheel.wheelCollider.brakeTorque = 0f;

                if (wheel.axel == Axel.Rear && rearWheelCount > 0)
                {
                    wheel.wheelCollider.motorTorque = (moveInput * activeMotorTorque) / rearWheelCount;
                }
                else
                {
                    wheel.wheelCollider.motorTorque = 0f;
                }
            }
            else
            {
                wheel.wheelCollider.motorTorque = 0f;
                wheel.wheelCollider.brakeTorque = 0f;
            }
        }
    }

    private void ApplyFourWheelLockBrake()
    {
        bool hasTrailer = IsTrailerAttached();

        float slideThreshold = hasTrailer ? trailerSlideSpeedThreshold : soloSlideSpeedThreshold;
        float minGrip = hasTrailer ? trailerMinGripStiffness : soloMinGripStiffness;
        float baseDecel = hasTrailer ? trailerBaseDecel : soloBaseDecel;

        float activeMaxSpeed = hasTrailer ? trailerMaxSpeedKmH : soloMaxSpeedKmH;
        float speedSlideFactor = Mathf.Clamp01((currentSpeedKmH - slideThreshold) / (activeMaxSpeed - slideThreshold));
        float slideAmount = hasTrailer ? Mathf.Clamp01(speedSlideFactor * 1.25f) : speedSlideFactor; // <-- Adicione esta linha de volta
        float startGrip = hasTrailer ? 0.35f : 0.75f;
        float gripMultiplier = Mathf.Lerp(startGrip, minGrip, slideAmount);

        if (currentSpeedKmH > 0.5f)
        {
            float minDecelFactor = hasTrailer ? 0.08f : 0.25f;
            float effectiveDecel = baseDecel * Mathf.Lerp(1f, minDecelFactor, slideAmount);
            rb.AddForce(-rb.linearVelocity.normalized * effectiveDecel, ForceMode.Acceleration);
        }

        for (int i = 0; i < wheels.Length; i++)
        {
            WheelCollider wc = wheels[i].wheelCollider;
            if (wc == null) continue;

            wc.motorTorque = 0f;
            wc.brakeTorque = handbrakeTorque;

            WheelFrictionCurve fFriction = wc.forwardFriction;
            fFriction.stiffness = originalForwardStiffness[i] * gripMultiplier;
            wc.forwardFriction = fFriction;

            WheelFrictionCurve sFriction = wc.sidewaysFriction;
            float minSideGrip = hasTrailer ? 0.15f : 0.30f;
            sFriction.stiffness = originalSidewaysStiffness[i] * Mathf.Lerp(startGrip, minSideGrip, slideAmount);
            wc.sidewaysFriction = sFriction;
        }
    }

    private void RestoreOriginalWheelFriction()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            WheelCollider wc = wheels[i].wheelCollider;
            if (wc == null) continue;

            if (!Mathf.Approximately(wc.forwardFriction.stiffness, originalForwardStiffness[i]))
            {
                WheelFrictionCurve fFriction = wc.forwardFriction;
                fFriction.stiffness = originalForwardStiffness[i];
                wc.forwardFriction = fFriction;

                WheelFrictionCurve sFriction = wc.sidewaysFriction;
                sFriction.stiffness = originalSidewaysStiffness[i];
                wc.sidewaysFriction = sFriction;
            }
        }
    }

    private float CalculateZeroLockFrontBrake(WheelCollider frontWheel)
    {
        float baseTorque = brakeTorque * currentBrakePressure * 0.45f;

        if (!useFrontABS) return baseTorque;

        float wheelCircumference = 2f * Mathf.PI * frontWheel.radius;
        float vehicleSpeedMetersPerSec = rb.linearVelocity.magnitude;
        float expectedRPM = (wheelCircumference > 0.01f) ? (vehicleSpeedMetersPerSec / wheelCircumference) * 60f : 0f;
        float currentWheelRPM = Mathf.Abs(frontWheel.rpm);

        if (expectedRPM > 5f && currentWheelRPM < expectedRPM * minWheelSpeedRatio)
        {
            return 0f;
        }

        if (frontWheel.GetGroundHit(out WheelHit hit))
        {
            if (Mathf.Abs(hit.forwardSlip) > absSlipThreshold)
            {
                return 0f;
            }
        }

        return baseTorque;
    }

    private void AnimateCabinTilt()
    {
        if (truckModel == null || rb == null) return;

        // Velocidade real no eixo frontal do caminhão (positivo = indo para frente, negativo = indo de ré)
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
        bool isMovingForward = forwardSpeed > 0.8f;

        // Só aplica a inclinação da cabine se o caminhão estiver realmente indo para frente
        bool isBrakingForward = isMovingForward && (moveInput < -0.05f || isHandbrakePressed);

        float tiltIntensity = isHandbrakePressed ? 1.15f : currentBrakePressure;
        float targetTilt = isBrakingForward ? (brakeTiltAngle * tiltIntensity) : 0f;

        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSpeed);
        truckModel.localRotation = Quaternion.Euler(currentTilt, 0f, 0f);
    }

    private void AnimateWheels()
    {
        foreach (var wheel in wheels)
        {
            if (wheel.wheelCollider == null || wheel.wheelModel == null) continue;

            wheel.wheelCollider.GetWorldPose(out Vector3 pos, out Quaternion rot);
            wheel.wheelModel.transform.position = pos;
            wheel.wheelModel.transform.rotation = rot;
        }
    }

    /// <summary>
    /// Ativa ou desativa o controle do motorista e aplica freio de estacionamento ao sair do caminhão.
    /// </summary>
    public void DefinirControleAtivo(bool ativo)
    {
        this.enabled = ativo;

        if (!ativo && wheels != null)
        {
            moveInput = 0f;
            steerInput = 0f;
            currentBrakePressure = 0f;

            foreach (var wheel in wheels)
            {
                if (wheel.wheelCollider != null)
                {
                    wheel.wheelCollider.motorTorque = 0f;
                    wheel.wheelCollider.brakeTorque = 10000f; // Freio de mão travado ao desembarcar
                }
            }
        }
    }
}