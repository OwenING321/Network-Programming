using UnityEngine;

public class UpgradeChanges : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private PlayerWeapon weapon;
    private NetworkGameManager gameManager;
    void Start()
    {
        gameManager = FindFirstObjectByType<NetworkGameManager>(); //FIX IT SO FINDS LOCAL PLAYERS WEAPON
        var player = gameManager.localPlayer;
        weapon = player.GetComponent<PlayerWeapon>(); //find weapon component in local player
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void BulletIncreaseByOneInPistol()
    {

        weapon.UpgradePistolRpc();

        Debug.Log("Weapon num increase!" + weapon.numOfBulletsInPistol);
        NetworkGameManager gameManager = FindAnyObjectByType<NetworkGameManager>();
        weapon.canShoot = true;
        gameManager.Tier2Panel.SetActive(false);
    }

    public void BulletIncreaseBythreeInShotgun()
    {
        weapon.numOfBulletsInShotgun += 3;
        weapon.canShoot = true;
        gameManager.Tier2Panel.SetActive(false);
    }

    public void WeaponUnlockShotgun()
    {
        weapon.isShotgunUnlocked = true;
        weapon.canShoot = true; 
        gameManager.Tier2Panel.SetActive(false);
    }

    public void WeaponUnlockSniper()
    {
        weapon.isSniperUnlocked = true;
        weapon.canShoot = true;
        gameManager.Tier2Panel.SetActive(false);
    }
}
