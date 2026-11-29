using UnityEngine;
using System;

public class DashThroughWall : MonoBehaviour
{
    private PlayerController player;
    public Collider wallCollider;
    private bool isIgnoringPlayer = false;
    private bool hasTriggeredThrough = false;

    public event Action<DashThroughWall> OnThrough;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
         player = MapManager.Instance.player.GetComponent<PlayerController>();
    }

    private void FixedUpdate()
    {
        if (player == null || player.col == null) return;

        bool isDashing = player.currentState is DashState;

        if (isDashing && !isIgnoringPlayer)
        {
            SetIgnoreCollision(true);
        }
        if (isIgnoringPlayer && !hasTriggeredThrough)
        {
            if (wallCollider.bounds.Intersects(player.col.bounds))
            {
                hasTriggeredThrough = true;
                OnThrough?.Invoke(this);
            }
        }

        if (!isDashing && isIgnoringPlayer)
        {
            if (!wallCollider.bounds.Intersects(player.col.bounds))
            {
                SetIgnoreCollision(false);
                hasTriggeredThrough = false;
            }
        }
    }

    private void SetIgnoreCollision(bool ignore)
    {
        Physics.IgnoreCollision(wallCollider, player.col, ignore);
        isIgnoringPlayer = ignore;
    }

    private void OnDisable()
    {
        if (isIgnoringPlayer && player != null && player.col != null && wallCollider != null)
        {
            SetIgnoreCollision(false);
        }
        hasTriggeredThrough = false;
    }
}
