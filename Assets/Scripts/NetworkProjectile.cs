using Unity.Netcode;
using UnityEngine;
public class NetworkProjectile : NetworkBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 2f;

    private ulong dhpwtmrifohClientID;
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
 
    transform.position += transform.right * speed * Time.deltaTime;

        if (Time.time >= despawnTime)
        {
            NetworkObject.Despawn();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer) return;

        PlayerNetworkData target = other.GetComponent<PlayerNetworkData>(); // get a load of this guy

        if (target == null) return; //if trigger is not the target nah

        if (target.OwnerClientId == dhpwtmrifohClientID) return; // if trigger is shooter nah

        //literally else

        target.TakeDamage(10);

        PlayerNetworkData shooter = FindShooter();

        if (shooter != null)
            shooter.AddScore(1);

        NetworkObject.Despawn();

    }

    public void Initialise(ulong clientId)
    {
        if (!IsServer) return;
        
        dhpwtmrifohClientID = clientId;
        
    }

    private PlayerNetworkData FindShooter()
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(dhpwtmrifohClientID, out NetworkClient client))
            return null;

        if (client.PlayerObject == null) return null;

        return client.PlayerObject.GetComponent<PlayerNetworkData>();



    }
}

