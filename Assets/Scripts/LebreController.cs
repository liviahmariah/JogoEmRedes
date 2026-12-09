using Unity.Netcode;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class LebreController : NetworkBehaviour
{
    public float velocidadeBase = 5f;
    private float velocidadeAtual;
    public float distanciaFaixa = 1f;
    private int faixaAtual = 0; // -1 (baixo), 0 (meio), 1 (cima)

    private Animator animator;
    private Rigidbody2D rb;

    public override void OnNetworkSpawn()
    {
        velocidadeAtual = velocidadeBase;
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        // Garante que apenas o dono calcule física; o outro jogador apenas sincroniza a posição
        if (rb != null && !IsOwner)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        bool emCorrida = (GerenciadorCorrida.Instance != null && GerenciadorCorrida.Instance.corridaIniciada.Value);

        if (animator != null)
        {
            // Se estiver correndo E não estiver travado na parede (velocidade > 0.1)
            bool movendo = emCorrida && (rb != null && rb.linearVelocity.x > 0.1f);
            animator.SetBool("Correndo", movendo);
        }

        if (!emCorrida) return;

        // Leitura híbrida (Novo e Antigo Input System)
        bool subiu = false;
        bool desceu = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            subiu |= Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame;
            desceu |= Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        subiu |= Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        desceu |= Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
#endif

        if (subiu && faixaAtual < 1)
        {
            faixaAtual++;
            AtualizarPosicaoY();
        }
        else if (desceu && faixaAtual > -1)
        {
            faixaAtual--;
            AtualizarPosicaoY();
        }
    }

    void FixedUpdate()
    {
        if (!IsOwner || rb == null) return;

        bool emCorrida = (GerenciadorCorrida.Instance != null && GerenciadorCorrida.Instance.corridaIniciada.Value);

        if (emCorrida)
        {
            // Aplica velocidade física para a direita (bloqueia automaticamente em paredes sólidas!)
            rb.linearVelocity = new Vector2(velocidadeAtual, 0f);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    void AtualizarPosicaoY()
    {
        if (rb != null)
        {
            // Move na vertical mantendo a posição X atual
            rb.position = new Vector2(rb.position.x, faixaAtual * distanciaFaixa);
        }
        else
        {
            Vector3 novaPos = transform.position;
            novaPos.y = faixaAtual * distanciaFaixa;
            transform.position = novaPos;
        }
    }

    // Triggers continuam funcionando para Moedas, Impulso e Linha de Chegada
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsOwner) return;

        if (other.CompareTag("Impulso"))
        {
            CancelInvoke(nameof(RestaurarVelocidade));
            velocidadeAtual = velocidadeBase * 1.6f;
            other.gameObject.SetActive(false);
            Invoke(nameof(RestaurarVelocidade), 1.5f);
        }
        else if (other.CompareTag("LinhaChegada"))
        {
            if (GerenciadorCorrida.Instance != null)
            {
                GerenciadorCorrida.Instance.RegistrarVencedorServerRpc(OwnerClientId, "LinhaChegada");
            }
        }
    }

    void RestaurarVelocidade() => velocidadeAtual = velocidadeBase;
}