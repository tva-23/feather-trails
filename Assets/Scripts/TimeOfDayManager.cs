using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class TimeOfDayManager : MonoBehaviour
{
    public Light sun;
    public Light lantern;
    public Volume atmosphere;
    public FieldBook journal;
    public Material sunsetSky;
    [Range(3, 5)]
    public float seconds = 4;
    [Header("Sunset overrides • daylight uses the scene lights")]
    public Vector3 sunsetAngles = new Vector3(19, -103, 0);
    public Color goldenLight = new Color(1, .59f, .27f);
    public float sunsetIntensity = .94f;
    public float sunsetLantern = 18;
    public Color sunsetFog = new Color(.99f, .66f, .48f);
    public float sunsetDensity = .024f;
    public bool Sunset { get; private set; }
    const string Setting = "FeatherTrails.Sunset";
    Material day, sky;
    ColorAdjustments grade;
    Vector3 angles;
    Color direct, fog, zenith, horizon, ground;
    float power, localPower, density, phase, nextAmbient;

    void Awake()
    {
        day = RenderSettings.skybox;
        sky = new Material(day);
        RenderSettings.skybox = sky;
        angles = sun.transform.eulerAngles;
        direct = sun.color;
        power = sun.intensity;
        localPower = lantern.intensity;
        fog = RenderSettings.fogColor;
        density = RenderSettings.fogDensity;
        zenith = RenderSettings.ambientSkyColor;
        horizon = RenderSettings.ambientEquatorColor;
        ground = RenderSettings.ambientGroundColor;
        atmosphere.profile.TryGet(out grade);
        Sunset = PlayerPrefs.GetInt(Setting, 0) == 1;
        phase = Sunset ? 1 : 0;
        Apply(phase);
    }

    public void Select(bool sunset)
    {
        if (Sunset == sunset)
            return;
        Sunset = sunset;
        PlayerPrefs.SetInt(Setting, sunset ? 1 : 0);
        PlayerPrefs.Save();
    }

    void Update()
    {
        if (journal.playing && Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            Select(!Sunset);
        float target = Sunset ? 1 : 0;
        if (phase == target)
            return;
        phase = Mathf.MoveTowards(phase, target, Time.unscaledDeltaTime / Mathf.Max(.1f, seconds));
        Apply(Mathf.SmoothStep(0, 1, phase));
    }

    void Apply(float t)
    {
        sun.transform.rotation = Quaternion.Euler(Mathf.LerpAngle(angles.x, sunsetAngles.x, t),
                                                  Mathf.LerpAngle(angles.y, sunsetAngles.y, t),
                                                  Mathf.LerpAngle(angles.z, sunsetAngles.z, t));
        sun.color = Color.Lerp(direct, goldenLight, t);
        sun.intensity = Mathf.Lerp(power, sunsetIntensity, t);
        lantern.intensity = Mathf.Lerp(localPower, sunsetLantern, t);
        sky.Lerp(day, sunsetSky, t);
        RenderSettings.fogColor = Color.Lerp(fog, sunsetFog, t);
        RenderSettings.fogDensity = Mathf.Lerp(density, sunsetDensity, t);
        grade.colorFilter.Override(Color.Lerp(Color.white, new Color(1, .945f, .865f), t));
        grade.postExposure.Override(.09f * t);
        if (t > 0 && t < 1 && Time.unscaledTime < nextAmbient)
            return;
        nextAmbient = Time.unscaledTime + .08f;
        RenderSettings.ambientSkyColor = Color.Lerp(zenith, new Color(.87f, .73f, .83f), t);
        RenderSettings.ambientEquatorColor = Color.Lerp(horizon, new Color(.73f, .55f, .49f), t);
        RenderSettings.ambientGroundColor = Color.Lerp(ground, new Color(.46f, .34f, .38f), t);
    }

    void OnDestroy()
    {
        if (RenderSettings.skybox == sky)
            RenderSettings.skybox = day;
        if (sky)
            Destroy(sky);
    }
}
