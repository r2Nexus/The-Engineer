using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using TheEngineer.TheEngineerCode.Character;
using TheEngineer.TheEngineerCode.Powers;
using TheEngineer.TheEngineerCode.Util;

namespace TheEngineer.TheEngineerCode.Cards.Attacks;

[Pool(typeof(TheEngineerCardPool))]
public class Excavate() : TheEngineerCard(
    0,
    CardType.Attack,
    CardRarity.Ancient,
    TargetType.AnyEnemy)
{
    private const decimal BASE_DAMAGE = 20m;
    private const decimal UPGRADE_DAMAGE = 5m;

    private const decimal BASE_PRODUCE = 2m;
    private const decimal BASE_COPPER = 2m;
    private const decimal UPGRADE_COPPER = 1m;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(BASE_DAMAGE, ValueProp.Move),
        new ProduceVar(BASE_PRODUCE),
        new PowerVar<CopperPower>(BASE_COPPER)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<CopperPower>(),
        HoverTipFactory.FromCard<Material>()
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);

        await CommonActions.CardAttack(this, play)
            .Execute(choiceContext);

        await MaterialHelper.ProduceMaterial(
            this,
            choiceContext,
            (int)DynamicVars.Produce().BaseValue,
            MaterialDestination.Hand);

        await CommonActions.ApplySelf<CopperPower>(choiceContext,this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(UPGRADE_DAMAGE);
        DynamicVars.Power<CopperPower>().UpgradeValueBy(UPGRADE_COPPER);
    }
}