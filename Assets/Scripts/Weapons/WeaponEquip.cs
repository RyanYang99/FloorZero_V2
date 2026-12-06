using UnityEngine;
using System.Collections;

/// <summary>오른손 GunSocket에 무기를 장착하고 인스펙터 오프셋, 라이플 상태와 탄약 복원을 관리합니다.</summary>
public class WeaponEquip : MonoBehaviour
{
    [Header("장착할 총 오브젝트 (프리팹)")]
    public GameObject gunObject;

    [Header("총 방향 및 위치 보정 (Inspector에서 조절)")] // 손 뼈 대비 총의 상대적인 회전/위치 오프셋
    public Vector3 gunRotationOffset = new Vector3(0f, 0f, 0f);
    public Vector3 gunPositionOffset = new Vector3(0f, 0f, 0f);

    [Header("라이플 장착 보정")]
    public Vector3 rifleRotationOffset = Vector3.zero;
    public Vector3 riflePositionOffset = Vector3.zero;

    [Header("라이플 탄창")]
    [Min(1)]
    public int rifleMagazineSize = 30;
    [Min(0)]
    public int rifleStartingReserveAmmo = 60;

    [Header("AR_A_1 모델 Transform 보정")]
    public Vector3 rifleModelPosition = new Vector3(-0.067f, -0.03f, -0.14f);
    public Vector3 rifleModelRotation = new Vector3(35.829f, -158.41f, -37.247f);
    public Vector3 rifleModelScale = new Vector3(0.8f, 0.8f, 0.8f);

    private Transform rightHandBone;
    private Transform gunSocket; // 건 소켓
    private GameObject equippedGun;
    private bool equippedWeaponUsesRifleOffsets;
    [SerializeField, Min(0.01f)] private float equippedFireInterval = 0.1f;

    public Transform EquippedGunTransform => equippedGun != null ? equippedGun.transform : null;
    public bool IsRifleEquipped => equippedWeaponUsesRifleOffsets;
    public int RifleMagazineSize => Mathf.Max(1, rifleMagazineSize);
    public int RifleStartingReserveAmmo => Mathf.Max(0, rifleStartingReserveAmmo);
    public float EquippedFireInterval => Mathf.Max(0.01f, equippedFireInterval);

    void Start()
    {
        Animator anim = GetComponentInChildren<Animator>();

        if (anim == null || anim.avatar == null)
        {
            Debug.LogError("[WeaponEquip] 설정을 확인할것");
            return;
        }

        // 오른손 뼈 Transform 가져오기
        rightHandBone = anim.GetBoneTransform(HumanBodyBones.RightHand);

        if (rightHandBone != null)
        {
            GameObject socketObj = new GameObject("GunSocket");
            gunSocket = socketObj.transform;
            gunSocket.SetParent(rightHandBone, false);

            if (gunObject != null)
                MountWeapon(gunObject, gunPositionOffset, gunRotationOffset);
        }

        if (StageRunState.HasRifleToRestore)
            StartCoroutine(RestoreCarriedRifle());
    }

    /// <summary>Stage 1에서 저장한 라이플과 탄약을 Stage 2 플레이어에게 복원합니다.</summary>
    private IEnumerator RestoreCarriedRifle()
    {
        // PlayerUI와 PlayerMovement의 Start 초기화가 끝난 뒤 무기 상태를 복원합니다.
        yield return null;

        if (!StageRunState.HasRifleToRestore)
            yield break;

        GameObject riflePrefab = Resources.Load<GameObject>(
            "Weapons/Low Poly AR Weapon Pack 1/Prefabs/Weapons/AR_A_1");
        if (riflePrefab == null)
        {
            Debug.LogError("[WeaponEquip] Stage 전환 후 복원할 AR_A_1 리소스를 찾지 못했습니다.");
            yield break;
        }

        int magazineAmmo = StageRunState.RifleMagazineAmmo;
        int reserveAmmo = StageRunState.RifleReserveAmmo;
        if (!EquipPickupWeapon(riflePrefab, StageRunState.RifleFireInterval))
        {
            Debug.LogError("[WeaponEquip] Stage 전환 후 라이플을 장착하지 못했습니다.");
            yield break;
        }

        PlayerUI playerUI = FindFirstObjectByType<PlayerUI>();
        if (playerUI != null)
            playerUI.RestoreRifleAmmo(magazineAmmo, reserveAmmo, RifleMagazineSize);

        PlayerMovement playerMovement = GetComponent<PlayerMovement>();
        if (playerMovement != null)
            playerMovement.SetRifleEquipped(true);

        ApplyCurrentOffsets();
        StageRunState.ClearRifle();
    }

    // AI활용코드: 애니메이션 또는 Animator Controller 교체 뒤 모델 Transform이 덮여 인스펙터 오프셋이 안 보이던 문제를 방지했습니다.
    // 매 프레임 마지막 단계에서 GunSocket과 라이플 모델별 Transform을 다시 적용합니다.
    private void LateUpdate()
    {
        ApplyCurrentOffsets();
    }

    /// <summary>현재 무기 종류에 맞는 소켓·모델 오프셋을 적용합니다.</summary>
    public void ApplyCurrentOffsets()
    {
        if (gunSocket == null || equippedGun == null)
            return;

        // Play 모드에서 Inspector 값을 바꾸면 현재 장착한 무기에도 바로 반영합니다.
        Vector3 positionOffset = equippedWeaponUsesRifleOffsets
            ? riflePositionOffset
            : gunPositionOffset;
        Vector3 rotationOffset = equippedWeaponUsesRifleOffsets
            ? rifleRotationOffset
            : gunRotationOffset;

        gunSocket.localPosition = positionOffset;
        gunSocket.localRotation = Quaternion.Euler(rotationOffset);

        if (equippedWeaponUsesRifleOffsets)
        {
            equippedGun.transform.localPosition = rifleModelPosition;
            equippedGun.transform.localRotation = Quaternion.Euler(rifleModelRotation);
            equippedGun.transform.localScale = rifleModelScale;
        }
    }

    /// <summary>획득한 무기 프리팹을 장착하고 해당 무기의 발사 간격을 저장합니다.</summary>
    public bool EquipPickupWeapon(GameObject weaponPrefab, float fireInterval = 0.1f)
    {
        if (weaponPrefab == null || gunSocket == null)
            return false;

        equippedFireInterval = Mathf.Max(0.01f, fireInterval);
        MountWeapon(weaponPrefab, riflePositionOffset, rifleRotationOffset, true);
        return true;
    }

    private void MountWeapon(
        GameObject weaponPrefab,
        Vector3 localPosition,
        Vector3 localRotation,
        bool useRifleOffsets = false)
    {
        if (equippedGun != null)
            Destroy(equippedGun);

        equippedWeaponUsesRifleOffsets = useRifleOffsets;
        equippedGun = Instantiate(weaponPrefab, gunSocket, false);

        gunSocket.localPosition = localPosition;
        gunSocket.localRotation = Quaternion.Euler(localRotation);
        equippedGun.transform.localPosition = useRifleOffsets ? rifleModelPosition : Vector3.zero;
        equippedGun.transform.localRotation = useRifleOffsets
            ? Quaternion.Euler(rifleModelRotation)
            : Quaternion.identity;
        equippedGun.transform.localScale = useRifleOffsets ? rifleModelScale : Vector3.one;

        ApplyCurrentOffsets();
        Debug.Log($"[WeaponEquip] {weaponPrefab.name} 장착 완료 / "
            + $"Model local position={equippedGun.transform.localPosition}, "
            + $"rotation={equippedGun.transform.localEulerAngles}, "
            + $"scale={equippedGun.transform.localScale}");
    }
}
