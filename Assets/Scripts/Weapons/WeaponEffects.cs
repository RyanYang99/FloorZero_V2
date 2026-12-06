using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>총구 섬광, 탄피 물리, 피격 파티클을 만들고 재사용 풀로 관리합니다.</summary>
public sealed class WeaponEffects : MonoBehaviour
{
    [Header("Hit effect")]
    public GameObject impactEffect;
    [Header("Blood")]
    public Color bloodColor = new Color(0.62f, 0.025f, 0.035f, 1f);
    [Range(1, 24)] public int bloodParticleCount = 8;
    [Min(0.005f)] public float bloodParticleSize = 0.045f;
    [Min(0.05f)] public float bloodParticleSpeed = 1.1f;
    [Min(0.05f)] public float bloodParticleLifetime = 0.45f;
    [Min(0f)] public float bloodGravity = 1.5f;
    [Header("Shell casing")]
    public float casingScale = 2f;
    public float casingEjectionForce = 0.45f;
    public float casingLifetime = 5f;

    private static Material flashMaterial;
    private static Material bloodMaterial;
    private GameObject flashObject;
    private ParticleSystem flashParticles;
    private Light flashLight;
    private GameObject shellPrefab;
    private readonly Stack<GameObject> availableShells = new Stack<GameObject>();
    private readonly Stack<GameObject> availableBloodEffects = new Stack<GameObject>();

    private void Awake()
    {
        shellPrefab = Resources.Load<GameObject>("Weapons/Ammo/ShellCasing");
        CreateReusableFlash();
    }

    public void PlayMuzzleFlash(Vector3 position, Vector3 direction)
    {
        if (flashObject == null) CreateReusableFlash();
        flashObject.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
        // AI활용코드: 재연사 중 파티클 Duration을 바꾸면 발생하던 Unity 오류를 해결했습니다.
        // 재생 중인 파티클을 StopEmittingAndClear로 정리한 뒤 같은 시스템을 다시 재생합니다.
        flashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        flashParticles.Play();
        flashLight.enabled = true;
        CancelInvoke(nameof(DisableFlashLight));
        Invoke(nameof(DisableFlashLight), 0.07f);
    }

    private void DisableFlashLight()
    {
        if (flashLight != null) flashLight.enabled = false;
    }

    private void CreateReusableFlash()
    {
        flashObject = new GameObject("ReusableMuzzleFlash");
        flashObject.transform.SetParent(transform, false);
        flashObject.SetActive(false);
        flashParticles = flashObject.AddComponent<ParticleSystem>();
        var main = flashParticles.main;
        main.loop = false; main.playOnAwake = false; main.duration = 0.06f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.035f, 0.06f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
        main.startColor = new Color(1f, 0.96f, 0.84f, 1f); main.maxParticles = 3;
        var emission = flashParticles.emission; emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
        var shape = flashParticles.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 6f; shape.radius = 0.004f;
        var renderer = flashObject.GetComponent<ParticleSystemRenderer>();
        if (flashMaterial == null) flashMaterial = CreateParticleMaterial();
        if (flashMaterial != null) renderer.sharedMaterial = flashMaterial;
        flashLight = flashObject.AddComponent<Light>();
        flashLight.type = LightType.Point; flashLight.color = new Color(1f, 0.94f, 0.78f);
        flashLight.intensity = 1.6f; flashLight.range = 0.9f; flashLight.shadows = LightShadows.None;
        flashLight.enabled = false;
        flashObject.SetActive(true);
    }

    private static Material CreateParticleMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        return shader != null ? new Material(shader) : null;
    }

    public void EjectShell(Transform player, Transform weapon, Vector3 shotDirection)
    {
        if (shellPrefab == null) return;
        Vector3 eject = player.right + Vector3.up * 0.15f;
        if (Vector3.Dot(eject, shotDirection) > 0f) eject -= shotDirection;
        eject.Normalize();
        Vector3 weaponPosition = weapon != null ? weapon.position : player.position + Vector3.up * 1.2f;
        Vector3 position = weaponPosition + player.right * 0.18f + Vector3.up * 0.08f;
        // AI활용코드: 탄피가 너무 작거나 바닥을 통과해 보이지 않는 문제를 보완했습니다.
        // 인스펙터 크기 배율, 중력·충돌체·연속 충돌을 설정하고 수명이 끝난 탄피는 풀에 반환합니다.
        GameObject casing = availableShells.Count > 0 ? availableShells.Pop() : Instantiate(shellPrefab);
        casing.transform.SetParent(null);
        casing.transform.SetPositionAndRotation(position, Random.rotation);
        casing.transform.localScale = shellPrefab.transform.localScale * casingScale;
        if (casing.GetComponent<Collider>() == null)
        {
            CapsuleCollider capsule = casing.AddComponent<CapsuleCollider>(); capsule.radius = 0.08f; capsule.height = 0.35f;
        }
        Rigidbody body = casing.GetComponent<Rigidbody>();
        if (body == null) body = casing.AddComponent<Rigidbody>();
        body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        body.useGravity = true; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        casing.SetActive(true);
        body.AddForce(eject * casingEjectionForce + Vector3.up * 0.25f, ForceMode.Impulse);
        body.AddTorque(Random.insideUnitSphere * 1.2f, ForceMode.Impulse);
        StartCoroutine(ReturnShellAfterDelay(casing, casingLifetime));
    }

    /// <summary>탄피를 일정 시간 보여준 뒤 물리 상태를 정리해 재사용 풀에 반환합니다.</summary>
    private IEnumerator ReturnShellAfterDelay(GameObject casing, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (casing == null) yield break;
        Rigidbody body = casing.GetComponent<Rigidbody>();
        if (body != null) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        casing.SetActive(false);
        casing.transform.SetParent(transform, false);
        availableShells.Push(casing);
    }

    /// <summary>피격 지점에 혈흔 및 표면 충돌 이펙트를 재생합니다.</summary>
    public void PlayHitEffects(Vector3 point, Vector3 normal, bool createBlood)
    {
        if (createBlood) CreateBlood(point, normal);
        if (impactEffect != null)
        {
            GameObject effect = Instantiate(impactEffect, point, Quaternion.LookRotation(normal));
            Destroy(effect, 2f);
        }
    }

    private void CreateBlood(Vector3 position, Vector3 surfaceNormal)
    {
        // AI활용코드: 좀비 피격을 눈으로 확인할 수 있도록 혈흔 파티클을 생성하고 재사용했습니다.
        GameObject blood = availableBloodEffects.Count > 0 ? availableBloodEffects.Pop() : CreateBloodEffect();
        Vector3 normal = surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : -transform.forward;
        blood.transform.SetPositionAndRotation(position + normal * 0.008f, Quaternion.LookRotation(normal));
        ParticleSystem particles = blood.GetComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        blood.SetActive(true);
        particles.Play();
        StartCoroutine(ReturnBloodAfterDelay(blood, bloodParticleLifetime + 0.2f));
    }

    private GameObject CreateBloodEffect()
    {
        var blood = new GameObject("PooledBloodImpact"); blood.SetActive(false);
        var particles = blood.AddComponent<ParticleSystem>(); var main = particles.main;
        main.loop = false; main.playOnAwake = false; main.duration = 0.08f;
        main.maxParticles = Mathf.Clamp(bloodParticleCount, 1, 24); main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = bloodGravity;
        main.startLifetime = new ParticleSystem.MinMaxCurve(bloodParticleLifetime * 0.55f, bloodParticleLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(bloodParticleSpeed * 0.35f, bloodParticleSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(bloodParticleSize * 0.55f, bloodParticleSize); main.startColor = bloodColor;
        var emission = particles.emission; emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(bloodParticleCount, 1, 24)) });
        var shape = particles.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 32f; shape.radius = 0.012f;
        var fade = new Gradient(); fade.SetKeys(new[] { new GradientColorKey(bloodColor, 0f), new GradientColorKey(bloodColor * 0.7f, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        var color = particles.colorOverLifetime; color.enabled = true; color.color = new ParticleSystem.MinMaxGradient(fade);
        var renderer = blood.GetComponent<ParticleSystemRenderer>();
        if (bloodMaterial == null) bloodMaterial = CreateParticleMaterial();
        if (bloodMaterial != null) renderer.sharedMaterial = bloodMaterial;
        main.stopAction = ParticleSystemStopAction.None;
        return blood;
    }

    private IEnumerator ReturnBloodAfterDelay(GameObject blood, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (blood == null) yield break;
        ParticleSystem particles = blood.GetComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        blood.SetActive(false);
        blood.transform.SetParent(transform, false);
        availableBloodEffects.Push(blood);
    }
}
