namespace Lewd_Meme_Seedbed_Expansion
{
    public class ModEntry : IMod
    {
        public const string ModId = "lewd_meme_seedbed_expansion";

        public void Init(ModManifest manifest)
        {
            OriginPheromone.Ensure();
        }

        public void OnEnable()
        {
            // ModLoader 已在调用 Init/OnEnable 前以 "mod." + ModId 自动执行 Harmony.PatchAll(assembly)，
            // 并在停用时自动 UnpatchAll；此处不再手动 PatchAll，避免所有补丁被挂两份导致双倍触发。
            OriginPheromone.Ensure();
            GuestCorrupt.Register();
            TentacleEvolution.RefreshAllLive();
            ElectronicMaiden.AttachAllOutputs();
            ElectronicMaidenBadge.Enable();
        }

        public void OnDisable()
        {
            FamiliarBody.Reset();
            SeedbedRepOverflow.Reset();
            FoodBankFullPrice.Reset();
            ElectronicMaidenBadge.Disable();
            ElectronicMaiden.DetachAllOutputs();
            OriginPheromone.Stop();
            GuestCorrupt.Unregister();
        }
    }
}
