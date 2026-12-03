using UnityEngine;

public class ScooterController : MonoBehaviour
{
    [Header("Wheel Colliders (Física)")]
    public WheelCollider frontWheelCollider; // Arraste o Collider_F
    public WheelCollider rearWheelCollider;  // Arraste o Collider_B

    [Header("Wheel Meshes (Visual)")]
    public Transform frontWheelMesh; // Arraste o Wheel_F
    public Transform rearWheelMesh;  // Arraste o Wheel_B

    [Header("Guidão (Visual)")]
    public Transform handlebars;     // Arraste o guidon_scooter

    [Header("Configurações da Moto")]
    public float motorForce = 1500f;
    public float brakeForce = 3000f;
    public float maxSteerAngle = 30f;

    private float horizontalInput;
    private float verticalInput;
    private bool isBraking;

    private void Update()
    {
        // Coleta os inputs do jogador
        horizontalInput = Input.GetAxis("Horizontal");
        verticalInput = Input.GetAxis("Vertical");
        isBraking = Input.GetKey(KeyCode.Space);
    }

    private void FixedUpdate()
    {
        HandleMotor();
        HandleSteering();
        UpdateWheels();
    }

    private void HandleMotor()
    {
        // Aplica a força do motor na roda traseira (tração traseira)
        rearWheelCollider.motorTorque = verticalInput * motorForce;

        // Aplica o freio em ambas as rodas se o espaço for pressionado
        float currentBrakeForce = isBraking ? brakeForce : 0f;
        frontWheelCollider.brakeTorque = currentBrakeForce;
        rearWheelCollider.brakeTorque = currentBrakeForce;
    }

    private void HandleSteering()
    {
        // Vira a roda física dianteira
        float currentSteerAngle = maxSteerAngle * horizontalInput;
        frontWheelCollider.steerAngle = currentSteerAngle;

        // Rotaciona o guidão visualmente (ajuste o eixo de rotação conforme o pivot do seu modelo)
        if (handlebars != null)
        {
            // Geralmente guidões rotacionam no eixo Y ou Z local dependendo de como foram modelados
            Vector3 handlebarRotation = handlebars.localEulerAngles;
            handlebarRotation.y = currentSteerAngle; // Troque .y por .z ou .x se o guidão girar errado
            handlebars.localEulerAngles = handlebarRotation;
        }
    }

    private void UpdateWheels()
    {
        // Sincroniza a posição e rotação visual das rodas com a física dos WheelColliders
        UpdateSingleWheel(frontWheelCollider, frontWheelMesh);
        UpdateSingleWheel(rearWheelCollider, rearWheelMesh);
    }

    private void UpdateSingleWheel(WheelCollider wheelCollider, Transform wheelTransform)
    {
        if (wheelTransform == null) return;

        Vector3 pos;
        Quaternion rot;
        wheelCollider.GetWorldPose(out pos, out rot);

        wheelTransform.position = pos;
        wheelTransform.rotation = rot;
    }
}