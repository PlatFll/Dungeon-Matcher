/// <summary>Player-facing inspection text from the selected enemy definition.</summary>
public static class CombatGuide
{
    public static string Enemy(EnemyActor actor)
    {
        var definition = actor.Definition;
        string text = definition.InspectionSummary;
        if (actor.HasSpecialAbility && definition.SpecialAbilityKind == EnemySpecialAbilityKind.ApplyPlayerStatus &&
            definition.appliedPlayerStatus != null)
        {
            var status = definition.appliedPlayerStatus;
            return text + "\n\n" + status.displayName + ": " + status.description;
        }
        return text;
    }
}
