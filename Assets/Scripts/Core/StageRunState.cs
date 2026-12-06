/// <summary>한 번의 플레이 중 씬이 바뀌어도 라이플 탄약과 발사 간격을 임시 보관합니다. 앱 재실행 후에는 초기화됩니다.</summary>
public static class StageRunState
{
    public static bool HasRifleToRestore { get; private set; }
    public static int RifleMagazineAmmo { get; private set; }
    public static int RifleReserveAmmo { get; private set; }
    public static float RifleFireInterval { get; private set; } = 0.1f;

    /// <summary>씬 전환 후 복원할 라이플 탄약과 발사 간격을 기록합니다.</summary>
    public static void RecordRifle(int magazineAmmo, int reserveAmmo, float fireInterval)
    {
        HasRifleToRestore = true;
        RifleMagazineAmmo = magazineAmmo < 0 ? 0 : magazineAmmo;
        RifleReserveAmmo = reserveAmmo < 0 ? 0 : reserveAmmo;
        RifleFireInterval = fireInterval > 0f ? fireInterval : 0.1f;
    }

    /// <summary>저장한 라이플 상태를 지워 새 게임 상태로 초기화합니다.</summary>
    public static void ClearRifle()
    {
        HasRifleToRestore = false;
        RifleMagazineAmmo = 0;
        RifleReserveAmmo = 0;
        RifleFireInterval = 0.1f;
    }
}
