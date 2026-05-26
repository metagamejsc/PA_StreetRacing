using UnityEngine;
using System.Collections;

public class OpponentCar : Car
{
    [Header("Nitro Timing")]
    [Tooltip("Seconds after race start before opponent activates nitro")]
    public float nitroDelay = 2f;

    [Header("VFX (optional)")]
    public TrailRenderer nitroParticles;

    private bool isNitroActive;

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
        if (stats.nitroSpeed > 0)
            StartCoroutine(NitroRoutine());
    }

    private IEnumerator NitroRoutine()
    {
        yield return new WaitForSeconds(nitroDelay);
        ActivateNitro();
    }

    public void ActivateNitro()
    {
        isNitroActive = true;
        if (nitroParticles != null) nitroParticles.emitting = true;
        GameManager.Instance.OnOpponentNitroActivated();
    }

    public override void ResetCar()
    {
        base.ResetCar();
        isNitroActive = false;
        if (nitroParticles != null) nitroParticles.emitting = false;
    }
}
