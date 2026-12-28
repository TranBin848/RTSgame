// Run through Unity MCP csharp-exec in Edit Mode. The resulting Unity assets are runtime inputs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RTS.DOTS;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AuthorFourRivalsRoster
{
    const string Art = "Assets/Game/Images/Tiny Swords/Enemy";
    const string Units = "Assets/Game/Prefabs/Units";
    const string Animations = "Assets/Game/Animations/Enemy/FourRivals";
    const string PreviewPath = "Assets/Game/Resources/FourRivalsPreview.prefab";
    const int Ppu = 64;
    const int Fps = 10;

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Author the roster in Edit Mode.");

        var library = AssetDatabase.LoadAssetAtPath<SwarmVisualLibrary>("Assets/Game/DOTS/Resources/DOTS/SwarmVisualLibrary.asset");
        var save = AssetDatabase.LoadAssetAtPath<SaveContentCatalog>("Assets/Game/SaveLoad/Resources/ProceduralSaveCatalog.asset");
        var skull = AssetDatabase.LoadAssetAtPath<GameObject>($"{Units}/Skull.prefab");
        var gnoll = AssetDatabase.LoadAssetAtPath<GameObject>($"{Units}/Gnoll.prefab").GetComponent<EnemyUnit>();
        if (typeof(FourRivalsPreview).GetNestedType("Rival", System.Reflection.BindingFlags.NonPublic)
            ?.GetField("Leader") == null)
            throw new InvalidOperationException("Refresh assets and let Unity compile the preview first.");

        if (!AssetDatabase.IsValidFolder(Animations))
            AssetDatabase.CreateFolder("Assets/Game/Animations/Enemy", "FourRivals");
        var bear = Create("Bear", "Run", 14, 11, 380, 24, .6f, 2.2f, 2.25f, .70f, -.73f);
        var troll = Create("Troll", "Walk", 16, 12, 520, 34, .8f, 3f, 1.6f, .95f, -1.39f);
        var thief = Create("Thief", "Run", 6, 13, 75, 9, .3f, 1.25f, 2.85f, .3f, -.47f);

        var contents = PrefabUtility.LoadPrefabContents(PreviewPath);
        try
        {
            var preview = new SerializedObject(contents.GetComponent<FourRivalsPreview>());
            var rivals = preview.FindProperty("m_Rivals");
            SetRival(rivals.GetArrayElementAtIndex(0), bear, skull.GetComponent<EnemyUnit>());
            SetRival(rivals.GetArrayElementAtIndex(1), troll, gnoll, thief);
            preview.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, PreviewPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        EditorUtility.SetDirty(library);
        EditorUtility.SetDirty(save);
        AssetDatabase.SaveAssets();

        foreach (var unit in new[] { bear, troll, thief })
        {
            var visual = library.Visuals[unit.DotsVisualId];
            if (unit.GetComponent<SpriteRenderer>().sprite != visual.Idle[0]
                || visual.Idle.Any(frame => !frame) || visual.Move.Any(frame => !frame) || visual.Attack.Any(frame => !frame)
                || save.NativeDefinition(unit.DotsVisualId, false) != unit.name.ToLowerInvariant())
                throw new InvalidOperationException($"Broken animation or save mapping for {unit.name}.");
        }
        save.BuildRuntimeCatalog();
        return "PASS: Bear, Troll and Thief prefab references, sprite frames, preview roster and save catalog.";

        EnemyUnit Create(string name, string moveName, int avatarId, int visualId, int health, int damage,
            float range, float interval, float speed, float hitTime, float footOffset)
        {
            var idle = Slice($"{Art}/{name}/{name}_Idle.png");
            var move = Slice($"{Art}/{name}/{name}_{moveName}.png");
            var attack = Slice($"{Art}/{name}/{name}_Attack.png");
            if (name == "Troll") attack = Slice($"{Art}/{name}/{name}_Windup.png").Concat(attack)
                .Concat(Slice($"{Art}/{name}/{name}_Recovery.png")).ToArray();
            var dead = name == "Troll" ? Slice($"{Art}/{name}/{name}_Dead.png") : new[] { idle[0] };
            string portraitPath = $"{Art}/Enemy Avatars/Enemy Avatars_{avatarId:00}.png";
            var portraitImporter = (TextureImporter)AssetImporter.GetAtPath(portraitPath);
            portraitImporter.textureType = TextureImporterType.Sprite;
            portraitImporter.spriteImportMode = SpriteImportMode.Single;
            portraitImporter.mipmapEnabled = false;
            portraitImporter.filterMode = FilterMode.Point;
            portraitImporter.alphaIsTransparency = true;
            portraitImporter.SaveAndReimport();
            var portrait = AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);

            var visual = new SwarmVisualLibrary.Visual
            {
                Name = name, Idle = idle, Move = move, Attack = attack, Dead = dead,
                FramesPerSecond = Fps, Scale = 1, FootOffset = footOffset
            };
            if (library.Visuals.Length <= visualId) Array.Resize(ref library.Visuals, visualId + 1);
            library.Visuals[visualId] = visual;

            var existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{Units}/{name}.prefab");
            if (existing)
            {
                if (existing.transform.localPosition != Vector3.zero
                    || existing.GetComponent<SpriteRenderer>().sprite != idle[0])
                {
                    var existingContents = PrefabUtility.LoadPrefabContents($"{Units}/{name}.prefab");
                    try
                    {
                        existingContents.transform.localPosition = Vector3.zero;
                        SetDefaultSprite(existingContents, idle[0]);
                        PrefabUtility.SaveAsPrefabAsset(existingContents, $"{Units}/{name}.prefab");
                    }
                    finally { PrefabUtility.UnloadPrefabContents(existingContents); }
                }
                Register(existing);
                return existing.GetComponent<EnemyUnit>();
            }
            var stagingScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(skull, stagingScene);
                instance.name = name;
                instance.transform.localPosition = Vector3.zero;
                var animator = instance.GetComponent<Animator>();
                var controller = new AnimatorOverrideController(animator.runtimeAnimatorController);
                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                controller.GetOverrides(overrides);
                var clips = new Dictionary<string, AnimationClip>
                {
                    ["SkullIdle"] = Clip(name, "Idle", idle, true),
                    ["SkullGuard"] = Clip(name, "Guard", idle, true),
                    ["SkullRun"] = Clip(name, "Move", move, true),
                    ["SkullAttack"] = Clip(name, "Attack", attack, false),
                    ["SkullDead"] = Clip(name, "Dead", dead, false)
                };
                if (overrides.Count != clips.Count || overrides.Any(pair => !clips.ContainsKey(pair.Key.name)))
                    throw new InvalidOperationException("The base enemy controller differs from the expected Skull controller.");
                for (int i = 0; i < overrides.Count; i++)
                {
                    var original = overrides[i].Key;
                    overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(original, clips[original.name]);
                }
                controller.ApplyOverrides(overrides);
                AssetDatabase.CreateAsset(controller, $"{Animations}/{name}.overrideController");
                animator.runtimeAnimatorController = controller;
                var stats = new SerializedObject(instance.GetComponent<EnemyUnit>());
                stats.FindProperty("m_DotsVisualId").intValue = visualId;
                stats.FindProperty("m_UnitIcon").objectReferenceValue = portrait;
                stats.FindProperty("m_Health").intValue = health;
                stats.FindProperty("m_AutoAttackDamage").intValue = damage;
                stats.FindProperty("m_AttackRange").floatValue = range;
                stats.FindProperty("m_AutoAttackFrequency").floatValue = interval;
                stats.FindProperty("m_AutoAttackDamageDelay").floatValue = hitTime;
                stats.ApplyModifiedPropertiesWithoutUndo();
                var movement = new SerializedObject(instance.GetComponent<AIPawn>());
                movement.FindProperty("m_Speed").floatValue = speed;
                movement.ApplyModifiedPropertiesWithoutUndo();
                var tag = instance.GetComponent<SaveDefinitionTag>();
                string id = name.ToLowerInvariant();
                tag.SetAuthoringId(id);
                foreach (var changed in new Component[] { instance.transform, animator, tag })
                    PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
                SetDefaultSprite(instance, idle[0]);
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, $"{Units}/{name}.prefab");
                Register(prefab);
                return prefab.GetComponent<EnemyUnit>();
            }
            finally { EditorSceneManager.ClosePreviewScene(stagingScene); }

            void Register(GameObject prefab)
            {
                string id = name.ToLowerInvariant();
                var unit = prefab.GetComponent<EnemyUnit>();
                if (!unit || prefab.GetComponent<SaveDefinitionTag>().DefinitionId != id || unit.DotsVisualId != visualId)
                    throw new InvalidOperationException($"Authored prefab does not match {id} / visual ID {visualId}.");
                if (save.Definitions.Any(item => item.Id == id && item.Prefab != prefab))
                    throw new InvalidOperationException($"Save ID {id} is already assigned.");
                if (save.Definitions.Any(item => item.Id == id)) return;
                var definition = new SaveContentCatalog.Definition
                {
                    Id = id, Prefab = prefab, Capabilities = SaveContentCatalog.CapabilitiesFor(prefab), NativeVisualId = visualId
                };
                save.Definitions = save.Definitions.Append(definition).ToArray();
            }
        }
    }

    static void SetDefaultSprite(GameObject root, Sprite sprite)
    {
        var renderer = root.GetComponent<SpriteRenderer>();
        var data = new SerializedObject(renderer);
        data.FindProperty("m_Sprite").objectReferenceValue = sprite;
        data.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }

    static void SetRival(SerializedProperty rival, EnemyUnit leader, params EnemyUnit[] units)
    {
        rival.FindPropertyRelative("Leader").objectReferenceValue = leader;
        var roster = rival.FindPropertyRelative("Roster");
        roster.arraySize = units.Length;
        for (int i = 0; i < units.Length; i++)
            roster.GetArrayElementAtIndex(i).objectReferenceValue = units[i];
    }

    static Sprite[] Slice(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (height == 0 || width % height != 0) throw new InvalidOperationException($"Invalid sheet {path}.");
        var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(frame => frame.name, StringComparer.Ordinal).ToArray();
        if (existing.Length == width / height && importer.spriteImportMode == SpriteImportMode.Multiple) return existing;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = Ppu;
        var textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        textureSettings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(textureSettings);
        importer.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
        var platform = importer.GetDefaultPlatformTextureSettings();
        platform.maxTextureSize = importer.maxTextureSize;
        platform.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SetPlatformTextureSettings(platform);
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = Enumerable.Range(0, width / height).Select(frame => new SpriteRect
        {
            name = $"{Path.GetFileNameWithoutExtension(path)}_{frame:00}",
            rect = new Rect(frame * height, 0, height, height),
            alignment = SpriteAlignment.Center,
            pivot = new Vector2(.5f, .5f),
            spriteID = GUID.Generate()
        }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var result = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(frame => frame.name, StringComparer.Ordinal).ToArray();
        if (result.Length != rects.Length) throw new InvalidOperationException($"Incorrect frame count for {path}.");
        return result;
    }

    static AnimationClip Clip(string unit, string state, Sprite[] sprites, bool loop)
    {
        var clip = new AnimationClip { name = unit + state, frameRate = Fps };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = sprites.Select((sprite, index) => new ObjectReferenceKeyframe
        { value = sprite, time = (float)index / Fps }).ToList();
        keys.Add(new ObjectReferenceKeyframe { value = sprites[sprites.Length - 1], time = (float)sprites.Length / Fps });
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, $"{Animations}/{clip.name}.anim");
        return clip;
    }
}
