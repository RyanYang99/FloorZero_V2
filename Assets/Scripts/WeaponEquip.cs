using UnityEngine;

// 무기 장착 스크립트
public class WeaponEquip : MonoBehaviour
{
    [Header("장착할 총 오브젝트 (프리팹)")]
    public GameObject gunObject;

    [Header("총 방향 및 위치 보정 (Inspector에서 조절)")] // 손 뼈 대비 총의 상대적인 회전/위치 오프셋
    public Vector3 gunRotationOffset = new Vector3(0f, 0f, 0f);
    public Vector3 gunPositionOffset = new Vector3(0f, 0f, 0f);

    private Transform rightHandBone;
    private Transform gunSocket; // 건 소켓
    private GameObject equippedGun;

    public Transform EquippedGunTransform => equippedGun != null ? equippedGun.transform : null;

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

        if (rightHandBone != null && gunObject != null)
        {
            EquipWeapon();
        }
    }

    // 총 장착 함수
    void EquipWeapon()
    {
        // 총 Clone - 프리팹이면 Instantiate
        if (gunObject.scene.rootCount == 0)
            equippedGun = Instantiate(gunObject);
        else
            equippedGun = gunObject;

        // 소켓 생성
        GameObject socketObj = new GameObject("GunSocket");
        gunSocket = socketObj.transform;

        // 소켓을 손 뼈에 붙이기
        gunSocket.SetParent(rightHandBone, false);

        // 총을 소켓에 붙이기
        equippedGun.transform.SetParent(gunSocket, false);

        // 소켓에 오프셋 값 적용
        gunSocket.localPosition = gunPositionOffset;
        gunSocket.localRotation = Quaternion.Euler(gunRotationOffset);

        // 총 자체의 로컬 값은 0으로 초기화
        equippedGun.transform.localPosition = Vector3.zero;
        equippedGun.transform.localRotation = Quaternion.identity;
        equippedGun.transform.localScale = Vector3.one;

        Debug.Log("[WeaponEquip] 총이 오른손에 성공적으로 장착되었습니다!");
    }

    // Inspector에서 수정용
    //void Update()
    //{
    //    if (equippedGun != null)
    //    {
    //        equippedGun.transform.localPosition = gunPositionOffset;
    //        equippedGun.transform.localRotation = Quaternion.Euler(gunRotationOffset);
    //    }
    //}
}
