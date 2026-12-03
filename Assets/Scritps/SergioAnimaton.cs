using UnityEngine;
using UnityEngine.InputSystem;

public class SergioAnimation : MonoBehaviour
{
    [Header("Animator")]
    public Animator animator;

    [Header("Movement")]
    public float speed;
    public bool isGrounded = true;

    [Header("Combate / Soco")]
    public float alcanceSoco = 2.0f;
    public int danoSoco = 25;
    public float tempoEntreSocos = 0.5f;

    [Header("Estado")]
    public bool bloqueadoPorInteracao = false;
    private bool isDead = false;
    private float proximoSoco = 0f;

    void Update()
    {
        if (animator == null || isDead)
            return;

        animator.SetFloat("Speed", speed);

        // Não ataca se estiver empurrando carrinho ou organizando o inventário 2D
        if (bloqueadoPorInteracao)
            return;
        if (InventarioUIController.Instancia != null && InventarioUIController.Instancia.EstaAberto)
            return;

        bool apertouSoco = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                           (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame);

        if (apertouSoco && Time.time >= proximoSoco)
        {
            proximoSoco = Time.time + tempoEntreSocos;
            PlayAttack();
        }
    }

    public void PlayAttack()
    {
        if (animator == null || isDead)
            return;

        animator.ResetTrigger("Attack");
        animator.SetTrigger("Attack");

        // Verifica policiais num raio à frente do Sérgio (sem usar colisor físico na mão)
        Vector3 pontoDoSoco = transform.position + transform.forward * 1.0f + Vector3.up * 1.0f;
        Collider[] atingidos = Physics.OverlapSphere(pontoDoSoco, alcanceSoco);

        foreach (Collider col in atingidos)
        {
            Debug.Log("Soco encostou em: " + col.gameObject.name); // Mostra tudo que está na frente do Sérgio
            if (col.gameObject == gameObject)
                continue;

            VidaPolicial policial = col.GetComponent<VidaPolicial>();
            if (policial == null)
                policial = col.GetComponentInParent<VidaPolicial>();

            if (policial != null)
            {
                policial.TomarDano(danoSoco);
                break;
            }
        }
    }

    public void SetMovement(float movementSpeed)
    {
        if (isDead)
            return;

        speed = Mathf.Clamp01(movementSpeed);
    }

    public void SetGrounded(bool grounded)
    {
        if (isDead)
            return;

        isGrounded = grounded;
    }

    public void PlayJump()
    {
        if (animator != null && isGrounded && !isDead)
        {
            animator.SetTrigger("Jump");
        }
    }

    public void PlayDeath()
    {
        if (animator == null || isDead)
            return;

        isDead = true;

        speed = 0f;

        animator.SetFloat("Speed", 0f);
        animator.ResetTrigger("Jump");
        animator.ResetTrigger("Attack");
        animator.SetTrigger("Death");

        Debug.Log("Animação de morte acionada.");
    }
}