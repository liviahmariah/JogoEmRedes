using Unity.Netcode;
using UnityEngine;
using TMPro;

public class GerenciadorCorrida : NetworkBehaviour
{
    public static GerenciadorCorrida Instance;

    public NetworkVariable<bool> corridaIniciada = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> corridaFinalizada = new NetworkVariable<bool>(false);

    // Placar de moedas sincronizado na rede
    public NetworkVariable<int> moedasHost = new NetworkVariable<int>(0);
    public NetworkVariable<int> moedasClient = new NetworkVariable<int>(0);

    public TextMeshProUGUI textoStatus;
    public TextMeshProUGUI textoMoedasJ1; // Arraste o texto de moedas do Jogador 1
    public TextMeshProUGUI textoMoedasJ2; // Arraste o texto de moedas do Jogador 2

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

        // Atualiza a UI automaticamente sempre que o número de moedas mudar
        moedasHost.OnValueChanged += (antigo, novo) => AtualizarPlacarUI();
        moedasClient.OnValueChanged += (antigo, novo) => AtualizarPlacarUI();

        if (textoStatus != null)
            textoStatus.text = "Aguardando o 2º jogador entrar...";

        AtualizarPlacarUI();
    }

    void VerificarJogadores(ulong clientId)
    {
        if (NetworkManager.Singleton.ConnectedClientsList.Count >= 2 && !corridaIniciada.Value)
        {
            corridaIniciada.Value = true;
            AtualizarTextoClientRpc("CORRIDA INICIADA! Pegue moedas e desvie!");
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void AdicionarMoedaServerRpc(ulong jogadorId)
    {
        if (!corridaIniciada.Value || corridaFinalizada.Value) return;

        if (jogadorId == 0)
            moedasHost.Value++;
        else
            moedasClient.Value++;
    }

    void AtualizarPlacarUI()
    {
        if (textoMoedasJ1 != null)
            textoMoedasJ1.text = $"J1 Moedas: {moedasHost.Value}";

        if (textoMoedasJ2 != null)
            textoMoedasJ2.text = $"J2 Moedas: {moedasClient.Value}";
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RegistrarVencedorServerRpc(ulong vencedorId, string motivo)
    {
        if (corridaFinalizada.Value) return;

        corridaFinalizada.Value = true;
        corridaIniciada.Value = false;

        // Desempate por moedas na linha de chegada
        if (motivo == "LinhaChegada")
        {
            if (moedasHost.Value > moedasClient.Value && vencedorId != 0)
            {
                vencedorId = 0;
                motivo = $"Desempate por moedas ({moedasHost.Value} x {moedasClient.Value})!";
            }
            else if (moedasClient.Value > moedasHost.Value && vencedorId != 1)
            {
                vencedorId = 1;
                motivo = $"Desempate por moedas ({moedasClient.Value} x {moedasHost.Value})!";
            }
            else
            {
                motivo = $"Cruzou primeiro ({moedasHost.Value} x {moedasClient.Value} moedas)!";
            }
        }

        AnunciarVencedorClientRpc(vencedorId, motivo);
    }

    [ClientRpc]
    void AnunciarVencedorClientRpc(ulong vencedorId, string motivo)
    {
        if (textoStatus == null) return;

        if (NetworkManager.Singleton.LocalClientId == vencedorId)
            textoStatus.text = $"VOCÊ VENCEU! {motivo}";
        else
            textoStatus.text = $"VOCÊ PERDEU! {motivo}";
    }

    [ClientRpc]
    void AtualizarTextoClientRpc(string mensagem)
    {
        if (textoStatus != null)
            textoStatus.text = mensagem;
    }
}