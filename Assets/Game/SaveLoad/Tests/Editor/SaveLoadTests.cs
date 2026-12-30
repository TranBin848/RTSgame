using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace RTS.SaveLoad.Tests
{
    public class SaveLoadTests
    {
        SaveCatalog m_Catalog;
        SaveCodec m_Codec;
        string m_Directory;
        string Primary => Path.Combine(m_Directory, "manual.json");

        [TestCase(0f)]
        [TestCase(1.2f)]
        [TestCase(2.4f)]
        public void PlayerKnockbackDistanceSurvivesSaveRoundTrip(float distance)
        {
            var save = Fixture();
            save.Objects[1].Actor.HitRecoilDirection = new SaveVector { X = 1 };
            float remaining = distance == 2.4f ? .18f : .06f;
            save.Objects[1].Actor.HitRecoilTime = remaining;
            save.Objects[1].Actor.HitRecoilDistanceOverride = distance;
            var restored = m_Codec.Decode(m_Codec.Encode(save));
            Assert.That(restored.Objects[1].Actor.HitRecoilDistanceOverride, Is.EqualTo(distance));
            Assert.That(restored.Objects[1].Actor.HitRecoilTime, Is.EqualTo(remaining));
        }
        [Test] public void EvolutionCountersAndPiercingHistorySurviveSaveRoundTrip()
        {
            var match = Fixture();
            match.Objects[1].Actor.Strikes = 17;
            match.Objects[1].Actor.SkillCooldown = 2.5f;
            var shot = match.Objects.Single(o => o.Projectile != null).Projectile;
            shot.Pierce = 2;
            shot.PreviousHit = 1;
            shot.Effects = 4;
            var restored = m_Codec.Decode(m_Codec.Encode(match));
            Assert.That(restored.Objects[1].Actor.Strikes, Is.EqualTo(17));
            Assert.That(restored.Objects[1].Actor.SkillCooldown, Is.EqualTo(2.5f));
            var projectile = restored.Objects.Single(o => o.Projectile != null).Projectile;
            Assert.That(projectile.Pierce, Is.EqualTo(2));
            Assert.That(projectile.PreviousHit, Is.EqualTo(1));
            Assert.That(projectile.Effects, Is.EqualTo(4));
        }

        [SetUp] public void Setup()
        {
            m_Catalog = Catalog("{\"clock\":[60,30,45],\"research\":\"fixture\"}");
            m_Codec = new SaveCodec(m_Catalog);
            m_Directory = Path.Combine(Path.GetTempPath(), "RTS-SaveLoadTests-" + Guid.NewGuid().ToString("N"));
        }
        [TearDown] public void Cleanup() { if (Directory.Exists(m_Directory)) Directory.Delete(m_Directory, true); }
        static readonly SaveDefinition[] BaseDefinitions =
        {
            new SaveDefinition("hall", SaveCapability.Body | SaveCapability.Actor | SaveCapability.Depot | SaveCapability.Construction | SaveCapability.Producer),
            new SaveDefinition("worker", SaveCapability.Body | SaveCapability.Actor | SaveCapability.Worker),
            new SaveDefinition("warrior", SaveCapability.Body | SaveCapability.Actor),
            new SaveDefinition("tree", SaveCapability.Resource),
            new SaveDefinition("arrow", SaveCapability.Projectile)
        };

        static SaveCatalog Catalog(string config, string legacy = null, string previousConquest = null) =>
            new(BaseDefinitions, new[] { "train_worker", "build_hall" }, new[] { "economy_tools" }, config, legacy, previousConquest);
        public MatchSaveData Fixture(long generation = 1)
        {
            return new MatchSaveData
            {
                SchemaVersion = SaveValidator.SchemaVersion, SaveId = Guid.NewGuid().ToString("N"), CapturedUtc = DateTimeOffset.UtcNow.ToString("O"),
                ContentFingerprint = m_Catalog.Fingerprint, Generation = generation, NextSaveId = 100, NextRequestId = 20,
                Map = new MapSaveData
                {
                    Width = 32, Height = 32, GeneratorVersion = 1, StartX = 16, StartY = 16, CellSize = 1,
                    SettingsJson = "{\"Seed\":1}", Terrain = Enumerable.Repeat((byte)1, 1024).ToArray(), Reserved = new byte[1024],
                    Explored = new byte[1024], RegionIds = Array.Empty<byte>(), Routes = Array.Empty<byte>(), Regions = Array.Empty<RegionSaveData>(),
                    Connections = Array.Empty<ConnectionSaveData>(), Gateways = Array.Empty<GatewaySaveData>(),
                    Placements = new[] { new PlacementSaveData { ObjectId = 3, X = 20, Y = 20 } }
                },
                Objects = new[]
                {
                    new ObjectSaveData { Id = 1, DefinitionId = "hall", MaxHealth = 1200, Body = Body(), Actor = Actor(4),
                        Depot = new DepotSaveData { ResourceMask = 7, TownHall = true }, Construction = new ConstructionSaveData(),
                        Producer = new ProducerSaveData { Queue = new[] { new TrainingSaveData { RequestId = 10, Duration = 4, ActionId = "train_worker", PrefabId = "worker" } }, CurrentRequest = 10, Elapsed = 1.5f } },
                    new ObjectSaveData { Id = 2, DefinitionId = "worker", MaxHealth = 100, Body = Body(), Actor = Actor(0),
                        Worker = new WorkerSaveData { Node = 3, Depot = 1, Phase = 2, ResourceType = 0, Carried = 7,
                            ResumeResource = 3, Timer = .75f, Profiles = new[] { new GatheringSaveData { ResourceType = 0, Amount = 2, Capacity = 10, TickTime = 1, State = 3, Task = 2 } } } },
                    new ObjectSaveData { Id = 3, DefinitionId = "tree", Resource = new ResourceSaveData { Type = 0, Radius = 1, Capacity = 4, Claims = 1 } },
                    new ObjectSaveData { Id = 4, DefinitionId = "arrow", Projectile = new ProjectileSaveData { Owner = 2, Target = 1,
                        Position = new SaveVector { X = 2, Y = 3 }, Age = .5f, Duration = 2, Speed = 5, Lifetime = 12, Radius = .08f,
                        Damage = 10, VisualScale = 1 } }
                },
                Player = new PlayerSaveData { Wallet = new ResourceAmounts { Wood = 73, Gold = 41, Meat = 19 },
                    UnlockedTechnologyIds = Array.Empty<string>(), ActiveTechnologyId = "economy_tools", ResearchTownHall = 1, ResearchElapsed = 4.2f, SurvivalNights = 5 },
                Clock = new ClockSaveData { Day = 2, Phase = 2, Elapsed = 12.25f },
                Wave = new WaveSaveData { WaveIndex = 1, SpawnedInWave = 3, StartedWaveCount = 2, SpawnTimer = .3f, DelayTimer = -.01f, WaveSeed = 8001, ProceduralStartingRange = 12 },
                Reports = new ReportSaveData { PreviousPhase = 2, CompletedNight = 1, LastAutosavedNight = 1, WarningConsumedDay = 2 },
                View = new ViewSaveData { Zoom = 9, Selection = new long[] { 2 } }
            };
        }
        [TestCase(0.7f)] [TestCase(0.4f)] [TestCase(0.1f)]
        public void WarriorComboSaveRetainsRemainingTimeBetweenHits(float remaining)
        {
            var save = Fixture();
            var actor = Actor(1); actor.WarriorCombo = true; actor.Windup = remaining;
            save.Objects = save.Objects.Append(new ObjectSaveData { Id = 5, DefinitionId = "warrior", MaxHealth = 100, Body = Body(), Actor = actor }).ToArray();
            var restored = m_Codec.Decode(m_Codec.Encode(save)).Objects.Single(o => o.Id == 5).Actor;
            Assert.That(restored.WarriorCombo, Is.True);
            Assert.That(restored.Windup, Is.EqualTo(remaining));
        }

        [TestCase("valid")] [TestCase("connection")] [TestCase("gateway")] [TestCase("role")] [TestCase("region-id")] [TestCase("version")]
        public void FourFrontiersTopologyIsValidatedBeforeRestore(string fault)
        {
            var value=Fixture(); var map=value.Map;map.GeneratorVersion=4;map.RequestedSeed=1543;map.Seed=1;map.UsedFallback=true;
            map.RegionIds=new byte[1024];map.Routes=new byte[1024];
            map.Regions=new[]{new RegionSaveData{X=16,Y=16,Radius=2,Role=0},new RegionSaveData{X=24,Y=16,Radius=2,Role=1},
                new RegionSaveData{X=16,Y=24,Radius=2,Role=2},new RegionSaveData{X=8,Y=16,Radius=2,Role=1},new RegionSaveData{X=16,Y=8,Radius=2,Role=2}};
            map.Connections=Enumerable.Range(1,4).Select(id=>new ConnectionSaveData{From=0,To=id}).ToArray();
            map.Gateways=new[]{new GatewaySaveData{X=31,Y=16,Region=1},new GatewaySaveData{X=16,Y=31,Region=2}};
            map.Landmark=new LandmarkSaveData{X=16,Y=24,Radius=2,Region=2};
            if(fault=="connection")map.Connections[3]=map.Connections[0];
            if(fault=="gateway")map.Gateways[1]=map.Gateways[0];
            if(fault=="role")map.Regions[4].Role=1;
            if(fault=="region-id")map.RegionIds[0]=5;
            if(fault=="version")map.GeneratorVersion=3;
            if(fault!="valid")Assert.Throws<SaveValidationException>(()=>m_Codec.Encode(value));
            else
            {
                var restored=m_Codec.Decode(m_Codec.Encode(value));
                Assert.That(restored.Map.Regions.Length,Is.EqualTo(5));Assert.That(restored.Map.Connections.Length,Is.EqualTo(4));
                Assert.That(restored.Map.RequestedSeed,Is.EqualTo(1543));Assert.That(restored.Map.Seed,Is.EqualTo(1));Assert.That(restored.Map.UsedFallback,Is.True);
            }
        }

        static BodySaveData Body() => new() { Radius = .25f, Health = 100, Targetable = true };
        static ActorSaveData Actor(int kind) => new() { Kind = kind, Interval = 1, Windup = -1, RandomSeed = 123,
            Projectile = new ProjectileParametersData { Speed = 10, VisualScale = 1 } };
        [Test] public void TutorialProgressIsOptionalOnlyForLegacySaves()
        {
            var save = Fixture();
            save.TutorialStep = "Gather";
            Assert.AreEqual("Gather", m_Codec.Decode(m_Codec.Encode(save)).TutorialStep);
            Assert.AreEqual("", m_Codec.Decode(Repack(x => x.Remove("TutorialStep"))).TutorialStep);
            Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Repack(x => x["TutorialStep"] = 42)));
        }

        [Test] public void DtoRoundTripPreservesEveryFieldAndLargeIds()
        {
            var value = Fixture();
            value.Objects[3].Id = 9007199254740993L; value.NextSaveId = long.MaxValue - 1;
            value.Player.Statistics.Deposited.Gold = 9007199254740993L;
            value.Objects[0].Depot.Stored = 19;
            value.Objects[0].Depot.Crates = 2;
            value.Objects[0].Depot.LastRepairDay = 1;
            value.Objects[1].Actor.LastBonusDay = 1;
            value.Player.Statistics.IssuedCrates = 1;
            value.Player.Statistics.SupplyArrows = 2;
            var decoded = m_Codec.Decode(m_Codec.Encode(value));
            Assert.That(JsonConvert.SerializeObject(decoded), Is.EqualTo(JsonConvert.SerializeObject(value)));
        }
        [TestCase("duplicate")] [TestCase("unknown")] [TestCase("dangling")] [TestCase("negativeId")]
        [TestCase("wrongReference")] [TestCase("nan")] [TestCase("infinity")] [TestCase("overflow")]
        [TestCase("mapSize")] [TestCase("mask")] [TestCase("schema")] [TestCase("config")]
        [TestCase("queue")] [TestCase("request")] [TestCase("technology")] [TestCase("capabilities")]
        [TestCase("cargo")] [TestCase("shelter")] [TestCase("claims")] [TestCase("construction")]
        public void InvalidStateIsRejected(string fault)
        {
            var value = Fixture();
            switch (fault)
            {
                case "duplicate": value.Objects[1].Id = 1; break;
                case "unknown": value.Objects[1].DefinitionId = "../../arbitrary"; break;
                case "dangling": value.Objects[1].Worker.Node = 99; break;
                case "negativeId": value.Objects[0].Id = -1; break;
                case "wrongReference": value.Objects[1].Worker.Node = 1; break;
                case "nan": value.Objects[0].Actor.Windup = float.NaN; break;
                case "infinity": value.View.Zoom = float.PositiveInfinity; break;
                case "overflow": value.NextSaveId = long.MaxValue; break;
                case "mapSize": value.Map.Width = int.MaxValue; break;
                case "mask": value.Map.Explored[0] = 2; break;
                case "schema": value.SchemaVersion++; break;
                case "config": value.ContentFingerprint = "changed"; break;
                case "queue": value.Objects[0].Producer.Queue = new TrainingSaveData[SaveValidator.MaxQueue + 1]; break;
                case "request": value.NextRequestId = 10; break;
                case "technology": value.Player.ActiveTechnologyId = "unknown"; break;
                case "capabilities": value.Objects[1].Resource = new ResourceSaveData(); break;
                case "cargo": value.Objects[1].Worker.Carried = -1; break;
                case "shelter": value.Objects[1].Worker.Phase = 5; value.Objects[1].Worker.Shelter = 1; break;
                case "claims": value.Objects[2].Resource.Claims = 5; break;
                case "construction": value.Objects[0].Construction.Active = true; break;
            }
            Assert.Throws<SaveValidationException>(() => m_Codec.Encode(value));
        }
        byte[] Repack(Action<JObject> mutate)
        {
            var envelope = JObject.Parse(Encoding.UTF8.GetString(m_Codec.Encode(Fixture())));
            using var reader = new JsonTextReader(new StringReader((string)envelope["payload"]))
                { DateParseHandling = DateParseHandling.None };
            var payload = JObject.Load(reader);
            mutate(payload);
            string text = payload.ToString(Formatting.None); var bytes = Encoding.UTF8.GetBytes(text);
            envelope["payload"] = text; envelope["payloadBytes"] = bytes.Length; envelope["checksum"] = SaveCatalog.Hash(bytes);
            return Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None));
        }
        [Test] public void LegacyStatisticsHaveNoEnemyOrWorkerBreakdown()
        {
            var saved = m_Codec.Decode(Repack(x =>
            {
                foreach (JObject stats in x.SelectTokens("$..Statistics"))
                {
                    stats.Remove("EnemiesKilled");
                    stats.Remove("WorkersLost");
                }
            }));
            Assert.That(saved.Player.Statistics.EnemiesKilled, Is.Zero);
            Assert.That(saved.Player.Statistics.WorkersLost, Is.Zero);
        }

        [TestCase(0, 0)]
        [TestCase(0, 17)]
        [TestCase(1, 0)]
        [TestCase(1, 17)]
        [TestCase(2, 0)]
        [TestCase(2, 17)]
        public void FiniteResourceStockRoundTrips(int type, int remaining)
        {
            var match = Fixture();
            var tree = match.Objects.Single(item => item.Id == 3).Resource;
            tree.Type = type;
            tree.Richness = type == 2 ? 0 : 1;
            tree.InitialStock = 200;
            tree.RemainingStock = remaining;
            var restored = m_Codec.Decode(m_Codec.Encode(match)).Objects.Single(item => item.Id == 3).Resource;
            Assert.That(restored.RemainingStock, Is.EqualTo(remaining));
            Assert.That(restored.InitialStock, Is.EqualTo(200));
            Assert.That(restored.Richness, Is.EqualTo(tree.Richness));
            tree.RemainingStock = 201;
            Assert.Throws<SaveValidationException>(() => m_Codec.Encode(match));
        }

        [Test] public void GuideUpdateAcceptsOnlyKnownPreviousConquestCatalog()
        {
            var previous = Catalog("prior conquest");
            var current = Catalog("guide update", previousConquest: "prior conquest");
            var bytes = Repack(x => x["ContentFingerprint"] = previous.Fingerprint);
            var codec = new SaveCodec(current);
            Assert.That(codec.Decode(bytes).ContentFingerprint, Is.EqualTo(current.Fingerprint));
            Assert.Throws<SaveValidationException>(() => codec.Decode(Repack(x => x["ContentFingerprint"] = Catalog("unrelated").Fingerprint)));
        }

        [Test] public void AdditiveEnemyDefinitionsKeepPublishedConquestSavesReadable()
        {
            var previous = Catalog("published conquest");
            var current = new SaveCatalog(
                BaseDefinitions.Append(new SaveDefinition("bear", SaveCapability.Body | SaveCapability.Enemy)),
                new[] { "train_worker", "build_hall" }, new[] { "economy_tools" }, "rival roster",
                null, new[] { "published conquest" }, new[] { "bear" });
            var codec = new SaveCodec(current);
            Assert.That(codec.Decode(Repack(x => x["ContentFingerprint"] = previous.Fingerprint)).ContentFingerprint,
                Is.EqualTo(current.Fingerprint));
            Assert.That(current.TryDefinition("bear", out _), Is.True);
            Assert.Throws<SaveValidationException>(() =>
                codec.Decode(Repack(x => x["ContentFingerprint"] = Catalog("unpublished conquest").Fingerprint)));
        }

        [TestCase(11, "76ed70900f5439394eaf6c7d935c8c31c7e1a1366e499bdfbc05ebde8882ab5c")]
        [TestCase(12, "28601d7c62e47b2c703cef31b3dd0d8dbc78bc168833d836a5034a3ff2097ba9")]
        public void HistoricRivalsSlotsRequireMatchingSchema(int version, string fingerprint)
        {
            byte[] Save(int schema)
            {
                var bytes = Repack(x =>
                {
                    x["SchemaVersion"] = schema;
                    x["ContentFingerprint"] = fingerprint;
                    if (schema == 11) ((JObject)x["Wave"]).Remove("RivalRewardChoices");
                });
                var envelope = JObject.Parse(Encoding.UTF8.GetString(bytes));
                envelope["schemaVersion"] = schema;
                return Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None));
            }
            var saved = m_Codec.Decode(Save(version));
            Assert.That(saved.Player.Wallet.Wood, Is.EqualTo(73));
            Assert.That(saved.ContentFingerprint, Is.EqualTo(m_Catalog.Fingerprint));
            Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Save(version == 11 ? 12 : 11)));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void HistoricalSurvivalSavesUpgradeWithoutLosingProgress(int version)
        {
            byte[] Legacy(bool removeOriginal = false, bool wrongBuild = false)
            {
                var bytes = Repack(x =>
                {
                    x["SchemaVersion"] = version;
                    x["ContentFingerprint"] = wrongBuild ? Catalog("unknown").Fingerprint : version == 2
                        ? "bcc1c3d5908c2424a2965e71dcfefb366ae5744b9ac73ac5e1712c94fac15f0d"
                        : "3f9dd4ebd6e1b0ed5fe7e34f4520be90077cb3bd252e8791295b4006087467d8";
                    if (removeOriginal) ((JObject)x["Objects"][1]["Actor"]).Remove("Speed");
                    ((JObject)x["Wave"]).Remove("OutpostCount");
                    foreach (var key in new[] { "InitialStock", "RemainingStock", "Richness" })
                        ((JObject)x["Objects"][2]["Resource"]).Remove(key);
                    if (version != 2) return;
                    x.Remove("TutorialStep");
                    foreach (JObject stats in x.SelectTokens("$..Statistics"))
                        foreach (string key in "WorkersLost EnemiesKilled IssuedCrates SupplyArrows".Split(' ')) stats.Remove(key);
                    foreach (var item in x["Objects"])
                    {
                        void Strip(string component, string fields)
                        {
                            if (item[component] is JObject obj)
                                foreach (string field in fields.Split(' ')) obj.Remove(field);
                        }
                        Strip("Actor", "MonkCastTarget MonkCast MonkHealNext HitRecoilDirection HitRecoilTime HitRecoilDistanceOverride " +
                            "HoldSeconds QuietSeconds MarkSeconds BeaconCooldown AmmoShots LastBonusDay BaseHealth LegionStacks Strikes " +
                            "Enraged SkillTime SkillCooldown BarrageClock ChargeRemaining WarriorCombo LancerThrust LancerBackdash RangedBackdash RangedBackdashCooldown");
                        Strip("Resource", "Harvests GuardianDay GuardianCooldown");
                        Strip("Depot", "Stored Crates Rations SupplyDay RationsUsed LastRepairDay LastMealDay");
                        Strip("Projectile", "PreviousHit EarlierHit FirstHit Effects Pierce Bounces MonkImpactRadius");
                    }
                });
                var envelope = JObject.Parse(Encoding.UTF8.GetString(bytes));
                envelope["schemaVersion"] = version;
                return Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None));
            }
            var saved = m_Codec.Decode(Legacy());
            Assert.That(saved.Wave.OutpostCount, Is.Zero);
            Assert.That(saved.Player.Wallet.Wood, Is.EqualTo(73));
            Assert.That(saved.Objects[1].Worker.Carried, Is.EqualTo(7));
            Assert.That(saved.Objects[2].Resource.InitialStock, Is.Zero);
            Assert.That(m_Codec.Decode(m_Codec.Encode(saved)).Clock.Day, Is.EqualTo(2));
            Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Legacy(removeOriginal: true)));
            Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Legacy(wrongBuild: true)));
        }

        [Test] public void VersionThreeLoadsAsSurvival()
        {
            var bytes = Repack(x =>
            {
                x["SchemaVersion"] = 3;
                x["ContentFingerprint"] = Catalog("previous build").Fingerprint;
                ((JObject)x["Wave"]).Remove("OutpostCount");
                foreach (var item in x["Objects"])
                    if (item["Enemy"] is JObject enemy)
                        foreach (string key in new[] { "Home", "OutpostId", "Order", "RecruitmentTimer" }) enemy.Remove(key);
            });
            var envelope = JObject.Parse(Encoding.UTF8.GetString(bytes));
            envelope["schemaVersion"] = 3;
            var current = Catalog("new build", "previous build");
            var encoded = Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None));
            Assert.Throws<SaveValidationException>(() => m_Codec.Decode(encoded));
            var saved = new SaveCodec(current).Decode(encoded);
            Assert.That(saved.ContentFingerprint, Is.EqualTo(current.Fingerprint));
            Assert.That(saved.Wave.OutpostCount, Is.Zero);
            Assert.That(saved.SchemaVersion, Is.EqualTo(SaveValidator.SchemaVersion));
        }

        [Test] public void MissingFieldDoesNotSilentlyDefault() => Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Repack(x => x.Remove("Clock"))));
        [Test] public void UnknownAndTypeMetadataRejected() => Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Repack(x => x["$type"] = "System.IO.FileInfo")));
        [Test] public void ChecksumDoesNotReplaceSemanticValidation() => Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Repack(x => x["Objects"][1]["Id"] = 1)));
        [Test] public void FractionalIntegerIsNotRounded() => Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Repack(x => x["Objects"][1]["Id"] = 2.4)));
        [Test] public void NumericStringIsNotCoerced() => Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Repack(x => x["NextSaveId"] = "100")));
        [Test] public void MissingZeroFieldIsRejected() => Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Repack(x => ((JObject)x["Wave"]).Remove("FailedSpawnAttempts"))));

        [Test] public void SchemaFiveUpgradesWithoutStartingRivalDiplomacyInSurvival()
        {
            var bytes = Repack(x =>
            {
                x["SchemaVersion"] = 5;
                var wave = (JObject)x["Wave"];
                foreach (string key in new[] { "RivalHostileMask", "TributeOfferedDay", "TruceUntilDay" }) wave.Remove(key);
            });
            var envelope = JObject.Parse(Encoding.UTF8.GetString(bytes));
            envelope["schemaVersion"] = 5;
            var saved = m_Codec.Decode(Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None)));
            Assert.That(saved.SchemaVersion, Is.EqualTo(SaveValidator.SchemaVersion));
            Assert.That(saved.Wave.RivalHostileMask, Is.Zero);
            Assert.That(saved.Wave.TributeOfferedDay, Is.Zero);
            Assert.That(saved.Wave.TruceUntilDay, Is.Zero);
        }

        [Test] public void SchemaSixUpgradesWithoutInventingScoutingIntelligence()
        {
            var bytes = Repack(x =>
            {
                x["SchemaVersion"] = 6;
                ((JObject)x["Wave"]).Remove("RivalScouting");
            });
            var envelope = JObject.Parse(Encoding.UTF8.GetString(bytes));
            envelope["schemaVersion"] = 6;
            var restored = m_Codec.Decode(Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None)));
            Assert.That(restored.Wave.RivalScouting, Is.Empty);
        }

        [Test] public void SchemaSevenUpgradesWithoutStartingAnAmbush()
        {
            var bytes = Repack(x =>
            {
                x["SchemaVersion"] = 7;
                ((JObject)x["Wave"]).Remove("RivalAmbushes");
            });
            var envelope = JObject.Parse(Encoding.UTF8.GetString(bytes));
            envelope["schemaVersion"] = 7;
            var restored = m_Codec.Decode(Encoding.UTF8.GetBytes(envelope.ToString(Formatting.None)));
            Assert.That(restored.Wave.RivalAmbushes, Is.Empty);
        }
        [Test] public void ObjectCountIsBounded()
        {
            var value = Fixture(); value.Objects = new ObjectSaveData[SaveValidator.MaxObjects + 1];
            Assert.Throws<SaveValidationException>(() => m_Codec.Encode(value));
        }
        [Test] public void FinishedConstructionKeepsOneTickOvershoot()
        {
            var value = Fixture(); value.Objects[0].Construction = new ConstructionSaveData { RequestId = 12, ActionId = "build_hall", Duration = 2,
                Elapsed = 2.016f, Middle = true, Finished = true };
            Assert.That(m_Codec.Decode(m_Codec.Encode(value)).Objects[0].Construction.Elapsed, Is.EqualTo(2.016f));
        }
        [TestCase("")] [TestCase("{}")] [TestCase("{\"format\":\"a\",\"format\":\"b\"}")]
        [TestCase("{}{}")]
        public void BrokenJsonRejected(string json) => Assert.Throws<SaveValidationException>(() => m_Codec.Decode(Encoding.UTF8.GetBytes(json)));
        [Test] public void CorruptionRejected()
        {
            var bytes = m_Codec.Encode(Fixture()); bytes[bytes.Length / 2] ^= 1;
            Assert.Throws<SaveValidationException>(() => m_Codec.Decode(bytes));
            Assert.Throws<SaveValidationException>(() => m_Codec.Decode(new byte[] { 255, 254 }));
        }
        [Test] public void CatalogFingerprintIsOrderStableButConfigSensitive()
        {
            var catalog = new SaveCatalog(new[] { new SaveDefinition("b", SaveCapability.Resource), new SaveDefinition("a", SaveCapability.Body) }, new[] { "b", "a" }, Array.Empty<string>(), "config");
            var reordered = new SaveCatalog(new[] { new SaveDefinition("a", SaveCapability.Body), new SaveDefinition("b", SaveCapability.Resource) }, new[] { "a", "b" }, Array.Empty<string>(), "config");
            Assert.That(catalog.Fingerprint, Is.EqualTo(reordered.Fingerprint));
            Assert.That(Catalog("changed").Fingerprint, Is.Not.EqualTo(m_Catalog.Fingerprint));
            Assert.Throws<ArgumentException>(() => new SaveCatalog(new[] { new SaveDefinition("a", SaveCapability.Body), new SaveDefinition("a", SaveCapability.Body) }, Array.Empty<string>(), Array.Empty<string>(), "config"));
        }
        [Test] public void FirstWriteThenReplacementKeepsPreviousGeneration()
        {
            var storage = new SaveSlotStorage(m_Directory, m_Codec);
            storage.Write(SaveSlot.Manual, Fixture());
            Assert.That(storage.Read(SaveSlot.Manual).Snapshot.Generation, Is.EqualTo(1));
            Assert.That(File.Exists(Primary + ".bak"), Is.False);
            storage.Write(SaveSlot.Manual, Fixture(2)); storage.Write(SaveSlot.Manual, Fixture(3));
            Assert.That(storage.Read(SaveSlot.Manual).Snapshot.Generation, Is.EqualTo(3));
            Assert.That(m_Codec.Decode(File.ReadAllBytes(Primary + ".bak")).Generation, Is.EqualTo(2));
            Assert.That(File.Exists(Primary + ".tmp"), Is.False);
        }
        [TestCase(SaveCommitStage.TempCreated)] [TestCase(SaveCommitStage.TempWritten)] [TestCase(SaveCommitStage.TempFlushed)]
        [TestCase(SaveCommitStage.TempVerified)] [TestCase(SaveCommitStage.BeforeCommit)] [TestCase(SaveCommitStage.Committed)]
        public void CommitFaultKeepsAtLeastOneVerifiedGeneration(SaveCommitStage fault)
        {
            var initial = new SaveSlotStorage(m_Directory, m_Codec);
            initial.Write(SaveSlot.Manual, Fixture()); initial.Write(SaveSlot.Manual, Fixture(2));
            byte[] before = File.ReadAllBytes(Primary), backup = File.ReadAllBytes(Primary + ".bak");
            var storage = new SaveSlotStorage(m_Directory, m_Codec, stage => { if (stage == fault) throw new IOException("Injected " + stage); });
            Assert.Throws<IOException>(() => storage.Write(SaveSlot.Manual, Fixture(3)));
            Assert.That(storage.Phase, Is.EqualTo(SaveOperationPhase.Failed));
            if (fault == SaveCommitStage.Committed)
            {
                Assert.That(initial.Read(SaveSlot.Manual).Snapshot.Generation, Is.EqualTo(3));
                Assert.That(File.ReadAllBytes(Primary + ".bak"), Is.EqualTo(before));
            }
            else
            {
                Assert.That(File.ReadAllBytes(Primary), Is.EqualTo(before));
                Assert.That(File.ReadAllBytes(Primary + ".bak"), Is.EqualTo(backup));
            }
            initial.Write(SaveSlot.Manual, Fixture(4));
            Assert.That(initial.Read(SaveSlot.Manual).Snapshot.Generation, Is.EqualTo(4));
        }
        [Test] public void CorruptPrimaryUsesBackupWithoutModifyingEitherFile()
        {
            var storage = new SaveSlotStorage(m_Directory, m_Codec);
            storage.Write(SaveSlot.Manual, Fixture()); storage.Write(SaveSlot.Manual, Fixture(2));
            File.WriteAllText(Primary, "truncated"); byte[] backup = File.ReadAllBytes(Primary + ".bak");
            var result = storage.Read(SaveSlot.Manual);
            Assert.That(result.UsedBackup, Is.True); Assert.That(result.Snapshot.Generation, Is.EqualTo(1)); Assert.That(result.PrimaryError, Is.Not.Empty);
            Assert.That(File.ReadAllText(Primary), Is.EqualTo("truncated")); Assert.That(File.ReadAllBytes(Primary + ".bak"), Is.EqualTo(backup));
            storage.Write(SaveSlot.Manual, Fixture(3));
            Assert.That(storage.Read(SaveSlot.Manual).Snapshot.Generation, Is.EqualTo(3));
            Assert.That(File.ReadAllBytes(Primary + ".bak"), Is.EqualTo(backup));
            File.WriteAllText(Primary, "broken");
            File.WriteAllText(Primary + ".bak", "broken");
            Assert.Throws<SaveValidationException>(() => storage.Read(SaveSlot.Manual));
        }
        [Test] public void SizeLimitIsCheckedBeforeReadingWholeFile()
        {
            Directory.CreateDirectory(m_Directory);
            using (var stream = File.Create(Primary)) stream.SetLength(SaveValidator.MaxFileBytes + 1L);
            Assert.Throws<SaveValidationException>(() => new SaveSlotStorage(m_Directory, m_Codec).Read(SaveSlot.Manual));
        }
        [Test] public void DoubleRequestAndSecondStorageInstanceAreBlocked()
        {
            var other = new SaveSlotStorage(m_Directory, m_Codec);
            SaveSlotStorage storage = null;
            storage = new SaveSlotStorage(m_Directory, m_Codec, stage =>
            {
                if (stage != SaveCommitStage.BeforeCommit) return;
                Assert.Throws<InvalidOperationException>(() => storage.Read(SaveSlot.Manual));
                Assert.Throws<IOException>(() => other.Write(SaveSlot.Dawn, Fixture()));
            });
            storage.Write(SaveSlot.Manual, Fixture());
            Assert.That(storage.Phase, Is.EqualTo(SaveOperationPhase.Idle));
            other.Write(SaveSlot.Dawn, Fixture());
            Assert.That(other.Read(SaveSlot.Dawn).Snapshot.Generation, Is.EqualTo(1));
        }
        [Test] public void NoSaveAndInvalidSlotDoNotCreateFiles()
        {
            var storage = new SaveSlotStorage(m_Directory, m_Codec);
            Assert.Throws<FileNotFoundException>(() => storage.Read(SaveSlot.Manual));
            Assert.Throws<ArgumentOutOfRangeException>(() => storage.Write((SaveSlot)99, Fixture()));
            Assert.That(Directory.Exists(m_Directory), Is.False);
        }
        [Test] public void GenerationCannotRegressOrReplaceWithInvalidData()
        {
            var storage = new SaveSlotStorage(m_Directory, m_Codec);
            storage.Write(SaveSlot.Manual, Fixture(3)); byte[] before = File.ReadAllBytes(Primary);
            Assert.Throws<SaveValidationException>(() => storage.Write(SaveSlot.Manual, Fixture(2)));
            var invalid = Fixture(4); invalid.Player.Wallet.Wood = -1;
            Assert.Throws<SaveValidationException>(() => storage.Write(SaveSlot.Manual, invalid));
            Assert.That(File.ReadAllBytes(Primary), Is.EqualTo(before));
        }
    }
}
