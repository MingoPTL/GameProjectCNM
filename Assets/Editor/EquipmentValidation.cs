using UnityEditor;

namespace ForestSurvival.Editor
{
    // Existing automation entry point now validates the active Burner equipment.
    public static class EquipmentValidation
    {
        [MenuItem("Forest Survival/Validate Equipment Poses")]
        public static void Run() { BurnerPackValidation.Run(); }
    }
}
