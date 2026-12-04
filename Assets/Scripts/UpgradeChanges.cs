using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static NetworkGameManager;

public class UpgradeChanges : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private PlayerWeapon weapon;
    private NetworkGameManager gameManager;
   

  public void SelectUpgrade(NetworkGameManager.UpgradeType upgradeType, PlayerNetworkData player)
    {
        
        weapon = player.GetComponent<PlayerWeapon>(); //find weapon component in local player
        //weapon.ResetAmmo();

        switch (upgradeType)
        {
            case NetworkGameManager.UpgradeType.BULLETINCREASE1:

                //if button is then pressed:
                Debug.Log("INCREASING BULLET");
                player.ownedUpgrades.Add((int)upgradeType); 
                BulletIncreaseByOneInPistol();

            break;

            case NetworkGameManager.UpgradeType.BULLETINCREASE3:

                Debug.Log("INCREASING BULLET 3X");
                player.ownedUpgrades.Add((int)upgradeType);
                BulletIncreaseByThreeInPistol();
            break;

            case NetworkGameManager.UpgradeType.FIRERATEINCREASE:
                Debug.Log("INCREASING FIRERATE");
                player.ownedUpgrades.Add(((int)upgradeType));
                IncreaseFireRate();
                break;

            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSHOTGUN:
                Debug.Log("UNLOCK SHOTGUN!");
                player.ownedUpgrades.Add(((int)upgradeType));
                WeaponUnlockShotgun();
                break;


            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSNIPER:
                Debug.Log("UNLOCK SNIPER!");
                player.ownedUpgrades.Add(((int)upgradeType));
                WeaponUnlockSniper();

                break;

            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSMG:
                Debug.Log("UNLOCK SMG!");
                player.ownedUpgrades.Add(((int)upgradeType));
                WeaponUnlockSMG();
                break;

            case NetworkGameManager.UpgradeType.INCREASESHOTGUNBULLET3:
                Debug.Log("INCREASE SHOTGUN BULLETS!");
                player.ownedUpgrades.Add(((int)upgradeType));
                BulletIncreaseBythreeInShotgun();

                break;
        }
    }
    private void BulletIncreaseByOneInPistol() //BLUE PRINT
    {

        weapon.UpgradePistolRpc();
     
    }

    private void BulletIncreaseByThreeInPistol()
    { 
        weapon.UpgradePistolRpc();
        Debug.Log("BULLET++++!");

        
    }

    private void BulletIncreaseBythreeInShotgun()
    {
        weapon.IncreaseShotgunBulletThreeRpc();
        Debug.Log("BULETSHOTGUN+++!");
        
    }

    private void WeaponUnlockShotgun()
    {
        Debug.Log("UNLOCKSHOTUN!");
        weapon.UnlockShotgunRpc();
        
    }

    private void WeaponUnlockSniper()
    {
        Debug.Log("UNLOCK SNIPWER!");
        weapon.UnlockSniperRpc();
        
    }

    private void WeaponUnlockSMG()
    {
        Debug.Log("UNLOCK SMG!");
        weapon.UnlockSMGRpc();
        
    }

    private void IncreaseFireRate()
    {
        Debug.Log("UNLOCK FRIREG!");
        weapon.IncreaseFirerateRpc();
       
    }
}
