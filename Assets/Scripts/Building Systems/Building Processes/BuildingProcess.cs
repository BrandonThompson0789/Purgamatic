using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class BuildingProcess : MonoBehaviour
{
    public enum ProcessState
    {
        ignored,
        idle,
        running,
        paused,
        completed,
        failed
    }
    public ProcessState state = ProcessState.ignored;
    public float progressNormalized = 0f;
    public float duration = 0f;
    public float startTime = 0f;
    public float endTime = 0f;

    public abstract void execute();
    public abstract void pause();
    public abstract float getProgressNormalized();
    public abstract void setState(ProcessState state);
    public abstract void onGridUpdate(Building building);
}
