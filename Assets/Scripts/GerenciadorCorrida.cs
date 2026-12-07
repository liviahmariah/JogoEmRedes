using Unity.Netcode;
using UnityEngine;
using TMPro;

public class GerenciadorCorrida : NetworkBehaviour
{
    public static GerenciadorCorrida Instance;

    public NetworkVariable<bool> corridaIniciada = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> corridaFinalizada = new NetworkVariable<bool>(false);

    public TextMeshProUGUI textoStatus;

    void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += VerificarJogadores;
        }

        if (textoStatus != null)
            textoStatus.text = "Aguardando o 2º jogador entrar...";
    }

    void VerificarJogadores(ulong clientId)
    {
        if (NetworkManager.Singleton.ConnectedClientsList.Count >= 2 && !corridaIniciada.Value)
        {
            corridaIniciada.Value = true;
            AtualizarTextoClientRpc("CORRIDA INICIADA! Use Cima/Baixo!");
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RegistrarVencedorServerRpc(ulong vencedorId, string motivo)
    {
        if (corridaFinalizada.Value) return;

        corridaFinalizada.Value = true;
        corridaIniciada.Value = false;
        AnunciarVencedorClientRpc(vencedorId, motivo);
    }

    [ClientRpc]
    void AnunciarVencedorClientRpc(ulong vencedorId, string motivo)
    {
        if (textoStatus == null) return;

        if (NetworkManager.Singleton.LocalClientId == vencedorId)
            textoStatus.text = $"VOCÊ VENCEU! ({motivo})";
        else
            textoStatus.text = $"VOCÊ PERDEU! ({motivo})";
    }

    [ClientRpc]
    void AtualizarTextoClientRpc(string mensagem)
    {
        if (textoStatus != null)
            textoStatus.text = mensagem;
    }
}