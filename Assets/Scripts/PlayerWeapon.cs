using System.Collections;
using System.Runtime.InteropServices.WindowsRuntime;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static PlayerNetworkData;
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


    private NetworkVariable<bool> isShotgunUnlocked = new(false);
    private NetworkVariable<bool> isSniperUnlocked = new(false);
    private NetworkVariable<bool> isSMGUnlocked = new(false);
    public NetworkVariable<bool> canShoot = new(false);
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
    private NetworkGameManager gameManager;

    private enum GunType { PISTOL, SHOTGUN, SNIPER, SMG };
    private GunType gunType;

  

    private float nextFireTime;
    private void Awake()
    {
        controls = new PlayerControls();
        playerData = GetComponent<PlayerNetworkData>();
        projectileData = GetComponent<NetworkProjectile>();

        numOfBulletsInShotgun = 5;//numOfBullets = many bullets are shot per shot  
        numOfBulletsInPistol = 1;
        numOfBulletsInSniper = 1;

    
        sniperMaxAmmo = 6;
        shotGunMaxAmmo = 50;
        SMGmaxAmmo = 100;
        pistolMaxAmmo = 40;
 
    }


    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            controls.Player.Enable();
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (IsServer) // only server can write networkVariables
        {
            isShotgunUnlocked.Value = false;
            isSniperUnlocked.Value = false;
            isSMGUnlocked.Value = false;

            canShoot.Value = true;
            SwitchGun(GunType.PISTOL);

        }
        GetGameManager();

    }

    private void GetGameManager()
    {
        if (gameManager != null) return;

         gameManager = FindFirstObjectByType<NetworkGameManager>();

    }
    public override void OnNetworkDespawn()
    {
        if (IsOwner)
            controls.Player.Disable();
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        GetGameManager();
    }
    private void Update()
    {
        if (!IsOwner) return;
        if (!playerData.isAlive.Value) return;
        if (playerData == null) return;
        if (gameManager == null) return;
        if (gameManager.state.Value != NetworkGameManager.gameState.GAMEINPROGRESS) return; //stops gunfire if not playing / in Lobby

        GunController();

        if (controls.Player.Fire.IsPressed())
        {
            RequestFireRpc(); //wanna do something? check with the server.
        }
    }

   
    private void GunController()
    {
        
        if (!canShoot.Value) return;

        if (controls.Player.SwitchToPistol.WasPerformedThisFrame())
        {
            Debug.Log("U working? P");
            SwitchGunRpc(GunType.PISTOL); 
        }
        if (controls.Player.SwitchToShotgun.WasPerformedThisFrame() && isShotgunUnlocked.Value)
        {
            Debug.Log("U working? S");
            SwitchGunRpc(GunType.SHOTGUN); 
        }
        if (controls.Player.SwitchToSniper.WasPerformedThisFrame() && isSniperUnlocked.Value)
        {
            Debug.Log("U working? SN");
            SwitchGunRpc(GunType.SNIPER); 
        }
        if(controls.Player.SwitchToSMG.WasPerformedThisFrame() && isSMGUnlocked.Value)
        {
            Debug.Log("U working? " + isSMGUnlocked.Value);
            SwitchGunRpc(GunType.SMG);
        }
        //if (controls.Player.Reload.WasPerformedThisFrame())
        //{
        //    Debug.Log("Reloading...sdaa");
        //    StartCoroutine(ReloadGuns());
        //}

        if(controls.Player.Debug.WasPerformedThisFrame())
        {
            Debug.Log("UNLOCKING");
            isSMGUnlocked.Value = true;
            isSniperUnlocked.Value = true;
            isShotgunUnlocked.Value  = true;
        }
    }
    //private IEnumerator ReloadGuns()
    //{
    //    Debug.Log("Reloading...");
    //    yield return new WaitForSeconds(2f);
    //}

    [Rpc(SendTo.Server)]
    private void SwitchGunRpc(GunType type)
    {
        SwitchGun(type);
        Debug.Log("gun STATE = " + type);
    }
    private void SwitchGun(GunType type) {

        gunType = type;
       
        switch (type)
        {
            case GunType.PISTOL:
               
                fireInterval = 0.6f;
                bulletSpeed = 40f;
                bulletCount = numOfBulletsInPistol;
                playerData.Ammo.Value = pistolMaxAmmo;
                bulletDamage = 10;
                break;

            case GunType.SHOTGUN:
               
                fireInterval = 1.3f;
                bulletSpeed = 60.0f;
                bulletCount = numOfBulletsInShotgun;
                playerData.Ammo.Value = shotGunMaxAmmo; 
                bulletDamage = 12;
                break;

            case GunType.SNIPER:
              
                fireInterval = 3.0f;
                bulletSpeed = 100f;
                bulletCount = numOfBulletsInSniper;
                playerData.Ammo.Value = sniperMaxAmmo; 
                bulletDamage = 75;
                break;

            case GunType.SMG:
               
                fireInterval = 0.05f;
                bulletSpeed = 60f;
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

        if (gunType == GunType.PISTOL)
        {
            StartCoroutine(ShootPistol(firePos));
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
    private IEnumerator ShootPistol(Vector3 firePos)
    {

        for (int i = 0; i < bulletCount; i++)
        {
            ShootingLogic(firePos, pistolBulletPrefab);

            yield return new WaitForSeconds(0.1f);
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
        Debug.Log("bullets really do be increasing: " + numOfBulletsInPistol);
        if (gunType == GunType.PISTOL)
        {
            bulletCount = numOfBulletsInPistol;
        }
      
    }

    [Rpc(SendTo.Server)]
    public void UnlockShotgunRpc()
    {
        isShotgunUnlocked.Value = true;
        canShoot.Value = true;
    }

    [Rpc(SendTo.Server)]
    public void UnlockSMGRpc()
    {
        isSMGUnlocked.Value = true;
        canShoot.Value = true;
        Debug.Log("U working? " + isSMGUnlocked.Value);
    }


    [Rpc(SendTo.Server)]
    public void UnlockSniperRpc()
    {
        isSniperUnlocked.Value = true;
        canShoot.Value = true;
    }

    [Rpc(SendTo.Server)]
    public void IncreaseFirerateRpc()
    {
        fireInterval *= 0.1f;
        canShoot.Value = true;
    }

    [Rpc(SendTo.Server)]
    public void BulletIncreaseByThreeInPistolRpc()
    {
        numOfBulletsInPistol += 3;

        if (gunType == GunType.PISTOL)
        {
            bulletCount = numOfBulletsInPistol;
        }
        canShoot.Value = true;
    }

    [Rpc(SendTo.Server)]
    public void IncreaseShotgunBulletThreeRpc()
    {
        numOfBulletsInShotgun += 3;

        if (gunType == GunType.SHOTGUN)
        {
            bulletCount = numOfBulletsInPistol;
        }
        canShoot.Value = true;
    }

    private IEnumerator MuzzleFlash()
    {
        gunFlash.SetActive(true);

        yield return new WaitForSeconds(0.1f);

        gunFlash.SetActive(false);
    }

 
}