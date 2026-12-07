using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuRede : MonoBehaviour
{
    public Button btnHost;
    public Button btnClient;
    public InputField inputIP; // <-- Alterado de TMP_InputField para InputField
    public GameObject painelMenu;

    void Start()
    {
        btnHost.onClick.AddListener(IniciarHost);
        btnClient.onClick.AddListener(IniciarClient);
    }

    void IniciarHost()
    {
        NetworkManager.Singleton.StartHost();
        if (painelMenu != null) painelMenu.SetActive(false);
    }

    void IniciarClient()
    {
        string ip = (inputIP != null && !string.IsNullOrWhiteSpace(inputIP.text))
            ? inputIP.text.Trim()
            : "127.0.0.1";

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport != null)
        {
            transport.ConnectionData.Address = ip;
        }

        NetworkManager.Singleton.StartClient();
        if (painelMenu != null) painelMenu.SetActive(false);
    }
}