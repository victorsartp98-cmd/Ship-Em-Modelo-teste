using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Alvo")]
    public Transform alvoJogador;
    public float alturaPivo = 1.1f;

    [Header("Sensibilidade")]
    public float sensibilidade = 0.12f;

    [Header("Limites verticais")]
    public float anguloMinimo = -30f;
    public float anguloMaximo = 70f;

    private float rotacaoX;
    private float rotacaoY;

    void Start()
    {
        Vector3 angulos = transform.eulerAngles;
        rotacaoX = angulos.x;
        rotacaoY = angulos.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (InventarioUIController.Instancia != null && InventarioUIController.Instancia.EstaAberto)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        rotacaoY += mouseDelta.x * sensibilidade;
        rotacaoX -= mouseDelta.y * sensibilidade;
        rotacaoX = Mathf.Clamp(rotacaoX, anguloMinimo, anguloMaximo);

        transform.rotation = Quaternion.Euler(rotacaoX, rotacaoY, 0f);
    }

    void LateUpdate()
    {
        if (alvoJogador != null)
            transform.position = alvoJogador.position + Vector3.up * alturaPivo;
    }
}