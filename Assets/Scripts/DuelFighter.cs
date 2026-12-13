using UnityEngine;

[RequireComponent(typeof(DuelInput))]
public class DuelFighter : MonoBehaviour
{
    public DuelFighter opponent;
    public Transform rig;
    public BoxCollider blade, hurtbox;
    public Transform shoulder, elbow, backShoulder, backElbow;
    public Transform frontLeg, frontKnee, rearLeg, rearKnee;
    public string lastContact = "Ready";
    public int hitsReceived;

    private enum Strike { None, Standing, Low, Air }
    private Strike strike;
    private DuelInput controls;
    private float groundY, jumpTime, swingTime, hitTime, blockFlash, walkPhase;
    private bool airborne, crouching, guarding, contactSpent;
    private Vector3 rigRest;
    private const float JumpDuration = 0.58f;
    public bool Airborne => airborne;
    public float JumpProgress => jumpTime / JumpDuration;
    public bool IsSwinging => strike != Strike.None;
    public bool IsLowAttack => strike == Strike.Low;
    public bool Busy => hitTime > 0f || IsSwinging;
    public int Facing { get; private set; }

    private void Start()
    {
        if (!opponent || !rig || !blade || !hurtbox || !shoulder || !elbow ||
            !backShoulder || !backElbow || !frontLeg || !frontKnee || !rearLeg || !rearKnee)
        {
            Debug.LogError("Connect opponent, rig, colliders and eight joints.", this);
            enabled = false;
            return;
        }
        controls = GetComponent<DuelInput>();
        groundY = transform.position.y;
        rigRest = rig.localPosition;
        Facing = transform.position.x < opponent.transform.position.x ? 1 : -1;
        transform.rotation = Quaternion.Euler(0f, Facing == 1 ? 0f : 180f, 0f);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        DuelCommand input = controls.Read(this);
        if (input.testHit) ReceiveHit();
        hitTime = Mathf.Max(0f, hitTime - dt);
        blockFlash = Mathf.Max(0f, blockFlash - dt);

        if (!Busy)
        {
            crouching = !airborne && input.crouch;
            guarding = !airborne && input.guard;
            if (input.jump && !airborne && !guarding && !crouching)
            {
                airborne = true;
                jumpTime = 0f;
            }
            if (input.attack && !guarding)
            {
                strike = airborne ? Strike.Air : crouching ? Strike.Low : Strike.Standing;
                swingTime = 0f;
                contactSpent = false;
            }
        }

        Vector3 position = transform.position;
        float oldX = position.x;
        if (hitTime <= 0f && !guarding && !crouching && (airborne || !IsSwinging))
        {
            float speed = input.move == Facing ? 2.5f : 1.7f;
            if (airborne) speed *= 0.75f;
            float desired = position.x + input.move * speed * dt;
            float boundary = opponent.transform.position.x - Facing * 0.52f;
            desired = Facing > 0 ? Mathf.Min(desired, boundary) : Mathf.Max(desired, boundary);
            position.x = Mathf.Clamp(desired, -3.5f, 3.5f);
        }
        if (airborne)
        {
            jumpTime += dt;
            float t = Mathf.Clamp01(JumpProgress);
            position.y = groundY + 4f * 0.65f * t * (1f - t);
            if (t >= 1f)
            {
                airborne = false;
                if (strike == Strike.Air) strike = Strike.None;
            }
        }
        transform.position = position;
        if (IsSwinging)
        {
            swingTime += dt;
            if (swingTime >= 0.45f) strike = Strike.None;
        }
        UpdatePose((position.x - oldX) * Facing);
    }

    private void UpdatePose(float forwardStep)
    {
        walkPhase += forwardStep * 5f;
        float step = Mathf.Abs(forwardStep) > 0.00001f ? Mathf.Sin(walkPhase) : 0f;
        float upper = -25f + 2f * Mathf.Sin(Time.time * 2.3f);
        float lower = forwardStep < 0f ? 82f : 70f;
        float leg = 32f + 14f * step, knee = -50f - 10f * step;
        float rear = -12f - 14f * step, rearBend = -15f + 8f * step;
        float bodyDrop = 0f;
        if (crouching)
        {
            bodyDrop = 0.25f;
            leg = 65f; knee = -106f; rear = -56f; rearBend = 12f;
            upper = -38f; lower = 62f;
        }
        if (airborne)
        {
            leg = 58f; knee = -90f; rear = -20f; rearBend = -48f;
            upper = -35f; lower = 80f;
        }
        if (guarding)
        {
            upper = crouching ? -60f : -8f;
            lower = crouching ? 102f : 92f;
            if (blockFlash > 0f) upper += 14f;
        }
        if (IsSwinging)
        {
            float wind = Mathf.SmoothStep(0f, 1f, swingTime / 0.12f);
            float reach = Mathf.SmoothStep(0f, 1f, (swingTime - 0.12f) / 0.09f);
            float recover = Mathf.SmoothStep(0f, 1f, (swingTime - 0.29f) / 0.16f);
            float aim = strike == Strike.Air ? -38f : strike == Strike.Low ? -18f : 0f;
            float raised = Mathf.Lerp(upper, 8f, wind);
            float folded = Mathf.Lerp(lower, 95f, wind);
            upper = Mathf.Lerp(Mathf.Lerp(raised, aim, reach), upper, recover);
            lower = Mathf.Lerp(Mathf.Lerp(folded, 0f, reach), lower, recover);
        }
        if (hitTime > 0f) { upper = -72f; lower = 110f; }
        rig.localPosition = rigRest + Vector3.down * bodyDrop;
        SetAngle(shoulder, upper); SetAngle(elbow, lower);
        SetAngle(backShoulder, guarding ? -48f : -125f - 6f * step);
        SetAngle(backElbow, guarding ? 108f : 80f);
        SetAngle(frontLeg, leg); SetAngle(frontKnee, knee);
        SetAngle(rearLeg, rear); SetAngle(rearKnee, rearBend);
        float height = crouching ? 1.60f : 1.86f;
        hurtbox.size = new Vector3(0.46f, height, 0.65f);
        hurtbox.center = Vector3.up * (height * 0.5f);
    }

    private static void SetAngle(Transform joint, float degrees)
    {
        joint.localRotation = Quaternion.Euler(0f, 0f, degrees);
    }

    private void LateUpdate()
    {
        if (!IsSwinging || contactSpent || swingTime < 0.18f || swingTime > 0.29f) return;
        BoxCollider body = opponent.hurtbox;
        if (!body || !opponent.enabled) return;
        bool overlaps = Physics.ComputePenetration(
            blade, blade.transform.position, blade.transform.rotation,
            body, body.transform.position, body.transform.rotation, out _, out _);
        if (!overlaps) return;
        contactSpent = true;
        bool blocked = opponent.guarding && (IsLowAttack == opponent.crouching);
        if (blocked)
        {
            opponent.blockFlash = 0.12f;
            opponent.lastContact = "Block";
        }
        else opponent.ReceiveHit();
    }

    private void ReceiveHit()
    {
        hitsReceived++;
        lastContact = "Hit";
        hitTime = 0.25f;
        strike = Strike.None;
        guarding = false;
        crouching = false;
    }
}
