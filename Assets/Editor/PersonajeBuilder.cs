using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Añade a la escena el personaje de la práctica (Female Warrior Assassin) y crea su Animator.
/// El paquete no está en el repositorio: hay que importarlo desde la Asset Store en Assets/RFA.
/// </summary>
public static class PersonajeBuilder
{
    const string Prefab = "Assets/RFA/URP/Prefabs/Player-URP.prefab";
    const string Animations = "Assets/RFA/Common/Animations/";
    const string ControllerPath = "Assets/Animation/Personaje.controller";

    public static bool IsImported => AssetDatabase.LoadAssetAtPath<GameObject>(Prefab) != null;

    public static Animator AddCharacter(Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Modelo";
        model.transform.SetParent(parent, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        // Se quitan los scripts de demostración del paquete, que controlan con teclado y ratón.
        // Unos dependen de otros: en cada pasada se borran los que ya no necesita nadie.
        var scripts = model.GetComponentsInChildren<MonoBehaviour>(true).ToList();
        while (scripts.Count > 0)
        {
            var free = scripts.Where(s => !scripts.Any(other => Requires(other, s))).ToList();
            if (free.Count == 0) break;
            free.ForEach(Object.DestroyImmediate);
            scripts = scripts.Except(free).ToList();
        }
        foreach (var body in model.GetComponentsInChildren<CharacterController>(true))
            Object.DestroyImmediate(body);

        var animator = model.GetComponent<Animator>();
        animator.runtimeAnimatorController = CreateController();
        animator.applyRootMotion = false; // el desplazamiento lo hace CharacterSensorController
        return animator;
    }

    static bool Requires(Component component, Component dependency) =>
        component != dependency && component.gameObject == dependency.gameObject
        && component.GetType().GetCustomAttributes(typeof(RequireComponent), true)
            .Cast<RequireComponent>()
            .SelectMany(a => new[] { a.m_Type0, a.m_Type1, a.m_Type2 })
            .Any(type => type != null && type.IsInstanceOfType(dependency));

    static AnimatorController CreateController()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animation"))
            AssetDatabase.CreateFolder("Assets", "Animation");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
        foreach (var trigger in new[] { "Attack", "Jump", "Death", "Revive" })
            controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

        var movement = controller.CreateBlendTreeInController("Movimiento", out BlendTree tree);
        tree.blendType = BlendTreeType.FreeformCartesian2D;
        tree.blendParameter = "MoveX";
        tree.blendParameterY = "MoveZ";
        AddMotion(tree, "Idle", 0, 0);
        AddMotion(tree, "RunForward", 0, 1);
        AddMotion(tree, "RunBackward", 0, -1);
        AddMotion(tree, "RunLeft", -1, 0);
        AddMotion(tree, "RunRight", 1, 0);
        AddMotion(tree, "RunForwardLeft", -1, 1);
        AddMotion(tree, "RunForwardRight", 1, 1);
        AddMotion(tree, "RunBackwardLeft", -1, -1);
        AddMotion(tree, "RunBackwardRight", 1, -1);

        var states = controller.layers[0].stateMachine;
        states.defaultState = movement;

        // Acciones de un solo disparo: al terminar vuelven al movimiento.
        foreach (var name in new[] { "Attack", "Jump" })
        {
            var state = states.AddState(name);
            state.motion = Clip(name, false);
            var start = movement.AddTransition(state);
            start.AddCondition(AnimatorConditionMode.If, 0, name);
            start.hasExitTime = false;
            start.duration = 0.1f;
            var end = state.AddTransition(movement);
            end.hasExitTime = true;
            end.exitTime = 0.9f;
            end.duration = 0.1f;
        }

        var death = states.AddState("Death");
        death.motion = Clip("Death", false);
        var die = states.AddAnyStateTransition(death);
        die.AddCondition(AnimatorConditionMode.If, 0, "Death");
        die.hasExitTime = false;
        die.duration = 0.15f;
        die.canTransitionToSelf = false;

        var revive = death.AddTransition(movement);
        revive.AddCondition(AnimatorConditionMode.If, 0, "Revive");
        revive.hasExitTime = false;
        revive.duration = 0.15f;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static void AddMotion(BlendTree tree, string name, float x, float z) =>
        tree.AddChild(Clip(name, true), new Vector2(x, z));

    static AnimationClip Clip(string name, bool loop)
    {
        string path = $"{Animations}RFA_{name}.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        // Algunas carreras y el Idle vienen sin bucle en el paquete.
        if (loop && !clips[0].loopTime)
        {
            clips[0].loopTime = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .First(c => !c.name.StartsWith("__"));
    }
}
