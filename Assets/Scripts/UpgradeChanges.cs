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


                player.ownedUpgrades.Add((int)upgradeType); 
                BulletIncreaseByOneInPistol();

            break;

            case NetworkGameManager.UpgradeType.BULLETINCREASE3:

             
                player.ownedUpgrades.Add((int)upgradeType);
                BulletIncreaseByThreeInPistol();
            break;

            case NetworkGameManager.UpgradeType.FIRERATEINCREASE:
                
                player.ownedUpgrades.Add(((int)upgradeType));
                IncreaseFireRate();
                break;

            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSHOTGUN:
               
                player.ownedUpgrades.Add(((int)upgradeType));
                WeaponUnlockShotgun();
                break;


            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSNIPER:
                
                player.ownedUpgrades.Add(((int)upgradeType));
                WeaponUnlockSniper();

                break;

            case NetworkGameManager.UpgradeType.WEAPONUNLOCKSMG:
               
                player.ownedUpgrades.Add(((int)upgradeType));
                WeaponUnlockSMG();
                break;

            case NetworkGameManager.UpgradeType.INCREASESHOTGUNBULLET3:
               
                player.ownedUpgrades.Add(((int)upgradeType));
                BulletIncreaseBythreeInShotgun();

                break;
        }
    }


    private void BulletIncreaseByOneInPistol() 
    {

        weapon.UpgradePistolRpc();
     
    }

    private void BulletIncreaseByThreeInPistol()
    { 
        weapon.UpgradePistolRpc();
        
    }

    private void BulletIncreaseBythreeInShotgun()
    {
        weapon.IncreaseShotgunBulletThreeRpc();
        
        
    }

    private void WeaponUnlockShotgun()
    {
       
        weapon.UnlockShotgunRpc();
        
    }

    private void WeaponUnlockSniper()
    {
       
        weapon.UnlockSniperRpc();
        
    }

    private void WeaponUnlockSMG()
    {
       
        weapon.UnlockSMGRpc();
        
    }

    private void IncreaseFireRate()
    {
     
        weapon.IncreaseFirerateRpc();
       
    }
}
