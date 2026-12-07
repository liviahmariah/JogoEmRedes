using Unity.Netcode;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class LebreController : NetworkBehaviour
{
    public float velocidadeBase = 5f;
    private float velocidadeAtual;
    public float distanciaFaixa = 1f; // Distância vertical entre as 3 pistas
    private int faixaAtual = 0; // -1 (baixo), 0 (meio), 1 (cima)

    public override void OnNetworkSpawn()
    {
        velocidadeAtual = velocidadeBase;

        // Pinta a lebre do Jogador 2 de dourado para diferenciar do Jogador 1
        if (OwnerClientId != 0)
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(1f, 0.85f, 0.4f);
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        // Só corre se a corrida já começou e ninguém venceu ainda
        if (GerenciadorCorrida.Instance == null || !GerenciadorCorrida.Instance.corridaIniciada.Value)
            return;

        // Avanço automático para a direita
        transform.Translate(Vector2.right * velocidadeAtual * Time.deltaTime);

        // Leitura compatível com Novo e Antigo Input System (Setas Cima/Baixo ou W/S)
        bool subiu = false;
        bool desceu = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            subiu = Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame;
            desceu = Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame;
        }
#else
        subiu = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        desceu = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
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

    void AtualizarPosicaoY()
    {
        Vector3 novaPos = transform.position;
        novaPos.y = faixaAtual * distanciaFaixa;
        transform.position = novaPos;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsOwner) return;

        if (other.CompareTag("Obstaculo"))
        {
            // Penalidade ao bater no obstáculo
            CancelInvoke(nameof(RestaurarVelocidade));
            velocidadeAtual = velocidadeBase * 0.35f;
            Invoke(nameof(RestaurarVelocidade), 1.3f);
        }
        else if (other.CompareTag("Impulso"))
        {
            // Bônus ao pegar cenoura/poção na pista
            CancelInvoke(nameof(RestaurarVelocidade));
            velocidadeAtual = velocidadeBase * 1.6f;
            other.gameObject.SetActive(false);
            Invoke(nameof(RestaurarVelocidade), 1.5f);
        }
        else if (other.CompareTag("LinhaChegada"))
        {
            // Envia "LinhaChegada" para o GerenciadorCorrida aplicar o desempate por moedas
            GerenciadorCorrida.Instance.RegistrarVencedorServerRpc(OwnerClientId, "LinhaChegada");
        }
    }

    void RestaurarVelocidade() => velocidadeAtual = velocidadeBase;
}