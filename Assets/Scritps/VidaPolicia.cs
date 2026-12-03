using UnityEngine;

public class VidaPolicial : MonoBehaviour
{
    [Header("Configuração de Vida")]
    public int vida = 50;

    [Header("Animação de Morte Instantânea")]
    [Tooltip("Nome EXATO do bloco da animação de morte no Animator")]
    public string nomeBlocoMorte = "Death";

    [Header("Ajuste para encostar no chão")]
    [Tooltip("Quanto o policial deve descer no eixo Y ao morrer para encostar no asfalto (ex: -0.9)")]
    public float alturaDeitarNoChao = -0.9f;
    public float velocidadeQueda = 2.5f;

    [Header("Exclusão")]
    [Range(0f, 10f)]
    public float tempoParaDeletar = 4.0f;

    private bool morreu = false;
    private Animator anim;
    private Transform alvoParaDescer;
    private bool usarLocalPosition = true;
    private Vector3 posicaoAlvoChao;

    void Start()
    {
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a.runtimeAnimatorController != null)
            {
                anim = a;
                // Se o Animator estiver num objeto filho, move o filho; se estiver no pai, move o pai
                if (a.transform != transform)
                {
                    alvoParaDescer = a.transform;
                    usarLocalPosition = true;
                }
                else
                {
                    alvoParaDescer = transform;
                    usarLocalPosition = false;
                }
                break;
            }
        }
    }

    void Update()
    {
        if (morreu && alvoParaDescer != null)
        {
            if (usarLocalPosition)
            {
                alvoParaDescer.localPosition = Vector3.Lerp(
                    alvoParaDescer.localPosition,
                    posicaoAlvoChao,
                    velocidadeQueda * Time.deltaTime
                );
            }
            else
            {
                Vector3 destinoMundo = new Vector3(
                    alvoParaDescer.position.x,
                    posicaoAlvoChao.y,
                    alvoParaDescer.position.z
                );
                alvoParaDescer.position = Vector3.Lerp(
                    alvoParaDescer.position,
                    destinoMundo,
                    velocidadeQueda * Time.deltaTime
                );
            }
        }
    }

    public void TomarDano(int dano)
    {
        if (morreu) return;

        vida -= dano;
        Debug.Log("Policial levou soco! Vida atual: " + vida);

        if (vida <= 0)
        {
            MorrerAgora();
        }
    }

    void MorrerAgora()
    {
        morreu = true;

        // 1. Trava a IA do policial
        AndarSozinho ia = GetComponentInParent<AndarSozinho>();
        if (ia == null) ia = GetComponentInChildren<AndarSozinho>();
        if (ia != null)
        {
            ia.Morrer();
            ia.enabled = false;
        }

        // 2. Força a animação de morte a começar INSTANTANEAMENTE no frame 0
        if (anim != null)
        {
            anim.SetInteger("Estado", -1);
            anim.ResetTrigger("Death");
            anim.Play(nomeBlocoMorte, 0, 0f);
        }

        // 3. Define a altura final no chão para não ficar flutuando
        if (alvoParaDescer != null)
        {
            if (usarLocalPosition)
            {
                posicaoAlvoChao = new Vector3(
                    alvoParaDescer.localPosition.x,
                    alturaDeitarNoChao,
                    alvoParaDescer.localPosition.z
                );
            }
            else
            {
                posicaoAlvoChao = new Vector3(
                    alvoParaDescer.position.x,
                    alvoParaDescer.position.y + alturaDeitarNoChao,
                    alvoParaDescer.position.z
                );
            }
        }

        // 4. Desativa todos os colisores e CharacterController
        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        foreach (CharacterController cc in GetComponentsInChildren<CharacterController>())
            cc.enabled = false;

        // 5. Deleta o policial após o tempo definido na barra do Inspector
        Destroy(gameObject, tempoParaDeletar);
    }
}