using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using TheEngineer.TheEngineerCode.Cards;
using TheEngineer.TheEngineerCode.Character;
using TheEngineer.TheEngineerCode.Hooks;
using TheEngineer.TheEngineerCode.Powers;

namespace TheEngineer.TheEngineerCode.Util;

public enum MaterialSource
{
    Hand,
    Draw,
    Discard,
    Stock
}

public enum MaterialDestination
{
    Hand,
    Draw,
    Discard
}

public readonly record struct MaterialRef(CardPile Pile, CardModel Card);

public static class MaterialHelper
{
    public static int CountMaterial(CardModel sourceCard, MaterialSource source)
        => CountMaterial(sourceCard.Owner, source);

    public static int CountMaterial(Player? owner, MaterialSource source)
    {
        if (owner == null)
            return 0;

        return GetMaterials(owner, source).Count
               + GetCopperAmount(owner, source);
    }

    public static bool CanConsumeMaterial(
        CardModel sourceCard,
        int amount,
        MaterialSource source)
        => CanConsumeMaterial(sourceCard.Owner, amount, source);

    private static bool CanConsumeMaterial(
        Player? owner,
        int amount,
        MaterialSource source)
    {
        if (owner == null || amount <= 0)
            return false;

        if (HasFreeConsume(owner))
            return true;

        return CountMaterial(owner, source) >= amount;
    }

    public static Task<bool> ConsumeMaterial(CardModel sourceCard,
        PlayerChoiceContext choiceContext,
        int amount,
        MaterialSource source, CardPlay? play = null)
        => ConsumeMaterial(
            sourceCard.Owner,
            choiceContext,
            amount,
            source,
            sourceCard,
            play);

    public static async Task<bool> ConsumeMaterial(
        Player? owner,
        PlayerChoiceContext choiceContext,
        int amount,
        MaterialSource source,
        AbstractModel? causedBy = null,
        CardPlay? play = null)
    {
        if (owner == null || amount <= 0)
            return false;

        if (await TrySpendFreeConsume(owner, choiceContext, causedBy))
        {
            await EngineerHooks.OnConsumed(
                owner.Creature.CombatState,
                choiceContext,
                owner,
                amount,
                source,
                causedBy,
                play);

            return true;
        }

        var materials = GetMaterials(owner, source);
        var copperAmount = GetCopperAmount(owner, source);

        if (materials.Count + copperAmount < amount)
            return false;

        var handMaterialCount = materials.Count(
            material => material.Pile == PileType.Hand.GetPile(owner));

        var handMaterialToSpend = Math.Min(handMaterialCount, amount);
        var copperToSpend = Math.Min(copperAmount, amount - handMaterialToSpend);
        var remainingMaterialToSpend = amount - handMaterialToSpend - copperToSpend;

        for (var i = 0; i < handMaterialToSpend; i++)
            await ExhaustMaterial(choiceContext, materials[i].Card);

        await SpendCopper(
            owner,
            choiceContext,
            copperToSpend,
            causedBy);

        for (var i = 0; i < remainingMaterialToSpend; i++)
            await ExhaustMaterial(
                choiceContext,
                materials[handMaterialToSpend + i].Card);

        await EngineerHooks.OnConsumed(
            owner.Creature.CombatState,
            choiceContext,
            owner,
            amount,
            source,
            causedBy,
            play);

        return true;
    }

    public static Task<int> ConsumeAllMaterial(CardModel sourceCard,
        PlayerChoiceContext choiceContext,
        MaterialSource source, CardPlay? play = null)
        => ConsumeAllMaterial(
            sourceCard.Owner,
            choiceContext,
            source,
            sourceCard,
            play);

    public static async Task<int> ConsumeAllMaterial(
        Player? owner,
        PlayerChoiceContext choiceContext,
        MaterialSource source,
        AbstractModel? causedBy = null,
        CardPlay? play = null)
    {
        if (owner == null)
            return 0;

        var materials = GetMaterials(owner, source);
        var copperAmount = GetCopperAmount(owner, source);
        var amount = materials.Count + copperAmount;

        if (amount <= 0)
            return 0;

        var handPile = PileType.Hand.GetPile(owner);

        foreach (var material in materials.Where(m => m.Pile == handPile))
            await ExhaustMaterial(choiceContext, material.Card);

        await SpendCopper(
            owner,
            choiceContext,
            copperAmount,
            causedBy);

        foreach (var material in materials.Where(m => m.Pile != handPile))
            await ExhaustMaterial(choiceContext, material.Card);

        await EngineerHooks.OnConsumed(
            owner.Creature.CombatState,
            choiceContext,
            owner,
            amount,
            source,
            causedBy,
            play);

        return amount;
    }

    public static Task<int> ProduceMaterial(
        CardModel sourceCard,
        PlayerChoiceContext choiceContext,
        int amount,
        MaterialDestination destination)
        => ProduceMaterial(
            sourceCard.Owner,
            choiceContext,
            amount,
            destination,
            sourceCard);

    public static async Task<int> ProduceMaterial(
        Player? owner,
        PlayerChoiceContext choiceContext,
        int amount,
        MaterialDestination destination,
        AbstractModel? causedBy = null)
    {
        if (owner == null || amount <= 0)
            return 0;

        PileType pileType = destination switch
        {
            MaterialDestination.Hand => PileType.Hand,
            MaterialDestination.Draw => PileType.Draw,
            MaterialDestination.Discard => PileType.Discard,
            _ => throw new ArgumentOutOfRangeException(nameof(destination))
        };

        var combatState = owner.Creature.CombatState;

        if (combatState == null)
            return 0;

        var produced = 0;

        for (var i = 0; i < amount; i++)
        {
            CardModel material = CreateProducedMaterial(owner, combatState);

            await CardPileCmd.AddGeneratedCardToCombat(
                material,
                pileType,
                owner);

            produced++;
        }

        if (produced > 0)
        {
            await EngineerHooks.OnProduced(
                combatState,
                choiceContext,
                owner,
                produced,
                destination,
                causedBy);
        }

        return produced;
    }

    public static async Task<int> ProduceMaterial(
        CardModel sourceCard,
        PlayerChoiceContext choiceContext,
        MaterialDestination destination,
        List<CardModel> materials,
        Player? target = null,
        CardPilePosition cardPilePosition = CardPilePosition.Bottom)
    {
        if (materials.Count == 0 || materials.Any(m => !IsMaterial(m)))
            return 0;

        target ??= sourceCard.Owner;

        var combatState = target.Creature.CombatState;

        if (combatState == null)
            return 0;

        PileType pileType = destination switch
        {
            MaterialDestination.Hand => PileType.Hand,
            MaterialDestination.Draw => PileType.Draw,
            MaterialDestination.Discard => PileType.Discard,
            _ => throw new ArgumentOutOfRangeException(nameof(destination))
        };

        var produced = 0;

        foreach (var material in materials)
        {
            if (cardPilePosition == CardPilePosition.Random)
            {
                CardCmd.PreviewCardPileAdd(
                        await CardPileCmd.AddGeneratedCardToCombat(
                            material,
                            pileType,
                            target,
                            cardPilePosition)
                );
            }
            else
            {
                await CardPileCmd.AddGeneratedCardToCombat(
                    material,
                    pileType,
                    target,
                    cardPilePosition);
            }

            produced++;
        }

        if (produced > 0)
        {
            await EngineerHooks.OnProduced(
                combatState,
                choiceContext,
                sourceCard.Owner,
                produced,
                destination,
                sourceCard);
        }

        return produced;
    }
    
    public static async Task<int> ProduceMaterial(
        PowerModel sourcePower,
        PlayerChoiceContext choiceContext,
        MaterialDestination destination,
        List<CardModel> materials,
        Player? target = null,
        CardPilePosition cardPilePosition = CardPilePosition.Bottom)
    {
        if (materials.Count == 0 || materials.Any(m => !IsMaterial(m)))
            return 0;

        target ??= sourcePower.Owner.Player;

        var combatState = target?.Creature.CombatState;

        if (combatState == null)
            return 0;

        PileType pileType = destination switch
        {
            MaterialDestination.Hand => PileType.Hand,
            MaterialDestination.Draw => PileType.Draw,
            MaterialDestination.Discard => PileType.Discard,
            _ => throw new ArgumentOutOfRangeException(nameof(destination))
        };

        var produced = 0;

        foreach (var material in materials)
        {
            await CardPileCmd.AddGeneratedCardToCombat(
                material,
                pileType,
                target,
                cardPilePosition);

            produced++;
        }

        if (produced > 0)
        {
            await EngineerHooks.OnProduced(
                combatState,
                choiceContext,
                sourcePower.Owner.Player!,
                produced,
                destination,
                null);
        }

        return produced;
    }
    
    private static CardModel CreateProducedMaterial(
        Player owner,
        ICombatState combatState)
    {
        OverhaulModPower? overhaulMod = GetOverhaulModPower(owner);

        if (overhaulMod != null)
        {
            CardModel replacement = overhaulMod.CreateMaterialReplacement(owner);

            EnsureMaterialKeyword(replacement);
            return replacement;
        }

        CardModel material = combatState.CreateCard<Material>(owner);

        EnsureMaterialKeyword(material);
        return material;
    }

    private static OverhaulModPower? GetOverhaulModPower(Player owner)
    {
        return owner.Creature
            .Powers
            .OfType<OverhaulModPower>()
            .FirstOrDefault(power => power.Amount > 0);
    }

    private static void EnsureMaterialKeyword(CardModel card)
    {
        if (!card.Keywords.Contains(TheEngineerKeyWords.Material))
            card.AddKeyword(TheEngineerKeyWords.Material);
    }

    private static bool IsMaterial(CardModel? card)
    {
        return card != null
               && (
                   card is Material
                   || card.Keywords.Contains(TheEngineerKeyWords.Material)
               );
    }

    private static bool HasFreeConsume(Player owner)
    {
        return GetFreeConsumePower(owner) != null;
    }

    private static FreeConsumePower? GetFreeConsumePower(Player owner)
    {
        return owner.Creature
            .Powers
            .OfType<FreeConsumePower>()
            .FirstOrDefault(power => power.Amount > 0);
    }

    private static async Task<bool> TrySpendFreeConsume(
        Player owner,
        PlayerChoiceContext choiceContext,
        AbstractModel? causedBy = null)
    {
        FreeConsumePower? freeConsume = GetFreeConsumePower(owner);

        if (freeConsume == null)
            return false;

        freeConsume.Flash();

        await CommonActions.Apply<FreeConsumePower>(
            choiceContext,
            owner.Creature,
            causedBy as CardModel,
            -1m);

        return true;
    }

    private static List<MaterialRef> GetMaterials(Player owner, MaterialSource source)
    {
        var result = source switch
        {
            MaterialSource.Hand =>
                ReadPile(PileType.Hand.GetPile(owner)),

            MaterialSource.Draw =>
                ReadPile(PileType.Draw.GetPile(owner)),

            MaterialSource.Discard =>
                ReadPile(PileType.Discard.GetPile(owner)),

            MaterialSource.Stock =>
                ReadPile(PileType.Hand.GetPile(owner))
                    .Concat(ReadPile(PileType.Draw.GetPile(owner)))
                    .Concat(ReadPile(PileType.Discard.GetPile(owner))),

            _ => Enumerable.Empty<MaterialRef>()
        };

        return result.ToList();
    }

    private static IEnumerable<MaterialRef> ReadPile(CardPile pile)
    {
        foreach (var card in pile.Cards)
        {
            if (IsMaterial(card))
                yield return new MaterialRef(pile, card);
        }
    }

    private static async Task ExhaustMaterial(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool causedByEthereal = false)
    {
        if (CombatManager.Instance.IsOverOrEnding)
            return;

        var combatState = card.CombatState ?? card.Owner.Creature.CombatState;

        if (card.Keywords.Contains(TheEngineerKeyWords.Science))
        {
            await CardCmd.AutoPlay(choiceContext, card, null);
        }
        else
        {
            await CardPileCmd.Add(card, PileType.Exhaust);

            if (combatState != null)
            {
                CombatManager.Instance.History.CardExhausted(combatState, card);

                await Hook.AfterCardExhausted(
                    combatState,
                    choiceContext,
                    card,
                    causedByEthereal);
            }
        }
    }
    
    private static int GetCopperAmount(Player owner, MaterialSource source)
    {
        if (source is not (MaterialSource.Hand or MaterialSource.Stock))
            return 0;

        return (int)(owner.Creature.Powers
            .OfType<CopperPower>()
            .FirstOrDefault(power => power.Amount > 0)?.Amount ?? 0m);
    }

    private static async Task SpendCopper(
        Player owner,
        PlayerChoiceContext choiceContext,
        int amount,
        AbstractModel? causedBy = null)
    {
        if (amount <= 0)
            return;

        await CommonActions.Apply<CopperPower>(
            choiceContext,
            owner.Creature,
            causedBy as CardModel,
            -amount);
    }
}