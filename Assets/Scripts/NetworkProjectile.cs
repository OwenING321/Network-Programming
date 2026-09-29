using Unity.Netcode;
using UnityEngine;
public class NetworkProjectile : NetworkBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 2f;
    private float despawnTime;
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;
        despawnTime = Time.time + lifetime;
    }
    private void Update()
    {
        if (!IsServer)
            return;
 
    transform.position += transform.up * speed * Time.deltaTime;

        if (Time.time >= despawnTime)
        {
            NetworkObject.Despawn();
        }
    }
}