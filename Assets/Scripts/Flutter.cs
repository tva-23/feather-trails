using UnityEngine;
public class Flutter : MonoBehaviour
{
    Vector3 center, goal;
    float phase, change;
    void Start()
    {
        center = goal = transform.position;
        phase = Random.value * 6;
        var a = GetComponentInChildren<Animation>();
        a.wrapMode = WrapMode.Loop;
        a.Play("Armature|Flying");
        a["Armature|Flying"].speed = 2;
    }
    void Update()
    {
        if (Time.time >= change)
        {
            change = Time.time + Random.Range(.9f, 2.4f);
            goal = center + new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(-.15f, .4f),
                                        Random.Range(-1.3f, 1.3f));
        }
        var d = goal + Vector3.up * .15f * Mathf.Sin(6 * Time.time + phase) - transform.position;
        transform.position += Vector3.ClampMagnitude(d, 1) * Time.deltaTime * 1.55f;
        d.y = 0;
        if (d.sqrMagnitude > .001f)
            transform.rotation =
                Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 4 * Time.deltaTime);
    }
}
