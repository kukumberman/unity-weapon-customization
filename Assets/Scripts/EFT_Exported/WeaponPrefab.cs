using UnityEngine;

public class WeaponPrefab : MonoBehaviour
{
    [SerializeField]
    private GameObject _weaponObject;

    public GameObject WeaponObject => _weaponObject;
}
