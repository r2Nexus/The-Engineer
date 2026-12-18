using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using TheEngineer.TheEngineerCode.Character;
using TheEngineer.TheEngineerCode.Powers;
using TheEngineer.TheEngineerCode.Util;

namespace TheEngineer.TheEngineerCode.Cards.Skills;

[Pool(typeof(TheEngineerCardPool))]
public sealed class PersonalBattery() : TheEngineerCard(
    0,
    CardType.Skill,
    CardRarity.Rare,
    TargetType.Self)
{
    private const int BASE_CARDS = 2;

    private const decimal BASE_CHARGE_INITIAL = 2m;
    private const decimal BASE_CHARGE_MAX = 9m;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromCard<PowerCell>(IsUpgraded),
        EnergyHoverTip,
        HoverTipFactory.FromPower<PersonalBatteryPower>(),
        EngineerHoverTips.GetStaticHoverTip("THEENGINEER-PRODUCEALL")
    ];

    
    protected override HashSet<CardTag> CanonicalTags =>
    [
        TheEngineerCardTags.Charge
    ];
    protected override bool ShouldGlowGoldInternal => ChargeHelper.IsFull(this);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(BASE_CARDS),

        new ChargeInitialVar(BASE_CHARGE_INITIAL),
        new ChargeCurrentVar(BASE_CHARGE_INITIAL),
        new ChargeMaxVar(BASE_CHARGE_MAX)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await CreatureCmd.TriggerAnim(
            Owner.Creature,
            "Cast",
            Owner.Character.CastAnimDelay);

        bool charged = await ChargeHelper.TrySpendFullCharge(choiceContext, this, this);

        var destination = charged
            ? MaterialDestination.Hand
            : MaterialDestination.Draw;
        var order = charged
            ? CardPilePosition.Bottom
            : CardPilePosition.Random;

        var powerCells = new List<CardModel>();
        
        for (int i = 0; i < DynamicVars.Cards.IntValue; i++)
        {
            PowerCell powerCell = CombatState.CreateCard<PowerCell>(Owner);

            if (IsUpgraded)
                CardCmd.Upgrade(powerCell);
            powerCells.Add(powerCell);
        }
        
        await MaterialHelper.ProduceMaterial(this,choiceContext, MaterialDestination.Hand, powerCells, Owner,order);
    }

    protected override void OnUpgrade()
    {
    }
}