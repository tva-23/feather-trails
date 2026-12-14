using UnityEngine;
using UnityEngine.InputSystem;
[RequireComponent(typeof(CharacterController))]
public class Ranger : MonoBehaviour
{
    public Camera eye;
    public bool stealth, zoom;
    public float speed;
    float pitch, vertical;
    CharacterController motor;
    FieldBook book;
    void Awake()
    {
        motor = GetComponent<CharacterController>();
        book = GetComponent<FieldBook>();
    }
    void Update()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        if (!book.playing || k == null || m == null)
            return;
        zoom = m.rightButton.isPressed;
        eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, zoom ? 23 : 69, 1 - Mathf.Exp(-14 * Time.deltaTime));
        var look = m.delta.ReadValue() * (zoom ? .042f : .12f);
        transform.Rotate(0, look.x, 0);
        pitch = Mathf.Clamp(pitch - look.y, -82, 82);
        eye.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        stealth = k.ctrlKey.isPressed;
        if (!stealth && motor.height < 1.6f &&
            Physics.Raycast(transform.position + Vector3.up * 1.1f, Vector3.up, .75f))
            stealth = true;
        motor.height = stealth ? 1.08f : 1.78f;
        motor.center = Vector3.up * motor.height * .5f;
        eye.transform.localPosition = Vector3.Lerp(eye.transform.localPosition,
                                                   Vector3.up * (motor.height - .16f), Time.deltaTime * 14);
        Vector3 dir = transform.forward * ((k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)) +
                      transform.right * ((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0));
        Step(dir.normalized * (stealth ? 1.35f : k.shiftKey.isPressed ? 6.6f : 3.65f));
        if (m.leftButton.wasPressedThisFrame)
            book.Snap();
    }
    public void Step(Vector3 velocity)
    {
        var p = transform.position;
        if (new Vector2(p.x, p.z).magnitude > 41 && Vector3.Dot(p, velocity) > 0)
            velocity = Vector3.ProjectOnPlane(velocity, new Vector3(p.x, 0, p.z).normalized);
        var ahead = p + velocity.normalized * .38f;
        if (Physics.Raycast(ahead + Vector3.up * .62f, Vector3.down, out var hit, 3) && hit.point.y < .11f &&
            hit.point.y < p.y)
            velocity = Vector3.zero;
        vertical = motor.isGrounded ? -2 : Mathf.Max(-30, vertical - 22 * Time.deltaTime);
        motor.Move((velocity + Vector3.up * vertical) * Time.deltaTime);
        speed = new Vector2(motor.velocity.x, motor.velocity.z).magnitude;
    }
}
