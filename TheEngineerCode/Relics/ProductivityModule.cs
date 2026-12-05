using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using TheEngineer.TheEngineerCode.Cards;
using TheEngineer.TheEngineerCode.Hooks;
using TheEngineer.TheEngineerCode.Util;

namespace TheEngineer.TheEngineerCode.Relics;

public sealed class ProductivityModule : TheEngineerRelic, IOnConsumed
{
    private bool _triggeredThisTurn;

    public override RelicRarity Rarity => RelicRarity.Rare;
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        EngineerHoverTips.GetStaticHoverTip("THEENGINEER-CONSUMEALL"),
        EngineerHoverTips.GetStaticHoverTip("THEENGINEER-PRODUCEALL"),
        HoverTipFactory.FromCard<Material>()
    ];

    public async Task OnConsumed(
        PlayerChoiceContext choiceContext, 
        Player player, 
        int amount, 
        MaterialSource source,
        AbstractModel? causedBy, 
        CardPlay? play)
    {
        if (player != Owner)
            return;

        if (_triggeredThisTurn)
            return;

        if (amount <= 0)
            return;

        _triggeredThisTurn = true;

        Flash();

        await MaterialHelper.ProduceMaterial(
            player,
            choiceContext,
            1,
            MaterialDestination.Hand,
            this);
    }

    public override Task AfterPlayerTurnStart(
        PlayerChoiceContext choiceContext,
        Player player)
    {
        if (player == Owner)
            _triggeredThisTurn = false;

        return Task.CompletedTask;
    }
}