using UnityEngine;
using System.Collections;

public class PlayerCar : Car
{
    [Header("VFX (optional)")]
    public TrailRenderer nitroParticles;

    private bool isNitroActive;
    private bool isUpgraded;

    void Update()
    {
        if (!isRacing) return;

        float targetSpeed = isNitroActive ? stats.nitroSpeed : stats.maxSpeed;
        currentSpeed  = Mathf.MoveTowards(currentSpeed, targetSpeed, stats.acceleration * Time.deltaTime);
        raceProgress += currentSpeed * Time.deltaTime;
        AdvancePosition();
    }

    public override void StartRace()
    {
        base.StartRace();
        if (isUpgraded && stats.nitroSpeed > 0)
            StartCoroutine(AutoNitroRoutine());
    }

    // After upgrade the car self-activates nitro at 1.5 s into the race.
    private IEnumerator AutoNitroRoutine()
    {
        yield return new WaitForSeconds(1.5f);
        ActivateNitro();
    }

    public void ActivateNitro()
    {
        isNitroActive = true;
        if (nitroParticles != null) nitroParticles.emitting = true;
        GameManager.Instance.OnPlayerNitroActivated();
    }

    public void ApplyUpgrade(CarStats newStats)
    {
        stats      = newStats;
        isUpgraded = true;
    }

    public override void ResetCar()
    {
        base.ResetCar();
        isNitroActive = false;
        if (nitroParticles != null) nitroParticles.emitting = false;
    }
}
