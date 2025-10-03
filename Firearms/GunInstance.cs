// GunInstance.cs - NEW SCRIPT
using UnityEngine;
using UnityEngine.Pool;
using System.Collections;

public class GunInstance : MonoBehaviour
{
    // Configuration data, passed in from the ScriptableObject
    private GunScriptableObject gunData;
    private float lastShootTime;
    private ParticleSystem shootSystem;
    private ObjectPool<TrailRenderer> trailPool;

    // Call this right after spawning the gun
    public void Initialize(GunScriptableObject data)
    {
        gunData = data;
        shootSystem = GetComponentInChildren<ParticleSystem>();
        trailPool = new ObjectPool<TrailRenderer>(CreateTrail);
    }

    public void Shoot()
    {
        if (Time.time > gunData.shootConfig.fireRate + lastShootTime)
        {
            lastShootTime = Time.time;
            shootSystem.Play();
            Vector3 shootDirection = shootSystem.transform.forward;

            if (Physics.Raycast(
                shootSystem.transform.position,
                shootDirection,
                out RaycastHit hit,
                float.MaxValue,
                gunData.shootConfig.HitMask))
            {
                StartCoroutine(PlayTrail(shootSystem.transform.position, hit.point, hit));
            }
            else
            {
                StartCoroutine(PlayTrail(shootSystem.transform.position, shootSystem.transform.position + (shootDirection * gunData.trailConfig.missDistance), new RaycastHit()));
            }
        }
    }

    // Copy the PlayTrail and CreateTrail methods from GunScriptableObject into here
    // Make sure to replace references like 'trailConfig' with 'gunData.trailConfig'

    private IEnumerator PlayTrail(Vector3 startPoint, Vector3 endPoint, RaycastHit hit)
    {
        TrailRenderer instance = trailPool.Get();
        instance.gameObject.SetActive(true);
        instance.transform.position = startPoint;
        yield return null;

        instance.emitting = true;

        float distance = Vector3.Distance(startPoint, endPoint);
        float remainingDistance = distance;
        while (remainingDistance > 0)
        {
            instance.transform.position = Vector3.Lerp(
                startPoint,
                endPoint,
                Mathf.Clamp01(1 - (remainingDistance / distance))
                );
            remainingDistance -= gunData.trailConfig.simulationSpeed * Time.deltaTime;

            yield return null;
        }

        instance.transform.position = endPoint;

        // Handle impact logic here

        yield return new WaitForSeconds(gunData.trailConfig.duration);
        yield return null;
        instance.emitting = false;
        instance.gameObject.SetActive(false);
        trailPool.Release(instance);
    }

    private TrailRenderer CreateTrail()
    {
        GameObject instance = new GameObject("Bullet Trail");
        TrailRenderer trail = instance.AddComponent<TrailRenderer>();
        trail.colorGradient = gunData.trailConfig.color;
        trail.material = gunData.trailConfig.material;
        trail.widthCurve = gunData.trailConfig.widthCurve;
        trail.time = gunData.trailConfig.duration;
        trail.minVertexDistance = gunData.trailConfig.minVertexDistance;

        trail.emitting = false;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        return trail;
    }
}