using UnityEngine;

public class TestAnimTrigger : MonoBehaviour
{
    public Animator animator;

    [Header("Triggers")]
    public string idleTrigger = "Idle_Base";
    public string turnTrigger = "Turn";
    public string seatTrigger = "Seat";

    void Reset()
    {
        animator = GetComponent<Animator>();
    }

#if UNITY_EDITOR
    [ContextMenu("Play Idle")]
    void PlayIdle() => animator.Play(idleTrigger);

    [ContextMenu("Trigger Turn")]
    void TriggerTurn() => animator.SetTrigger(turnTrigger);

    [ContextMenu("Trigger Seat")]
    void TriggerSeat() => animator.SetTrigger(seatTrigger);
#endif
}

