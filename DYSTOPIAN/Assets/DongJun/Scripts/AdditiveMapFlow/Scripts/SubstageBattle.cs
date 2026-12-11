using System;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[RequireComponent(typeof(AdditiveMapSection))]
public sealed class SubstageBattle : MonoBehaviour
{
    [Header("Encounter boundary")]
    [SerializeField] private BoxCollider[] barriers = Array.Empty<BoxCollider>();
    [SerializeField] private BoxCollider cameraFrame;
    [Header("Preparation")]
    [SerializeField] private BoxCollider preparationGate;
    [SerializeField, Min(0)] private int countdownSeconds = 3;
    [SerializeField] private UnityEvent onBattleStarted = new UnityEvent();
    [SerializeField] private UnityEvent onBattleCleared = new UnityEvent();

    private AdditiveMapSection section;
    private AdditiveMapFlow flow;
    private SideViewCameraFollow cameraController;
    private PlayerController lockedPlayer;
    private float countdownRemaining;
    private int lastCount;

    public static SubstageBattle Active { get; private set; }
    public AdditiveMapSection Section => section;
    public bool IsPreparing { get; private set; }
    public bool IsWaitingForEntry { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsEncounterActive => Active == this;
    public bool IsCleared => flow != null && section != null && flow.HasClearedSection(section.routeIndex);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActive() => Active = null;

    private void Awake()
    {
        section = GetComponent<AdditiveMapSection>();
        flow = FindFirstObjectByType<AdditiveMapFlow>();
        cameraController = FindFirstObjectByType<SideViewCameraFollow>();
        SetBarriersClosed(false);
        SetGateClosed(preparationGate, isActiveAndEnabled && !IsCleared);
    }

    private void OnEnable()
    {
        if (section != null) SetGateClosed(preparationGate, !IsCleared);
    }

    private void OnTriggerEnter(Collider other) => TryProgress(other);
    private void OnTriggerStay(Collider other) => TryProgress(other);

    private void TryProgress(Collider other)
    {
        if (!isActiveAndEnabled || IsCleared || flow == null || !flow.IsReady || flow.IsBusy) return;
        if (flow.CurrentSection != section || other.GetComponent<PlayerController>() != flow.Player) return;
        if (!IsEncounterActive)
        {
            if (HasFullyEntered(other.bounds)) BeginPreparation();
        }
        else if (IsWaitingForEntry && IsPastPreparationGate(other.bounds)) BeginBattle();
    }

    private void Update()
    {
        if (!IsEncounterActive) return;
        if (flow == null || flow.CurrentIndex != section.routeIndex) { CancelBattle(); return; }
        if (!IsPreparing) return;
        countdownRemaining = Mathf.Max(0f, countdownRemaining - Time.deltaTime);
        int count = Mathf.CeilToInt(countdownRemaining);
        if (count > 0 && count != lastCount) PrintCount(count);
        if (countdownRemaining <= 0f) FinishPreparation();
    }

    [ContextMenu("Begin Preparation")]
    public void BeginPreparation()
    {
        if (!CanStartEncounter()) return;
        var playerBody = flow.Player.GetComponent<CharacterController>();
        if (playerBody == null || !HasFullyEntered(playerBody.bounds)) return;
        Active = this;
        IsPreparing = true;
        SetBarriersClosed(true);
        SetGateClosed(preparationGate, true);
        cameraController.SetConfinement(cameraFrame);
        lockedPlayer = flow.Player;
        lockedPlayer.AcquireControlLock(this);
        countdownRemaining = Mathf.Max(0, countdownSeconds);
        lastCount = -1;
        if (countdownRemaining > 0f) PrintCount(countdownSeconds);
        else FinishPreparation();
    }

    private bool CanStartEncounter()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || IsEncounterActive || IsCleared) return false;
        if (flow == null || !flow.IsReady || flow.CurrentSection != section || Active != null) return false;
        if (cameraFrame != null && cameraController != null && barriers.Length >= 2) return true;
        Debug.LogError("[SubstageBattle] Assign the camera frame and both encounter barriers.", this);
        return false;
    }

    private void PrintCount(int count)
    {
        lastCount = count;
        Debug.Log("[SubstageBattle] " + gameObject.scene.name + " : " + count, this);
    }

    private void FinishPreparation()
    {
        IsPreparing = false;
        IsWaitingForEntry = true;
        ReleasePlayerControl();
        SetGateClosed(preparationGate, false);
        Debug.Log("[SubstageBattle] " + gameObject.scene.name + " : Ready. Entrance opened.", this);
    }

    [ContextMenu("Begin Battle")]
    public void BeginBattle()
    {
        // Calling this during countdown must not skip preparation.
        if (!IsWaitingForEntry || !isActiveAndEnabled || IsCleared || flow == null) return;
        var playerBody = flow.Player.GetComponent<CharacterController>();
        if (playerBody == null || !IsPastPreparationGate(playerBody.bounds)) return;
        IsWaitingForEntry = false;
        IsRunning = true;
        // The preparation entrance and camera bounds stay as set by preparation.
        onBattleStarted.Invoke();
    }

    [ContextMenu("Complete Battle")]
    public void CompleteBattle()
    {
        if (!IsEncounterActive) return;
        flow.ClearSection(section.routeIndex);
        ReleaseLocks();
        onBattleCleared.Invoke();
    }

    [ContextMenu("Cancel Battle")]
    public void CancelBattle()
    {
        if (IsEncounterActive) ReleaseLocks();
    }

    private void OnDisable()
    {
        CancelBattle();
        SetGateClosed(preparationGate, false);
    }

    private void ReleaseLocks()
    {
        IsPreparing = IsWaitingForEntry = IsRunning = false;
        countdownRemaining = 0f;
        if (Active == this) Active = null;
        ReleasePlayerControl();
        SetBarriersClosed(false);
        SetGateClosed(preparationGate, false);
        if (cameraController != null) cameraController.ClearConfinement(cameraFrame);
    }

    private void ReleasePlayerControl()
    {
        if (lockedPlayer != null) lockedPlayer.ReleaseControlLock(this);
        lockedPlayer = null;
    }

    private void SetBarriersClosed(bool closed)
    {
        foreach (var barrier in barriers) SetGateClosed(barrier, closed);
    }

    private static void SetGateClosed(BoxCollider gate, bool closed)
    {
        if (gate == null) return;
        gate.enabled = closed;
        var visual = gate.GetComponent<Renderer>();
        if (visual != null) visual.enabled = closed;
    }

    private bool IsPastPreparationGate(Bounds player)
    {
        if (preparationGate == null) return true;
        Vector3 roomCenter = cameraFrame.transform.TransformPoint(cameraFrame.center);
        return IsPastGate(preparationGate, player, roomCenter);
    }

    private bool HasFullyEntered(Bounds player)
    {
        if (cameraFrame == null) return false;
        Vector3 roomCenter = cameraFrame.transform.TransformPoint(cameraFrame.center);
        foreach (var barrier in barriers)
            if (barrier != null && !IsPastGate(barrier, player, roomCenter)) return false;
        return true;
    }

    private static bool IsPastGate(BoxCollider gate, Bounds player, Vector3 inside)
    {
        Vector3 size = Vector3.Scale(gate.size, gate.transform.lossyScale);
        Vector3 normal = gate.transform.right;
        float thickness = Mathf.Abs(size.x);
        if (Mathf.Abs(size.y) < thickness) { normal = gate.transform.up; thickness = Mathf.Abs(size.y); }
        if (Mathf.Abs(size.z) < thickness) { normal = gate.transform.forward; thickness = Mathf.Abs(size.z); }
        Vector3 point = gate.transform.TransformPoint(gate.center);
        if (Vector3.Dot(inside - point, normal) < 0f) normal = -normal;
        float radius = Vector3.Dot(player.extents, new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z)));
        return Vector3.Dot(player.center - point, normal) >= radius + thickness * 0.5f + 0.05f;
    }
}
