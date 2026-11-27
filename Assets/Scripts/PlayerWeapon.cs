using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerWeapon : NetworkBehaviour
{
    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject gunFlash;
    [SerializeField] private GameObject predictedProjectilePrefab; 
    private PlayerControls controls;
    private PlayerNetworkData playerData;

    private NetworkProjectile projectileData;

    public int numOfBulletsInPistol;
    public int numOfBulletsInShotgun;
    public int numOfBulletsInSniper;
    public bool isShotgunUnlocked;
    public bool isSniperUnlocked;
    private float fireInterval;
    private float bulletSpeed;
    private float bulletCount;
    private int bulletDamage;
    private float angleOffset;
    private Quaternion bulletOffsetAngle;

    private enum GunType { PISTOL, SHOTGUN, SNIPER };
    private GunType gunType;

    public bool canShoot;

    private float nextFireTime;
    private void Awake()
    {
        controls = new PlayerControls();
        playerData = GetComponent<PlayerNetworkData>();
        projectileData = GetComponent<NetworkProjectile>();

        canShoot = true;
        numOfBulletsInShotgun = 5;
        numOfBulletsInPistol = 1;
        numOfBulletsInSniper = 1;
        isShotgunUnlocked = false;
        isSniperUnlocked = false;

        SwitchGun(GunType.PISTOL);

    }
    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            controls.Player.Enable();
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
            controls.Player.Disable();
    }

    private void Update()
    {
        if (!IsOwner) return;
        if (!playerData.isAlive.Value) return;

        GunController();

        if (controls.Player.Fire.WasPressedThisFrame())
        {
            if (!IsServer)
            {
                Instantiate(predictedProjectilePrefab, firePoint.position, firePoint.rotation);
            }

            RequestFireRpc(); //wanna do something? check with the server.
        }
    }

    private void GunController()
    {
        if (!canShoot) return;

        if (controls.Player.SwitchToPistol.WasPerformedThisFrame())
        {
            SwitchGunRpc(GunType.PISTOL); 
        }
        if (controls.Player.SwitchToShotgun.WasPerformedThisFrame() && isShotgunUnlocked)
        {
            SwitchGunRpc(GunType.SHOTGUN); 
        }
        if (controls.Player.SwitchToSniper.WasPerformedThisFrame() && isSniperUnlocked)
        {
            SwitchGunRpc(GunType.SNIPER); 
        }
    }

    [Rpc(SendTo.Server)]
    private void SwitchGunRpc(GunType type)
    {
        SwitchGun(type);
    }
    private void SwitchGun(GunType type) {

        gunType = type;

        switch (type)
        {
            case GunType.PISTOL:

                fireInterval = 0.25f;
                bulletSpeed = 40f;
                bulletCount = numOfBulletsInPistol;

                Debug.Log("why is it noy showing" + numOfBulletsInPistol);
                playerData.Ammo.Value = 30;
                bulletDamage = 10;
                break;

            case GunType.SHOTGUN:

                fireInterval = 1.0f;
                bulletSpeed = 40.0f;
                bulletCount = numOfBulletsInShotgun;
                playerData.Ammo.Value = 20; //reload button?
                bulletDamage = 5;
                break;

            case GunType.SNIPER:
                fireInterval = 3.0f;
                bulletCount = numOfBulletsInSniper;
                playerData.Ammo.Value = 4; //reload button?
                bulletDamage = 75;

                break;

        }
    }


    [Rpc(SendTo.Server)]
    private void RequestFireRpc()
    {
        if (!playerData.isAlive.Value) return; //double check for security

        Vector3 firePos = firePoint.transform.position; //get the player details to prevent client-side interference
        Quaternion fireRot = firePoint.transform.rotation;
        bulletOffsetAngle = fireRot; //seperate version of fireRot for different weapons

        if (playerData.Ammo.Value < 1) return; // no ammo no shooting unc
       

        if (Time.time < nextFireTime)
            return;

        nextFireTime = Time.time + fireInterval;

        float spreadAngle = 20f;


        for (int i = 0; i < bulletCount; i++)
        {
            if (gunType == GunType.SHOTGUN || gunType == GunType.PISTOL)
            {
                angleOffset = -spreadAngle / 2f + (spreadAngle / (bulletCount - 1) * i); // AI did this calculation
                bulletOffsetAngle = fireRot * Quaternion.Euler(0, 0, angleOffset);
            }

            NetworkObject projectile = Instantiate(projectilePrefab, firePos, bulletOffsetAngle);

            playerData.Ammo.Value--;

            ShowMuzzleFlashRpc();

            projectile.Spawn();// only 1 spawn to prevent 'already spawned' network error

            NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>(); //get projectile data after it spawns cause we want the data of the spawned projectile

            projectileData.Initialise(OwnerClientId, bulletSpeed, bulletDamage); //set this projectile to an owner
        }
       
    }


    [Rpc(SendTo.Everyone)]
    private void ShowMuzzleFlashRpc()
    {
        StartCoroutine(MuzzleFlash());

    }

    [Rpc(SendTo.Server)]
    public void UpgradePistolRpc()
    {
        numOfBulletsInPistol++;
    }


    private IEnumerator MuzzleFlash()
    {
        gunFlash.SetActive(true);

        yield return new WaitForSeconds(0.1f);

        gunFlash.SetActive(false);
    }

 
}