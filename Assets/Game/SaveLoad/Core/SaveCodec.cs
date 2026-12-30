using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace RTS.SaveLoad
{
    public sealed class SaveCodec
    {
        // Historical Survival builds used different definition/technology manifests.
        // These are complete content fingerprints, scoped to their original schema.
        const string SurvivalV2 = "bcc1c3d5908c2424a2965e71dcfefb366ae5744b9ac73ac5e1712c94fac15f0d";
        const string SurvivalV3 = "3f9dd4ebd6e1b0ed5fe7e34f4520be90077cb3bd252e8791295b4006087467d8";
        // Full fingerprints from the two Four Rivals releases before construction costs.
        const string RivalsV11 = "76ed70900f5439394eaf6c7d935c8c31c7e1a1366e499bdfbc05ebde8882ab5c";
        const string RivalsV12 = "28601d7c62e47b2c703cef31b3dd0d8dbc78bc168833d836a5034a3ff2097ba9";
        // The first construction-cost build preceded the movement and receipt animation changes.
        const string RivalsV13 = "e77cf65497b547728dcf64f3638ff40480137505113c8a7a82001476e9ae6c88";
        // Menu hover adjustment only. Keep saves from the previous UI revision readable.
        const string BeforeMenuHoverV13 = "6aaa40557c9302ac4ebd9ee5757a27aa6f06a1720720d11db759239a22ef2248";
        const string BeforeTreeLayoutV13 = "3d2e2e0924dd3775168de57441f2e65be0705c079976db1e1b821c4f9c25eab1";
        const string BeforeTreeEffectsV13 = "df556770808e5e2bf8305b2a5ea7968fe0cd2c599b3cbe53caff35d5ffeb2baf";
        const string BeforeTreeFeedbackV13 = "378f7ec7a77cbc8e4c8678e7810d65fb48b56b8188cca0f9525f2d6e8424be66";
        const string BeforeMinimapCacheV13 = "02fa73f4dc7aa462c8df40af4f4318d27a440089129ed5441f99c785009b63a8";
        const string BeforeGroupPathsV13 = "571570c509961f15b5e5bb8e5d613bf5a48b18fe4e52c0257720c05994cf63b4";
        readonly SaveCatalog m_Catalog;
        static readonly UTF8Encoding Utf8 = new(false, true);
        sealed class RequiredFields : DefaultContractResolver
        {
            protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization serialization)
            {
                var property = base.CreateProperty(member, serialization);
                property.Required = Required.AllowNull;
                return property;
            }
        }
        static JsonSerializer Serializer() => JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new RequiredFields(), TypeNameHandling = TypeNameHandling.None,
            MissingMemberHandling = MissingMemberHandling.Error, DateParseHandling = DateParseHandling.None,
            Culture = CultureInfo.InvariantCulture, MaxDepth = 24, FloatParseHandling = FloatParseHandling.Double
        });
        public SaveCodec(SaveCatalog catalog) { m_Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog)); }
        public byte[] Encode(MatchSaveData snapshot)
        {
            SaveValidator.Validate(snapshot, m_Catalog);
            var serializer = Serializer();
            string payload = JObject.FromObject(snapshot, serializer).ToString(Formatting.None);
            byte[] bytes = Utf8.GetBytes(payload);
            var envelope = new JObject
            {
                ["format"] = "RTS.MatchSave", ["schemaVersion"] = SaveValidator.SchemaVersion,
                ["payloadBytes"] = bytes.Length, ["checksum"] = SaveCatalog.Hash(bytes), ["payload"] = payload
            };
            byte[] result = Utf8.GetBytes(envelope.ToString(Formatting.None));
            SaveValidator.Require(result.Length <= SaveValidator.MaxFileBytes, "Save file size limit exceeded.");
            return result;
        }
        public MatchSaveData Decode(byte[] bytes)
        {
            SaveValidator.Require(bytes != null && bytes.Length > 0 && bytes.Length <= SaveValidator.MaxFileBytes, "Invalid save file size.");
            try
            {
                var envelope = Parse(Utf8.GetString(bytes));
                SaveValidator.Require(envelope.Count == 5 && (string)envelope["format"] == "RTS.MatchSave"
                    && envelope["schemaVersion"]?.Type == JTokenType.Integer
                    && (int)envelope["schemaVersion"] is >= 2 and <= SaveValidator.SchemaVersion
                    && envelope["payloadBytes"]?.Type == JTokenType.Integer
                    && envelope["checksum"]?.Type == JTokenType.String && envelope["payload"]?.Type == JTokenType.String, "Invalid file envelope/schema.");
                string payload = (string)envelope["payload"];
                byte[] payloadBytes = Utf8.GetBytes(payload);
                SaveValidator.Require((long)envelope["payloadBytes"] == payloadBytes.Length
                    && (string)envelope["checksum"] == SaveCatalog.Hash(payloadBytes), "Save checksum/size mismatch.");
                var token = Parse(payload);
                ValidateTokens(token);
                int version = (int)envelope["schemaVersion"];
                SaveValidator.Require(token["SchemaVersion"]?.Type == JTokenType.Integer && (int)token["SchemaVersion"] == version,
                    "Inconsistent save schema.");
                if (version is 2 or 3)
                {
                    string source = token["ContentFingerprint"]?.Type == JTokenType.String ? (string)token["ContentFingerprint"] : null;
                    SaveValidator.Require(source != null && (version == 2 ? source == SurvivalV2 :
                        source == SurvivalV3 || source == m_Catalog.VersionThreeFingerprint || source == m_Catalog.Fingerprint),
                        "Unknown Survival content version.");
                    if (version == 2) UpgradeSurvivalV2(token);
                    token["ContentFingerprint"] = m_Catalog.Fingerprint;
                    if (token["Wave"] is JObject wave) wave.Add("OutpostCount", 0);
                    if (token["Objects"] is JArray items)
                        foreach (var item in items)
                            if (item is JObject obj && obj["Enemy"] is JObject enemy)
                            {
                                enemy.Add("OutpostId", 0);
                                enemy.Add("Order", 0);
                                enemy.Add("Home", new JObject { ["X"] = 0f, ["Y"] = 0f });
                                enemy.Add("RecruitmentTimer", 0f);
                            }
                }
                if (version < 5)
                {
                    if (token["Objects"] is JArray legacyObjects)
                        foreach (var item in legacyObjects)
                            if (item is JObject obj && obj["Resource"] is JObject resource)
                                foreach (string key in new[] { "InitialStock", "RemainingStock", "Richness" })
                                    if (resource[key] == null) resource.Add(key, 0);
                }
                if (version < 6)
                {
                    if (token["Wave"] is JObject wave)
                    {
                        bool wasPreview = (int?)wave["OutpostCount"] == 2
                            && token["Map"]?["Regions"] is JArray regions && regions.Count == 5;
                        wave["RivalHostileMask"] = wasPreview ? 3 : 0;
                        wave["TributeOfferedDay"] = 0;
                        wave["TruceUntilDay"] = 0;
                    }
                }
                if (version < 7)
                {
                    if (token["Wave"] is JObject wave) wave["RivalScouting"] = new JArray();
                }
                if (version < 8)
                {
                    if (token["Wave"] is JObject wave) wave["RivalAmbushes"] = new JArray();
                }
                if (version < 9)
                {
                    if (token["Wave"] is JObject wave) wave["RivalCampaign"] = false;
                }
                if (version < 10)
                {
                    if (token["Wave"] is JObject wave) wave["RivalJournal"] = new JArray();
                }
                if (version < 11)
                {
                    if (token["Wave"] is JObject wave) wave["RivalSupplies"] = new JArray();
                }
                if (version < 12)
                {
                    token["SchemaVersion"] = SaveValidator.SchemaVersion;
                    if (token["Wave"] is JObject wave) wave["RivalRewardChoices"] = 0;
                }
                // Saves predating the guide resume directly in gameplay.
                if (token["TutorialStep"] == null) token["TutorialStep"] = "";
                ValidateShape(token, typeof(MatchSaveData));
                var snapshot = token.ToObject<MatchSaveData>(Serializer());
                // Tutorial, SFX and camp presentation changed the baked catalog without changing v4 simulation data.
                if (version >= 4 && snapshot.ContentFingerprint != null
                    && (m_Catalog.AcceptsPreviousV4(snapshot.ContentFingerprint)
                        || version == 11 && snapshot.ContentFingerprint == RivalsV11
                        || version == 12 && snapshot.ContentFingerprint == RivalsV12
                        || version == 13 && (snapshot.ContentFingerprint == RivalsV13 || snapshot.ContentFingerprint == BeforeMenuHoverV13
                            || snapshot.ContentFingerprint == BeforeTreeLayoutV13 || snapshot.ContentFingerprint == BeforeTreeEffectsV13
                            || snapshot.ContentFingerprint == BeforeTreeFeedbackV13 || snapshot.ContentFingerprint == BeforeMinimapCacheV13
                            || snapshot.ContentFingerprint == BeforeGroupPathsV13)))
                    snapshot.ContentFingerprint = m_Catalog.Fingerprint;
                SaveValidator.Validate(snapshot, m_Catalog);
                return snapshot;
            }
            catch (Exception error) when (error is JsonException || error is DecoderFallbackException
                || error is FormatException || error is OverflowException || error is InvalidCastException || error is ArgumentException)
            { throw new SaveValidationException("Invalid save JSON: " + error.Message); }
        }
        // Only supply fields introduced after v2. Missing original fields must still fail ValidateShape.
        static void UpgradeSurvivalV2(JObject token)
        {
            static void Zeros(JObject target, params string[] keys)
            {
                foreach (string key in keys) target.Add(key, 0);
            }
            foreach (string path in new[] { "Player.Statistics", "Reports.PreviousDawn.Statistics", "Reports.LatestNight.Statistics" })
                if (token.SelectToken(path) is JObject stats) Zeros(stats, "SupplyArrows", "IssuedCrates");
            SaveValidator.Require(token["Objects"] is JArray objects && objects.Count <= SaveValidator.MaxObjects,
                "Invalid legacy object list.");
            foreach (var item in (JArray)token["Objects"])
            {
                if (item is not JObject obj) continue;
                if (obj["Actor"] is JObject actor)
                {
                    Zeros(actor, "MonkCastTarget", "MonkCast", "HitRecoilTime", "HitRecoilDistanceOverride",
                        "HoldSeconds", "QuietSeconds", "MarkSeconds", "BeaconCooldown", "AmmoShots", "LastBonusDay",
                        "BaseHealth", "LegionStacks", "Strikes", "Enraged", "SkillTime", "SkillCooldown", "BarrageClock",
                        "ChargeRemaining", "LancerBackdash", "RangedBackdash", "RangedBackdashCooldown");
                    actor.Add("HitRecoilDirection", new JObject { ["X"] = 0, ["Y"] = 0 });
                    actor.Add("MonkHealNext", false);
                    actor.Add("WarriorCombo", false);
                    actor.Add("LancerThrust", false);
                }
                if (obj["Resource"] is JObject resource) Zeros(resource, "Harvests", "GuardianDay", "GuardianCooldown");
                if (obj["Depot"] is JObject depot)
                    Zeros(depot, "Stored", "Crates", "Rations", "SupplyDay", "RationsUsed", "LastRepairDay", "LastMealDay");
                if (obj["Enemy"] is JObject enemy)
                {
                    Zeros(enemy, "Chill", "PullTime", "CollapseDamage");
                    enemy.Add("PullCenter", new JObject { ["X"] = 0, ["Y"] = 0 });
                }
                if (obj["Projectile"] is JObject shot)
                    Zeros(shot, "PreviousHit", "EarlierHit", "FirstHit", "Effects", "Pierce", "Bounces", "MonkImpactRadius");
            }
        }

        static JObject Parse(string text)
        {
            using var input = new StringReader(text);
            using var reader = new JsonTextReader(input) { MaxDepth = 24, DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Double };
            var result = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error, CommentHandling = CommentHandling.Load });
            SaveValidator.Require(!reader.Read(), "Trailing JSON content.");
            return result;
        }
        static void ValidateTokens(JToken token)
        {
            if (token is JArray array) SaveValidator.Require(array.Count <= SaveValidator.MaxDimension * SaveValidator.MaxDimension, "JSON array limit exceeded.");
            if (token.Type == JTokenType.Float)
            {
                double number = (double)token;
                SaveValidator.Require(!double.IsNaN(number) && !double.IsInfinity(number), "Non-finite JSON number.");
            }
            SaveValidator.Require(token.Type != JTokenType.Comment && token.Type != JTokenType.Constructor
                && token.Type != JTokenType.Undefined, "Unsupported JSON token.");
            foreach (var child in token.Children()) ValidateTokens(child);
        }
        static void ValidateShape(JToken token, Type type)
        {
            if (token.Type == JTokenType.Null)
            { SaveValidator.Require(!type.IsValueType, "Null scalar in save."); return; }
            if (type == typeof(string))
            { SaveValidator.Require(token.Type == JTokenType.String, "Expected JSON string."); return; }
            if (type == typeof(bool))
            { SaveValidator.Require(token.Type == JTokenType.Boolean, "Expected JSON boolean."); return; }
            if (type == typeof(int) || type == typeof(long))
            {
                SaveValidator.Require(token.Type == JTokenType.Integer, "Expected JSON integer.");
                long value = (long)token;
                SaveValidator.Require(type != typeof(int) || value >= int.MinValue && value <= int.MaxValue, "Integer out of range.");
                return;
            }
            // Older saves predate the worker breakdown and enemy counter.
            if (type == typeof(StatisticsSaveData) && token is JObject stats
                && stats["WorkersLost"] == null && stats["EnemiesKilled"] == null)
            {
                stats["WorkersLost"] = 0;
                stats["EnemiesKilled"] = 0;
            }
            if (type == typeof(float))
            { SaveValidator.Require(token.Type == JTokenType.Float || token.Type == JTokenType.Integer, "Expected JSON number."); return; }
            if (type == typeof(byte[]))
            {
                SaveValidator.Require(token.Type == JTokenType.String && ((string)token).Length <= (SaveValidator.MaxDimension * SaveValidator.MaxDimension + 2) / 3 * 4, "Invalid/oversized binary mask.");
                return;
            }
            if (type.IsArray)
            {
                int maximum = type.GetElementType() == typeof(TrainingSaveData) ? SaveValidator.MaxQueue
                    : type.GetElementType() == typeof(GatheringSaveData) ? 3 : SaveValidator.MaxObjects;
                SaveValidator.Require(token is JArray array && array.Count <= maximum, "Invalid/oversized typed array.");
                foreach (var child in token.Children()) ValidateShape(child, type.GetElementType());
                return;
            }
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            SaveValidator.Require(token is JObject obj && obj.Count == fields.Length, "Missing or unknown snapshot field.");
            foreach (var field in fields)
            {
                var child = token[field.Name];
                SaveValidator.Require(child != null, "Missing snapshot field: " + field.Name);
                ValidateShape(child, field.FieldType);
            }
        }
    }
}
