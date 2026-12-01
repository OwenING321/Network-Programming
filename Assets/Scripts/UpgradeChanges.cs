using Unity.Netcode;
using UnityEngine;
using static NetworkGameManager;

public class UpgradeChanges : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private PlayerWeapon weapon;
    private NetworkGameManager gameManager;
    void Start()
    {
        gameManager = FindFirstObjectByType<NetworkGameManager>(); //FIX IT SO FINDS LOCAL PLAYERS WEAPON
        var player = gameManager.localPlayer;
        
    }

    [Rpc(SendTo.Server)]
    public void SelectUpgradeRpc(NetworkGameManager.UpgradeType upgradeType)
    {
        Debug.Log("SELECTING UPGRADE!" + upgradeType);
        SelectUpgrade(upgradeType);
    }


    private void SelectUpgrade(NetworkGameManager.UpgradeType upgradeType)
    {
        NetworkGameManager gameManager = FindAnyObjectByType<NetworkGameManager>();
        var player = gameManager.localPlayer;
        weapon = player.GetComponent<PlayerWeapon>(); //find weapon component in local player
        weapon.ResetAmmo();

        switch (upgradeType)
        {
            case NetworkGameManager.UpgradeType.BULLETINCREASE1:

                //if button is then pressed:
                Debug.Log("INCREASING BULLET");
                player.ownedUpgrades.Add(upgradeType); 
                BulletIncreaseByOneInPistol();

            break;

            case NetworkGameManager.UpgradeType.BULLETINCREASE3:

                Debug.Log("INCREASING BULLET 3X");
                player.ownedUpgrades.Add(upgradeType);
                BulletIncreaseByThreeInPistol();
            break;

            case NetworkGameManager.UpgradeType.FIRERATEINCREASE:
                Debug.Log("INCREASING FIRERATE");
                player.ownedUpgrades.Add(upgradeType);
                IncreaseFireRate();
                break;

            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSHOTGUN:
                Debug.Log("UNLOCK SHOTGUN!");
                player.ownedUpgrades.Add(upgradeType);
                WeaponUnlockShotgun();
                break;


            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSNIPER:
                Debug.Log("UNLOCK SNIPER!");
                player.ownedUpgrades.Add(upgradeType);
                WeaponUnlockSniper();

                break;

            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSMG:
                Debug.Log("UNLOCK SMG!");
                player.ownedUpgrades.Add(upgradeType);
                WeaponUnlockSMG();
                break;

            case NetworkGameManager.UpgradeType.INCREASESHOTGUNBULLET3:
                Debug.Log("INCREASE SHOTGUN BULLETS!");
                player.ownedUpgrades.Add(upgradeType);
                BulletIncreaseBythreeInShotgun();

                break;
        }
    }
    private void BulletIncreaseByOneInPistol() //BLUE PRINT
    {

        weapon.UpgradePistolRpc();
        Debug.Log("BULLET++!");
        gameManager.Tier2Panel.SetActive(false);
    }

    private void BulletIncreaseByThreeInPistol()
    { 
        weapon.UpgradePistolRpc();
        Debug.Log("BULLET++++!");

        gameManager.Tier3Panel.SetActive(false);
    }

    private void BulletIncreaseBythreeInShotgun()
    {
        weapon.IncreaseShotgunBulletThreeRpc();
        Debug.Log("BULETSHOTGUN+++!");
        gameManager.Tier3Panel.SetActive(false);
    }

    private void WeaponUnlockShotgun()
    {
        Debug.Log("UNLOCKSHOTUN!");
        weapon.UnlockShotgunRpc();
        gameManager.Tier3Panel.SetActive(false);
    }

    private void WeaponUnlockSniper()
    {
        Debug.Log("UNLOCK SNIPWER!");
        weapon.UnlockSniperRpc();
        gameManager.Tier3Panel.SetActive(false);
    }

    private void WeaponUnlockSMG()
    {
        Debug.Log("UNLOCK SMG!");
        weapon.UnlockSMGRpc();
        gameManager.Tier2Panel.SetActive(false);
    }

    private void IncreaseFireRate()
    {
        Debug.Log("UNLOCK FRIREG!");
        weapon.IncreaseFirerateRpc();
        gameManager.Tier2Panel.SetActive(false);
    }
}
