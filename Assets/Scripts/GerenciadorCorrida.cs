using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GerenciadorCorrida : NetworkBehaviour
{
    public static GerenciadorCorrida Instance;

    [Header("Prefabs dos Jogadores")]
    public GameObject prefabAmarelo; // Host / J1
    public GameObject prefabRosa;    // Client / J2

    [Header("Estado da Corrida")]
    public NetworkVariable<bool> corridaIniciada = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> corridaFinalizada = new NetworkVariable<bool>(false);

    [Header("Placar de Moedas")]
    public NetworkVariable<int> moedasHost = new NetworkVariable<int>(0);
    public NetworkVariable<int> moedasClient = new NetworkVariable<int>(0);

    [Header("Interface (UI)")]
    public TextMeshProUGUI textoStatus;
    public TextMeshProUGUI textoMoedasJ1;
    public TextMeshProUGUI textoMoedasJ2;

    [Header("Painel de Fim de Jogo")]
    public GameObject painelResultado;
    public TextMeshProUGUI textoResultadoFinal;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (painelResultado != null)
            painelResultado.SetActive(false);

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
            NetworkManager.Singleton.ConnectionApprovalCallback = AprovarConexao;
        }
    }

    void AprovarConexao(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = true;
        response.CreatePlayerObject = true;

        GameObject prefabEscolhido = (request.ClientNetworkId == 0) ? prefabAmarelo : prefabRosa;

        if (prefabEscolhido != null)
        {
            response.PlayerPrefabHash = prefabEscolhido.GetComponent<NetworkObject>().PrefabIdHash;
        }

        response.Position = (request.ClientNetworkId == 0) ? new Vector3(0f, 0.5f, 0f) : new Vector3(0f, -0.5f, 0f);
        response.Rotation = Quaternion.identity;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += VerificarJogadores;
        }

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
            textoMoedasJ1.text = $"Amarelo (J1): {moedasHost.Value}";

        if (textoMoedasJ2 != null)
            textoMoedasJ2.text = $"Rosa (J2): {moedasClient.Value}";
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RegistrarVencedorServerRpc(ulong vencedorId, string motivo)
    {
        if (corridaFinalizada.Value) return;

        corridaFinalizada.Value = true;
        corridaIniciada.Value = false;

        if (motivo == "LinhaChegada")
        {
            if (moedasHost.Value > moedasClient.Value && vencedorId != 0)
            {
                vencedorId = 0;
                motivo = $"Amarelo venceu no desempate por moedas ({moedasHost.Value} x {moedasClient.Value})!";
            }
            else if (moedasClient.Value > moedasHost.Value && vencedorId != 1)
            {
                vencedorId = 1;
                motivo = $"Rosa venceu no desempate por moedas ({moedasClient.Value} x {moedasHost.Value})!";
            }
            else
            {
                string nomeVencedor = (vencedorId == 0) ? "Amarelo" : "Rosa";
                motivo = $"{nomeVencedor} cruzou primeiro ({moedasHost.Value} x {moedasClient.Value} moedas)!";
            }
        }
        else
        {
            string nomePerdedor = (vencedorId == 0) ? "Rosa" : "Amarelo";
            motivo = $"{nomePerdedor} ficou para trás!";
        }

        AnunciarVencedorClientRpc(vencedorId, motivo);
    }

    [ClientRpc]
    void AnunciarVencedorClientRpc(ulong vencedorId, string motivo)
    {
        bool venceu = (NetworkManager.Singleton.LocalClientId == vencedorId);
        string titulo = venceu ? "VOCÊ VENCEU!" : "VOCÊ PERDEU!";
        string mensagemCompleta = $"{titulo}\n{motivo}";

        if (textoStatus != null)
            textoStatus.text = titulo;

        if (textoResultadoFinal != null)
            textoResultadoFinal.text = mensagemCompleta;

        if (painelResultado != null)
            painelResultado.SetActive(true);
    }

    [ClientRpc]
    void AtualizarTextoClientRpc(string mensagem)
    {
        if (textoStatus != null)
            textoStatus.text = mensagem;
    }

    // Método chamado pelo botão "Voltar ao Menu"
    public void VoltarAoMenu()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}