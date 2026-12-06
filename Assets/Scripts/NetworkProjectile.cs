using System.Collections;
using Unity.Netcode;
using UnityEngine;
public class NetworkProjectile : NetworkBehaviour
{
    public float speed = 10f;
    public int damage = 0;
    [SerializeField] private float lifetime = 2f;

    [SerializeField] private GameObject impactEffect;
    private PlayerWeapon playerWeapon;
    private ulong shooterClientID;
    private float despawnTime;
    private Rigidbody2D rb;
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;
        despawnTime = Time.time + lifetime;
        playerWeapon = GetComponent<PlayerWeapon>();
       
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        rb.MovePosition(rb.position + (Vector2)transform.right * speed * Time.deltaTime);
    }

    private void Update()
    {
        if (!IsServer) return; //only server can despawn objects

        if (Time.time >= despawnTime)
        {
            NetworkObject.Despawn();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer) return;

        //WALL CHECK IS FIRST SO THE CODE WORKS IF THERE ARE NO TARGETS AROUND
        if (other.CompareTag("Wall"))
        {
            ImpactEffectRpc(transform.position); //play effect
            NetworkObject.Despawn(); //despawn bullet
        }

        NetworkEnemy enemy = other.GetComponent<NetworkEnemy>();

        if (enemy != null)
        {
            bool killedEnemy = enemy.TakeDamage(damage);

            PlayerNetworkData shooter = FindShooter();

            if (shooter != null && shooter.isAlive.Value == true)
            {
                shooter.AddScore(0.1f);
                if (killedEnemy)
                {
                    shooter.AddScore(1);
                }
            }
            NetworkObject.Despawn();
            return;
        }

        PlayerNetworkData target = other.GetComponent<PlayerNetworkData>(); // player that is hit

        if (target == null) return; //if theres no target

        if (target.OwnerClientId == shooterClientID) return; // if projectile hits himself, dont do anything

        ImpactEffectRpc(transform.position);
        
        bool killedPlayer = target.TakeDamage(damage);
        PlayerNetworkData shooters = FindShooter();

        if (shooters != null)
        {
            shooters.AddScore(0.1f); 
            if (killedPlayer)
            {
                shooters.AddScore(1);
            }
        }
          
        NetworkObject.Despawn();

    }

    [Rpc(SendTo.Everyone)]
    private void ImpactEffectRpc(Vector3 hitPos)
    {
       GameObject effect = Instantiate(impactEffect, hitPos, Quaternion.identity);

        Destroy(effect, 0.05f);
    }

  

    public void Initialise(ulong clientId, float bulletSpeed, int bulletDamage)
    {
        if (!IsServer) return;
        
        shooterClientID = clientId;  // shooterClientID = OwnerClientID
        speed = bulletSpeed;
        damage = bulletDamage;
    }

    private PlayerNetworkData FindShooter()
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(shooterClientID, out NetworkClient client))
            return null;

        if (client.PlayerObject == null) return null; //saftey check

        return client.PlayerObject.GetComponent<PlayerNetworkData>();

    }
}

