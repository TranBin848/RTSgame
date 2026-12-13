using System;
using RTS.DOTS;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Progression/Economy Tools")]
public sealed class EconomyResearchDefinition : ScriptableObject
{
    public string Id = GameplaySimulationSystem.EconomyToolsId;
    public int Wood = 35, Gold = 10, Meat;
    public float Duration = 20, WoodMultiplier = 1.25f;
    public ResearchDefinition[] AdditionalTechnologies = Defaults();
    public static ResearchDefinition[] Defaults() => new[] {
        new ResearchDefinition { Id="economy_cargo", Prerequisite="economy_tools",Wood=70,Gold=30,Duration=30,WoodMultiplier=1,CargoMultiplier=1.5f },
        new ResearchDefinition { Id="military_archery",Wood=45,Gold=25,Meat=0,Duration=25,WoodMultiplier=1 },
        new ResearchDefinition { Id="military_training",Prerequisite="military_archery",Wood=75,Gold=55,Meat=20,Duration=35,WoodMultiplier=1,TrainingMultiplier=0.8f },
        new ResearchDefinition { Id="expansion_tower",Wood=50,Gold=20,Duration=25,WoodMultiplier=1 },
        new ResearchDefinition { Id="expansion_fortify",Prerequisite="expansion_tower",Wood=95,Gold=65,Duration=40,WoodMultiplier=1,TowerMultiplier=1.25f },
        new ResearchDefinition { Id="economy_road", Prerequisite="economy_tools", Wood=55, Gold=25, Meat=0, Duration=22, WoodMultiplier=1 },
        new ResearchDefinition { Id="economy_dusk", Prerequisite="economy_tools", Wood=65, Gold=30, Meat=0, Duration=25, WoodMultiplier=1 },
        new ResearchDefinition { Id="military_hold", Prerequisite="military_archery", Wood=60, Gold=35, Meat=15, Duration=25, WoodMultiplier=1 },
        new ResearchDefinition { Id="military_volley", Prerequisite="military_archery", Wood=75, Gold=50, Meat=15, Duration=30, WoodMultiplier=1 },
        new ResearchDefinition { Id="expansion_beacon", Prerequisite="expansion_tower", Wood=65, Gold=35, Meat=0, Duration=25, WoodMultiplier=1 },
        new ResearchDefinition { Id="expansion_supply", Prerequisite="expansion_tower", Wood=70, Gold=40, Meat=0, Duration=28, WoodMultiplier=1 },
        new ResearchDefinition { Id="combo_ammo", Prerequisite="economy_cargo", SecondPrerequisite="expansion_supply", Wood=95, Gold=70, Meat=0, Duration=35, WoodMultiplier=1 },
        new ResearchDefinition { Id="combo_focus", Prerequisite="military_volley", SecondPrerequisite="expansion_beacon", Wood=100, Gold=80, Meat=0, Duration=35, WoodMultiplier=1 },
        new ResearchDefinition { Id="combo_rations", Prerequisite="economy_road", SecondPrerequisite="military_hold", Wood=90, Gold=65, Meat=0, Duration=35, WoodMultiplier=1 },
        new ResearchDefinition { Id = "triple_shot", Prerequisite = "military_volley", Wood = 55, Gold = 30, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "piercing_arrow", Prerequisite = "military_volley", Wood = 65, Gold = 35, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "ricochet", Prerequisite = "military_volley", Wood = 75, Gold = 40, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "explosive_arrow", Prerequisite = "military_volley", Wood = 85, Gold = 45, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "arrow_rain", Prerequisite = "military_volley", Wood = 55, Gold = 50, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "arcane_split", Prerequisite = "military_training", Wood = 65, Gold = 30, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "chain_magic", Prerequisite = "military_training", Wood = 75, Gold = 35, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "arcane_giant", Prerequisite = "military_training", Wood = 85, Gold = 40, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "gravity_orb", Prerequisite = "military_training", Wood = 55, Gold = 45, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "magic_nova", Prerequisite = "military_training", Wood = 65, Gold = 50, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "titan_blood", Prerequisite = "military_hold", Wood = 75, Gold = 30, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "wide_slash", Prerequisite = "military_hold", Wood = 85, Gold = 35, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "blade_wave", Prerequisite = "military_hold", Wood = 55, Gold = 40, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "earth_splitter", Prerequisite = "military_hold", Wood = 65, Gold = 45, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "berserker", Prerequisite = "military_hold", Wood = 75, Gold = 50, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "giant_spear", Prerequisite = "military_hold", Wood = 85, Gold = 30, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "skewer", Prerequisite = "military_hold", Wood = 55, Gold = 35, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "phantom_spear", Prerequisite = "military_hold", Wood = 65, Gold = 40, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "impaling_charge", Prerequisite = "military_hold", Wood = 75, Gold = 45, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "shockwave", Prerequisite = "military_hold", Wood = 85, Gold = 50, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "twin_turret", Prerequisite = "expansion_tower", Wood = 55, Gold = 30, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "giant_ballista", Prerequisite = "expansion_fortify", Wood = 65, Gold = 35, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "frost_tower", Prerequisite = "expansion_beacon", Wood = 75, Gold = 40, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "thunder_tower", Prerequisite = "expansion_fortify", Wood = 85, Gold = 45, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "overdrive", Prerequisite = "expansion_supply", Wood = 55, Gold = 50, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "giant_axe", Prerequisite = "economy_cargo", Wood = 65, Gold = 30, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "golden_fever", Prerequisite = "economy_cargo", Wood = 75, Gold = 35, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "treasure_hunter", Prerequisite = "economy_dusk", Wood = 85, Gold = 40, Duration = 20, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "adrenaline_rush", Prerequisite = "economy_road", Wood = 55, Gold = 45, Duration = 23, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "battle_workers", Prerequisite = "economy_dusk", Wood = 65, Gold = 50, Duration = 26, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "army_of_giants", Prerequisite = "titan_blood", SecondPrerequisite = "giant_spear", Wood = 100, Gold = 75, Duration = 35, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "arcane_cataclysm", Prerequisite = "arcane_split", SecondPrerequisite = "gravity_orb", Wood = 100, Gold = 75, Duration = 35, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "endless_barrage", Prerequisite = "triple_shot", SecondPrerequisite = "twin_turret", Wood = 100, Gold = 75, Duration = 35, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "crimson_legion", Prerequisite = "berserker", SecondPrerequisite = "phantom_spear", Wood = 100, Gold = 75, Duration = 35, WoodMultiplier = 1 },
        new ResearchDefinition { Id = "natures_wrath", Prerequisite = "giant_axe", SecondPrerequisite = "frost_tower", Wood = 100, Gold = 75, Duration = 35, WoodMultiplier = 1 }
    };
    public ResearchDefinition[] ToCatalog()
    {
        var first = ToData(); first.Id = Id;
        var extra = AdditionalTechnologies ?? Array.Empty<ResearchDefinition>();
        var catalog = new ResearchDefinition[extra.Length + 1]; catalog[0] = first;
        Array.Copy(extra, 0, catalog, 1, extra.Length);
        GameplaySimulationSystem.ValidateResearchCatalog(catalog); return catalog;
    }
    public ResearchDefinition ToData()
    {
        if (Id != GameplaySimulationSystem.EconomyToolsId)
            throw new ArgumentException("This first research catalog supports only economy_tools.");
        var data = new ResearchDefinition { Wood = Wood, Gold = Gold, Meat = Meat, Duration = Duration, WoodMultiplier = WoodMultiplier };
        data.Validate(); return data;
    }
}
