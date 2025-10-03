using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerGunSelector : MonoBehaviour
{
    [SerializeField] private GunType Gun;
    [SerializeField] private Transform gunParent;
    [SerializeField] private List<GunScriptableObject> guns;

    public GunInstance activeGun;

    private void Start()
    {
        GunScriptableObject gunData = guns.Find(gun => gun.type == Gun);

        if (gunData == null)
        {
            Debug.LogError($"No GunScriptableObject Found for GunType: {gunData}");
            return;
        }

        GameObject gunModel = Instantiate(gunData.modelPrefab, gunParent);
        gunModel.transform.localPosition = gunData.spawnPoint;
        gunModel.transform.localRotation = Quaternion.Euler(gunData.spawnRotation);

        activeGun = gunModel.GetComponent<GunInstance>();
        activeGun.Initialize(gunData);
    }

    //Transform[] allChildren = gunParent.GetComponentsInChildren<Transform>();
    //inverseKinematics.LeftElbowIKTarget = allChildren.FirstOrDefault(allChildren => child.name == "LeftElbow");
    //inverseKinematics.LeftHandIKTarget = allChildren.FirstOrDefault(allChildren => child.name == "LeftHand");
    //inverseKinematics.RightElbowIKTarget = allChildren.FirstOrDefault(allChildren => child.name == "RightElbow");
    //inverseKinematics.RightHandIKTarget = allChildren.FirstOrDefault(allChildren => child.name == "RightHand");
}
