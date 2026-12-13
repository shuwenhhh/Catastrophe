using UnityEngine;

public sealed partial class CatController
{
    // Pose time follows the flight rather than a fixed animation duration.
    // The physical controller remains the sole owner of world displacement.
    private void UpdateRefinedJumpPose()
    {
        if (!hasRefinedJump) return;
        if (jumpPreparing)
            jumpPosePhase = Mathf.Lerp(0f, .24f,
                (Time.time - jumpInputStartedAt) / JumpAnticipationDuration);
        else if (isJumping)
        {
            float elapsed = Time.time - jumpStartedAt;
            float desired;
            if (body.linearVelocity.y > 0f)
                desired = Mathf.Lerp(.24f, .50f,
                    1f - Mathf.Clamp01(body.linearVelocity.y / Mathf.Max(.01f, jumpLaunchSpeed)));
            else
                desired = Mathf.Lerp(.50f, .78f, Mathf.Clamp01(-body.linearVelocity.y / 2.4f));
            // Both paws leave the takeoff pose promptly, even on a held jump.
            desired = Mathf.Max(desired, Mathf.Lerp(.24f, .35f, elapsed / .12f));
            jumpPosePhase = Mathf.MoveTowards(jumpPosePhase,
                Mathf.Max(jumpPosePhase, desired), Time.deltaTime * 2.8f);
        }
        else if (!float.IsNegativeInfinity(jumpLandingAt))
            jumpPosePhase = Mathf.Lerp(.78f, 1f, (Time.time - jumpLandingAt) / .28f);
        else
            jumpPosePhase = 1f;
        animator.SetFloat("JumpPhase", jumpPosePhase);
    }
}
