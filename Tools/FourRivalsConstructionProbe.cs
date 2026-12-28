// Unity MCP csharp-exec. Run in campaign Play Mode.
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FourRivalsConstructionProbe
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();

    public static async Task<string> Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Campaign Play Mode first.");
        var load = SceneManager.LoadSceneAsync("ProceduralGame");
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!load.isDone || Find<GameSceneCompositionRoot>()?.IsReady != true)
        {
            Check(Time.realtimeSinceStartup < deadline, "Campaign startup timed out.");
            await Task.Delay(30);
        }
        var game = Find<GameManager>();
        var bridge = Find<SwarmGameBridge>();
        var map = Find<TilemapManager>();
        var worker = game.GetFriendlyUnits(true).OfType<WorkerUnit>().First();
        var action = AssetDatabase.LoadAssetAtPath<BuildActionSo>("Assets/Game/ScriptableObjects/Units/BuildBarrackAction.asset");
        var place = typeof(GameManager).GetMethod("TryStartConstruction", BindingFlags.NonPublic | BindingFlags.Instance);
        Check(bridge.Gameplay.UsesCampaignPricing, "Campaign prices were not enabled.");
        game.AddResources(2000, 2000, 0);
        var expected = new[] { 1d, 1.35d, 1.35d * 1.35d };
        var quotes = new System.Collections.Generic.List<string>();
        foreach (double scale in expected)
        {
            var quote = game.QuoteConstruction(action);
            Check(quote.Wood == (int)Math.Round(action.WoodCost * scale, MidpointRounding.AwayFromZero)
                && quote.Gold == (int)Math.Round(action.GoldCost * scale, MidpointRounding.AwayFromZero), "Incorrect price tier.");
            var candidate = Vector3.zero;
            bool found = false;
            for (int r = 4; r <= 12 && !found; r++)
            for (int x = -r; x <= r && !found; x++)
            for (int y = -r; y <= r && !found; y++)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != r) continue;
                var preview = new PlacementProcess(action, map, worker.transform.position + new Vector3(x, y), null, 5, game);
                Check(preview.WoodCost == quote.Wood && preview.GoldCost == quote.Gold, "Placement quote differs.");
                found = preview.TryGetPlacementPosition(out candidate);
                preview.CleanUp();
            }
            Check(found, "Could not find a valid placement.");
            int wood = game.Wood, gold = game.Gold;
            Check((bool)place.Invoke(game, new object[] { action, candidate, worker }), "Placement refused.");
            Check(game.Wood == wood - quote.Wood && game.Gold == gold - quote.Gold, "Placement debit differs from quote.");
            quotes.Add($"{quote.Wood} wood/{quote.Gold} gold");
        }
        return "PASS: accepted three foundations with a fresh quote and exact debit each time: " + string.Join(", ", quotes);
    }

    static void Check(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }
}
