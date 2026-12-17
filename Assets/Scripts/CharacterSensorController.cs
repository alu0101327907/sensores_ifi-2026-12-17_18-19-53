using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Orienta al personaje al norte, lo mueve según la inclinación, lo detiene fuera
/// del rango GPS y dispara Attack (toque) y Jump (golpe hacia arriba).
/// </summary>
public class CharacterSensorController : MonoBehaviour
{
    [Header("Referencias")]
    public Animator animator;

    [Header("Brújula")]
    public float turnSpeed = 5f;
    public float headingOffset;

    [Header("Inclinación")]
    public float moveSpeed = 8f;
    public float deadZone = 0.1f;
    [Tooltip("Inclinación a partir de la cual se alcanza la velocidad máxima")]
    public float maxTilt = 0.5f;
    public bool invertSide;
    public bool invertForward;

    [Header("Rango GPS válido (ESIT, La Laguna)")]
    public float minLatitude = 28.4815f;
    public float maxLatitude = 28.4845f;
    public float minLongitude = -16.3235f;
    public float maxLongitude = -16.3200f;
    [Tooltip("Segundos fuera del rango antes de reproducir Death")]
    public float secondsToDie = 5f;

    [Header("Salto")]
    [Tooltip("Pico de aceleración vertical, en g, que dispara Jump")]
    public float jumpThreshold = 0.8f;
    public float jumpCooldown = 1f;

    static readonly int MoveX = Animator.StringToHash("MoveX");
    static readonly int MoveZ = Animator.StringToHash("MoveZ");
    static readonly int Attack = Animator.StringToHash("Attack");
    static readonly int Jump = Animator.StringToHash("Jump");
    static readonly int Death = Animator.StringToHash("Death");
    static readonly int Revive = Animator.StringToHash("Revive");

    Text status;
    Vector3 gravity;
    float outsideTime;
    float nextJumpTime;
    bool dead;

    void Awake()
    {
        var canvas = UiFactory.CreateCanvas().transform;
        status = UiFactory.CreateText(canvas, new Vector2(0.03f, 0.7f), new Vector2(0.6f, 0.97f), 30);
        status.color = Color.black; // legible sobre el cielo
        status.GetComponent<Shadow>().enabled = false;
        UiFactory.CreateSceneButton(canvas, "Sensores", "Sensores");
    }

    IEnumerator Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        yield return GpsCompass.StartServices();
    }

    void OnEnable() => Enable(Accelerometer.current);

    void OnDisable()
    {
        if (Accelerometer.current != null) InputSystem.DisableDevice(Accelerometer.current);
    }

    static void Enable(InputDevice device)
    {
        if (device != null && !device.enabled) InputSystem.EnableDevice(device);
    }

    void Update()
    {
        var sensor = Accelerometer.current;
        Enable(sensor);
        Vector3 acceleration = sensor != null ? sensor.acceleration.ReadValue() : Vector3.zero;

        FaceNorth();
        bool inside = UpdateRange();
        Vector2 tilt = inside ? ReadTilt(acceleration) : Vector2.zero;
        Move(tilt);
        if (inside) CheckActions(acceleration);
        ShowStatus(acceleration, inside);
    }

    void FaceNorth()
    {
        if (!Input.compass.enabled || dead) return;
        // La cámara mira a +Z: si el usuario gira h grados, el norte queda a -h.
        var target = Quaternion.Euler(0f, -(Input.compass.trueHeading + headingOffset), 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    bool UpdateRange()
    {
        bool inside = IsInsideRange();
        if (inside)
        {
            outsideTime = 0f;
            if (dead)
            {
                dead = false;
                if (animator != null) animator.SetTrigger(Revive);
            }
            return true;
        }

        outsideTime += Time.deltaTime;
        if (!dead && outsideTime > secondsToDie)
        {
            dead = true;
            if (animator != null) animator.SetTrigger(Death);
        }
        return false;
    }

    // Hasta tener la primera posición se considera que está dentro del rango.
    bool IsInsideRange()
    {
        if (Input.location.status != LocationServiceStatus.Running) return true;
        var gps = Input.location.lastData;
        return gps.latitude >= minLatitude && gps.latitude <= maxLatitude
            && gps.longitude >= minLongitude && gps.longitude <= maxLongitude;
    }

    // Con el móvil plano la lectura es (0, 0, -1): la inclinación lateral aparece
    // en x del sensor y la de delante/atrás en y del sensor, que es z del personaje.
    Vector2 ReadTilt(Vector3 acceleration)
    {
        float x = invertSide ? -acceleration.x : acceleration.x;
        float z = invertForward ? -acceleration.y : acceleration.y;
        return new Vector2(ApplyDeadZone(x), ApplyDeadZone(z));
    }

    float ApplyDeadZone(float value) =>
        Mathf.Abs(value) < deadZone ? 0f : Mathf.Clamp(value / maxTilt, -1f, 1f);

    void Move(Vector2 tilt)
    {
        // Desplazamiento en ejes locales: lateral sin dejar de mirar al norte.
        var velocity = new Vector3(tilt.x, 0f, tilt.y) * moveSpeed;
        transform.Translate(Vector3.ClampMagnitude(velocity, moveSpeed) * Time.deltaTime, Space.Self);

        if (animator == null) return;
        // Se redondea a -1, 0 o 1 para elegir una animación de la tabla.
        animator.SetFloat(MoveX, Sign(tilt.x), 0.1f, Time.deltaTime);
        animator.SetFloat(MoveZ, Sign(tilt.y), 0.1f, Time.deltaTime);
    }

    static float Sign(float value) => value > 0f ? 1f : value < 0f ? -1f : 0f;

    void CheckActions(Vector3 acceleration)
    {
        if (gravity == Vector3.zero) gravity = acceleration;
        gravity = Vector3.Lerp(gravity, acceleration, 1f - Mathf.Exp(-4f * Time.deltaTime));
        if (animator == null) return;

        // Pico en la dirección vertical, sea cual sea la postura del móvil.
        float vertical = Vector3.Dot(acceleration - gravity, gravity.normalized);
        if (vertical > jumpThreshold && Time.time >= nextJumpTime)
        {
            nextJumpTime = Time.time + jumpCooldown;
            animator.SetTrigger(Jump);
        }

        var screen = Touchscreen.current;
        if (screen != null && screen.primaryTouch.press.wasPressedThisFrame && !IsOverUi(screen))
            animator.SetTrigger(Attack);
    }

    static bool IsOverUi(Touchscreen screen) =>
        EventSystem.current != null
        && EventSystem.current.IsPointerOverGameObject(screen.primaryTouch.touchId.ReadValue());

    void ShowStatus(Vector3 acceleration, bool inside)
    {
        var gps = Input.location.lastData;
        status.text =
            $"Norte: {Input.compass.trueHeading:F0}°\n" +
            $"Acelerómetro: ({acceleration.x:F2}, {acceleration.y:F2}, {acceleration.z:F2})\n" +
            $"GPS ({Input.location.status}): {gps.latitude:F5}, {gps.longitude:F5}\n" +
            (dead ? "FUERA DE RANGO: muerto" :
             inside ? "Dentro del rango" : $"Fuera del rango: {outsideTime:F1} s");
    }
}
