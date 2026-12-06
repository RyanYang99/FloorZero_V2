/// <summary>
/// Carries the current run's weapon state between gameplay scenes.
/// This intentionally resets when the application starts again.
/// </summary>
public static class StageRunState
{
    public static bool HasRifleToRestore { get; private set; }
    public static int RifleMagazineAmmo { get; private set; }
    public static int RifleReserveAmmo { get; private set; }
    public static float RifleFireInterval { get; private set; } = 0.1f;

    public static void RecordRifle(int magazineAmmo, int reserveAmmo, float fireInterval)
    {
        HasRifleToRestore = true;
        RifleMagazineAmmo = magazineAmmo < 0 ? 0 : magazineAmmo;
        RifleReserveAmmo = reserveAmmo < 0 ? 0 : reserveAmmo;
        RifleFireInterval = fireInterval > 0f ? fireInterval : 0.1f;
    }

    public static void ClearRifle()
    {
        HasRifleToRestore = false;
        RifleMagazineAmmo = 0;
        RifleReserveAmmo = 0;
        RifleFireInterval = 0.1f;
    }
}
