// Compatibility entry point. Run from an existing Play session; never closes the editor.
public static class MonsterSpawnValidation
{
    public static void Begin() => ForestSurvival.Editor.CreatureCombatValidation.Run();
}
