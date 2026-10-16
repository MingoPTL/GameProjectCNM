using UnityEditor;

namespace ForestSurvival.Editor
{
    // Existing automation entry point now validates the active Burner equipment.
    public static class AK74UValidation
    {
        public static void RebuildSoldierAndRun() { SoldierModelSetup.Build(); Run(); }
        [MenuItem("Forest Survival/Legacy AK74U validation alias")]
        public static void Run() { BurnerPackValidation.Run(); }
    }
}
