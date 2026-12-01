using HarmonyLib;

namespace Lewd_Meme_Seedbed_Expansion
{
    public class ModEntry : IMod
    {
        public const string ModId = "lewd_meme_seedbed_expansion";

        Harmony harmony;

        public void Init(ModManifest manifest)
        {
            OriginPheromone.Ensure();
        }

        public void OnEnable()
        {
            OriginPheromone.Ensure();
            GuestCorrupt.Register();
            harmony = new Harmony(ModId);
            harmony.UnpatchAll(ModId);
            harmony.PatchAll(typeof(ModEntry).Assembly);
            TentacleEvolution.RefreshAllLive();
        }

        public void OnDisable()
        {
            OriginPheromone.Stop();
            GuestCorrupt.Unregister();
            if (harmony != null)
            {
                harmony.UnpatchAll(ModId);
            }
        }
    }
}
