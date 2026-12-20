using DnDGame.Domain.Entities.Cards;

namespace DnDGame.BusinessLayer.Dtos.Battles;

/// <summary>Display details and effective values for a card in the player’s hand.</summary>
public class CardInstanceDto
{
    public Guid InstanceId { get; init; }
    public int CardId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int Cost { get; init; }
    public int Damage { get; init; }
    public string EffectType { get; init; } = string.Empty;

    public static CardInstanceDto FromDomain(CardInstance card) => new()
    {
        InstanceId = card.InstanceId,
        CardId = card.CardId,
        Name = card.Card.Name,
        Description = card.Card.Description,
        Cost = card.GetEffectiveCost(),
        Damage = card.GetEffectiveDamage(),
        EffectType = card.Card.EffectType.ToString()
    };
}
