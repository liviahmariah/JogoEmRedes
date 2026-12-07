using Unity.Netcode;
using UnityEngine;

public class CameraCorrida : NetworkBehaviour
{
    public float distanciaParaPerder = 9f; // Distância atrás da câmera para perder
    public float avancoFrente = 3f; // Mantém o líder um pouco à esquerda da tela

    private NetworkVariable<float> cameraPosX = new NetworkVariable<float>(0f);

    void Update()
    {
        if (GerenciadorCorrida.Instance == null || !GerenciadorCorrida.Instance.corridaIniciada.Value)
            return;

        if (IsServer)
        {
            LebreController[] lebres = FindObjectsByType<LebreController>(FindObjectsSortMode.None);
            if (lebres.Length < 2) return;

            // Descobre qual lebre está mais à frente
            float maiorX = float.MinValue;
            foreach (var lebre in lebres)
            {
                if (lebre.transform.position.x > maiorX)
                    maiorX = lebre.transform.position.x;
            }

            // A câmera acompanha o líder (nunca volta para trás)
            float alvoX = maiorX + avancoFrente;
            if (alvoX > cameraPosX.Value)
            {
                cameraPosX.Value = alvoX;
            }

            // Verifica se alguma lebre ficou muito para trás da câmera e perdeu
            foreach (var lebre in lebres)
            {
                if (lebre.transform.position.x < cameraPosX.Value - distanciaParaPerder)
                {
                    ulong vencedorId = (lebre.OwnerClientId == 0) ? 1ul : 0ul;
                    GerenciadorCorrida.Instance.RegistrarVencedorServerRpc(vencedorId, "O adversário ficou para trás!");
                    break;
                }
            }
        }

        // Atualiza a posição X da câmera tanto no Host quanto no Client
        Vector3 pos = transform.position;
        pos.x = cameraPosX.Value;
        transform.position = pos;
    }
}