using Unity.Netcode;
using UnityEngine;

public class Moeda : NetworkBehaviour
{
    private bool coletada = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (coletada) return;

        LebreController lebre = other.GetComponent<LebreController>();
        if (lebre != null && lebre.IsOwner)
        {
            coletada = true;

            if (GerenciadorCorrida.Instance != null)
            {
                GerenciadorCorrida.Instance.AdicionarMoedaServerRpc(lebre.OwnerClientId);
            }

            ColetarMoedaServerRpc();
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    void ColetarMoedaServerRpc()
    {
        EsconderMoedaClientRpc();
    }

    [ClientRpc]
    void EsconderMoedaClientRpc()
    {
        gameObject.SetActive(false);
    }
}