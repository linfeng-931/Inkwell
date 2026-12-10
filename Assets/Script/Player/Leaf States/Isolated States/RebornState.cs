using UnityEngine;

public class RebornState : PlayerState
{
    private float startTime;
    private bool startAni;
    private const float Timeout = 5f;

    public RebornState(PlayerController manager) : base(manager) { }

    public override void Enter()
    {
        base.Enter();

        startTime = Time.unscaledTime;
        startAni = false;

        manager.rig.linearVelocity = Vector3.zero;
        manager.isPlayerInputEnabled = false;
        manager.canTurn = false;

        manager.loadout.HidePlayer();
        manager.loadout.SetWeaponVisible(false);
    }

    public override void Update()
    {
        base.Update();

        float elapsed = Time.unscaledTime - startTime;

        if (!startAni)
        {
            startAni = true;
            manager.playerFace2.SetActive(true);
            manager.animator2.Play(PlayerAnimateHash.Reborn, 0, 0f);
            return;
        }

        AnimatorStateInfo stateInfo = manager.animator2.GetCurrentAnimatorStateInfo(0);
        if ((stateInfo.shortNameHash == PlayerAnimateHash.Reborn && stateInfo.normalizedTime >= 1.0f)
            || elapsed > Timeout)
        {
            manager.TransitionToState<IdleState>();
        }
    }

    public override void Exit()
    {
        base.Exit();

        manager.loadout.ShowPlayer();
        manager.loadout.SetWeaponVisible(true);

        manager.playerFace2.SetActive(false);

        manager.isPlayerInputEnabled = true;
        manager.canTurn = true;
    }
}
