using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DnDGame.Domain.Engine.Models;
using DnDGame.Domain.Engine.Effects;
using DnDGame.Domain.Entities.Game;
using DnDGame.Domain.Entities.Cards;

namespace DnDGame.API.Persistence;

internal static class ArenaJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { ConfigureArena } },
        PropertyNameCaseInsensitive = true
    };

    private static void ConfigureArena(JsonTypeInfo info)
    {
        if (info.Type == typeof(ActiveEffect))
            info.PolymorphismOptions = new JsonPolymorphismOptions
            {
                DerivedTypes = {
                    new(typeof(BurnEffect), "burn"), new(typeof(PoisonEffect), "poison"),
                    new(typeof(StrengthEffect), "strength"), new(typeof(DefenseUpEffect), "defense"),
                    new(typeof(WeakEffect), "weak"), new(typeof(VulnerableEffect), "vulnerable")
                }
            };

        if (info.Type == typeof(PlayerCard))
            foreach (var field in info.Properties.Where(p => p.Name is "Quantity" or "Unlocked" or "VisibilityRule"))
                field.Set = (target,value) => typeof(PlayerCard).GetProperty(field.Name)!.SetValue(target,value);

        foreach (var property in info.Properties)
            if ((info.Type == typeof(PlayerCard) && property.Name == "Card")
                || (info.Type == typeof(SessionLogEntry) && property.Name == "GameSession")
                || (info.Type == typeof(GameSession) && property.Name is "PlayerCharacter" or "Adventure" or "CurrentNode" or "LogEntries")
                || (info.Type == typeof(Battle) && property.Name is "GameSession" or "Enemy")
                || (info.Type == typeof(BattleDeck) && property.Name == "Deck"))
                property.ShouldSerialize = (_, _) => false;
    }

}
