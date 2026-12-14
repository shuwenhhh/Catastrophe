using UnityEngine;

/// <summary>
/// Procedural secondary motion for the rigged kitten's jump. The authored jump
/// clip only moves the limbs, so the torso used to travel as a level, rigid
/// block. This layer adds the missing weight: a crouch before takeoff, a
/// nose-up launch, a nose-down descent, a stretch along the flight path, a
/// springy landing squash, and a tail and head that lag behind the body.
/// It is visual only: physics, colliders and jump heights are untouched.
/// </summary>
[DefaultExecutionOrder(200)]
public sealed class CatJumpFeel : MonoBehaviour
{
    [Header("Body")]
    [SerializeField] private float launchPitch = 30f;
    [SerializeField] private float descentPitch = 20f;
    [SerializeField] private float crouchSquash = .16f;
    [SerializeField] private float airStretch = .12f;
    [SerializeField] private float landingSquash = .18f;
    [SerializeField] private float fullEffectSpeed = 4.2f;

    [Header("Followers")]
    [SerializeField] private float tailLag = 34f;
    [SerializeField] private float headCounter = .45f;

    // Distance from the visual origin down to the paws, in the cat root's units.
    [SerializeField] private float pawDepth = .26f;

    private CatController cat;
    private Rigidbody body;
    private Vector3 basePosition, baseScale;
    private Quaternion baseRotation;
    private float pitch, pitchVelocity;
    private float squash, squashVelocity;      // > 0 flattens, < 0 stretches
    private float tail, tailVelocity;
    private float seenLandingAt = float.NegativeInfinity;
    private float lastAirSpeedY;
    private Transform head;
    private Transform[] tailBones = System.Array.Empty<Transform>();
    private Quaternion headWritten, headSource;
    private Quaternion[] tailWritten, tailSource;

    public void Initialize(CatController owner)
    {
        cat = owner;
        body = owner.GetComponent<Rigidbody>();
        basePosition = transform.localPosition;
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;
        var found = new System.Collections.Generic.List<Transform>();
        foreach (Transform bone in GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "Head") head = bone;
            else if (bone.name.StartsWith("Tail_")) found.Add(bone);
        }
        found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        tailBones = found.ToArray();
        tailWritten = new Quaternion[tailBones.Length];
        tailSource = new Quaternion[tailBones.Length];
    }

    private void OnDisable()
    {
        if (!cat) return;
        transform.localPosition = basePosition;
        transform.localScale = baseScale;
        transform.localRotation = baseRotation;
    }

    private void LateUpdate()
    {
        if (!cat || !body) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 velocity = body.linearVelocity;
        float planar = new Vector2(velocity.x, velocity.z).magnitude;
        bool preparing = cat.IsJumpPreparing;
        bool airborne = (cat.IsJumping && !preparing) || (!cat.IsHidden && velocity.y < -1.2f);
        float rise = Mathf.Clamp(velocity.y / fullEffectSpeed, -1f, 1f);

        float targetPitch = 0f, targetSquash = 0f, targetTail = 0f;
        if (preparing)
        {
            // Load the hindquarters: body sinks and the nose lifts slightly.
            targetSquash = crouchSquash;
            targetPitch = -5f;
            targetTail = tailLag * .35f;
        }
        else if (airborne)
        {
            // A standing hop leans less than a travelling leap.
            float lean = Mathf.Lerp(.5f, 1f, Mathf.Clamp01(planar / 1.2f));
            targetPitch = rise > 0f ? -launchPitch * rise * lean : descentPitch * -rise * lean;
            targetSquash = -airStretch * Mathf.Abs(rise);
            // The tail trails the motion: pressed back on the way up, lifted on the way down.
            targetTail = -tailLag * rise;
            lastAirSpeedY = velocity.y;
        }

        if (cat.LastJumpLandingAt != seenLandingAt)
        {
            seenLandingAt = cat.LastJumpLandingAt;
            if (!float.IsNegativeInfinity(seenLandingAt))
            {
                // Kick the springs with the impact so harder landings sink further.
                float impact = Mathf.Clamp01(-lastAirSpeedY / 6f);
                squashVelocity += landingSquash * Mathf.Lerp(12f, 30f, impact);
                pitchVelocity += Mathf.Lerp(30f, 95f, impact);
                tailVelocity += tailLag * Mathf.Lerp(3f, 7f, impact);
                lastAirSpeedY = 0f;
            }
        }

        pitch = Spring(pitch, targetPitch, ref pitchVelocity, airborne ? 150f : 210f, airborne ? 20f : 19f, dt);
        squash = Spring(squash, targetSquash, ref squashVelocity, preparing ? 520f : 300f, preparing ? 40f : 19f, dt);
        tail = Spring(tail, targetTail, ref tailVelocity, 95f, 11f, dt);
        squash = Mathf.Clamp(squash, -.3f, .4f);

        Vector3 scale = squash >= 0f
            ? new Vector3(1f + squash * .5f, 1f - squash, 1f + squash * .5f)
            : new Vector3(1f + squash * .35f, 1f + squash * .35f, 1f - squash);
        transform.localScale = Vector3.Scale(baseScale, scale);
        transform.localRotation = baseRotation * Quaternion.Euler(pitch, 0f, 0f);
        // Squash toward the paws so a crouch or landing never lifts the feet.
        Vector3 position = basePosition;
        if (squash > 0f) position.y -= pawDepth * squash;
        transform.localPosition = position;

        Vector3 right = cat.transform.right;
        if (head) Offset(head, ref headWritten, ref headSource, Quaternion.AngleAxis(-pitch * headCounter, right));
        for (int i = 0; i < tailBones.Length; i++)
            Offset(tailBones[i], ref tailWritten[i], ref tailSource[i],
                Quaternion.AngleAxis(tail * (i == 0 ? .5f : .3f), right));
    }

    // Semi-implicit spring: stable at low frame rates, slightly underdamped for life.
    private static float Spring(float value, float target, ref float velocity, float stiffness, float damping, float dt)
    {
        dt = Mathf.Min(dt, 1f / 30f);
        velocity += (-stiffness * (value - target) - damping * velocity) * dt;
        return value + velocity * dt;
    }

    // Adds a world-space offset on top of the animated pose. Bones a clip does
    // not key keep last frame's value, so undo our own write before re-applying.
    private static void Offset(Transform bone, ref Quaternion written, ref Quaternion source, Quaternion worldOffset)
    {
        Quaternion animated = Quaternion.Angle(bone.localRotation, written) < .01f ? source : bone.localRotation;
        source = animated;
        bone.localRotation = animated;
        bone.rotation = worldOffset * bone.rotation;
        written = bone.localRotation;
    }
}

