using UnityEngine;
public class Songbird : MonoBehaviour
{
    public enum Mood
    {
        Idle,
        Perching,
        Foraging,
        Hopping,
        Flying,
        Landing,
        Alert,
        Fleeing,
        Hiding,
        Recovering
    }
    public Mood state;
    public int id;
    public Ranger ranger;
    public Vector3[] perches;
    public bool perched;
    public Transform model;
    public Vector3 Focus => transform.position + Vector3.up * .21f;
    public bool Visible => state != Mood.Hiding;
    Animation anim;
    AudioSource call;
    Vector3 home, target, from, via;
    bool escape, toPerch;
    float elapsed, duration, callAt;
    void Start()
    {
        home = transform.position;
        anim = model.GetComponentInChildren<Animation>();
        anim.wrapMode = WrapMode.Loop;
        call = GetComponent<AudioSource>();
        callAt = Time.time + Random.Range(2, 18);
        Enter(perched ? Mood.Perching : Mood.Idle, Random.Range(4, 10));
    }
    void Enter(Mood m, float seconds)
    {
        state = m;
        elapsed = 0;
        duration = seconds;
        model.gameObject.SetActive(Visible);
        if (!Visible)
            return;
        string clip = m == Mood.Flying || m == Mood.Fleeing || m == Mood.Landing ? "flap"
                      : m == Mood.Foraging                                       ? "attack"
                      : m == Mood.Alert                                          ? "sing1"
                                                                                 : "idle";
        anim.CrossFade("bird-skeleton|" + clip, .12f);
        anim["bird-skeleton|" + clip].speed = clip == "flap" ? 2.7f : 1;
    }
    bool Clear(Vector3 a, Vector3 b)
    {
        var d = b - a;
        return !Physics.SphereCast(a + Vector3.up * .23f, .135f, d.normalized, out _, d.magnitude, ~0,
                                   QueryTriggerInteraction.Ignore);
    }
    bool Ground(Vector3 p, out Vector3 q)
    {
        q = p;
        if (!Physics.Raycast(p + Vector3.up * 6, Vector3.down, out var h, 13) || h.point.y < .35f ||
            h.normal.y < .79f)
            return false;
        q = h.point + Vector3.up * .025f;
        return true;
    }
    void Fly(bool scared)
    {
        from = transform.position;
        for (int i = 0; i < 32; i++)
        {
            bool branch = i < 18 && (scared || !perched);
            var offset = Random.insideUnitCircle * 7;
            Vector3 q = branch && perches.Length > 0 ? perches[Random.Range(0, perches.Length)] : home;
            if (!branch && !Ground(home + new Vector3(offset.x, 0, offset.y), out q))
                continue;
            float len = Vector3.Distance(q, from);
            if (q.y < .15f || len < 2 || len > 23 ||
                Vector3.Distance(q, ranger.transform.position) < (scared ? 8 : 5))
                continue;
            via = Vector3.Lerp(from, q, .5f) + Vector3.up * Mathf.Min(4, len * .48f);
            if (!Clear(from, via) || !Clear(via, q))
                continue;
            escape = scared;
            target = q;
            toPerch = branch;
            Enter(scared ? Mood.Fleeing : Mood.Flying, (len + 1) / (scared ? 8 : 5));
            return;
        }
        Enter(Mood.Alert, .45f);
    }
    void Update()
    {
        if (Time.deltaTime <= 0)
            return;
        elapsed += Time.deltaTime;
        float u = Mathf.Clamp01(elapsed / duration),
              dist = Vector3.Distance(Focus, ranger.eye.transform.position);
        float near = ranger.stealth ? 2.3f : 4.15f + .41f * ranger.speed;
        bool flying = state == Mood.Flying || state == Mood.Fleeing;
        if (state == Mood.Hiding)
        {
            if (u >= 1 && dist > near + 2)
                Enter(Mood.Recovering, 2);
            return;
        }
        if (state == Mood.Hopping && dist < near * 1.55f)
        {
            transform.position = from;
        }
        if (!flying && state != Mood.Landing && state != Mood.Alert && dist < near * 1.55f)
            Enter(Mood.Alert, .48f);
        if (Time.time > callAt && !flying)
        {
            call.pitch = .69f + id * .067f;
            call.Play();
            callAt = Time.time + Random.Range(14, 32);
        }
        model.localRotation =
            Quaternion.Euler(state == Mood.Foraging ? 18 + 18 * Mathf.Sin(elapsed * 8) : 0, 0, 0);
        if (flying)
        {
            var next = u < .5f ? Vector3.Lerp(from, via, u * 2) : Vector3.Lerp(via, target, u * 2 - 1);
            var d = next - transform.position;
            if (d.sqrMagnitude > .00001f)
                transform.rotation =
                    Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 13);
            transform.position = next;
            if (u >= 1)
            {
                perched = toPerch;
                transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
                Enter(Mood.Landing, .38f);
            }
            return;
        }
        if (state == Mood.Alert)
            transform.rotation =
                Quaternion.Slerp(transform.rotation,
                                 Quaternion.LookRotation(Vector3.ProjectOnPlane(
                                     ranger.transform.position - transform.position, Vector3.up)),
                                 Time.deltaTime * 6);
        if (state == Mood.Hopping)
            transform.position = Vector3.Lerp(from, target, u) + Vector3.up * .15f * Mathf.Sin(u * Mathf.PI);
        if (u < 1)
            return;
        switch (state)
        {
        case Mood.Landing:
            Enter(escape ? Mood.Hiding : perched ? Mood.Perching : Mood.Idle, Random.Range(4, 8));
            break;
        case Mood.Alert:
            if (dist < near)
                Fly(true);
            else if (dist > near * 1.55f)
                Enter(Mood.Recovering, 1);
            break;
        case Mood.Recovering:
            Enter(perched ? Mood.Perching : Mood.Idle, 3);
            break;
        case Mood.Perching:
            Fly(false);
            break;
        case Mood.Idle:
            Enter(Mood.Foraging, Random.Range(2, 5));
            break;
        default:
            from = transform.position;
            transform.Rotate(0, Random.Range(-115, 115), 0);
            if (Random.value < .36f || !Ground(from + transform.forward * .6f, out target) ||
                Mathf.Abs(target.y - from.y) > .26f || !Clear(from, target))
                Fly(false);
            else
                Enter(state == Mood.Hopping ? Mood.Idle : Mood.Hopping, state == Mood.Hopping ? 3 : .45f);
            break;
        }
    }
}
