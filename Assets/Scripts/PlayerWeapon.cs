using System.Collections;
using System.Runtime.InteropServices.WindowsRuntime;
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

    private int numOfBulletsInPistol;
    private int numOfBulletsInShotgun;
    private int numOfBulletsInSniper;
    private bool isShotgunUnlocked;
    private bool isSniperUnlocked;
    private bool isSMGUnlocked;
    private float fireInterval;
    private float bulletSpeed;
    private float bulletCount;
    private int bulletDamage;
    private float angleOffset;

    private int sniperMaxAmmo;
    private int shotGunMaxAmmo;
    private int SMGmaxAmmo;
    private int pistolMaxAmmo;
    private Quaternion bulletOffsetAngle;

    private enum GunType { PISTOL, SHOTGUN, SNIPER, SMG };
    private GunType gunType;

    public bool canShoot;

    private float nextFireTime;
    private void Awake()
    {
        controls = new PlayerControls();
        playerData = GetComponent<PlayerNetworkData>();
        projectileData = GetComponent<NetworkProjectile>();

        canShoot = true;
        numOfBulletsInShotgun = 5;//numOfBullets = many bullets are shot per shot  
        numOfBulletsInPistol = 1;
        numOfBulletsInSniper = 1;
        isShotgunUnlocked = false;
        isSniperUnlocked = false;
        sniperMaxAmmo = 6;
        shotGunMaxAmmo = 50;
        SMGmaxAmmo = 100;
        pistolMaxAmmo = 40;
        ResetAmmo();
        SwitchGun(GunType.PISTOL);

    }

    public void ResetAmmo()
    {
        if(gunType == GunType.PISTOL)
        {
            playerData.Ammo.Value = pistolMaxAmmo;
        }
        if (gunType == GunType.SHOTGUN)
        {
            playerData.Ammo.Value = shotGunMaxAmmo;
        }
        if (gunType == GunType.SNIPER)
        {
            playerData.Ammo.Value = sniperMaxAmmo;
        }
        if (gunType == GunType.SMG)
        {
            playerData.Ammo.Value = SMGmaxAmmo;
        }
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
        if (playerData == null) return;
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
        if(controls.Player.SwitchToSMG.WasPerformedThisFrame() && isSMGUnlocked)
        {
            SwitchGunRpc(GunType.SMG);
        }
        if (controls.Player.Reload.WasPerformedThisFrame())
        {
            Debug.Log("Reloading...sdaa");
            StartCoroutine(ReloadGuns());
        }
    }
    private IEnumerator ReloadGuns()
    {
        Debug.Log("Reloading...");
        yield return new WaitForSeconds(2f);
        ResetAmmo();
    }
    [Rpc(SendTo.Server)]
    private void SwitchGunRpc(GunType type)
    {
        SwitchGun(type);
    }
    private void SwitchGun(GunType type) {

        gunType = type;
        Debug.Log("gun STATE = " + type);
        switch (type)
        {
            case GunType.PISTOL:

                fireInterval = 0.25f;
                bulletSpeed = 40f;
                bulletCount = numOfBulletsInPistol;
                playerData.Ammo.Value = pistolMaxAmmo;
                bulletDamage = 10;
                break;

            case GunType.SHOTGUN:

                fireInterval = 1.0f;
                bulletSpeed = 60.0f;
                bulletCount = numOfBulletsInShotgun;
                playerData.Ammo.Value = shotGunMaxAmmo; //reload button?
                bulletDamage = 12;
                break;

            case GunType.SNIPER:
                fireInterval = 3.0f;
                bulletCount = numOfBulletsInSniper;
                playerData.Ammo.Value = sniperMaxAmmo; //reload button?
                bulletDamage = 75;
                break;

            case GunType.SMG:

                fireInterval = 0.1f;
                bulletCount = 1; // 1 bullet or too op
                playerData.Ammo.Value = SMGmaxAmmo; 
                bulletDamage = 5;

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
            if (bulletCount <= 1)
            {
                bulletOffsetAngle = fireRot;
            }
            else 
            { 
                angleOffset = -spreadAngle / 2f + (spreadAngle / (bulletCount - 1) * i); // AI did this calculation
                bulletOffsetAngle = fireRot * Quaternion.Euler(0, 0, angleOffset);
            }

            NetworkObject projectile = Instantiate(projectilePrefab, firePos, bulletOffsetAngle);

            playerData.Ammo.Value--;

            ShowMuzzleFlashRpc();

            projectile.Spawn();// only 1 spawn to prevent 'already spawned' network error

            NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>(); //get data after it spawns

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

        if (gunType == GunType.PISTOL)
        {
            bulletCount = numOfBulletsInPistol;
        }
        Debug.Log("numof bullets " + numOfBulletsInPistol);
    }

    [Rpc(SendTo.Server)]
    public void UnlockShotgunRpc()
    {
        isShotgunUnlocked = true;
        canShoot = true;
    }

    [Rpc(SendTo.Server)]
    public void UnlockSMGRpc()
    {
        isSMGUnlocked = true;
        canShoot = true;
    }


    [Rpc(SendTo.Server)]
    public void UnlockSniperRpc()
    {
        isSniperUnlocked = true;
        canShoot = true;
    }

    [Rpc(SendTo.Server)]
    public void IncreaseFirerateRpc()
    {
        fireInterval *= 0.25f;
        canShoot = true;
    }

    [Rpc(SendTo.Server)]
    public void BulletIncreaseByThreeInPistolRpc()
    {
        numOfBulletsInPistol += 3;

        if (gunType == GunType.PISTOL)
        {
            bulletCount = numOfBulletsInPistol;
        }
        canShoot = true;
    }

    [Rpc(SendTo.Server)]
    public void IncreaseShotgunBulletThreeRpc()
    {
        numOfBulletsInShotgun += 3;

        if (gunType == GunType.SHOTGUN)
        {
            bulletCount = numOfBulletsInPistol;
        }
        canShoot = true;
    }

    private IEnumerator MuzzleFlash()
    {
        gunFlash.SetActive(true);

        yield return new WaitForSeconds(0.1f);

        gunFlash.SetActive(false);
    }

 
}