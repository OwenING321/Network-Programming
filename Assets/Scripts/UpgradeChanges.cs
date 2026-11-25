using UnityEngine;

public class UpgradeChanges : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private PlayerWeapon weapon;
    void Start()
    {
        weapon = FindFirstObjectByType<PlayerWeapon>(); //FIX IT SO FINDS LOCAL PLAYERS WEAPON
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void BulletIncreaseByOneInPistol()
    {
        weapon.numOfBulletsInPistol++;
        NetworkGameManager gameManager = FindAnyObjectByType<NetworkGameManager>();
        gameManager.Tier2Panel.SetActive(false);
    }

    public void BulletIncreaseBythreeInShotgun()
    {
        weapon.numOfBulletsInShotgun += 3;
   
    }

    public void WeaponUnlockShotgun()
    {
        weapon.isShotgunUnlocked = true;
    }

    public void WeaponUnlockSniper()
    {
        weapon.isSniperUnlocked = true;
    }
}
