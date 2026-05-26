using UnityEngine;

[System.Serializable]
public class CarStats
{
    public float maxSpeed     = 12f;
    public float acceleration = 6f;
    public float nitroSpeed   = 0f;   // 0 = no nitro
    public float nitroDuration = 3f;
}

// Base component shared by PlayerCar and OpponentCar.
public class Car : MonoBehaviour
{
    [Header("Car Config")]
    public CarStats stats = new CarStats();

    protected float currentSpeed;
    protected float raceProgress;
    protected bool  isRacing;
    protected Vector3 startLocalPos;

    public float RaceProgress  => raceProgress;
    public float CurrentSpeed  => currentSpeed;

    protected virtual void Awake()
    {
        startLocalPos = transform.localPosition;
    }

    public virtual void StartRace()
    {
        isRacing = true;
    }

    public virtual void StopRace()
    {
        isRacing = false;
        StopAllCoroutines();
    }

    public virtual void ResetCar()
    {
        StopAllCoroutines();
        isRacing       = false;
        currentSpeed   = 0f;
        raceProgress   = 0f;
        transform.localPosition = startLocalPos;
    }

    // Call from subclass Update() to advance position along local X axis.
    protected void AdvancePosition()
    {
        transform.localPosition = startLocalPos + Vector3.forward * raceProgress;
    }
}
