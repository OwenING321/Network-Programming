using System.Collections;
using System.Runtime.InteropServices.WindowsRuntime;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerWeapon : NetworkBehaviour
{
    [SerializeField] private NetworkObject pistolBulletPrefab;
    [SerializeField] private NetworkObject ShotGunBulletPrefab;
    [SerializeField] private NetworkObject SniperBulletPrefab;
    [SerializeField] private NetworkObject SMGbulletPrefab;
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

        if (controls.Player.Fire.IsPressed())
        {
        
            RequestFireRpc(); //wanna do something? check with the server.
        }
    }

   
    private void GunController()
    {
      

        if (!canShoot) return;

        if (controls.Player.SwitchToPistol.WasPerformedThisFrame())
        {
            Debug.Log("U working? P");
            SwitchGunRpc(GunType.PISTOL); 
        }
        if (controls.Player.SwitchToShotgun.WasPerformedThisFrame() && isShotgunUnlocked)
        {
            Debug.Log("U working? S");
            SwitchGunRpc(GunType.SHOTGUN); 
        }
        if (controls.Player.SwitchToSniper.WasPerformedThisFrame() && isSniperUnlocked)
        {
            Debug.Log("U working? SN");
            SwitchGunRpc(GunType.SNIPER); 
        }
        if(controls.Player.SwitchToSMG.WasPerformedThisFrame() && isSMGUnlocked)
        {
            Debug.Log("U working? SMH");
            SwitchGunRpc(GunType.SMG);
        }
        if (controls.Player.Reload.WasPerformedThisFrame())
        {
            Debug.Log("Reloading...sdaa");
            StartCoroutine(ReloadGuns());
        }

        if(controls.Player.Debug.WasPerformedThisFrame())
        {
            Debug.Log("UNLOCKING");
            isSMGUnlocked = true;
                isSniperUnlocked = true;
                isShotgunUnlocked = true;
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
       
        switch (type)
        {
            case GunType.PISTOL:
                Debug.Log("gun STATE = " + type);
                fireInterval = 0.6f;
                bulletSpeed = 40f;
                bulletCount = numOfBulletsInPistol;
                if (IsServer) playerData.Ammo.Value = pistolMaxAmmo;
                bulletDamage = 10;
                break;

            case GunType.SHOTGUN:
                Debug.Log("gun STATE = " + type);
                fireInterval = 1.3f;
                bulletSpeed = 60.0f;
                bulletCount = numOfBulletsInShotgun;
                if (IsServer) playerData.Ammo.Value = shotGunMaxAmmo; 
                bulletDamage = 12;
                break;

            case GunType.SNIPER:
                Debug.Log("gun STATE = " + type);
                fireInterval = 3.0f;
                bulletSpeed = 100f;
                bulletCount = numOfBulletsInSniper;
                if(IsServer) playerData.Ammo.Value = sniperMaxAmmo; 
                bulletDamage = 75;
                break;

            case GunType.SMG:
                Debug.Log("gun STATE = " + type);
                fireInterval = 0.05f;
                bulletSpeed = 60f;
                bulletCount = 1; // 1 bullet or too op
                if (IsServer) playerData.Ammo.Value = SMGmaxAmmo; 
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

        if (gunType == GunType.PISTOL)
        {
            StartCoroutine(ShootPistol(firePos, fireRot));
        }
        if (gunType == GunType.SHOTGUN)
        {
            ShootShotgun(firePos, fireRot);
        }
        if (gunType == GunType.SNIPER)
        {
            ShootingLogic(firePos, SniperBulletPrefab);
        }
        if (gunType == GunType.SMG)
        {
            ShootingLogic(firePos, SMGbulletPrefab);
        }
    }

    private void ShootShotgun(Vector3 firePos, Quaternion fireRot)
    {
        float spreadAngle = 20f;

        for (int i = 0; i < bulletCount; i++)
        {
           angleOffset = -spreadAngle / 2f + (spreadAngle / (bulletCount - 1) * i); // AI did this calculation
           bulletOffsetAngle = fireRot * Quaternion.Euler(0, 0, angleOffset);
           ShootingLogic(firePos, ShotGunBulletPrefab);
        }

       
    }
    private IEnumerator ShootPistol(Vector3 firePos, Quaternion fireRot)
    {

        for (int i = 0; i < bulletCount; i++)
        {
            ShootingLogic(firePos, pistolBulletPrefab);

            yield return new WaitForSeconds(0.02f);
        }
       
    }

    private void ShootingLogic(Vector3 firePos, NetworkObject Bulletprefab)
    {
        NetworkObject projectile = Instantiate(Bulletprefab, firePos, bulletOffsetAngle);

        playerData.Ammo.Value--;

        ShowMuzzleFlashRpc();

        projectile.Spawn();// only 1 spawn to prevent 'already spawned' network error

        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>(); //get data after it spawns

        projectileData.Initialise(OwnerClientId, bulletSpeed, bulletDamage); //set this projectile to an owner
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