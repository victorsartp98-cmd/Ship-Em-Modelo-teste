using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Wheel Colliders (Física)")]
    public WheelCollider frontLeftCollider;
    public WheelCollider frontRightCollider;
    public WheelCollider rearLeftCollider;
    public WheelCollider rearRightCollider;

    [Header("Wheel Meshes (Visual)")]
    public Transform frontLeftMesh;
    public Transform frontRightMesh;
    public Transform rearLeftMesh;
    public Transform rearRightMesh;

    [Header("Configurações do Carro")]
    public float motorForce = 1500f;
    public float maxSteerAngle = 30f;
    public float brakeForce = 3000f;

    [Header("Limites e Suavidade")]
    public float maxSpeedKmh = 90f;
    public float maxReverseSpeedKmh = 25f;
    public float naturalDecelBrake = 220f;
    public float torqueBuildUpSpeed = 2400f;
    public float steerSmoothSpeed = 10f;

    [Header("Física Extra")]
    public Vector3 centerOfMassOffset = new Vector3(0, -0.5f, 0);

    private Rigidbody rb;
    private float horizontalInput;
    private float verticalInput;
    private bool isBraking;

    private float currentAppliedTorque;
    private float currentSteerAngle;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;
    }

    void Update()
    {
        LerInputs();
        UpdateWheelMeshes();
    }

    private void LerInputs()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            float v = 0f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) v += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) v -= 1f;

            float h = 0f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) h += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) h -= 1f;

            verticalInput = v;
            horizontalInput = h;
            isBraking = Keyboard.current.spaceKey.isPressed;
            return;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        horizontalInput = Input.GetAxis("Horizontal");
        verticalInput = Input.GetAxis("Vertical");
        isBraking = Input.GetKey(KeyCode.Space);
#endif
    }

    void FixedUpdate()
    {
        if (rb == null) return;
        HandleMotor();
        HandleSteering();
    }

    void HandleMotor()
    {
        float currentSpeedKmh = rb.linearVelocity.magnitude * 3.6f;
        float forwardSpeed = Vector3.Dot(transform.forward, rb.linearVelocity);

        if (isBraking)
        {
            currentAppliedTorque = 0f;
            AplicarTorqueRodas(0f, brakeForce);
            return;
        }

        float targetTorque = 0f;
        float activeBrake = 0f;

        if (verticalInput > 0.05f)
        {
            targetTorque = (currentSpeedKmh < maxSpeedKmh) ? verticalInput * motorForce : 0f;
        }
        else if (verticalInput < -0.05f)
        {
            if (forwardSpeed > 1f)
            {
                // Freia antes de engatar a ré
                currentAppliedTorque = 0f;
                AplicarTorqueRodas(0f, brakeForce * 0.8f);
                return;
            }
            targetTorque = (currentSpeedKmh < maxReverseSpeedKmh) ? verticalInput * (motorForce * 0.6f) : 0f;
        }
        else
        {
            activeBrake = naturalDecelBrake;
        }

        float rampRate = Mathf.Abs(targetTorque) > Mathf.Abs(currentAppliedTorque)
            ? torqueBuildUpSpeed
            : torqueBuildUpSpeed * 2.5f;

        currentAppliedTorque = Mathf.MoveTowards(currentAppliedTorque, targetTorque, Time.fixedDeltaTime * rampRate);
        AplicarTorqueRodas(currentAppliedTorque, activeBrake);
    }

    private void AplicarTorqueRodas(float motorTorque, float brakeTorque)
    {
        if (rearLeftCollider != null) rearLeftCollider.motorTorque = motorTorque;
        if (rearRightCollider != null) rearRightCollider.motorTorque = motorTorque;

        if (frontLeftCollider != null) frontLeftCollider.brakeTorque = brakeTorque;
        if (frontRightCollider != null) frontRightCollider.brakeTorque = brakeTorque;
        if (rearLeftCollider != null) rearLeftCollider.brakeTorque = brakeTorque;
        if (rearRightCollider != null) rearRightCollider.brakeTorque = brakeTorque;
    }

    void HandleSteering()
    {
        float speedFactor = Mathf.Clamp01((rb.linearVelocity.magnitude * 3.6f) / maxSpeedKmh);
        float dynamicMaxSteer = Mathf.Lerp(maxSteerAngle, maxSteerAngle * 0.45f, speedFactor);
        float targetAngle = dynamicMaxSteer * horizontalInput;

        currentSteerAngle = Mathf.MoveTowards(currentSteerAngle, targetAngle, Time.fixedDeltaTime * maxSteerAngle * steerSmoothSpeed);

        if (frontLeftCollider != null) frontLeftCollider.steerAngle = currentSteerAngle;
        if (frontRightCollider != null) frontRightCollider.steerAngle = currentSteerAngle;
    }

    void UpdateWheelMeshes()
    {
        UpdateSingleWheel(frontLeftCollider, frontLeftMesh);
        UpdateSingleWheel(frontRightCollider, frontRightMesh);
        UpdateSingleWheel(rearLeftCollider, rearLeftMesh);
        UpdateSingleWheel(rearRightCollider, rearRightMesh);
    }

    void UpdateSingleWheel(WheelCollider wheelCollider, Transform wheelTransform)
    {
        if (wheelCollider == null || wheelTransform == null) return;
        wheelCollider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        wheelTransform.position = pos;
        wheelTransform.rotation = rot;
    }

    public void DefinirControleAtivo(bool ativo)
    {
        this.enabled = ativo;

        if (!ativo)
        {
            verticalInput = 0f;
            horizontalInput = 0f;
            isBraking = false;
            currentAppliedTorque = 0f;
            AplicarTorqueRodas(0f, brakeForce * 2f);
        }
    }
}