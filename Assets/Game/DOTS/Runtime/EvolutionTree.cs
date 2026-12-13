namespace RTS.DOTS
{
    [System.Flags]
    public enum Evolution : ulong
    {
        None = 0,
        TripleShot = 1UL << 0,
        PiercingArrow = 1UL << 1,
        Ricochet = 1UL << 2,
        ExplosiveArrow = 1UL << 3,
        ArrowRain = 1UL << 4,
        ArcaneSplit = 1UL << 5,
        ChainMagic = 1UL << 6,
        ArcaneGiant = 1UL << 7,
        GravityOrb = 1UL << 8,
        MagicNova = 1UL << 9,
        TitanBlood = 1UL << 10,
        WideSlash = 1UL << 11,
        BladeWave = 1UL << 12,
        EarthSplitter = 1UL << 13,
        Berserker = 1UL << 14,
        GiantSpear = 1UL << 15,
        Skewer = 1UL << 16,
        PhantomSpear = 1UL << 17,
        ImpalingCharge = 1UL << 18,
        Shockwave = 1UL << 19,
        TwinTurret = 1UL << 20,
        GiantBallista = 1UL << 21,
        FrostTower = 1UL << 22,
        ThunderTower = 1UL << 23,
        Overdrive = 1UL << 24,
        GiantAxe = 1UL << 25,
        GoldenFever = 1UL << 26,
        TreasureHunter = 1UL << 27,
        AdrenalineRush = 1UL << 28,
        BattleWorkers = 1UL << 29,
        ArmyOfGiants = 1UL << 30,
        ArcaneCataclysm = 1UL << 31,
        EndlessBarrage = 1UL << 32,
        CrimsonLegion = 1UL << 33,
        NaturesWrath = 1UL << 34,
    }

    public static class EvolutionTree
    {
        public static Evolution Find(string id) => id switch
        {
            "triple_shot" => Evolution.TripleShot,
            "piercing_arrow" => Evolution.PiercingArrow,
            "ricochet" => Evolution.Ricochet,
            "explosive_arrow" => Evolution.ExplosiveArrow,
            "arrow_rain" => Evolution.ArrowRain,
            "arcane_split" => Evolution.ArcaneSplit,
            "chain_magic" => Evolution.ChainMagic,
            "arcane_giant" => Evolution.ArcaneGiant,
            "gravity_orb" => Evolution.GravityOrb,
            "magic_nova" => Evolution.MagicNova,
            "titan_blood" => Evolution.TitanBlood,
            "wide_slash" => Evolution.WideSlash,
            "blade_wave" => Evolution.BladeWave,
            "earth_splitter" => Evolution.EarthSplitter,
            "berserker" => Evolution.Berserker,
            "giant_spear" => Evolution.GiantSpear,
            "skewer" => Evolution.Skewer,
            "phantom_spear" => Evolution.PhantomSpear,
            "impaling_charge" => Evolution.ImpalingCharge,
            "shockwave" => Evolution.Shockwave,
            "twin_turret" => Evolution.TwinTurret,
            "giant_ballista" => Evolution.GiantBallista,
            "frost_tower" => Evolution.FrostTower,
            "thunder_tower" => Evolution.ThunderTower,
            "overdrive" => Evolution.Overdrive,
            "giant_axe" => Evolution.GiantAxe,
            "golden_fever" => Evolution.GoldenFever,
            "treasure_hunter" => Evolution.TreasureHunter,
            "adrenaline_rush" => Evolution.AdrenalineRush,
            "battle_workers" => Evolution.BattleWorkers,
            "army_of_giants" => Evolution.ArmyOfGiants,
            "arcane_cataclysm" => Evolution.ArcaneCataclysm,
            "endless_barrage" => Evolution.EndlessBarrage,
            "crimson_legion" => Evolution.CrimsonLegion,
            "natures_wrath" => Evolution.NaturesWrath,
            _ => Evolution.None
        };

        public static bool Has(this Evolution effects, Evolution flag) => (effects & flag) != 0;
    }
}
