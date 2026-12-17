using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menú Practica: crea las escenas, ajusta el proyecto y genera la APK.</summary>
public static class PracticaSetup
{
    const string SensorsScene = "Assets/Scenes/Sensores.unity";
    const string CharacterScene = "Assets/Scenes/Personaje.unity";

    [MenuItem("Practica/1. Crear escenas y configurar proyecto")]
    public static void Setup()
    {
        CreateSensorsScene();
        CreateCharacterScene();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(SensorsScene, true),
            new EditorBuildSettingsScene(CharacterScene, true)
        };
        PlayerSettings.productName = "Sensores IFI";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "es.ull.ifi.sensores");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
    }

    static void CreateSensorsScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var camera = Camera.main;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
        new GameObject("SensorPanel").AddComponent<SensorPanel>();
        EditorSceneManager.SaveScene(scene, SensorsScene);
    }

    static void CreateCharacterScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Suelo";
        ground.transform.localScale = new Vector3(20f, 1f, 20f);

        // Marcador del norte del mundo (+Z).
        var north = GameObject.CreatePrimitive(PrimitiveType.Cube);
        north.name = "Norte";
        north.transform.position = new Vector3(0f, 1f, 15f);
        north.transform.localScale = new Vector3(1f, 2f, 1f);

        var player = new GameObject("Personaje");
        var controller = player.AddComponent<CharacterSensorController>();
        if (PersonajeBuilder.IsImported)
        {
            controller.animator = PersonajeBuilder.AddCharacter(player.transform);
        }
        else
        {
            // Figura provisional si falta el paquete: la "nariz" marca el frente.
            Debug.LogWarning("Falta el personaje (Assets/RFA). Se usa una figura provisional.");
            AddPlaceholder(player.transform, PrimitiveType.Capsule, new Vector3(0f, 1f, 0f), Vector3.one);
            AddPlaceholder(player.transform, PrimitiveType.Cube, new Vector3(0f, 1.4f, 0.6f),
                new Vector3(0.3f, 0.3f, 0.5f));
        }

        var camera = Camera.main;
        camera.transform.rotation = Quaternion.Euler(25f, 0f, 0f);
        var follow = camera.gameObject.AddComponent<FollowCamera>();
        follow.target = player.transform;
        follow.offset = new Vector3(0f, 3f, -4.5f);
        camera.transform.position = follow.offset;

        EditorSceneManager.SaveScene(scene, CharacterScene);
    }

    static void AddPlaceholder(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = "Provisional " + type;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
    }

    [MenuItem("Practica/3. Generar APK")]
    public static void BuildApk()
    {
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { SensorsScene, CharacterScene },
            locationPathName = "Builds/SensoresIFI.apk",
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"La APK no se ha generado: {report.summary.result}");
        Debug.Log($"APK generada en {report.summary.outputPath}");
    }
}

/// <summary>Añade al manifiesto el permiso que necesita el contador de pasos.</summary>
public class ActivityRecognitionPermission : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 0;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifest = Path.Combine(path, "src/main/AndroidManifest.xml");
        string xml = File.ReadAllText(manifest);
        if (xml.Contains("ACTIVITY_RECOGNITION")) return;
        xml = xml.Replace("<application",
            "<uses-permission android:name=\"android.permission.ACTIVITY_RECOGNITION\" />\n  <application");
        File.WriteAllText(manifest, xml);
    }
}
