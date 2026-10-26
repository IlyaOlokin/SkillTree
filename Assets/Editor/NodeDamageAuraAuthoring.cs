using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Visual;

/// <summary>Explicit, scoped authoring for the two damage-type node auras.</summary>
public static class NodeDamageAuraAuthoring
{
    private const string MaterialFolder = "Assets/Materials/NodeDamageAuras";
    private const string VisualFolder = "Assets/Prefabs/Visual";
    private const string SpriteFolder = "Assets/Sprites/NodeDamageAuras";
    private const string QuadSpritePath = SpriteFolder + "/AuraQuad.png";
    private const string LightPrefabPath = VisualFolder + "/NodeLightDamageAura.prefab";
    private const string DarknessPrefabPath = VisualFolder + "/NodeDarknessDamageAura.prefab";

    private static readonly string[] NodePrefabPaths =
    {
        "Assets/Prefabs/Nodes/SmallNode.prefab",
        "Assets/Prefabs/Nodes/BigNode.prefab",
        "Assets/Prefabs/Nodes/SpecialNode.prefab",
        "Assets/Prefabs/Nodes/SocketNode.prefab",
        "Assets/Prefabs/Nodes/InfiniteNode.prefab",
        "Assets/Prefabs/Nodes/HarmNode.prefab",
        "Assets/Prefabs/Nodes/TravelNode.prefab"
    };

    [MenuItem("Tools/Visual/Node Damage Auras/Configure Project")]
    public static void ConfigureProject()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Configure node damage auras in Edit Mode.");
        RequireShader("SkillTree/Node Light Aura");
        RequireShader("SkillTree/Node Darkness Aura");
        RequireShader("SkillTree/Node Aura Particle");
        RequireSortingLayer("Nodes");
        if (LayerMask.NameToLayer("Node") < 0)
            throw new InvalidOperationException("The Node GameObject layer is missing.");

        EnsureFolder(MaterialFolder);
        EnsureFolder(VisualFolder);
        EnsureFolder(SpriteFolder);
        Sprite quad = EnsureQuadSprite();
        Material lightMaterial = ConfigureMaterial("LightAura", "SkillTree/Node Light Aura");
        Material darknessMaterial = ConfigureMaterial("DarknessAura", "SkillTree/Node Darkness Aura");
        Material particleMaterial = ConfigureMaterial("DarknessMotes", "SkillTree/Node Aura Particle");

        GameObject lightPrefab = ConfigureLightPrefab(quad, lightMaterial);
        GameObject darknessPrefab = ConfigureDarknessPrefab(quad, darknessMaterial, particleMaterial);
        int configured = 0;
        foreach (string path in NodePrefabPaths)
            if (ConfigureNodePrefab(path, lightPrefab, darknessPrefab))
                configured++;

        Debug.Log($"Node damage auras configured. Updated {configured} node prefabs; " +
                  "Light and Darkness visual prefabs and three shared materials are ready. MainScene was not saved.");
    }

    private static Shader RequireShader(string name)
    {
        Shader shader = Shader.Find(name);
        if (shader == null)
            throw new InvalidOperationException("Missing node aura shader: " + name);
        return shader;
    }

    private static void RequireSortingLayer(string name)
    {
        foreach (SortingLayer layer in SortingLayer.layers)
            if (layer.name == name)
                return;
        throw new InvalidOperationException("Missing node aura sorting layer: " + name);
    }

    private static Material ConfigureMaterial(string name, string shaderName)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = RequireShader(shaderName);
        if (material == null)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }
        SetFloatIfPresent(material, "_Intensity", 0.9f);
        SetFloatIfPresent(material, "_AnimationSpeed", 1.05f);
        SetFloatIfPresent(material, "_Visibility", 1f);
        SetFloatIfPresent(material, "_AnimationWeight", 1f);
        SetFloatIfPresent(material, "_Seed", 0f);
        SetFloatIfPresent(material, "_StateScale", 1f);
        if (name == "LightAura")
            SetFloatIfPresent(material, "_Spread", 0.65f);
        else if (name == "DarknessAura")
        {
            SetFloatIfPresent(material, "_Spread", 0.72f);
            material.SetColor("_AuraColor", new Color(0.40f, 0.045f, 0.95f, 1f));
            material.SetColor("_CoreColor", new Color(0.93f, 0.20f, 1.80f, 1f));
            material.SetColor("_Color", Color.white);
        }
        material.renderQueue = 3000;
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
        return material;
    }

    private static void SetFloatIfPresent(Material material, string property, float value)
    {
        if (material.HasProperty(property))
            material.SetFloat(property, value);
    }

    private static Sprite EnsureQuadSprite()
    {
        if (!File.Exists(QuadSpritePath))
        {
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[16 * 16];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 255, 255, 255);
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(QuadSpritePath, texture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(QuadSpritePath, ImportAssetOptions.ForceSynchronousImport);
        }

        var importer = AssetImporter.GetAtPath(QuadSpritePath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException("Could not import node aura quad sprite.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16f; // Full rectangle is exactly one local unit wide.
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(0.5f, 0.5f);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(QuadSpritePath);
        if (sprite == null)
            throw new InvalidOperationException("Node aura quad sprite is missing after import.");
        return sprite;
    }

    private static GameObject ConfigureLightPrefab(Sprite sprite, Material material)
    {
        return ConfigureVisualPrefab(LightPrefabPath, "NodeLightDamageAura", root =>
        {
            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            if (renderer == null)
                renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = Color.white;
            renderer.maskInteraction = SpriteMaskInteraction.None;
            ConfigureRenderer(renderer, 5);
        });
    }

    private static GameObject ConfigureDarknessPrefab(Sprite sprite, Material material, Material particleMaterial)
    {
        return ConfigureVisualPrefab(DarknessPrefabPath, "NodeDarknessDamageAura", root =>
        {
            // Migrate the earlier angular mesh to the same radial sprite layout
            // used by Light, while retaining the existing prefab identity.
            MeshRenderer oldRenderer = root.GetComponent<MeshRenderer>();
            if (oldRenderer != null)
                UnityEngine.Object.DestroyImmediate(oldRenderer);
            MeshFilter oldFilter = root.GetComponent<MeshFilter>();
            if (oldFilter != null)
                UnityEngine.Object.DestroyImmediate(oldFilter);
            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            if (renderer == null)
                renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = Color.white;
            renderer.maskInteraction = SpriteMaskInteraction.None;
            ConfigureRenderer(renderer, 5);

            Transform child = root.transform.Find("Darkness Motes");
            GameObject particleObject;
            if (child == null)
            {
                particleObject = new GameObject("Darkness Motes");
                particleObject.transform.SetParent(root.transform, false);
            }
            else
            {
                particleObject = child.gameObject;
            }
            particleObject.layer = LayerMask.NameToLayer("Node");
            particleObject.transform.localPosition = Vector3.zero;
            particleObject.transform.localRotation = Quaternion.identity;
            // Sprite root width is one and its frame radius is 0.303 in [-1,1]
            // UVs. Keep the particle settings in frame-radius units as before.
            particleObject.transform.localScale = Vector3.one * (0.303f * 0.5f);
            ParticleSystem system = particleObject.GetComponent<ParticleSystem>();
            if (system == null)
                system = particleObject.AddComponent<ParticleSystem>();
            ConfigureParticles(system, particleMaterial);
        });
    }

    private static void ConfigureParticles(ParticleSystem system, Material material)
    {
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        system.useAutoRandomSeed = false;
        system.randomSeed = 17;
        var main = system.main;
        main.duration = 4f;
        main.loop = true;
        main.prewarm = false;
        main.playOnAwake = false;
        main.maxParticles = 12;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.cullingMode = ParticleSystemCullingMode.Pause;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.09f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.12f, 1f, 1f),
            new Color(0.78f, 0.32f, 1f, 1f));
        var emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 3f;
        emission.rateOverDistance = 0f;
        emission.SetBursts(Array.Empty<ParticleSystem.Burst>());
        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.25f;
        shape.radiusThickness = 0.25f;
        shape.arc = 360f;
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = 0f;
        velocity.y = 0f;
        velocity.z = 0f;
        // Unity requires all three orbital axes to use the same curve mode.
        velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
        velocity.radial = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
        var noise = system.noise;
        noise.enabled = true;
        noise.separateAxes = true;
        noise.strengthX = 0.055f;
        noise.strengthY = 0.055f;
        noise.strengthZ = 0f;
        noise.frequency = 0.6f;
        noise.scrollSpeed = 0.15f;
        noise.quality = ParticleSystemNoiseQuality.Low;
        var rotation = system.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-0.65f, 0.65f);
        var colors = system.colorOverLifetime;
        colors.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.13f),
                new GradientAlphaKey(0.6f, 0.68f), new GradientAlphaKey(0f, 1f) });
        colors.color = gradient;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0.2f)));
        var collision = system.collision;
        collision.enabled = false;
        var lights = system.lights;
        lights.enabled = false;
        var trails = system.trails;
        trails.enabled = false;
        var subEmitters = system.subEmitters;
        subEmitters.enabled = false;
        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.sortMode = ParticleSystemSortMode.None;
        renderer.localBounds = new Bounds(Vector3.zero, new Vector3(4.8f, 4.8f, 0.5f));
        ConfigureRenderer(renderer, 6);
    }

    private static void ConfigureRenderer(Renderer renderer, int order)
    {
        renderer.enabled = true;
        renderer.sortingLayerName = "Nodes";
        renderer.sortingOrder = order;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static GameObject ConfigureVisualPrefab(string path, string name, Action<GameObject> configure)
    {
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
        try
        {
            root.name = name;
            root.layer = LayerMask.NameToLayer("Node");
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            configure(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null)
                throw new InvalidOperationException("Could not save node aura prefab: " + path);
            return prefab;
        }
        finally
        {
            if (exists)
                PrefabUtility.UnloadPrefabContents(root);
            else
                UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static bool ConfigureNodePrefab(string path, GameObject lightPrefab, GameObject darknessPrefab)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            throw new InvalidOperationException("Missing node prefab: " + path);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.GetComponent<SkillTree.Node>() == null || root.GetComponent<NodeVisual>() == null)
                return false;
            NodeDamageAuraVisual visual = root.GetComponent<NodeDamageAuraVisual>();
            bool changed = visual == null;
            if (visual == null)
                visual = root.AddComponent<NodeDamageAuraVisual>();
            var serialized = new SerializedObject(visual);
            SerializedProperty light = serialized.FindProperty("lightAuraPrefab");
            SerializedProperty darkness = serialized.FindProperty("darknessAuraPrefab");
            if (light == null || darkness == null)
                throw new InvalidOperationException("NodeDamageAuraVisual prefab reference fields are missing.");
            if (light.objectReferenceValue != lightPrefab)
            {
                light.objectReferenceValue = lightPrefab;
                changed = true;
            }
            if (darkness.objectReferenceValue != darknessPrefab)
            {
                darkness.objectReferenceValue = darknessPrefab;
                changed = true;
            }
            changed |= serialized.ApplyModifiedPropertiesWithoutUndo();
            // Persist the current manual schema as well as reference changes.
            // Existing Has Aura / Aura Type choices are deliberately untouched.
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        if (string.IsNullOrEmpty(parent))
            throw new InvalidOperationException("Invalid node aura asset folder: " + folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
