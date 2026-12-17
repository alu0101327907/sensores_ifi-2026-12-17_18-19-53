using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Gyroscope = UnityEngine.InputSystem.Gyroscope;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>Muestra en pantalla el valor de todos los sensores, el GPS y la brújula.</summary>
public class SensorPanel : MonoBehaviour
{
    struct Row
    {
        public string Name;
        public Func<InputDevice> Find;
        public Func<InputDevice, string> Read;
    }

    readonly List<Row> rows = new List<Row>();
    readonly List<InputDevice> enabledByUs = new List<InputDevice>();
    Text leftText;
    Text rightText;
    Text statusText;

    void Awake()
    {
        Add<Accelerometer>("Accelerometer (g)", d => V(d.acceleration.ReadValue()));
        Add<Gyroscope>("Gyroscope (rad/s)", d => V(d.angularVelocity.ReadValue()));
        Add<GravitySensor>("GravitySensor (g)", d => V(d.gravity.ReadValue()));
        Add<AttitudeSensor>("AttitudeSensor (euler °)", d => V(d.attitude.ReadValue().eulerAngles));
        Add<LinearAccelerationSensor>("LinearAcceleration (g)", d => V(d.acceleration.ReadValue()));
        Add<MagneticFieldSensor>("MagneticField (µT)", d => V(d.magneticField.ReadValue()));
        Add<LightSensor>("Light (lux)", d => F(d.lightLevel.ReadValue()));
        Add<PressureSensor>("Pressure (hPa)", d => F(d.atmosphericPressure.ReadValue()));
        Add<ProximitySensor>("Proximity (cm)", d => F(d.distance.ReadValue()));
        Add<HumiditySensor>("Humidity (%)", d => F(d.relativeHumidity.ReadValue()));
        Add<AmbientTemperatureSensor>("AmbientTemperature (°C)", d => F(d.ambientTemperature.ReadValue()));
        Add<StepCounter>("StepCounter (pasos)", d => d.stepCounter.ReadValue().ToString());

        var canvas = UiFactory.CreateCanvas().transform;
        leftText = UiFactory.CreateText(canvas, new Vector2(0.03f, 0.02f), new Vector2(0.52f, 0.86f), 30);
        rightText = UiFactory.CreateText(canvas, new Vector2(0.55f, 0.02f), new Vector2(0.98f, 0.86f), 30);
        statusText = UiFactory.CreateText(canvas, new Vector2(0.03f, 0.88f), new Vector2(0.5f, 0.97f), 28);
        statusText.text = "Sensores del dispositivo";
        UiFactory.CreateButton(canvas, "Guardar medida", new Vector2(0.55f, 0.88f), new Vector2(0.75f, 0.97f))
            .onClick.AddListener(SaveMeasure);
        UiFactory.CreateSceneButton(canvas, "Personaje", "Personaje");
    }

    void Add<T>(string name, Func<T, string> read) where T : InputDevice
    {
        rows.Add(new Row
        {
            Name = name,
            Find = () => InputSystem.GetDevice<T>(),
            Read = d => read((T)d)
        });
    }

    IEnumerator Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if UNITY_ANDROID && !UNITY_EDITOR
        // El contador de pasos necesita este permiso desde Android 10.
        const string activity = "android.permission.ACTIVITY_RECOGNITION";
        if (!Permission.HasUserAuthorizedPermission(activity))
        {
            Permission.RequestUserPermission(activity);
            yield return new WaitForSeconds(1f);
        }
#endif
        yield return GpsCompass.StartServices();
    }

    void Update()
    {
        var sensors = new StringBuilder("<b>Input System</b>\n");
        foreach (var row in rows)
        {
            var device = row.Find();
            if (device == null)
            {
                sensors.AppendLine($"{row.Name}: no disponible");
                continue;
            }
            // Los sensores están deshabilitados por defecto.
            if (!device.enabled)
            {
                InputSystem.EnableDevice(device);
                if (!enabledByUs.Contains(device)) enabledByUs.Add(device);
            }
            sensors.AppendLine($"{row.Name}: {row.Read(device)}");
        }
        leftText.text = sensors.ToString();
        rightText.text = LocationReport();
    }

    static string LocationReport()
    {
        var text = new StringBuilder("<b>GPS</b>\n");
        text.AppendLine($"Estado: {Input.location.status}");
        if (Input.location.status == LocationServiceStatus.Running)
        {
            var gps = Input.location.lastData;
            text.AppendLine($"Latitud: {gps.latitude:F6}");
            text.AppendLine($"Longitud: {gps.longitude:F6}");
            text.AppendLine($"Altitud: {gps.altitude:F1} m");
            text.AppendLine($"Precisión horizontal: {gps.horizontalAccuracy:F1} m");
        }
        text.AppendLine("\n<b>Brújula</b>");
        text.AppendLine($"Norte verdadero: {Input.compass.trueHeading:F1}°");
        text.AppendLine($"Norte magnético: {Input.compass.magneticHeading:F1}°");
        text.AppendLine($"Campo (µT): {V(Input.compass.rawVector)}");
        return text.ToString();
    }

    /// <summary>Añade la lectura actual a medidas.txt y la copia al portapapeles.</summary>
    void SaveMeasure()
    {
        string report = $"=== {DateTime.Now:yyyy-MM-dd HH:mm:ss} · {SystemInfo.deviceModel} ===\n"
                        + leftText.text + rightText.text;
        report = report.Replace("<b>", "").Replace("</b>", "");
        File.AppendAllText(Path.Combine(Application.persistentDataPath, "medidas.txt"), report + "\n");
        GUIUtility.systemCopyBuffer = report;
        statusText.text = "Medida guardada y copiada al portapapeles";
    }

    void OnDisable()
    {
        foreach (var device in enabledByUs)
            if (device.added) InputSystem.DisableDevice(device);
        enabledByUs.Clear();
    }

    static string V(Vector3 v) => $"({v.x:F2}, {v.y:F2}, {v.z:F2})";
    static string F(float f) => f.ToString("F1");
}
