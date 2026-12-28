using System;
using System.Collections.Generic;
using System.Linq;
using RTS.DOTS;
using RTS.SaveLoad;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/SaveLoad/Content catalog")]
public sealed class SaveContentCatalog : ScriptableObject
{
    [Serializable] public sealed class Definition
    {
        public string Id;
        public GameObject Prefab;
        public SaveCapability Capabilities;
        public int NativeVisualId = -1;
    }
    [Serializable] public sealed class ActionDefinition { public string Id; public ActionSO Action; }
    public Definition[] Definitions = Array.Empty<Definition>();
    public ActionDefinition[] Actions = Array.Empty<ActionDefinition>();
    public EconomyResearchDefinition Research;
    public DayNightCycleDefinition Clock;
    [SerializeField] string m_ContentHash;
    public string ContentHash => m_ContentHash;
    public SaveCatalog BuildRuntimeCatalog()
    {
        if (m_ContentHash == null || m_ContentHash.Length != 64 || Research == null || Clock == null || Definitions == null || Actions == null)
            throw new InvalidOperationException("Save content catalog has not been baked.");
        var seenPrefabs = new HashSet<GameObject>();
        var seenActions = new HashSet<ActionSO>();
        var nativeIds = new HashSet<string>();
        foreach (var item in Definitions)
        {
            if (item == null || item.Prefab == null || !seenPrefabs.Add(item.Prefab)
                || item.Capabilities != CapabilitiesFor(item.Prefab)
                || item.Prefab.GetComponent<SaveDefinitionTag>()?.DefinitionId != item.Id)
                throw new InvalidOperationException("Save definition does not match its tagged authoring prefab.");
            if (item.NativeVisualId >= 0 && !nativeIds.Add(((item.Capabilities & SaveCapability.Projectile) != 0 ? "projectile:" : "enemy:") + item.NativeVisualId))
                throw new InvalidOperationException("Ambiguous native visual mapping.");
        }
        foreach (var item in Actions)
            if (item == null || item.Action == null || !seenActions.Add(item.Action))
                throw new InvalidOperationException("Invalid save action catalog.");
        return new SaveCatalog(Definitions.Select(x => new SaveDefinition(x.Id, x.Capabilities)),
            Actions.Select(x => x.Id), Research.ToCatalog().Select(x => x.Id), m_ContentHash,
            // Last Survival catalog. Keep checking the complete definition, action and technology manifest.
            versionThreeConfiguration: "f51bd13a0f055cb97a4f9362248993b255b2256fc2e9b4f8efda84b739ca4495",
            compatibleV4: new[]
            {
                "f4919d004780fecc99276e98d6dfd2fa312c68be57723c1119bb0e16c8a07f9f",
                "86d69e0e81992aaafe4cdd948a4ab64f3d56033ad6e8cf3c6d02290ec82334cd",
                "091212731552cae632f5b3acb7d9dec6615879ad881e9ebdfb54e1348ea0be6b",
                "bd261b082a9a986837ed7cea57a41a2c38f58643dfb9dfb196968e59695f1456",
                "494c14aa942feae1e6f96ef2b60424f1994a74b2ae330781be753058b0fd7768",
                "62746111f24d6aec4af8d3d3b848ebc3c6db8a5057313a22d56eed50f1f32fcb",
                "c39fc8c5b8f2e080cc8aa996e3e599e1085bb799332e4ef7efcecd2c655a76ac",
                "e7c4da9527944d31cdfccee0714c4fbf151bdae7eef991907d979cfd86ddec99",
                "f89e5480a12a97b09d67087ca2ef054ec7c499d88676a8ea95cdbf2bedef053b",
                "cdfe541cf8aacc7e0a7aa8567cc5e519e5ddf64c448d55d4ddfaa924255976da",
                "c7eb22d97950a4eeefee9696013255c174c33e53c71eb9e63dac2ecede5067a3",
                "894f36352bb26088b5f2e00c5140d6149e6a16ef596fb042fb8ee52818eb2e7a",
                "b2488b620296c09cdbced7973a2c28a1743e16aa087cf1a3c7797989281bc6c7",
                "33c42cd7d0bce2b7b7158b024428abdff09ef293a3609d2576ceaad1a46297cf",
                "1e12497cd8ff101b3781b7fbde202ba7974a30cc4352116b187127e023c1d51d",
                "ececa003607d3986a083831d32bbea243111cbc7ea602c08c3268a346f8549ac",
                "c00027ad951685e19d9321c098cc6ffb31a861e5fc4326d0a9eff82776866b09",
                // Construction approach fix changes the baked hash while retaining the same save data.
                "01e7a190c60efb845757d5bde49317d05be789f59b3e67aa1a1158e103b8ef42",
                "c679e5527e700ae5d1075af74fd9e14b821eb9235eec094e63792bc647169e4f",
                "5a2039d5b60a7cbbab9b3a96e61c2e19c439af726e5036b7f93d8bd675286f1a",
                // Tower targeting and blast scale retain the previous save data layout.
                "a0faa83997cc45188d0665644fc0ce69bd9ce4eabcfc3bdf17d2b2165552947f",
                "23a487a344b97eea5614e95e0678f1b279928e4cea6f3276caa4e346ed629140",
                // Conquest price and shield threshold changes retain research durations and save fields.
                "92a9c2e2c69fc4b88665e9345f984ca2d2ca58beb2520d2dfc00f194f345d679",
                // Before the English UI and harvest feedback update.
                "4687df95aed34c7e1f20c5f5a895df7de9c67d9b3e1ae1df26a311a13cba134d",
                "d5ba8ced90f5f35303196c1d70bac57c13d01a5027cc45d458c9c4d2222e9044",
                "22dfa2477bc5e799ab201ff1b639e8c9c4d4eb61c835f74042b2a9306290f2e9",
                "82a025883b228a13faa5f0efe71609f878c5e023214b8e326ee0e71ff5476eef",
                "cfee0caffc946ce8bcfd64cc097ad8a8c094edbcccaa4379c0df395792169395",
                "6bf488387ee284dfb158a00a30831e3e923c8da4033e605cdbffbbb77fdb5a84",
                "1f9c80249fe8c43c647bc4607cc226c5a2dc376af3b3e29deccb6a74e5ece3eb",
                // Tower targeting and blast scale retain the previous save data layout.
                "a0faa83997cc45188d0665644fc0ce69bd9ce4eabcfc3bdf17d2b2165552947f",
                "23a487a344b97eea5614e95e0678f1b279928e4cea6f3276caa4e346ed629140",
                // Published Conquest content immediately before the opt-in Four Rivals preview.
                "9b14024144b159ee313514d20661459a5489b81f0f2353dacec5e46e7d5a5f83",
            },
            // Published fingerprints above predate these additive roster definitions.
            additionalDefinitionIds: new[]
            {
                "bear", "troll", "thief", "spider", "snake", "lizard", "gnome",
                "turtle", "paddlefish", "harpoonfish", "panda", "harpoon"
            });
    }
    public string DefinitionFor(GameObject view)
    {
        var tag = view != null ? view.GetComponent<SaveDefinitionTag>() : null;
        if (tag == null || !Definitions.Any(x => x.Id == tag.DefinitionId && x.Capabilities == CapabilitiesFor(view)))
            throw new InvalidOperationException("Object has no allowed save definition: " + (view != null ? view.name : "null"));
        return tag.DefinitionId;
    }
    public string NativeDefinition(int visual, bool projectile)
    {
        var item = Definitions.SingleOrDefault(x => x.NativeVisualId == visual
            && ((x.Capabilities & SaveCapability.Projectile) != 0) == projectile
            && (projectile || (x.Capabilities & SaveCapability.Enemy) != 0));
        return item?.Id ?? throw new InvalidOperationException("Unknown native save visual: " + visual);
    }
    public GameObject ResolvePrefab(string id) => Definitions.SingleOrDefault(x => x.Id == id)?.Prefab
        ?? throw new InvalidOperationException("Unknown save prefab ID.");
    public string ActionId(ActionSO action) => Actions.SingleOrDefault(x => x.Action == action)?.Id
        ?? throw new InvalidOperationException("Unknown save action asset.");
    public ActionSO ResolveAction(string id) => Actions.SingleOrDefault(x => x.Id == id)?.Action
        ?? throw new InvalidOperationException("Unknown save action ID.");
    public static SaveCapability CapabilitiesFor(GameObject prefab)
    {
        if (prefab.GetComponent<Projectile>() != null) return SaveCapability.Projectile;
        if (prefab.GetComponent<EnemyUnit>() != null) return SaveCapability.Body | SaveCapability.Enemy;
        if (prefab.GetComponent<Unit>() is { } unit)
        {
            var flags = SaveCapability.Body | SaveCapability.Actor;
            if (unit is WorkerUnit) flags |= SaveCapability.Worker;
            if (unit is SheepUnit) flags |= SaveCapability.Resource;
            if (unit is StructureUnit) flags |= SaveCapability.Depot | SaveCapability.Construction;
            if (unit is ProductionBuilding) flags |= SaveCapability.Producer;
            return flags;
        }
        if (prefab.GetComponent<ResourceNodeBase>() != null) return SaveCapability.Resource;
        return 0;
    }
#if UNITY_EDITOR
    public void SetBakedHash(string value) { m_ContentHash = value; }
#endif
}
