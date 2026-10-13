namespace ForestSurvival.Editor
{
    public static class MonsterPackBuilder
    {
        [UnityEditor.MenuItem("Forest Survival/Rebuild Monsters")]
        public static void Build() => CreatureAssetBuilder.Build();
    }
}
