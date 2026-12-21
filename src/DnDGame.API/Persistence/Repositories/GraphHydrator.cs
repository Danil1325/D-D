using DnDGame.Domain.Entities.Game;

namespace DnDGame.API.Persistence.Repositories;

internal static class GraphHydrator
{
    public static StoryNode HydrateNode(GameUnitOfWork store, StoryNode node)
    {
        node.Choices = store.Choices
            .Where(c => c.StoryNodeId == node.Id)
            .Select(c => HydrateChoice(store, c))
            .ToList();

        if (node.EnemyId.HasValue)
        {
            node.Enemy = store.Enemies.FirstOrDefault(e => e.Id == node.EnemyId.Value);
        }

        if (node.NextNodeId.HasValue)
        {
            node.NextNode = FindShallow(store, node.NextNodeId.Value);
        }

        return node;
    }

    private static Choice HydrateChoice(GameUnitOfWork store, Choice choice)
    {
        if (choice.EnemyId.HasValue)
        {
            choice.Enemy = store.Enemies.FirstOrDefault(e => e.Id == choice.EnemyId.Value);
        }

        if (choice.NextNodeId.HasValue)
        {
            choice.NextNode = FindShallow(store, choice.NextNodeId.Value);
        }

        if (choice.FailureNodeId.HasValue)
        {
            choice.FailureNode = FindShallow(store, choice.FailureNodeId.Value);
        }

        return choice;
    }

    private static StoryNode? FindShallow(GameUnitOfWork store, int id) =>
        store.StoryNodes.FirstOrDefault(n => n.Id == id);
}
