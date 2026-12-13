using UnityEngine;

public struct DuelCommand
{
    public int move;
    public bool jump, attack, crouch, guard, testHit;
}

public class DuelInput : MonoBehaviour
{
    public bool computer;
    private DuelCommand held;
    private float nextDecision;
    private bool waitingForAirAttack;

    public DuelCommand Read(DuelFighter self)
    {
        if (!computer)
        {
            return new DuelCommand
            {
                move = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
                jump = Input.GetKeyDown(KeyCode.W),
                attack = Input.GetKeyDown(KeyCode.Space),
                guard = Input.GetKey(KeyCode.S),
                crouch = Input.GetKey(KeyCode.LeftControl),
                testHit = Input.GetKeyDown(KeyCode.H)
            };
        }

        if (waitingForAirAttack && self.Airborne && self.JumpProgress >= 0.32f)
        {
            waitingForAirAttack = false;
            DuelCommand followUp = held;
            followUp.attack = true;
            return followUp;
        }
        if (Time.time < nextDecision) return held;
        nextDecision = Time.time + Random.Range(0.24f, 0.40f);
        held = new DuelCommand();
        if (self.Airborne || self.Busy) return held;

        waitingForAirAttack = false;
        DuelFighter rival = self.opponent;
        float gap = Mathf.Abs(self.transform.position.x - rival.transform.position.x);
        int toward = self.Facing;
        if (gap > 1.45f)
        {
            held.move = toward;
            return held;
        }

        if (rival.IsSwinging && Random.value < 0.65f)
        {
            held.guard = true;
            held.crouch = rival.IsLowAttack;
            return held;
        }

        DuelCommand press = held;
        switch (Random.Range(0, 8))
        {
            case 0: press.move = held.move = -toward; break;
            case 1: press.guard = held.guard = true; break;
            case 2: press.crouch = held.crouch = true; break;
            case 3: press.crouch = held.crouch = true; press.guard = held.guard = true; break;
            case 4:
                press.jump = true; press.move = held.move = toward;
                waitingForAirAttack = true; break;
            case 5: press.crouch = true; press.attack = true; break;
            default: press.attack = true; break;
        }
        return press;
    }
}
